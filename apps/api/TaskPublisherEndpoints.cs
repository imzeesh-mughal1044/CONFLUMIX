using System.Security.Claims;
using Npgsql;

namespace Conflumix.Api;

public static class TaskPublisherEndpoints
{
    public static void MapTaskPublisherEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/tasks/mine", Mine).RequireAuthorization();
        app.MapPost("/api/tasks/{taskId:guid}/close", Close).RequireAuthorization();
        app.MapGet("/api/tasks/mine/analytics", Analytics).RequireAuthorization();
    }

    private static async Task<List<PublisherTask>> Read(NpgsqlConnection connection, Guid owner, CancellationToken ct)
    {
        await using var command=connection.CreateCommand();
        command.CommandText="""
            SELECT t.id,t.title,t.status,t.version,t.published_at,t.deadline,t.created_at,t.updated_at,
                   c.name,c.slug,
                   (SELECT count(*)::int FROM app.task_proposal p WHERE p.task_id=t.id AND p.status <> 'draft'),
                   a.id,profile.display_name,completion.completed_at
            FROM app.task t
            LEFT JOIN ref.category c ON c.id=t.category_id
            LEFT JOIN app.task_assignment a ON a.task_id=t.id
            LEFT JOIN app.user_profile profile ON profile.user_id=a.solver_user_id
            LEFT JOIN app.task_completion completion ON completion.task_id=t.id AND completion.outcome='completed'
            WHERE t.owner_user_id=@owner ORDER BY t.created_at DESC,t.id;
            """;
        command.Parameters.AddWithValue("owner",owner);
        await using var reader=await command.ExecuteReaderAsync(ct); var rows=new List<PublisherTask>();
        while(await reader.ReadAsync(ct))
        {
            var status=reader.GetString(2); var assigned=!reader.IsDBNull(11);
            rows.Add(new(reader.GetGuid(0),reader.GetString(1),status,reader.GetInt32(3),
                reader.IsDBNull(4)?null:reader.GetDateTime(4),reader.IsDBNull(5)?null:reader.GetDateTime(5),reader.GetDateTime(6),reader.GetDateTime(7),
                reader.IsDBNull(8)?null:reader.GetString(8),reader.IsDBNull(9)?null:reader.GetString(9),reader.GetInt32(10),
                assigned?reader.GetGuid(11):null,reader.IsDBNull(12)?null:reader.GetString(12),reader.IsDBNull(13)?null:reader.GetDateTime(13),
                TaskPublisherRules.CanAuthor(status,assigned),TaskPublisherRules.CanClose(status,assigned)));
        }
        return rows;
    }

    private static async Task<IResult> Mine(ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var profile=await profiles.EnsureAsync(user,ct); if(profile is null)return Results.Unauthorized();
        if(db.DataSource is null)return Results.StatusCode(503);
        await using var connection=await db.DataSource.OpenObservedConnectionAsync(ct);
        return Results.Ok(await Read(connection,profile.AccountId,ct));
    }

    private static async Task<IResult> Close(Guid taskId,TaskCloseInput input,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var profile=await profiles.EnsureAsync(user,ct); if(profile is null)return Results.Unauthorized();
        if(profile.Status is "suspended" or "deleted")return Results.Forbid();
        if(db.DataSource is null)return Results.StatusCode(503);
        await using var connection=await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var transaction=await connection.BeginTransactionAsync(ct);
        await using var check=connection.CreateCommand();check.Transaction=transaction;
        check.CommandText="SELECT status,version,EXISTS(SELECT 1 FROM app.task_assignment a WHERE a.task_id=t.id) FROM app.task t WHERE id=@id AND owner_user_id=@owner FOR UPDATE;";
        check.Parameters.AddWithValue("id",taskId);check.Parameters.AddWithValue("owner",profile.AccountId);
        await using var reader=await check.ExecuteReaderAsync(ct);
        if(!await reader.ReadAsync(ct))return Results.NotFound();
        var status=reader.GetString(0);var version=reader.GetInt32(1);var assigned=reader.GetBoolean(2);await reader.CloseAsync();
        if(version!=input.Version)return Results.Conflict(new {error="This task changed. Refresh before closing."});
        if(!TaskPublisherRules.CanClose(status,assigned))return Results.Conflict(new {error="Only unassigned published tasks receiving proposals or under review can be closed here."});
        await using var command=connection.CreateCommand();command.Transaction=transaction;
        command.CommandText="""
            UPDATE app.task SET status='closed',closed_at=now(),updated_at=now(),version=version+1 WHERE id=@id AND owner_user_id=@owner;
            INSERT INTO app.task_activity(task_id,event_type,actor_user_id,detail) VALUES(@id,'task_closed',@owner,'Publisher closed the unassigned task. Existing proposals and attachments retained.');
            """;
        command.Parameters.AddWithValue("id",taskId);command.Parameters.AddWithValue("owner",profile.AccountId);
        await command.ExecuteNonQueryAsync(ct);await transaction.CommitAsync(ct);
        return Results.Ok(new {id=taskId,status="closed",version=version+1});
    }

    private static async Task<IResult> Analytics(ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,IConfiguration config,IHttpClientFactory clients,ILoggerFactory logs,CancellationToken ct)
    {
        var logger=logs.CreateLogger("Conflumix.Api.PublisherAnalytics");
        logger.LogInformation("Publisher analytics request received.");
        var profile=await profiles.EnsureAsync(user,ct);if(profile is null)return Results.Unauthorized();
        if(db.DataSource is null)return Results.StatusCode(503);
        var baseUrl=config["Analytics:BaseUrl"];
        if(!Uri.TryCreate(baseUrl,UriKind.Absolute,out var uri) || uri.Scheme is not ("http" or "https")) { logger.LogWarning("Analytics:BaseUrl is missing or invalid."); return Results.Problem(statusCode:503,title:"Publisher analytics is not configured"); }
        await using var connection=await db.DataSource.OpenObservedConnectionAsync(ct);var tasks=await Read(connection,profile.AccountId,ct);
        await connection.CloseAsync();
        using var http=clients.CreateClient(ProductionDeployment.AnalyticsClient);http.Timeout=TimeSpan.FromSeconds(15);
        try {
            using var response=await http.PostAsJsonAsync(new Uri(uri,"/forge/publisher-summary"),new {tasks},ct);
            logger.LogInformation("Analytics service returned HTTP {Status} for {Count} scoped tasks.",(int)response.StatusCode,tasks.Count);
            if(!response.IsSuccessStatusCode)return Results.Problem(statusCode:503,title:"Publisher analytics unavailable");
            var body=await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>(ct);
            return Results.Ok(body);
        } catch(HttpRequestException){return Results.Problem(statusCode:503,title:"Publisher analytics unavailable");}
          catch(TaskCanceledException) when(!ct.IsCancellationRequested){return Results.Problem(statusCode:503,title:"Publisher analytics timed out");}
    }
}

public static class TaskPublisherRules
{
    public static bool CanAuthor(string status,bool assigned)=>!assigned && status is "draft" or "published" or "receiving_proposals";
    public static bool CanClose(string status,bool assigned)=>!assigned && status is "published" or "receiving_proposals" or "under_review";
}
public sealed record TaskCloseInput(int Version);
public sealed record PublisherTask(Guid Id,string Title,string Status,int Version,DateTime? PublishedAt,DateTime? Deadline,DateTime CreatedAt,DateTime UpdatedAt,string? Category,string? CategorySlug,int ProposalCount,Guid? AssignmentId,string? SolverName,DateTime? CompletedAt,bool CanEdit,bool CanClose);
