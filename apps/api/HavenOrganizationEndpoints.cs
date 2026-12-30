using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

public static class HavenOrganizationEndpoints
{
    private const string Bucket="haven-organization-documents";
    public static void MapHavenOrganizationEndpoints(this IEndpointRouteBuilder app)
    {
        var group=app.MapGroup("/api/haven/organization").RequireAuthorization().RequireRateLimiting("seller");
        group.MapGet("/me",Read);
        group.MapPut("/me",Save).WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(65536));
        group.MapPost("/documents/{kind}",Upload).DisableAntiforgery().WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(6*1024*1024));
        group.MapGet("/documents/{id:guid}",Download);
        group.MapDelete("/documents/{id:guid}",Remove);
        group.MapGet("/analytics",Analytics);
    }
    internal static async Task Actor(NpgsqlConnection c,NpgsqlTransaction tx,Guid id,CancellationToken ct)
    {
        await using var q=new NpgsqlCommand("SELECT set_config('app.haven_actor',@actor,true)",c,tx);
        q.Parameters.AddWithValue("actor",id.ToString("D"));await q.ExecuteNonQueryAsync(ct);
    }
    private static async Task<AuthProfile?> Identity(ClaimsPrincipal user,ProfileStore profiles,CancellationToken ct)
    {var p=await profiles.EnsureAsync(user,ct);return p is {Status:"active"}?p:null;}
    private static IResult Unavailable()=>Results.Problem(statusCode:503,title:"HAVEN organization service unavailable",detail:"Organization persistence is not ready. Retry after the approved database migration is applied.");
    private static async Task<bool> Ready(NpgsqlConnection c,CancellationToken ct)
    {await using var q=new NpgsqlCommand("SELECT to_regclass('app.haven_organization_profile') IS NOT NULL AND to_regclass('app.haven_organization_document') IS NOT NULL",c);return (bool)(await q.ExecuteScalarAsync(ct))!;}
    private static async Task<IResult> Read(ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext context,CancellationToken ct)
    {
        var actor=await Identity(user,profiles,ct);if(actor is null)return Results.Unauthorized();if(db.DataSource is null)return Unavailable();
        context.Response.Headers.CacheControl="private, no-store";
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await Ready(c,ct))return Unavailable();
        await using var tx=await c.BeginTransactionAsync(ct);await Actor(c,tx,actor.AccountId,ct);
        await using var q=new NpgsqlCommand("""
            SELECT jsonb_build_object('id',o.id,'profile',p.data,'version',p.version,'completedAt',p.completed_at,
              'verificationStatus',o.verification_status,'documents',coalesce((SELECT jsonb_agg(jsonb_build_object(
                'id',d.id,'kind',d.kind,'name',d.name,'mimeType',d.mime_type,'byteSize',d.byte_size) ORDER BY d.created_at,d.id)
                FROM app.haven_organization_document d WHERE d.organization_id=o.id AND d.deleted_at IS NULL),'[]'::jsonb))::text
            FROM app.haven_organization_profile p JOIN app.organization o ON o.id=p.organization_id
            WHERE p.owner_user_id=@actor AND o.created_by=@actor
              AND EXISTS(SELECT 1 FROM app.organization_member m WHERE m.organization_id=o.id AND m.user_id=@actor AND m.role='owner' AND m.status='active');
            """,c,tx);q.Parameters.AddWithValue("actor",actor.AccountId);
        var json=(string?)await q.ExecuteScalarAsync(ct);
        if(json is null){
            await using var defaults=new NpgsqlCommand("SELECT phone,city FROM app.user_profile WHERE user_id=@actor",c,tx);
            defaults.Parameters.AddWithValue("actor",actor.AccountId);string phone="",city="";
            await using(var r=await defaults.ExecuteReaderAsync(ct)){if(await r.ReadAsync(ct)){phone=r.IsDBNull(0)?"":r.GetString(0);city=r.IsDBNull(1)?"":r.GetString(1);}}
            return Results.Ok(new{organization=(object?)null,defaults=new{email=actor.Email,representative=actor.FullName,phone,city}});
        }
        using var document=JsonDocument.Parse(json);var root=document.RootElement;
        var input=root.GetProperty("profile").Deserialize<HavenProfileInput>(JsonSerializerOptions.Web)!;
        var missing=HavenProfileRules.Missing(input);var status=root.GetProperty("verificationStatus").GetString();
        return Results.Ok(new{organization=root.Clone(),completeness=new{completed=HavenProfileRules.Required.Length-missing.Length,total=HavenProfileRules.Required.Length,missing},
            eligible=root.GetProperty("completedAt").ValueKind!=JsonValueKind.Null&&missing.Length==0&&status is not ("suspended" or "rejected")});
    }
    private static async Task<IResult> Save(HavenProfileWrite input,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var actor=await Identity(user,profiles,ct);if(actor is null)return Results.Unauthorized();if(db.DataSource is null)return Unavailable();
        if(input.Profile is null)return Results.BadRequest(new{error="Organization profile is required."});
        var p=HavenProfileRules.Clean(input.Profile);var errors=HavenProfileRules.Validate(p,input.Complete,DateTime.UtcNow.Year);
        if(input.Version<0)errors["version"]=["Invalid profile version."];
        if(errors.Count>0)return Results.ValidationProblem(errors);
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await Ready(c,ct))return Unavailable();
        await using var tx=await c.BeginTransactionAsync(ct);await Actor(c,tx,actor.AccountId,ct);
        // Serialize same-account creation, including document operations, without locking other accounts.
        await using(var gate=new NpgsqlCommand("SELECT id FROM app.app_user WHERE id=@id AND status='active' FOR UPDATE",c,tx))
        {gate.Parameters.AddWithValue("id",actor.AccountId);if(await gate.ExecuteScalarAsync(ct) is null)return Results.Forbid();}
        var id=Guid.NewGuid();var version=0;var completed=false;
        await using(var find=new NpgsqlCommand("""
            SELECT p.organization_id,p.version,p.completed_at IS NOT NULL,o.verification_status,
              EXISTS(SELECT 1 FROM app.organization_member m WHERE m.organization_id=o.id AND m.user_id=@actor AND m.role='owner' AND m.status='active'),p.location_id
            FROM app.haven_organization_profile p JOIN app.organization o ON o.id=p.organization_id WHERE p.owner_user_id=@actor FOR UPDATE OF p,o
            """,c,tx))
        {find.Parameters.AddWithValue("actor",actor.AccountId);await using var r=await find.ExecuteReaderAsync(ct);
            if(await r.ReadAsync(ct)){id=r.GetGuid(0);version=r.GetInt32(1);completed=r.GetBoolean(2);if(r.GetString(3) is "suspended" or "rejected"||!r.GetBoolean(4))return Results.Forbid();if(p.LocationId is null&&!p.ClearLocation&&!r.IsDBNull(5))p=p with{LocationId=r.GetGuid(5)};}}
        if(await GeographicSelection.Validate(c,tx,p.LocationId,ct) is {} geographicError)return Results.ValidationProblem(new Dictionary<string,string[]>{{"locationId",[geographicError]}});
        if(version!=input.Version)return Results.Conflict(new{error="The organization profile changed. Reload before saving to preserve the latest changes."});
        if(completed){errors=HavenProfileRules.Validate(p,true,DateTime.UtcNow.Year);if(errors.Count>0)return Results.ValidationProblem(errors);}
        await using var q=c.CreateCommand();q.Transaction=tx;
        q.CommandText=version==0?"""
            INSERT INTO app.organization(id,name,slug,organization_type,description,registration_reference,contact_email,contact_phone,created_by,location_id)
            VALUES(@org,@name,@slug,nullif(@type,''),@description,@registration,@email,@phone,@actor,@geography);
            INSERT INTO app.organization_member(organization_id,user_id,role) VALUES(@org,@actor,'owner');
            INSERT INTO app.haven_organization_profile(organization_id,owner_user_id,data,completed_at,location_id)
            VALUES(@org,@actor,@data,CASE WHEN @complete THEN now() ELSE NULL END,@geography);
            """:"""
            UPDATE app.organization SET name=@name,organization_type=nullif(@type,''),description=@description,
              registration_reference=@registration,contact_email=@email,contact_phone=@phone,location_id=@geography WHERE id=@org AND created_by=@actor;
            UPDATE app.haven_organization_profile SET location_id=@geography,data=@data,version=version+1,updated_at=now(),
              completed_at=CASE WHEN @complete THEN coalesce(completed_at,now()) ELSE completed_at END
              WHERE organization_id=@org AND owner_user_id=@actor;
            """;
        GeographicSelection.Bind(q,p.LocationId,p.ClearLocation);
        q.Parameters.AddWithValue("org",id);q.Parameters.AddWithValue("actor",actor.AccountId);q.Parameters.AddWithValue("name",p.Name);
        if(version==0)q.Parameters.AddWithValue("slug",$"organization-{id:N}");
        q.Parameters.AddWithValue("type",p.OrganizationType);q.Parameters.AddWithValue("description",p.Description);q.Parameters.AddWithValue("registration",p.RegistrationNumber);
        q.Parameters.AddWithValue("email",p.Email);q.Parameters.AddWithValue("phone",p.Phone);q.Parameters.AddWithValue("complete",input.Complete);
        q.Parameters.AddWithValue("data",NpgsqlDbType.Jsonb,JsonSerializer.Serialize(p with{ClearLocation=false},JsonSerializerOptions.Web));
        await q.ExecuteNonQueryAsync(ct);await tx.CommitAsync(ct);
        return Results.Ok(new{id,version=version+1,complete=completed||input.Complete});
    }
    internal static async Task<Guid?> Owned(NpgsqlConnection c,NpgsqlTransaction tx,Guid actor,bool complete,CancellationToken ct)
    {
        await using var q=new NpgsqlCommand("""
            SELECT p.organization_id FROM app.haven_organization_profile p JOIN app.organization o ON o.id=p.organization_id
            JOIN app.organization_member m ON m.organization_id=o.id AND m.user_id=p.owner_user_id AND m.role='owner' AND m.status='active'
            JOIN app.app_user u ON u.id=p.owner_user_id AND u.status='active'
            WHERE p.owner_user_id=@actor AND o.created_by=@actor AND o.verification_status NOT IN ('suspended','rejected')
              AND (NOT @complete OR p.completed_at IS NOT NULL) FOR UPDATE OF p,o
            """,c,tx);q.Parameters.AddWithValue("actor",actor);q.Parameters.AddWithValue("complete",complete);
        return await q.ExecuteScalarAsync(ct) is Guid id?id:null;
    }
    internal static HttpRequestMessage? Storage(IConfiguration config,HttpMethod method,string path,string bucket=Bucket)
    {
        if(bucket is not ("haven-organization-documents" or "haven-need-documents" or HavenResourceEndpoints.Bucket)||!ForgePrivateStorage.ValidObjectPath(path)||!Uri.TryCreate(config["Supabase:Url"],UriKind.Absolute,out var uri)||uri.Scheme!="https")return null;
        var key=config["Supabase:SecretKey"];if(string.IsNullOrWhiteSpace(key))return null;
        var request=new HttpRequestMessage(method,$"{uri.ToString().TrimEnd('/')}/storage/v1/object/{bucket}/{path}");
        request.Headers.Add("apikey",key);if(!key.StartsWith("sb_secret_",StringComparison.Ordinal))request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",key);
        return request;
    }
    private static async Task<IResult> Upload(string kind,IFormFile file,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,IConfiguration config,IHttpClientFactory clients,CancellationToken ct)
    {
        var actor=await Identity(user,profiles,ct);if(actor is null)return Results.Unauthorized();if(db.DataSource is null)return Unavailable();
        if(kind is not ("logo" or "registration" or "activity_evidence" or "other"))return Results.BadRequest(new{error="Choose a supported document type."});
        if(file.Length is <=0 or >5242880)return Results.BadRequest(new{error="Choose a document up to 5 MB."});
        using var buffer=new MemoryStream();await file.CopyToAsync(buffer,ct);var bytes=buffer.ToArray();var mime=TaskAttachmentEndpoints.Signature(bytes);
        if(mime is null||mime!=file.ContentType||(kind=="logo"&&mime=="application/pdf"))return Results.BadRequest(new{error="Choose a valid PNG, JPEG, WebP or PDF. Logos must be images."});
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await Ready(c,ct))return Unavailable();
        await using var tx=await c.BeginTransactionAsync(ct);await Actor(c,tx,actor.AccountId,ct);
        var org=await Owned(c,tx,actor.AccountId,false,ct);if(org is null)return Results.NotFound();
        await using(var count=new NpgsqlCommand("SELECT count(*) FROM app.haven_organization_document WHERE organization_id=@org AND deleted_at IS NULL",c,tx))
        {count.Parameters.AddWithValue("org",org.Value);if((long)(await count.ExecuteScalarAsync(ct))!>=20)return Results.BadRequest(new{error="Remove an existing document before adding another (maximum 20)."});}
        var id=Guid.NewGuid();var path=$"{actor.AuthUserId:D}/{id:D}";
        using var request=Storage(config,HttpMethod.Post,path);if(request is null)return Results.Problem(statusCode:503,title:"Private organization storage is not configured");
        request.Content=new ByteArrayContent(bytes);request.Content.Headers.ContentType=new MediaTypeHeaderValue(mime);
        using var http=clients.CreateClient();http.Timeout=TimeSpan.FromSeconds(20);
        using var response=await http.SendAsync(request,ct);if(!response.IsSuccessStatusCode)return Results.Problem(statusCode:503,title:"Private document upload unavailable");
        try {
            await using var q=new NpgsqlCommand("""
                UPDATE app.haven_organization_document SET deleted_at=now() WHERE organization_id=@org AND kind='logo' AND @kind='logo' AND deleted_at IS NULL;
                INSERT INTO app.haven_organization_document(id,organization_id,kind,object_path,name,mime_type,byte_size) VALUES(@id,@org,@kind,@path,@name,@mime,@size);
                """,c,tx);
            var name=Path.GetFileName(file.FileName).Replace("\r","").Replace("\n","");if(name.Length==0)name="organization-document";name=name[..Math.Min(name.Length,180)];
            q.Parameters.AddWithValue("org",org.Value);q.Parameters.AddWithValue("kind",kind);q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("path",path);q.Parameters.AddWithValue("name",name);q.Parameters.AddWithValue("mime",mime);q.Parameters.AddWithValue("size",file.Length);
            await q.ExecuteNonQueryAsync(ct);await tx.CommitAsync(ct);return Results.Ok(new{id,kind,name,mimeType=mime,byteSize=file.Length});
        } catch {
            using var cleanup=Storage(config,HttpMethod.Delete,path);if(cleanup is not null){using var cleanupCts=new CancellationTokenSource(TimeSpan.FromSeconds(10));using var ignored=await http.SendAsync(cleanup,cleanupCts.Token);}throw;
        }
    }
    private static async Task<IResult> Download(Guid id,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,IConfiguration config,IHttpClientFactory clients,HttpContext context,CancellationToken ct)
    {
        var actor=await Identity(user,profiles,ct);if(actor is null)return Results.Unauthorized();if(db.DataSource is null)return Unavailable();
        string path,mime,name;
        await using(var c=await db.DataSource.OpenObservedConnectionAsync(ct)){if(!await Ready(c,ct))return Unavailable();
        await using var tx=await c.BeginTransactionAsync(ct);await Actor(c,tx,actor.AccountId,ct);
        var org=await Owned(c,tx,actor.AccountId,false,ct);if(org is null)return Results.NotFound();
        await using var q=new NpgsqlCommand("SELECT object_path,mime_type,name FROM app.haven_organization_document WHERE id=@id AND organization_id=@org AND deleted_at IS NULL",c,tx);
        q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("org",org.Value);
        await using(var r=await q.ExecuteReaderAsync(ct)){if(!await r.ReadAsync(ct))return Results.NotFound();path=r.GetString(0);mime=r.GetString(1);name=r.GetString(2);}
        }
        using var request=Storage(config,HttpMethod.Get,path);if(request is null)return Unavailable();using var http=clients.CreateClient();http.Timeout=TimeSpan.FromSeconds(20);
        return await ForgePrivateStorage.DownloadAsync(http,request,mime,name,context,ct);
    }
    private static async Task<IResult> Remove(Guid id,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var actor=await Identity(user,profiles,ct);if(actor is null)return Results.Unauthorized();if(db.DataSource is null)return Unavailable();
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await Ready(c,ct))return Unavailable();
        await using var tx=await c.BeginTransactionAsync(ct);await Actor(c,tx,actor.AccountId,ct);var org=await Owned(c,tx,actor.AccountId,false,ct);if(org is null)return Results.NotFound();
        await using var q=new NpgsqlCommand("UPDATE app.haven_organization_document SET deleted_at=now() WHERE id=@id AND organization_id=@org AND deleted_at IS NULL",c,tx);
        q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("org",org.Value);if(await q.ExecuteNonQueryAsync(ct)==0)return Results.NotFound();await tx.CommitAsync(ct);return Results.NoContent();
    }
    private static async Task<IResult> Analytics(ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,IConfiguration config,IHttpClientFactory clients,CancellationToken ct)
    {
        var actor=await Identity(user,profiles,ct);if(actor is null)return Results.Unauthorized();if(db.DataSource is null)return Unavailable();
        object? payload;
        {
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await Ready(c,ct))return Unavailable();
        await using var tx=await c.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead,ct);await Actor(c,tx,actor.AccountId,ct);
        var org=await Owned(c,tx,actor.AccountId,true,ct);if(org is null)return Results.Problem(statusCode:409,title:"Complete your organization profile to open Organization Studio");
        payload=await HavenAnalyticsSource.Read(c,tx,org.Value,ct);if(payload is null)return Results.Problem(statusCode:503,title:"Organization analytics exceeds the supported dataset limit");
        await tx.CommitAsync(ct);
        }
        if(!Uri.TryCreate(config["Analytics:BaseUrl"],UriKind.Absolute,out var uri)||uri.Scheme is not ("http" or "https"))return Results.Problem(statusCode:503,title:"HAVEN analytics unavailable");
        using var http=clients.CreateClient(ProductionDeployment.AnalyticsClient);http.Timeout=TimeSpan.FromSeconds(12);
        try {using var response=await http.PostAsJsonAsync(new Uri(uri,"/v1/haven/organization-dashboard"),payload,ct);
            if(!response.IsSuccessStatusCode)return Results.Problem(statusCode:503,title:"HAVEN analytics unavailable");
            return Results.Ok(await response.Content.ReadFromJsonAsync<JsonElement>(ct));}
        catch(Exception e) when(e is HttpRequestException or JsonException || e is TaskCanceledException&&!ct.IsCancellationRequested)
        {return Results.Problem(statusCode:503,title:"HAVEN analytics unavailable",detail:"Recorded activity could not be analyzed. This is not zero activity.");}
    }
}
