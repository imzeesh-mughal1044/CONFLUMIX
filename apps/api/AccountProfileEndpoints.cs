using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;
using Npgsql;

namespace Conflumix.Api;

/// <summary>One personal profile; specialized role records and permissions are never written here.</summary>
public static class AccountProfileEndpoints
{
    [System.Text.Json.Serialization.JsonUnmappedMemberHandling(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
    public sealed record ProfileInput(string? FullName,string? DisplayName,string? Bio,string? Phone,
        string? Locality,bool PublicProfileEnabled,string? Version,Guid? LocationId=null,bool ClearLocation=false);

    public static void MapAccountProfileEndpoints(this IEndpointRouteBuilder app)
    {
        var g=app.MapGroup("/api/account/profile").RequireAuthorization().RequireRateLimiting("seller");
        g.MapGet("",Read);g.MapPut("",Save);
        g.MapGet("/appearance",ReadAppearance);g.MapPut("/appearance",SaveAppearance);
        g.MapPost("/photo",Upload).DisableAntiforgery()
            .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(6*1024*1024));
        g.MapDelete("/photo",RemovePhoto);
        g.MapGet("/photo",PrivatePhoto);
        app.MapGet("/api/users/{id:guid}",Public).RequireRateLimiting("seller");
        app.MapGet("/api/users/{id:guid}/photo",PublicPhoto).RequireRateLimiting("seller");
    }

    public sealed record AppearanceInput(string? ThemePreference);
    public static bool ValidAppearance(string? value)=>value is "light" or "dark" or "system";
    static async Task<IResult> ReadAppearance(ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext context,CancellationToken ct)
    {
        if(db.DataSource is null)return Results.StatusCode(503);
        var p=await Identity(user,profiles,ct);if(p is null)return Results.Unauthorized();
        context.Response.Headers.CacheControl="private, no-store";
        await using var c=await db.DataSource.OpenConnectionAsync(ct);
        // JSON extraction remains safe until the separately approved column exists.
        await using var q=new NpgsqlCommand("SELECT coalesce(to_jsonb(s)->>'theme_preference','light') FROM app.user_setting s WHERE user_id=@actor",c);
        q.Parameters.AddWithValue("actor",p.AccountId);
        return Results.Ok(new{themePreference=(string?)await q.ExecuteScalarAsync(ct)??"light"});
    }
    static async Task<IResult> SaveAppearance(AppearanceInput input,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        if(!ValidAppearance(input.ThemePreference))return Results.ValidationProblem(new Dictionary<string,string[]>{{"themePreference",["Choose light, dark or system."]}});
        if(db.DataSource is null)return Results.StatusCode(503);
        var p=await Identity(user,profiles,ct);if(p is null)return Results.Unauthorized();
        await using var c=await db.DataSource.OpenConnectionAsync(ct);
        await using var q=new NpgsqlCommand("UPDATE app.user_setting SET theme_preference=@theme,updated_at=now() WHERE user_id=@actor RETURNING theme_preference",c);
        q.Parameters.AddWithValue("actor",p.AccountId);q.Parameters.AddWithValue("theme",input.ThemePreference!);
        try {
            var saved=(string?)await q.ExecuteScalarAsync(ct);
            return saved is null?Results.Conflict(new{error="Account settings are unavailable. Reload and retry."}):Results.Ok(new{themePreference=saved});
        } catch(PostgresException e) when(e.SqlState==PostgresErrorCodes.UndefinedColumn) {
            return Results.Json(new{error="Saving appearance is unavailable until the account theme migration is approved and applied."},statusCode:503);
        }
    }

    public static Dictionary<string,string[]> Validate(ProfileInput i)
    {
        var errors=new Dictionary<string,string[]>();
        void Text(string name,string? value,int max,bool required=false){
            if(required&&string.IsNullOrWhiteSpace(value)||value?.Trim().Length>max||
                value?.Any(c=>char.IsControl(c)&&c!='\n'&&c!='\r')==true)
                errors[name]=[$"Provide {(required?"a non-empty ":"")}value of at most {max} characters."];
        }
        Text("fullName",i.FullName,120,true);Text("displayName",i.DisplayName,80,true);
        Text("bio",i.Bio,280);Text("locality",i.Locality,160);Text("phone",i.Phone,24);
        if(!string.IsNullOrWhiteSpace(i.Phone)&&!System.Text.RegularExpressions.Regex.IsMatch(i.Phone,@"\A\+?[0-9 ()-]{7,24}\z"))
            errors["phone"]=["Enter a valid contact phone number."];
        if(string.IsNullOrEmpty(i.Version)||i.Version.Length>30)errors["version"]=["Reload the saved profile before editing."];
        return errors;
    }
    internal static async Task<AuthProfile?> Identity(ClaimsPrincipal user,ProfileStore store,CancellationToken ct)
    {var p=await store.EnsureAsync(user,ct);return p is {Status:"active"}?p:null;}
    internal static IResult Json(string? json)=>json is null?Results.NotFound():Results.Content(json,"application/json");

    public const string PrivateSql="""
        SELECT jsonb_build_object('accountId',p.user_id,'email',u.email,'fullName',coalesce(p.full_name,''),
          'displayName',p.display_name,'bio',coalesce(p.bio,''),'phone',coalesce(p.phone,''),
          'locationId',p.location_id,'locality',coalesce(p.city,''),'hasPhoto',EXISTS(SELECT 1 FROM app.uploaded_asset a
            WHERE a.id=p.avatar_asset_id AND a.owner_user_id=p.user_id AND a.purpose='profile_avatar'
              AND a.deleted_at IS NULL),'publicProfileEnabled',s.public_profile_enabled,
          'version',p.xmin::text||':'||s.xmin::text,'createdAt',u.created_at,'updatedAt',p.updated_at)::text
        FROM app.user_profile p JOIN app.app_user u ON u.id=p.user_id
        JOIN app.user_setting s ON s.user_id=p.user_id WHERE p.user_id=@actor
        """;
    static async Task<IResult> Read(ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext context,CancellationToken ct)
    {
        if(db.DataSource is null)return Results.StatusCode(503);
        var p=await Identity(user,profiles,ct);if(p is null)return Results.Unauthorized();
        context.Response.Headers.CacheControl="private, no-store";
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var q=new NpgsqlCommand(PrivateSql,c);q.Parameters.AddWithValue("actor",p.AccountId);
        return Json((string?)await q.ExecuteScalarAsync(ct));
    }
    static async Task<IResult> Save(ProfileInput input,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var errors=Validate(input);if(errors.Count>0)return Results.ValidationProblem(errors);
        if(db.DataSource is null)return Results.StatusCode(503);
        var p=await Identity(user,profiles,ct);if(p is null)return Results.Unauthorized();
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(ct);
        if(await GeographicSelection.Validate(c,tx,input.LocationId,ct) is {} geoError)return Results.ValidationProblem(new Dictionary<string,string[]>{{"locationId",[geoError]}});
        await using(var gate=new NpgsqlCommand("SELECT p.xmin::text||':'||s.xmin::text FROM app.user_profile p JOIN app.user_setting s ON s.user_id=p.user_id WHERE p.user_id=@actor FOR UPDATE OF p,s",c,tx)){
            gate.Parameters.AddWithValue("actor",p.AccountId);
            if((string?)await gate.ExecuteScalarAsync(ct)!=input.Version)return Results.Conflict(new{error="Your profile changed. Reload before saving."});
        }
        await using(var q=new NpgsqlCommand("""
            UPDATE app.user_profile SET full_name=@name,display_name=@display,bio=@bio,phone=@phone,
              city=nullif(@city,''),location_id=CASE WHEN @changeGeography THEN @geography ELSE location_id END,updated_at=now() WHERE user_id=@actor;
            UPDATE app.user_setting SET public_profile_enabled=@public,updated_at=now() WHERE user_id=@actor;
            """,c,tx)){
            q.Parameters.AddWithValue("actor",p.AccountId);q.Parameters.AddWithValue("name",input.FullName!.Trim());
            q.Parameters.AddWithValue("display",input.DisplayName!.Trim());q.Parameters.AddWithValue("bio",input.Bio?.Trim()??"");
            q.Parameters.AddWithValue("phone",input.Phone?.Trim()??"");q.Parameters.AddWithValue("city",input.Locality?.Trim()??"");
            GeographicSelection.Bind(q,input.LocationId,input.ClearLocation);q.Parameters.AddWithValue("public",input.PublicProfileEnabled);await q.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);return Results.NoContent();
    }

    static async Task<IResult> Public(Guid id,ConflumixDatabase db,HttpContext context,CancellationToken ct)
    {
        if(db.DataSource is null)return Results.StatusCode(503);context.Response.Headers.CacheControl="no-store";
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var q=new NpgsqlCommand("""
            SELECT jsonb_build_object('accountId',p.user_id,'displayName',p.display_name,'bio',coalesce(p.bio,''),
              'locationId',p.location_id,'locality',coalesce((SELECT name FROM ref.geo_location WHERE id=p.location_id),p.city,''),'hasPhoto',EXISTS(SELECT 1 FROM app.uploaded_asset a
                WHERE a.id=p.avatar_asset_id AND a.owner_user_id=p.user_id AND a.purpose='profile_avatar' AND a.deleted_at IS NULL),
              'stores',coalesce((SELECT jsonb_agg(jsonb_build_object('id',st.id,'name',st.name,'mode',st.mode))
                FROM app.seller_profile sp JOIN app.seller_participation part ON part.seller_profile_id=sp.id AND part.status='active'
                JOIN app.store st ON st.seller_profile_id=sp.id AND st.mode=part.mode AND st.status='active'
                WHERE sp.user_id=p.user_id),'[]'::jsonb),
              'listings',coalesce((SELECT jsonb_agg(x) FROM (
                SELECT l.id,'trove'::text AS mode,l.title,l.price AS price FROM app.product_listing l
                JOIN app.seller_profile sp ON sp.id=l.seller_profile_id JOIN app.store st ON st.id=l.store_id AND st.status='active'
                JOIN app.seller_participation part ON part.seller_profile_id=sp.id AND part.mode='trove' AND part.status='active'
                WHERE sp.user_id=p.user_id AND l.status IN ('published','sold_out')
                UNION ALL SELECT l.id,'reuse',l.title,l.asking_price FROM app.reuse_listing l
                LEFT JOIN app.seller_profile sp ON sp.id=l.seller_profile_id
                WHERE (l.owner_user_id=p.user_id OR sp.user_id=p.user_id) AND l.status='active'
                  AND (l.seller_profile_id IS NULL OR EXISTS(SELECT 1 FROM app.store st
                    JOIN app.seller_participation part ON part.seller_profile_id=st.seller_profile_id AND part.mode=st.mode
                      AND part.status='active' WHERE st.seller_profile_id=l.seller_profile_id AND st.mode='reuse' AND st.status='active'))
                LIMIT 48) x),'[]'::jsonb),
              'ratings',coalesce((SELECT jsonb_agg(x) FROM (SELECT mode,count(*) AS count,avg(rating) AS average
                FROM app.review WHERE subject_user_id=p.user_id AND status='published' AND rating IS NOT NULL
                GROUP BY mode) x),'[]'::jsonb))::text
            FROM app.user_profile p JOIN app.user_setting s ON s.user_id=p.user_id
            JOIN app.app_user u ON u.id=p.user_id AND u.status='active'
            WHERE p.user_id=@id AND s.public_profile_enabled
            """,c);q.Parameters.AddWithValue("id",id);return Json((string?)await q.ExecuteScalarAsync(ct));
    }
    static Task<IResult> PublicPhoto(Guid id,ConflumixDatabase db,IConfiguration config,IHttpClientFactory clients,HttpContext context,CancellationToken ct)
        =>Photo(id,true,db,config,clients,context,ct);
    static async Task<IResult> PrivatePhoto(ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,IConfiguration config,IHttpClientFactory clients,HttpContext context,CancellationToken ct){
        if(db.DataSource is null)return Results.StatusCode(503);var p=await Identity(user,profiles,ct);
        return p is null?Results.Unauthorized():await Photo(p.AccountId,false,db,config,clients,context,ct);
    }
    static async Task<IResult> Photo(Guid id,bool publicOnly,ConflumixDatabase db,IConfiguration config,IHttpClientFactory clients,HttpContext context,CancellationToken ct)
    {
        if(db.DataSource is null)return Results.StatusCode(503);
        string path,mime;
        await using(var c=await db.DataSource.OpenObservedConnectionAsync(ct)) { await using var q=new NpgsqlCommand("""
            SELECT a.object_path,a.mime_type FROM app.user_profile p JOIN app.user_setting s ON s.user_id=p.user_id
            JOIN app.app_user u ON u.id=p.user_id AND u.status='active'
            JOIN app.uploaded_asset a ON a.id=p.avatar_asset_id AND a.owner_user_id=p.user_id
              AND a.purpose='profile_avatar' AND a.bucket='forge-profile-media' AND a.deleted_at IS NULL
            WHERE p.user_id=@id AND (NOT @public OR s.public_profile_enabled)
            """,c);q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("public",publicOnly);
        await using(var r=await q.ExecuteReaderAsync(ct)){if(!await r.ReadAsync(ct))return Results.NotFound();path=r.GetString(0);mime=r.GetString(1);}
        }
        if(mime is not ("image/png" or "image/jpeg" or "image/webp"))return Results.NotFound();
        using var request=ForgePrivateStorage.CreateRequest(config,HttpMethod.Get,path,null,"forge-profile-media");
        if(request is null)return Results.StatusCode(503);
        return await ForgePrivateStorage.DownloadAsync(clients.CreateClient(),request,mime,"profile-photo",context,ct);
    }
    static async Task<IResult> Upload(IFormFile file,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,IConfiguration config,IHttpClientFactory clients,HttpContext context,CancellationToken ct)
    {
        if(db.DataSource is null)return Results.StatusCode(503);var p=await Identity(user,profiles,ct);if(p is null)return Results.Unauthorized();
        if(file.Length is <=0 or >5242880)return Results.BadRequest(new{error="Choose a PNG, JPEG or WebP image up to 5 MB."});
        using var data=new MemoryStream();await file.CopyToAsync(data,ct);var bytes=data.ToArray();
        var mime=TaskAttachmentEndpoints.Signature(bytes);
        if(mime is not ("image/png" or "image/jpeg" or "image/webp")||mime!=file.ContentType||!ProfilePhotoRules.Valid(bytes,mime))
            return Results.BadRequest(new{error="The photograph is not a supported image."});
        var asset=Guid.NewGuid();var path=$"{p.AuthUserId:D}/{asset:D}";
        using var request=ForgePrivateStorage.CreateRequest(config,HttpMethod.Post,path,context.Request.Headers.Authorization.ToString(),"forge-profile-media");
        if(request is null)return Results.StatusCode(503);request.Content=new ByteArrayContent(bytes);request.Content.Headers.ContentType=new MediaTypeHeaderValue(mime);
        var http=clients.CreateClient();using var response=await http.SendAsync(request,ct);if(!response.IsSuccessStatusCode)return Results.Problem(statusCode:503,title:"Photograph upload failed; your previous photograph is unchanged.");
        try{
            await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(ct);
            await using var q=new NpgsqlCommand("""
                INSERT INTO app.uploaded_asset(id,owner_user_id,purpose,bucket,object_path,original_filename,mime_type,byte_size,visibility)
                VALUES(@asset,@actor,'profile_avatar','forge-profile-media',@path,'profile-photo',@mime,@size,'private');
                UPDATE app.user_profile SET avatar_asset_id=@asset,updated_at=now() WHERE user_id=@actor;
                """,c,tx);q.Parameters.AddWithValue("asset",asset);q.Parameters.AddWithValue("actor",p.AccountId);q.Parameters.AddWithValue("path",path);
            q.Parameters.AddWithValue("mime",mime);q.Parameters.AddWithValue("size",file.Length);await q.ExecuteNonQueryAsync(ct);await tx.CommitAsync(ct);
        }catch{
            using var cleanup=ForgePrivateStorage.CreateRequest(config,HttpMethod.Delete,path,context.Request.Headers.Authorization.ToString(),"forge-profile-media");
            if(cleanup is not null){try{using var ignored=await http.SendAsync(cleanup,CancellationToken.None);}catch(HttpRequestException){}}
            throw;
        }
        return Results.NoContent();
    }
    static async Task<IResult> RemovePhoto(ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        if(db.DataSource is null)return Results.StatusCode(503);var p=await Identity(user,profiles,ct);if(p is null)return Results.Unauthorized();
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);await using var q=new NpgsqlCommand("UPDATE app.user_profile SET avatar_asset_id=NULL,updated_at=now() WHERE user_id=@actor",c);
        q.Parameters.AddWithValue("actor",p.AccountId);await q.ExecuteNonQueryAsync(ct);return Results.NoContent();
    }
}
