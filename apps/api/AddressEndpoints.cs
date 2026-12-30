using System.Security.Claims;
using Npgsql;

namespace Conflumix.Api;

public static class AddressEndpoints
{
    private sealed record AddressInput(string Label,string RecipientName,string ContactEmail,
        string ContactPhone,string Line1,string Area,string City,string Province,string Country,
        string? PostalCode,string? Landmark,string? DeliveryInstructions,bool IsDefault,Guid? LocationId=null,bool ClearLocation=false);

    public static IEndpointRouteBuilder MapAddressEndpoints(this IEndpointRouteBuilder app)
    {
        var group=app.MapGroup("/api/account/addresses").RequireAuthorization().RequireRateLimiting("seller");
        group.MapGet("",List);
        group.MapPost("",Create);
        return app;
    }
    private static async Task<(Guid? Id,IResult? Error)> User(ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        if(db.DataSource is null)return(null,Results.StatusCode(503));
        var profile=await profiles.EnsureAsync(principal,ct);
        return profile is {Status:"active"}?(profile.AccountId,null):(null,Results.Unauthorized());
    }
    private static async Task<IResult> List(ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,HttpContext context,CancellationToken ct)
    {
        context.Response.Headers.CacheControl="private, no-store";
        var user=await User(principal,profiles,db,ct);
        if(user.Error is not null)return user.Error;
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        var archive=await AccountAddressManagement.ArchiveReady(connection,null,ct)?" AND archived_at IS NULL":"";
        await using var command=new NpgsqlCommand($"""
            SELECT id,label,recipient_name,contact_email,contact_phone,line1,area,city,
              province,country,postal_code,landmark,delivery_instructions,is_default,xmin::text,location_id
            FROM app.user_address WHERE user_id=@user{archive} ORDER BY is_default DESC,updated_at DESC,id DESC LIMIT 20
            """,connection);
        command.Parameters.AddWithValue("user",user.Id!.Value);
        var items=new List<object>();
        await using var reader=await command.ExecuteReaderAsync(ct);
        while(await reader.ReadAsync(ct))items.Add(new{
            id=reader.GetGuid(0),label=reader.IsDBNull(1)?null:reader.GetString(1),
            recipientName=reader.IsDBNull(2)?null:reader.GetString(2),
            contactEmail=reader.IsDBNull(3)?null:reader.GetString(3),
            contactPhone=reader.IsDBNull(4)?null:reader.GetString(4),
            line1=reader.GetString(5),area=reader.IsDBNull(6)?null:reader.GetString(6),
            city=reader.IsDBNull(7)?null:reader.GetString(7),
            province=reader.IsDBNull(8)?null:reader.GetString(8),country=reader.GetString(9),
            postalCode=reader.IsDBNull(10)?null:reader.GetString(10),
            landmark=reader.IsDBNull(11)?null:reader.GetString(11),
            deliveryInstructions=reader.IsDBNull(12)?null:reader.GetString(12),
            isDefault=reader.GetBoolean(13),version=reader.GetString(14),locationId=reader.IsDBNull(15)?(Guid?)null:reader.GetGuid(15)});
        return Results.Ok(new{items});
    }
    private static async Task<IResult> Create(AddressInput input,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var user=await User(principal,profiles,db,ct);
        if(user.Error is not null)return user.Error;
        if(input.Label?.Length>60 || string.IsNullOrWhiteSpace(input.RecipientName)||input.RecipientName.Length>120||
            !System.Net.Mail.MailAddress.TryCreate(input.ContactEmail,out _)||
            string.IsNullOrWhiteSpace(input.ContactPhone)||input.ContactPhone.Length>24||
            string.IsNullOrWhiteSpace(input.Line1)||input.Line1.Length>160||
            string.IsNullOrWhiteSpace(input.Area)||input.Area.Length>120||
            string.IsNullOrWhiteSpace(input.City)||input.City.Length>100||
            string.IsNullOrWhiteSpace(input.Province)||input.Province.Length>100||
            input.Country!="Pakistan"||input.PostalCode?.Length>20||
            input.Landmark?.Length>160||input.DeliveryInstructions?.Length>500)
            return Results.BadRequest(new{error="Provide a complete valid Pakistan address."});
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(ct);
        if(await GeographicSelection.Validate(connection,tx,input.LocationId,ct) is {} geographyError)return Results.BadRequest(new{error=geographyError});
        await AccountAddressManagement.Lock(connection,tx,user.Id!.Value,ct);
        var archive=await AccountAddressManagement.ArchiveReady(connection,tx,ct)?" AND archived_at IS NULL":"";
        await using(var count=new NpgsqlCommand($"SELECT count(*) FROM app.user_address WHERE user_id=@user{archive}",connection,tx)){
            count.Parameters.AddWithValue("user",user.Id!.Value);
            if((long)(await count.ExecuteScalarAsync(ct))!>=20)return Results.Conflict(new{error="Keep at most 20 saved addresses."});
        }
        if(input.IsDefault)
        {
            await using var clear=new NpgsqlCommand("UPDATE app.user_address SET is_default=false WHERE user_id=@user AND is_default",connection,tx);
            clear.Parameters.AddWithValue("user",user.Id!.Value);
            await clear.ExecuteNonQueryAsync(ct);
        }
        await using var command=new NpgsqlCommand("""
            INSERT INTO app.user_address(user_id,label,recipient_name,contact_email,contact_phone,
              line1,area,city,province,country,postal_code,landmark,delivery_instructions,is_default,location_id)
            VALUES (@user,@label,@recipient,@email,@phone,@line1,@area,@city,@province,'Pakistan',
              @postal,@landmark,@instructions,@is_default,@geography) RETURNING id
            """,connection,tx);
        command.Parameters.AddWithValue("user",user.Id!.Value);
        command.Parameters.AddWithValue("label",(object?)input.Label?.Trim()??DBNull.Value);
        command.Parameters.AddWithValue("recipient",input.RecipientName.Trim());
        command.Parameters.AddWithValue("email",input.ContactEmail.Trim());
        command.Parameters.AddWithValue("phone",input.ContactPhone.Trim());
        command.Parameters.AddWithValue("line1",input.Line1.Trim());
        command.Parameters.AddWithValue("area",input.Area.Trim());
        command.Parameters.AddWithValue("city",input.City.Trim());
        command.Parameters.AddWithValue("province",input.Province.Trim());
        command.Parameters.AddWithValue("postal",(object?)input.PostalCode?.Trim()??DBNull.Value);
        command.Parameters.AddWithValue("landmark",(object?)input.Landmark?.Trim()??DBNull.Value);
        command.Parameters.AddWithValue("instructions",(object?)input.DeliveryInstructions?.Trim()??DBNull.Value);
        command.Parameters.AddWithValue("is_default",input.IsDefault);
        GeographicSelection.Bind(command,input.LocationId,input.ClearLocation);
        var id=(Guid)(await command.ExecuteScalarAsync(ct))!;
        await tx.CommitAsync(ct);
        return Results.Created($"/api/account/addresses/{id}",new{id});
    }
}
