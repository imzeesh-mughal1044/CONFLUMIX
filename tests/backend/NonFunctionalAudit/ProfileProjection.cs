using System.Reflection;
using System.Text.Json;
using Conflumix.Api;
using Npgsql;

internal static class ProfileProjection
{
    public static async Task Run(NpgsqlConnection c,string output)
    {
        await using var tx=await c.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead);
        try {
            await using(var bounds=new NpgsqlCommand("SET TRANSACTION READ ONLY; SET LOCAL statement_timeout='3s'; SET LOCAL lock_timeout='500ms'",c,tx))await bounds.ExecuteNonQueryAsync();
            var identities=new List<(Guid Id,Guid Auth,string Email,string Status)>();
            await using(var find=new NpgsqlCommand("SELECT id,auth_user_id,email,status FROM app.app_user WHERE lower(email)=ANY(@emails) AND auth_user_id IS NOT NULL ORDER BY id LIMIT 3",c,tx)) {
                find.Parameters.AddWithValue("emails",new[]{"rehan1159ravian@gmail.com","ravianzeeshan036@gmail.com","skill.learn1603@gmail.com"});
                await using var rows=await find.ExecuteReaderAsync();while(await rows.ReadAsync())identities.Add((rows.GetGuid(0),rows.GetGuid(1),rows.GetString(2),rows.GetString(3)));
            }
            if(identities.Count!=3)throw new InvalidOperationException("Three approved existing identities required.");
            var type=typeof(ProfileStore);var flags=BindingFlags.NonPublic|BindingFlags.Static;
            var current=(string)type.GetProperty("InitializedAccountSql",flags)!.GetValue(null)!;
            var tail=current[current.IndexOf("SELECT account.id",StringComparison.Ordinal)..];
            var projection="WITH account AS (SELECT id,auth_user_id,email,status FROM app.app_user WHERE id=@id) "+tail;
            var profile=type.GetMethod("ReadProfileAsync",flags)!;var access=type.GetMethod("ReadSellerAccessAsync",flags)!;
            var comparisons=new List<object>();
            foreach(var actor in identities) {
                var oldProfile=await (Task<(string FullName,string DisplayName)>)profile.Invoke(null,[c,tx,actor.Id,CancellationToken.None])!;
                var oldAccess=await (Task<SellerAccess>)access.Invoke(null,[c,tx,actor.Id,CancellationToken.None])!;
                await using var query=new NpgsqlCommand(projection,c,tx);query.Parameters.AddWithValue("id",actor.Id);
                await using var row=await query.ExecuteReaderAsync();if(!await row.ReadAsync())throw new InvalidOperationException("Projection absent.");
                var next=new SellerAccess(row.GetBoolean(6),row.GetBoolean(7),row.GetBoolean(8),row.GetBoolean(9),row.IsDBNull(10)?null:row.GetString(10),row.IsDBNull(11)?null:row.GetString(11));
                var equal=row.GetGuid(0)==actor.Id&&row.GetGuid(1)==actor.Auth&&row.GetString(2)==actor.Email&&row.GetString(3)==actor.Status
                    &&(row.IsDBNull(4)?"CONFLUMIX user":row.GetString(4))==oldProfile.FullName
                    &&(row.IsDBNull(5)?"CONFLUMIX user":row.GetString(5))==oldProfile.DisplayName&&next==oldAccess;
                if(!equal)throw new InvalidOperationException("Profile projection differs.");
                comparisons.Add(new{equal=true,immutableIdentityPreserved=true,profilePreserved=true,freshSellerEligibilityPreserved=true});
            }
            var categoryComparisons=new List<object>();
            var owners=new List<(Guid Config,Guid Seller,Guid Store,string Mode)>();
            await using(var find=new NpgsqlCommand("SELECT cfg.id,cfg.seller_profile_id,cfg.store_id,cfg.mode FROM app.seller_category_configuration cfg JOIN app.seller_profile s ON s.id=cfg.seller_profile_id WHERE s.user_id=ANY(@owners) ORDER BY cfg.id LIMIT 6",c,tx)) {
                find.Parameters.AddWithValue("owners",identities.Select(x=>x.Id).ToArray());
                await using var r=await find.ExecuteReaderAsync();while(await r.ReadAsync())owners.Add((r.GetGuid(0),r.GetGuid(1),r.GetGuid(2),r.GetString(3)));
            }
            foreach(var owner in owners) {
                var categoryType=typeof(SellerCategoryEndpoints);
                var contextType=categoryType.GetNestedType("SellerContext",BindingFlags.NonPublic)!;
                var context=Activator.CreateInstance(contextType,[owner.Seller,owner.Store])!;
                var configuration=await (Task<SellerCategoryConfigurationDto>)categoryType.GetMethod("ReadConfiguration",flags)!.Invoke(null,[c,context,owner.Mode,CancellationToken.None])!;
                var categories=new HashSet<Guid>();var attributes=new HashSet<Guid>();
                await using(var q=new NpgsqlCommand("SELECT category_id FROM app.seller_category_selection WHERE configuration_id=@id; SELECT attribute_id FROM app.seller_attribute_selection WHERE configuration_id=@id",c,tx)) {
                    q.Parameters.AddWithValue("id",owner.Config);await using var r=await q.ExecuteReaderAsync();
                    while(await r.ReadAsync())categories.Add(r.GetGuid(0));await r.NextResultAsync();while(await r.ReadAsync())attributes.Add(r.GetGuid(0));
                }
                var equal=categories.SetEquals(configuration.CategoryIds)&&attributes.SetEquals(configuration.AttributeIds);
                if(!equal)throw new InvalidOperationException("Category selection projection differs.");
                categoryComparisons.Add(new{mode=owner.Mode,equal=true,categories=categories.Count,attributes=attributes.Count});
            }
            await File.WriteAllTextAsync(output,JsonSerializer.Serialize(new{utc=DateTimeOffset.UtcNow,comparisons,categoryComparisons,
                scope="Existing authorized identities; SELECT-only equivalence against the retained original profile/seller readers. No account UPDATE, role change, new identity, credential or business row export. Mutation statement separately EXPLAINed without ANALYZE."},new JsonSerializerOptions{WriteIndented=true}));
            Console.WriteLine($"PASS: three identity/profile/seller projections and {categoryComparisons.Count} category selection sets exactly equal; read-only transaction rolled back.");
        }finally{await tx.RollbackAsync();}
    }
}
