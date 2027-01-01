using System.Net.Http.Headers;
using System.Security.Claims;
using Npgsql;
using Microsoft.AspNetCore.Mvc;

namespace Conflumix.Api;

public static partial class TaskExecutionEndpoints
{
    private static void MapAttachments(RouteGroupBuilder group)
    {
        group.MapGet("/attachments",ReadAttachments);
        group.MapPost("/attachments",UploadAttachment).WithMetadata(new RequestSizeLimitAttribute(6291456),new RequestFormLimitsAttribute { MultipartBodyLengthLimit=6291456 }).DisableAntiforgery();
        group.MapGet("/attachments/{attachmentId:guid}",DownloadAttachment);
        group.MapDelete("/attachments/{attachmentId:guid}",RemoveAttachment);
    }

    private static HttpRequestMessage? StorageRequest(IConfiguration config,HttpMethod method,string path,string? bearer=null)
    {
        return ForgePrivateStorage.CreateRequest(config,method,path,bearer);
    }

    private static async Task<IResult> ReadAttachments(Guid taskId,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var profile=await profiles.EnsureAsync(user,ct);if(profile is null)return Results.Unauthorized();
        if(profile.Status is "suspended" or "deleted")return Results.Forbid();if(db.DataSource is null)return Unavailable();
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(ct);
        var gate=await Gate(c,tx,taskId,profile.AccountId,false,ct);if(gate is null)return Results.NotFound();
        if(!await ExecutionSchemaReady(c,tx,ct))return SchemaPending();
        await using var q=c.CreateCommand();q.Transaction=tx;q.CommandText="""
            SELECT a.id,u.original_filename,u.mime_type,u.byte_size,a.submission_id,
                   u.owner_user_id=@actor,a.assignment_id
            FROM app.task_attachment a JOIN app.uploaded_asset u ON u.id=a.asset_id
            WHERE a.task_id=@task AND (a.assignment_id=@assignment OR a.assignment_id IS NULL)
              AND u.bucket='forge-task-attachments' AND u.deleted_at IS NULL
            ORDER BY a.created_at,a.id;
            """;
        AddGate(q,taskId,gate,profile.AccountId);
        try
        {
            await using var r=await q.ExecuteReaderAsync(ct);var items=new List<object>();
            while(await r.ReadAsync(ct))items.Add(new {id=r.GetGuid(0),name=r.GetString(1),mimeType=r.GetString(2),byteSize=r.GetInt64(3),submissionId=r.IsDBNull(4)?(Guid?)null:r.GetGuid(4),canRemove=r.GetBoolean(5)&&r.IsDBNull(4)&&!r.IsDBNull(6)&&TaskExecutionRules.CanNote(gate.TaskStatus,gate.AssignmentStatus),canSubmit=r.GetBoolean(5)&&r.IsDBNull(4)&&!r.IsDBNull(6)});
            return Results.Ok(items);
        }
        catch(PostgresException e) when(e.SqlState=="42703") {return Results.Problem(statusCode:503,title:"Execution attachment migration is pending");}
    }

    private static async Task<IResult> UploadAttachment(Guid taskId,IFormFile file,HttpContext context,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,IConfiguration config,IHttpClientFactory clients,CancellationToken ct)
    {
        var profile=await profiles.EnsureAsync(user,ct);if(profile is null)return Results.Unauthorized();if(profile.Status is "suspended" or "deleted")return Results.Forbid();if(db.DataSource is null)return Unavailable();
        if(file.Length is <=0 or >5242880)return Invalid("Choose a file between 1 byte and 5 MiB.");
        using var buffer=new MemoryStream();await file.CopyToAsync(buffer,ct);var bytes=buffer.ToArray();
        var mime=TaskAttachmentEndpoints.Signature(bytes);if(mime is null||mime!=file.ContentType)return Invalid("Choose a valid PNG, JPEG, WebP or PDF file.");
        var filename=Path.GetFileName(file.FileName);if(string.IsNullOrWhiteSpace(filename)||filename.Length>200)return Invalid("Use a file name of 1 to 200 characters.");
        var extension=Path.GetExtension(filename).ToLowerInvariant();
        if((mime,extension) is not (("image/png",".png") or ("image/jpeg",".jpg" or ".jpeg") or ("image/webp",".webp") or ("application/pdf",".pdf")))return Invalid("The file extension must match its validated content type.");
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(ct);
        var gate=await Gate(c,tx,taskId,profile.AccountId,true,ct);if(gate is null)return Results.NotFound();
        if(!await ExecutionSchemaReady(c,tx,ct))return SchemaPending();
        if(!TaskExecutionRules.CanNote(gate.TaskStatus,gate.AssignmentStatus))return Conflict();
        await using(var limit=c.CreateCommand())
        {
            limit.Transaction=tx;limit.CommandText="SELECT count(*) FROM app.task_attachment a JOIN app.uploaded_asset u ON u.id=a.asset_id WHERE a.task_id=@task AND a.assignment_id=@assignment AND a.submission_id IS NULL AND u.owner_user_id=@actor AND u.deleted_at IS NULL;";AddGate(limit,taskId,gate,profile.AccountId);
            try {if((long)(await limit.ExecuteScalarAsync(ct))!>=10)return Invalid("Submit or remove existing pending files before uploading more (maximum ten).");}
            catch(PostgresException e) when(e.SqlState=="42703"){return Results.Problem(statusCode:503,title:"Execution attachment migration is pending");}
        }
        var asset=Guid.NewGuid();var attachment=Guid.NewGuid();var path=$"{profile.AuthUserId:D}/{asset:D}";
        using var upload=StorageRequest(config,HttpMethod.Post,path,context.Request.Headers.Authorization.ToString());
        if(upload is null)return Results.Problem(statusCode:503,title:"Private storage is not configured");
        upload.Content=new ByteArrayContent(bytes);upload.Content.Headers.ContentType=new MediaTypeHeaderValue(mime);
        var http=clients.CreateClient();using var response=await http.SendAsync(upload,ct);if(!response.IsSuccessStatusCode)return Results.Problem(statusCode:503,title:"Attachment upload failed");
        var commitAttempted=false;
        try
        {
            await using var q=c.CreateCommand();q.Transaction=tx;q.CommandText="""
                INSERT INTO app.uploaded_asset(id,owner_user_id,purpose,bucket,object_path,original_filename,mime_type,byte_size,visibility)
                VALUES(@asset,@actor,'task_attachment','forge-task-attachments',@path,@name,@mime,@size,'private');
                INSERT INTO app.task_attachment(id,task_id,asset_id,assignment_id) VALUES(@id,@task,@asset,@assignment);
                """;
            AddGate(q,taskId,gate,profile.AccountId);q.Parameters.AddWithValue("asset",asset);q.Parameters.AddWithValue("id",attachment);q.Parameters.AddWithValue("path",path);q.Parameters.AddWithValue("name",filename);q.Parameters.AddWithValue("mime",mime);q.Parameters.AddWithValue("size",file.Length);
            await q.ExecuteNonQueryAsync(ct);commitAttempted=true;await tx.CommitAsync(ct);return Results.Ok(new {id=attachment,name=filename,mimeType=mime,byteSize=file.Length});
        }
        catch
        {
            if(!commitAttempted)
            {
                await tx.RollbackAsync(CancellationToken.None);
                using var cleanup=StorageRequest(config,HttpMethod.Delete,path,context.Request.Headers.Authorization.ToString());
                if(cleanup is not null)using(await http.SendAsync(cleanup,CancellationToken.None)){}
            }
            // Ambiguous commit: retain the object for reconciliation; it may already be referenced.
            throw;
        }
    }

    private static async Task<IResult> DownloadAttachment(Guid taskId,Guid attachmentId,HttpContext context,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,IConfiguration config,IHttpClientFactory clients,CancellationToken ct)
    {
        var profile=await profiles.EnsureAsync(user,ct);if(profile is null)return Results.Unauthorized();if(profile.Status is "suspended" or "deleted")return Results.Forbid();if(db.DataSource is null)return Unavailable();
        string path,name,mime;Guid uploader;
        await using(var c=await db.DataSource.OpenObservedConnectionAsync(ct)){await using var tx=await c.BeginTransactionAsync(ct);
        var gate=await Gate(c,tx,taskId,profile.AccountId,false,ct);if(gate is null)return Results.NotFound();
        if(!await ExecutionSchemaReady(c,tx,ct))return SchemaPending();
        await using var q=c.CreateCommand();q.Transaction=tx;q.CommandText="""
            SELECT u.object_path,u.original_filename,u.mime_type,u.owner_user_id FROM app.task_attachment a JOIN app.uploaded_asset u ON u.id=a.asset_id
            WHERE a.id=@id AND a.task_id=@task AND (a.assignment_id=@assignment OR a.assignment_id IS NULL)
              AND u.bucket='forge-task-attachments' AND u.deleted_at IS NULL AND u.visibility='private';
            """;
        AddGate(q,taskId,gate,profile.AccountId);q.Parameters.AddWithValue("id",attachmentId);
        await using var r=await q.ExecuteReaderAsync(ct);if(!await r.ReadAsync(ct))return Results.NotFound();
        path=r.GetString(0);name=r.GetString(1);mime=r.GetString(2);uploader=r.GetGuid(3);
        }
        if(!ForgePrivateStorage.ValidObjectPath(path))return Results.NotFound();
        // Uploader reads use the existing owner Storage policy; another participant uses only
        // server-held credentials, after the same task/assignment gate and metadata checks.
        var bearer=uploader==profile.AccountId?context.Request.Headers.Authorization.ToString():null;
        using var request=StorageRequest(config,HttpMethod.Get,path,bearer);
        if(request is null)return Results.Problem(statusCode:503,title:"Private file delivery is not configured. Contact the project administrator.");
        return await ForgePrivateStorage.DownloadAsync(clients.CreateClient(),request,mime,name,context,ct);
    }

    private static async Task<IResult> RemoveAttachment(Guid taskId,Guid attachmentId,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var profile=await profiles.EnsureAsync(user,ct);if(profile is null)return Results.Unauthorized();if(profile.Status is "suspended" or "deleted")return Results.Forbid();if(db.DataSource is null)return Unavailable();
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(ct);
        var gate=await Gate(c,tx,taskId,profile.AccountId,true,ct);if(gate is null)return Results.NotFound();if(!TaskExecutionRules.CanNote(gate.TaskStatus,gate.AssignmentStatus))return Conflict();
        if(!await ExecutionSchemaReady(c,tx,ct))return SchemaPending();
        // Logical removal preserves metadata/object history and prevents broken submitted references.
        await using var q=c.CreateCommand();q.Transaction=tx;q.CommandText="""
            UPDATE app.uploaded_asset u SET deleted_at=now()
            FROM app.task_attachment a WHERE a.asset_id=u.id AND a.id=@id AND a.task_id=@task
              AND a.assignment_id=@assignment AND a.submission_id IS NULL AND u.owner_user_id=@actor AND u.deleted_at IS NULL;
            """;
        AddGate(q,taskId,gate,profile.AccountId);q.Parameters.AddWithValue("id",attachmentId);
        if(await q.ExecuteNonQueryAsync(ct)!=1)return Results.NotFound();await tx.CommitAsync(ct);return Results.NoContent();
    }
}
