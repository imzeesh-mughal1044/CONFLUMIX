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
        group.MapGet("/counts",Count);
        group.MapPost("/seen",Seen);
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
        var unread=request.Query["unread"].ToString();
        if(page<1||page>10000||size<1||size>50||unread is not ("" or "true" or "false")||mode is not ("" or "trove" or "reuse" or "forge" or "haven" or "account"))
            return Results.BadRequest(new{error="Invalid notification filter."});
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            SELECT id,CASE WHEN mode IS NULL AND entity_type IN ('task','task_proposal','task_assignment','task_submission','task_completion','task_price_confirmation') THEN 'forge' ELSE coalesce(mode,'account') END AS source_mode,type_code,title,body,entity_type,entity_id,deep_link,read_at,created_at,
              count(*) OVER(),seen_at FROM app.notification
            WHERE recipient_user_id=@recipient AND (NOT @unread OR read_at IS NULL) AND (@mode='' OR
              CASE WHEN mode IS NULL AND entity_type IN ('task','task_proposal','task_assignment','task_submission','task_completion','task_price_confirmation') THEN 'forge' ELSE coalesce(mode,'account') END=@mode)
            ORDER BY created_at DESC,id DESC LIMIT @size OFFSET @offset
            """,connection);
        command.Parameters.AddWithValue("recipient",resolved.User!.Value);
        command.Parameters.AddWithValue("mode",mode);
        command.Parameters.AddWithValue("unread",unread=="true");
        command.Parameters.AddWithValue("size",size);
        command.Parameters.AddWithValue("offset",(page-1)*size);
        var items=new List<NotificationItem>();long total=0;
        await using var reader=await command.ExecuteReaderAsync(ct);
        while(await reader.ReadAsync(ct))
        {
            total=reader.GetInt64(10);
            items.Add(new NotificationItem(reader.GetGuid(0),reader.GetString(1),reader.GetString(2),reader.GetString(3),reader.IsDBNull(4)?null:reader.GetString(4),reader.IsDBNull(5)?null:reader.GetString(5),reader.IsDBNull(6)?null:reader.GetGuid(6),reader.IsDBNull(7)?null:SafeInternalLink(reader.GetString(7)),reader.IsDBNull(8)?null:reader.GetDateTime(8),reader.GetDateTime(9),reader.IsDBNull(11)?null:reader.GetDateTime(11)));
        }
        await reader.DisposeAsync();
        var destinations=await HavenNotificationDestinations.Resolve(connection,resolved.User.Value,items.Where(i=>i.mode=="haven" || i.entityType is "donation_claim" or "donation_match" or "haven_listing_opportunity" or "haven_contribution" or "haven_financial_contribution" or "haven_sponsorship").Select(i=>i.id).ToArray(),ct);
        items=items.Select(i=>destinations.TryGetValue(i.id,out var href)?i with{href=href}:i).ToList();
        return Results.Ok(new{items,total,page,pageSize=size});
    }
    private sealed record NotificationItem(Guid id,string mode,string type,string title,string? body,string? entityType,Guid? entityId,string? href,DateTime? readAt,DateTime createdAt,DateTime? seenAt);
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
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            SELECT count(*) FILTER (WHERE read_at IS NULL),count(*) FILTER (WHERE seen_at IS NULL)
            FROM app.notification WHERE recipient_user_id=@recipient
            """,connection);
        command.Parameters.AddWithValue("recipient",resolved.User!.Value);
        await using var reader=await command.ExecuteReaderAsync(ct);
        await reader.ReadAsync(ct);
        return Results.Ok(new{count=reader.GetInt64(0),unreadCount=reader.GetInt64(0),unseenCount=reader.GetInt64(1)});
    }
    private static async Task<IResult> Read(Guid id,ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,CancellationToken ct)
    {
        var resolved=await Resolve(principal,profiles,db,ct);
        if(resolved.Error is not null)return resolved.Error;
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            UPDATE app.notification SET read_at=coalesce(read_at,now()),seen_at=coalesce(seen_at,read_at,now())
            WHERE id=@id AND recipient_user_id=@recipient RETURNING id
            """,connection);
        command.Parameters.AddWithValue("id",id);
        command.Parameters.AddWithValue("recipient",resolved.User!.Value);
        return await command.ExecuteScalarAsync(ct) is null ? Results.NotFound() : Results.NoContent();
    }
    public sealed record NotificationBatch(Guid[]? Ids);

    private static Task<IResult> Seen(NotificationBatch batch,ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,CancellationToken ct) => UpdateBatch(batch,false,principal,profiles,db,ct);

    // One statement and MVCC snapshot define the eligible existing set. In particular,
    // a notification committed after this statement starts is never swept into it,
    // even if its producer transaction began earlier and supplied an older created_at.
    private const string ReadAllSql = """
        WITH boundary AS MATERIALIZED (SELECT statement_timestamp() AS cutoff),
        changed AS (
            UPDATE app.notification SET read_at=boundary.cutoff,
              seen_at=coalesce(seen_at,boundary.cutoff)
            FROM boundary
            WHERE recipient_user_id=@recipient AND read_at IS NULL
              AND created_at<=boundary.cutoff
            RETURNING id
        )
        SELECT (SELECT count(*) FROM changed),cutoff FROM boundary
        """;

    private static async Task<IResult> ReadAll(ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,CancellationToken ct)
    {
        var resolved=await Resolve(principal,profiles,db,ct);
        if(resolved.Error is not null)return resolved.Error;
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand(ReadAllSql,connection);
        command.Parameters.AddWithValue("recipient",resolved.User!.Value);
        await using var reader=await command.ExecuteReaderAsync(ct);
        await reader.ReadAsync(ct);
        return Results.Ok(new{updated=reader.GetInt64(0),cutoff=reader.GetDateTime(1)});
    }

    private static async Task<IResult> UpdateBatch(NotificationBatch batch,bool read,ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,CancellationToken ct)
    {
        if(batch.Ids is not { Length: >0 and <=50 } || batch.Ids.Any(id=>id==Guid.Empty))
            return Results.BadRequest(new{error="Supply between 1 and 50 notification IDs from the retrieved batch."});
        var resolved=await Resolve(principal,profiles,db,ct);
        if(resolved.Error is not null)return resolved.Error;
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            UPDATE app.notification SET seen_at=coalesce(seen_at,read_at,now()),
              read_at=CASE WHEN @read THEN coalesce(read_at,now()) ELSE read_at END
            WHERE recipient_user_id=@recipient AND id=ANY(@ids)
              AND (seen_at IS NULL OR (@read AND read_at IS NULL))
            """,connection);
        command.Parameters.AddWithValue("recipient",resolved.User!.Value);
        command.Parameters.AddWithValue("ids",batch.Ids.Distinct().ToArray());
        command.Parameters.AddWithValue("read",read);
        var count=await command.ExecuteNonQueryAsync(ct);
        return Results.Ok(new{updated=count});
    }
}
