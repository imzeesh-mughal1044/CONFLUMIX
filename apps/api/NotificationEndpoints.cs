using System.Security.Claims;
using Npgsql;

namespace Conflumix.Api;

public static class NotificationEndpoints
{
    public static IEndpointRouteBuilder MapNotificationEndpoints(this IEndpointRouteBuilder app)
    {
        var group=app.MapGroup("/api/notifications").RequireAuthorization().RequireRateLimiting("seller");
        group.MapGet("",List);
        group.MapGet("/unread-count",Count);
        group.MapPost("/{id:guid}/read",Read);
        group.MapPost("/read-all",ReadAll);
        return app;
    }

    public static async Task Add(NpgsqlConnection connection,NpgsqlTransaction transaction,
        Guid recipient,string mode,string type,string title,string body,string entityType,
        Guid entityId,string link,string dedupe,CancellationToken ct)
    {
        await using var command=new NpgsqlCommand("""
            INSERT INTO app.notification(recipient_user_id,type_code,title,body,entity_type,entity_id,
              deep_link,mode,dedupe_key)
            VALUES (@recipient,@type,@title,@body,@entity_type,@entity_id,@link,@mode,@dedupe)
            ON CONFLICT (recipient_user_id,dedupe_key) WHERE dedupe_key IS NOT NULL DO NOTHING
            """,connection,transaction);
        command.Parameters.AddWithValue("recipient",recipient);
        command.Parameters.AddWithValue("type",type);
        command.Parameters.AddWithValue("title",title);
        command.Parameters.AddWithValue("body",body);
        command.Parameters.AddWithValue("entity_type",entityType);
        command.Parameters.AddWithValue("entity_id",entityId);
        command.Parameters.AddWithValue("link",link);
        command.Parameters.AddWithValue("mode",mode);
        command.Parameters.AddWithValue("dedupe",dedupe);
        await command.ExecuteNonQueryAsync(ct);
    }

    private static async Task<(Guid? User,IResult? Error)> Resolve(ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        if(db.DataSource is null)return(null,Results.StatusCode(503));
        var profile=await profiles.EnsureAsync(principal,ct);
        return profile is { Status:"active" } ? (profile.AccountId,null) : (null,Results.Unauthorized());
    }
    private static async Task<IResult> List(HttpRequest request,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var resolved=await Resolve(principal,profiles,db,ct);
        if(resolved.Error is not null)return resolved.Error;
        var page=int.TryParse(request.Query["page"],out var parsedPage)?parsedPage:1;
        var size=int.TryParse(request.Query["pageSize"],out var parsedSize)?parsedSize:20;
        var mode=request.Query["mode"].ToString();
        if(page<1||page>10000||size<1||size>50||mode is not ("" or "trove" or "reuse" or "forge" or "haven" or "account"))
            return Results.BadRequest(new{error="Invalid notification filter."});
        await using var connection=await db.DataSource!.OpenConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            SELECT id,CASE WHEN mode IS NULL AND entity_type IN ('task','task_proposal','task_assignment','task_submission','task_completion') THEN 'forge' ELSE coalesce(mode,'account') END AS source_mode,type_code,title,body,entity_type,entity_id,deep_link,read_at,created_at,
              count(*) OVER() FROM app.notification
            WHERE recipient_user_id=@recipient AND (@mode='' OR
              CASE WHEN mode IS NULL AND entity_type IN ('task','task_proposal','task_assignment','task_submission','task_completion') THEN 'forge' ELSE coalesce(mode,'account') END=@mode)
            ORDER BY created_at DESC,id DESC LIMIT @size OFFSET @offset
            """,connection);
        command.Parameters.AddWithValue("recipient",resolved.User!.Value);
        command.Parameters.AddWithValue("mode",mode);
        command.Parameters.AddWithValue("size",size);
        command.Parameters.AddWithValue("offset",(page-1)*size);
        var items=new List<object>();long total=0;
        await using var reader=await command.ExecuteReaderAsync(ct);
        while(await reader.ReadAsync(ct))
        {
            total=reader.GetInt64(10);
            items.Add(new{id=reader.GetGuid(0),mode=reader.GetString(1),
                type=reader.GetString(2),title=reader.GetString(3),body=reader.IsDBNull(4)?null:reader.GetString(4),
                entityType=reader.IsDBNull(5)?null:reader.GetString(5),
                entityId=reader.IsDBNull(6)?(Guid?)null:reader.GetGuid(6),
                href=reader.IsDBNull(7)?null:SafeInternalLink(reader.GetString(7)),
                readAt=reader.IsDBNull(8)?(DateTime?)null:reader.GetDateTime(8),
                createdAt=reader.GetDateTime(9)});
        }
        return Results.Ok(new{items,total,page,pageSize=size});
    }
    private static string? SafeInternalLink(string value)
    {
        if (!value.StartsWith('/') || value.StartsWith("//") || value.Contains('\\') ||
            value.Any(char.IsControl) || value.Contains("%2f",StringComparison.OrdinalIgnoreCase) ||
            value.Contains("%5c",StringComparison.OrdinalIgnoreCase)) return null;
        return value;
    }
    private static async Task<IResult> Count(ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,CancellationToken ct)
    {
        var resolved=await Resolve(principal,profiles,db,ct);
        if(resolved.Error is not null)return resolved.Error;
        await using var connection=await db.DataSource!.OpenConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            SELECT count(*) FROM app.notification WHERE recipient_user_id=@recipient AND read_at IS NULL
            """,connection);
        command.Parameters.AddWithValue("recipient",resolved.User!.Value);
        return Results.Ok(new{count=(long)(await command.ExecuteScalarAsync(ct)??0L)});
    }
    private static async Task<IResult> Read(Guid id,ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,CancellationToken ct)
    {
        var resolved=await Resolve(principal,profiles,db,ct);
        if(resolved.Error is not null)return resolved.Error;
        await using var connection=await db.DataSource!.OpenConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            UPDATE app.notification SET read_at=coalesce(read_at,now())
            WHERE id=@id AND recipient_user_id=@recipient RETURNING id
            """,connection);
        command.Parameters.AddWithValue("id",id);
        command.Parameters.AddWithValue("recipient",resolved.User!.Value);
        return await command.ExecuteScalarAsync(ct) is null ? Results.NotFound() : Results.NoContent();
    }
    private static async Task<IResult> ReadAll(ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,CancellationToken ct)
    {
        var resolved=await Resolve(principal,profiles,db,ct);
        if(resolved.Error is not null)return resolved.Error;
        await using var connection=await db.DataSource!.OpenConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            UPDATE app.notification SET read_at=now()
            WHERE recipient_user_id=@recipient AND read_at IS NULL
            """,connection);
        command.Parameters.AddWithValue("recipient",resolved.User!.Value);
        var count=await command.ExecuteNonQueryAsync(ct);
        return Results.Ok(new{updated=count});
    }
}
