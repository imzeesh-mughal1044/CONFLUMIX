using System.Net.Http.Headers;
using System.Security.Claims;
using Npgsql;

namespace Conflumix.Api;

public static class TaskAttachmentEndpoints
{
    private const string Bucket = "forge-task-attachments";
    public static void MapTaskAttachmentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/tasks/{taskId:guid}/attachments").RequireAuthorization();
        group.MapGet("", List);
        group.MapPost("", Upload).DisableAntiforgery(); // JWT bearer only; no cookie authentication.
        group.MapGet("/{attachmentId:guid}", Download);
        group.MapDelete("/{attachmentId:guid}", Remove);
    }

    private static async Task<bool> Own(NpgsqlConnection connection, Guid taskId, Guid owner, bool edit, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT EXISTS(SELECT 1 FROM app.task WHERE id=@task AND owner_user_id=@owner" + (edit ? " AND status IN ('draft','published','receiving_proposals')" : "") + ");";
        command.Parameters.AddWithValue("task", taskId); command.Parameters.AddWithValue("owner", owner);
        return (bool)(await command.ExecuteScalarAsync(ct))!;
    }

    private static HttpRequestMessage Storage(HttpContext context, IConfiguration config, HttpMethod method, string path)
    {
        var request = new HttpRequestMessage(method, config["Supabase:Url"]!.TrimEnd('/') + "/storage/v1/object/" + path);
        request.Headers.Authorization = AuthenticationHeaderValue.Parse(context.Request.Headers.Authorization.ToString());
        request.Headers.Add("apikey", config["Supabase:PublishableKey"]);
        return request;
    }

    private static async Task<IResult> List(Guid taskId, ClaimsPrincipal user, ProfileStore profiles, ConflumixDatabase db, CancellationToken ct)
    {
        var profile = await profiles.EnsureAsync(user, ct); if (profile is null) return Results.Unauthorized();
        if (db.DataSource is null) return Results.StatusCode(503);
        await using var connection = await db.DataSource.OpenConnectionAsync(ct);
        if (!await Own(connection, taskId, profile.AccountId, false, ct)) return Results.NotFound();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT a.id,u.original_filename,u.mime_type,u.byte_size FROM app.task_attachment a JOIN app.uploaded_asset u ON u.id=a.asset_id WHERE a.task_id=@task AND u.deleted_at IS NULL ORDER BY a.created_at;";
        command.Parameters.AddWithValue("task", taskId);
        await using var reader = await command.ExecuteReaderAsync(ct); var items = new List<object>();
        while (await reader.ReadAsync(ct)) items.Add(new { id=reader.GetGuid(0), name=reader.GetString(1), mimeType=reader.GetString(2), byteSize=reader.GetInt64(3) });
        return Results.Ok(items);
    }

    private static async Task<IResult> Upload(Guid taskId, IFormFile file, HttpContext context, ClaimsPrincipal user, ProfileStore profiles, ConflumixDatabase db, IConfiguration config, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(config["Supabase:PublishableKey"]) || string.IsNullOrWhiteSpace(config["Supabase:Url"]))
            return Results.Problem(statusCode:503,title:"Attachment storage is not configured",detail:"Configure Supabase:Url and Supabase:PublishableKey on the API, then retry. Your saved task can be reused.");
        var profile = await profiles.EnsureAsync(user, ct); if (profile is null) return Results.Unauthorized();
        if (profile.Status is "suspended" or "deleted") return Results.Forbid();
        if (db.DataSource is null) return Results.StatusCode(503);
        if (file.Length is <=0 or >5242880) return Results.BadRequest(new {error="Files must be between 1 byte and 5 MB."});
        using var buffer = new MemoryStream(); await file.CopyToAsync(buffer, ct); var bytes=buffer.ToArray();
        var mime = Signature(bytes);
        if (mime is null || mime != file.ContentType) return Results.BadRequest(new {error="Choose a valid PNG, JPEG, WebP or PDF file."});
        await using var connection = await db.DataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        await using var gate=connection.CreateCommand(); gate.Transaction=transaction;
        gate.CommandText="SELECT id FROM app.task WHERE id=@task AND owner_user_id=@owner AND status IN ('draft','published','receiving_proposals') FOR UPDATE;";
        gate.Parameters.AddWithValue("task",taskId); gate.Parameters.AddWithValue("owner",profile.AccountId);
        if (await gate.ExecuteScalarAsync(ct) is null) return Results.NotFound();
        await using var count=connection.CreateCommand(); count.Transaction=transaction; count.CommandText="SELECT count(*) FROM app.task_attachment WHERE task_id=@task;"; count.Parameters.AddWithValue("task",taskId);
        if ((long)(await count.ExecuteScalarAsync(ct))! >= 10) return Results.BadRequest(new {error="A task supports up to 10 attachments."});
        var asset=Guid.NewGuid(); var id=Guid.NewGuid(); var path=$"{profile.AuthUserId:D}/{asset:D}";
        using var http=new HttpClient(); using var request=Storage(context,config,HttpMethod.Post,$"{Bucket}/{path}");
        request.Content=new ByteArrayContent(bytes); request.Content.Headers.ContentType=new MediaTypeHeaderValue(mime);
        using var response=await http.SendAsync(request,ct); if (!response.IsSuccessStatusCode) return Results.Problem(statusCode:503,title:"Attachment upload failed");
        try
        {
            await using var command=connection.CreateCommand(); command.Transaction=transaction;
            command.CommandText="INSERT INTO app.uploaded_asset(id,owner_user_id,purpose,bucket,object_path,original_filename,mime_type,byte_size,visibility) VALUES(@asset,@owner,'task_attachment',@bucket,@path,@name,@mime,@size,'private'); INSERT INTO app.task_attachment(id,task_id,asset_id) VALUES(@id,@task,@asset);";
            command.Parameters.AddWithValue("asset",asset); command.Parameters.AddWithValue("owner",profile.AccountId); command.Parameters.AddWithValue("bucket",Bucket); command.Parameters.AddWithValue("path",path); command.Parameters.AddWithValue("name",Path.GetFileName(file.FileName)[..Math.Min(Path.GetFileName(file.FileName).Length,200)]); command.Parameters.AddWithValue("mime",mime); command.Parameters.AddWithValue("size",file.Length); command.Parameters.AddWithValue("id",id); command.Parameters.AddWithValue("task",taskId);
            await command.ExecuteNonQueryAsync(ct); await transaction.CommitAsync(ct);
            return Results.Ok(new {id,name=Path.GetFileName(file.FileName),mimeType=mime,byteSize=file.Length});
        }
        catch
        {
            using var cleanup=Storage(context,config,HttpMethod.Delete,$"{Bucket}/{path}");
            await http.SendAsync(cleanup,CancellationToken.None); throw;
        }
    }

    private static async Task<IResult> Download(Guid taskId, Guid attachmentId, HttpContext context, ClaimsPrincipal user, ProfileStore profiles, ConflumixDatabase db, IConfiguration config, CancellationToken ct)
    {
        var profile=await profiles.EnsureAsync(user,ct); if(profile is null)return Results.Unauthorized(); if(db.DataSource is null)return Results.StatusCode(503);
        await using var connection=await db.DataSource.OpenConnectionAsync(ct);
        if(!await Own(connection,taskId,profile.AccountId,false,ct))return Results.NotFound();
        var asset=await Find(connection,taskId,attachmentId,ct); if(asset is null)return Results.NotFound();
        using var http=new HttpClient(); using var request=Storage(context,config,HttpMethod.Get,$"authenticated/{Bucket}/{asset.Value.Path}");
        using var response=await http.SendAsync(request,ct); if(!response.IsSuccessStatusCode)return Results.NotFound();
        return Results.File(await response.Content.ReadAsByteArrayAsync(ct),asset.Value.Mime,asset.Value.Name);
    }

    private static async Task<IResult> Remove(Guid taskId, Guid attachmentId, HttpContext context, ClaimsPrincipal user, ProfileStore profiles, ConflumixDatabase db, IConfiguration config, CancellationToken ct)
    {
        var profile=await profiles.EnsureAsync(user,ct); if(profile is null)return Results.Unauthorized(); if(profile.Status is "suspended" or "deleted")return Results.Forbid(); if(db.DataSource is null)return Results.StatusCode(503);
        await using var connection=await db.DataSource.OpenConnectionAsync(ct);
        if(!await Own(connection,taskId,profile.AccountId,true,ct))return Results.NotFound();
        var asset=await Find(connection,taskId,attachmentId,ct); if(asset is null)return Results.NotFound();
        using var http=new HttpClient(); using var request=Storage(context,config,HttpMethod.Delete,$"{Bucket}/{asset.Value.Path}");
        using var response=await http.SendAsync(request,ct); if(!response.IsSuccessStatusCode)return Results.Problem(statusCode:503,title:"Attachment removal failed");
        await using var command=connection.CreateCommand(); command.CommandText="WITH removed AS (DELETE FROM app.task_attachment WHERE id=@id AND task_id=@task RETURNING asset_id) UPDATE app.uploaded_asset SET deleted_at=now() WHERE id IN (SELECT asset_id FROM removed);";
        command.Parameters.AddWithValue("id",attachmentId); command.Parameters.AddWithValue("task",taskId); await command.ExecuteNonQueryAsync(ct); return Results.NoContent();
    }

    private static async Task<(string Path,string Name,string Mime)?> Find(NpgsqlConnection connection,Guid task,Guid id,CancellationToken ct)
    {
        await using var command=connection.CreateCommand(); command.CommandText="SELECT u.object_path,u.original_filename,u.mime_type FROM app.task_attachment a JOIN app.uploaded_asset u ON u.id=a.asset_id WHERE a.id=@id AND a.task_id=@task AND u.bucket='forge-task-attachments' AND u.deleted_at IS NULL;"; command.Parameters.AddWithValue("id",id); command.Parameters.AddWithValue("task",task);
        await using var reader=await command.ExecuteReaderAsync(ct); return await reader.ReadAsync(ct)?(reader.GetString(0),reader.GetString(1),reader.GetString(2)):null;
    }

    internal static string? Signature(byte[] b)
    {
        if(b.Length>=8 && b.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}))return "image/png";
        if(b.Length>=3 && b[0]==255 && b[1]==216 && b[2]==255)return "image/jpeg";
        if(b.Length>=12 && b.AsSpan(0,4).SequenceEqual("RIFF"u8) && b.AsSpan(8,4).SequenceEqual("WEBP"u8))return "image/webp";
        if(b.Length>=5 && b.AsSpan(0,5).SequenceEqual("%PDF-"u8))return "application/pdf";
        return null;
    }
}
