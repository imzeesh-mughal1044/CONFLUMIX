using System.Security.Claims;
using Npgsql;

namespace Conflumix.Api;

public static class AccountAddressManagement
{
    public sealed record AddressInput(string? Label,string? RecipientName,string? ContactEmail,string? ContactPhone,
        string? Line1,string? Area,string? City,string? Province,string? Country,string? PostalCode,string? Landmark,
        string? DeliveryInstructions,bool IsDefault,string? Version,Guid? LocationId=null,bool ClearLocation=false);
    public static void MapAccountAddressManagement(this IEndpointRouteBuilder app)
    {
        var g=app.MapGroup("/api/account/addresses").RequireAuthorization().RequireRateLimiting("seller");
        g.MapPut("/{id:guid}",Edit);g.MapDelete("/{id:guid}",Remove);
    }
    public static bool Valid(AddressInput i)=>!string.IsNullOrWhiteSpace(i.Version)&&i.Version.Length<=20&&
        (i.Label?.Length??0)<=60&&i.RecipientName?.Trim().Length is >=1 and <=120&&
        System.Net.Mail.MailAddress.TryCreate(i.ContactEmail,out _)&&i.ContactEmail?.Length<=254&&
        i.ContactPhone is not null&&System.Text.RegularExpressions.Regex.IsMatch(i.ContactPhone,@"\A\+?[0-9 ()-]{7,24}\z")&&i.Line1?.Trim().Length is >=1 and <=160&&
        i.Area?.Trim().Length is >=1 and <=120&&i.City?.Trim().Length is >=1 and <=100&&
        i.Province?.Trim().Length is >=1 and <=100&&i.Country=="Pakistan"&&
        (i.PostalCode?.Length??0)<=20&&(i.Landmark?.Length??0)<=160&&(i.DeliveryInstructions?.Length??0)<=500;
    internal static async Task<bool> ArchiveReady(NpgsqlConnection c,NpgsqlTransaction? tx,CancellationToken ct)
    {await using var q=new NpgsqlCommand("SELECT EXISTS(SELECT 1 FROM pg_attribute WHERE attrelid='app.user_address'::regclass AND attname='archived_at' AND NOT attisdropped)",c,tx);return (bool)(await q.ExecuteScalarAsync(ct))!;}
    static async Task<IResult> Edit(Guid id,AddressInput input,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        if(!Valid(input))return Results.BadRequest(new{error="Provide a complete valid address and reload before editing."});
        if(db.DataSource is null)return Results.StatusCode(503);var actor=await AccountProfileEndpoints.Identity(user,profiles,ct);if(actor is null)return Results.Unauthorized();
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(ct);
        if(await GeographicSelection.Validate(c,tx,input.LocationId,ct) is {} geographyError)return Results.BadRequest(new{error=geographyError});
        var archived=await ArchiveReady(c,tx,ct)?" AND archived_at IS NULL":"";
        await Lock(c,tx,actor.AccountId,ct);
        await using(var gate=new NpgsqlCommand($"SELECT xmin::text FROM app.user_address WHERE id=@id AND user_id=@actor{archived} FOR UPDATE",c,tx)){
            gate.Parameters.AddWithValue("id",id);gate.Parameters.AddWithValue("actor",actor.AccountId);
            var token=(string?)await gate.ExecuteScalarAsync(ct);if(token is null)return Results.NotFound();
            if(token!=input.Version)return Results.Conflict(new{error="The address changed. Reload before saving."});
        }
        if(input.IsDefault){await using var clear=new NpgsqlCommand("UPDATE app.user_address SET is_default=false,updated_at=now() WHERE user_id=@actor AND is_default AND id<>@id",c,tx);clear.Parameters.AddWithValue("actor",actor.AccountId);clear.Parameters.AddWithValue("id",id);await clear.ExecuteNonQueryAsync(ct);}
        await using var q=new NpgsqlCommand("""
            UPDATE app.user_address SET label=@label,recipient_name=@recipient,contact_email=@email,contact_phone=@phone,
              line1=@line,area=@area,city=@city,province=@province,postal_code=@postal,landmark=@landmark,
              delivery_instructions=@instructions,is_default=@default,location_id=CASE WHEN @changeGeography THEN @geography ELSE location_id END,updated_at=now() WHERE id=@id AND user_id=@actor
            """,c,tx);
        q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("actor",actor.AccountId);
        foreach(var (name,value) in new[]{("label",input.Label),("recipient",input.RecipientName),("email",input.ContactEmail),("phone",input.ContactPhone),("line",input.Line1),("area",input.Area),("city",input.City),("province",input.Province),("postal",input.PostalCode),("landmark",input.Landmark),("instructions",input.DeliveryInstructions)})q.Parameters.AddWithValue(name,value?.Trim()??"");
        GeographicSelection.Bind(q,input.LocationId,input.ClearLocation);
        q.Parameters.AddWithValue("default",input.IsDefault);await q.ExecuteNonQueryAsync(ct);await tx.CommitAsync(ct);return Results.NoContent();
    }
    internal static async Task Lock(NpgsqlConnection c,NpgsqlTransaction tx,Guid actor,CancellationToken ct)
    {await using var q=new NpgsqlCommand("SELECT id FROM app.app_user WHERE id=@actor FOR UPDATE",c,tx);q.Parameters.AddWithValue("actor",actor);await q.ExecuteScalarAsync(ct);}
    static async Task<IResult> Remove(Guid id,HttpRequest request,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var version=request.Headers.IfMatch.ToString();if(version.Length is <1 or >20)return Results.BadRequest(new{error="Reload the address before removal."});
        if(db.DataSource is null)return Results.StatusCode(503);var actor=await AccountProfileEndpoints.Identity(user,profiles,ct);if(actor is null)return Results.Unauthorized();
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(ct);
        if(!await ArchiveReady(c,tx,ct))return Results.Problem(statusCode:503,title:"Address removal awaits the approved archive migration. Existing addresses and checkout remain available.");
        await Lock(c,tx,actor.AccountId,ct);
        await using var q=new NpgsqlCommand("UPDATE app.user_address SET archived_at=now(),is_default=false,updated_at=now() WHERE id=@id AND user_id=@actor AND xmin::text=@version AND archived_at IS NULL",c,tx);
        q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("actor",actor.AccountId);q.Parameters.AddWithValue("version",version);
        if(await q.ExecuteNonQueryAsync(ct)!=1)return Results.Conflict(new{error="The address was changed or is unavailable. Reload your addresses."});
        await tx.CommitAsync(ct);return Results.NoContent();
    }
}
