#nullable enable
using Conflumix.Api;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Configuration;
using Npgsql;

static class LiveStorageDatabaseChecks
{
    public static async Task Run()
    {
        try
        {
            var config=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").AddEnvironmentVariables().Build();
            var configured=!string.IsNullOrWhiteSpace(config["Supabase:SecretKey"]);
            Console.WriteLine($"Effective .NET server Storage key configured: {configured}");
            if(!configured){Console.WriteLine("BLOCKED: configure the approved key for apps/api; no secret value emitted.");Environment.ExitCode=2;return;}
            if(config["Supabase:Url"]?.TrimEnd('/')!="https://ddjwwkhvtcmuwkjjukbk.supabase.co")throw new Exception("Unexpected project");
            await using var c=new NpgsqlConnection(config.GetConnectionString("Conflumix"));await c.OpenAsync();await using var tx=await c.BeginTransactionAsync();
            await using var q=c.CreateCommand();q.Transaction=tx;q.CommandText="SET TRANSACTION READ ONLY; SELECT current_user;";
            if((string)(await q.ExecuteScalarAsync())! != "conflumix_api_login")throw new Exception("Restricted role required");
            q.CommandText="""
                SELECT u.object_path,u.original_filename,u.mime_type,u.byte_size
                FROM app.task_attachment f JOIN app.uploaded_asset u ON u.id=f.asset_id
                JOIN app.task t ON t.id=f.task_id
                JOIN app.task_assignment a ON a.task_id=t.id AND a.owner_user_id=t.owner_user_id
                JOIN app.task_proposal p ON p.id=a.proposal_id AND p.task_id=t.id AND p.solver_user_id=a.solver_user_id
                WHERE (f.assignment_id=a.id OR f.assignment_id IS NULL) AND p.status IN ('accepted','completed')
                  AND u.bucket='forge-task-attachments' AND u.visibility='private' AND u.deleted_at IS NULL;
                """;
            var files=new List<(string Path,string Name,string Mime,long Size)>();
            await using(var r=await q.ExecuteReaderAsync())while(await r.ReadAsync())files.Add((r.GetString(0),r.GetString(1),r.GetString(2),r.GetInt64(3)));
            await tx.RollbackAsync();
            using var client=new HttpClient{Timeout=TimeSpan.FromSeconds(30)};
            foreach(var file in files)
            {
                using var request=ForgePrivateStorage.CreateRequest(config,HttpMethod.Get,file.Path)??throw new Exception("Storage configuration invalid");
                var result=await ForgePrivateStorage.DownloadAsync(client,request,file.Mime,file.Name,new DefaultHttpContext(),CancellationToken.None);
                if(result is not FileContentHttpResult download)throw new Exception($"Storage response status {(result as IStatusCodeHttpResult)?.StatusCode}");
                if(download.FileContents.Length!=file.Size||download.FileDownloadName!=file.Name||download.ContentType!=file.Mime||!MatchesSignature(download.FileContents.Span,file.Mime))throw new Exception("Stored file integrity mismatch");
            }
            if(files.Count==0)throw new Exception("No eligible existing files to verify");
            Console.WriteLine($"PASS: {files.Count} existing private workroom objects delivered with production helper; filename/MIME/byte size/signature verified. Restricted DB READ ONLY; Storage GET only. This is server delivery, not authenticated publisher/solver HTTP acceptance.");
        }
        catch(Exception e)
        {
            Console.Error.WriteLine($"Private Storage verification failed ({e.GetType().Name}); credentials, paths and file contents omitted.");Environment.ExitCode=1;
        }
    }

    private static bool MatchesSignature(ReadOnlySpan<byte> bytes,string mime)=>mime switch
    {
        "application/pdf"=>bytes.StartsWith("%PDF-"u8),
        "image/png"=>bytes.StartsWith(new byte[]{137,80,78,71,13,10,26,10}),
        "image/jpeg"=>bytes.StartsWith(new byte[]{255,216,255}),
        "image/webp"=>bytes.Length>=12&&bytes[..4].SequenceEqual("RIFF"u8)&&bytes.Slice(8,4).SequenceEqual("WEBP"u8),
        _=>false
    };
}
