using System.Net.Mail;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

/// <summary>Independent FORGE role extensions; account identity and photograph remain shared.</summary>
public static class ForgeProfileEndpoints
{
    public static void MapForgeProfileEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/tasks/profiles").RequireAuthorization();
        group.MapGet("/me", Read);
        group.MapPut("/{role}", Save);
        group.MapPost("/photo", Photo).DisableAntiforgery();
        group.MapGet("/{accountId:guid}/photo", DownloadPhoto);
        group.MapGet("/solver/{proposalId:guid}", Professional);
        group.MapGet("/studio/{role}", Studio);
    }

    private static async Task<IResult> Studio(string role,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        if(role is not ("publisher" or "solver"))return Results.NotFound();
        var p=await Identity(user,profiles,ct);if(p is null)return Results.Unauthorized();if(db.DataSource is null)return Results.StatusCode(503);
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);await using var q=c.CreateCommand();
        q.CommandText="""
            WITH tasks AS (SELECT t.* FROM app.task t WHERE (@publisher AND t.owner_user_id=@id) OR (NOT @publisher AND EXISTS(SELECT 1 FROM app.task_proposal p WHERE p.task_id=t.id AND p.solver_user_id=@id))),
            proposals AS (SELECT p.* FROM app.task_proposal p JOIN tasks t ON t.id=p.task_id WHERE @publisher OR p.solver_user_id=@id),
            assignments AS (SELECT a.* FROM app.task_assignment a WHERE (@publisher AND a.owner_user_id=@id) OR (NOT @publisher AND a.solver_user_id=@id)),
            reputation AS (SELECT r.* FROM app.review r JOIN assignments a ON a.task_id=r.task_id AND a.status='completed'
              WHERE r.subject_user_id=@id AND r.author_user_id=CASE WHEN @publisher THEN a.solver_user_id ELSE a.owner_user_id END)
            SELECT jsonb_build_object('tasks',(SELECT count(*) FROM tasks),'proposals',(SELECT count(*) FROM proposals),
             'pendingConfirmations',(SELECT count(*) FROM proposals WHERE status='pending_confirmation'),
             'activeAssignments',(SELECT count(*) FROM assignments WHERE status='active'),
             'completedTasks',(SELECT count(*) FROM assignments WHERE status='completed'),
             'agreedValue',(SELECT coalesce(sum(agreed_compensation),0) FROM assignments WHERE status IN ('active','completed')),
             'reviewCount',(SELECT count(*) FROM reputation WHERE mode='forge' AND status='published'),
             'publishedFeedback',coalesce((SELECT jsonb_agg(x) FROM (SELECT r.id,r.rating,r.comment,r.created_at AS "createdAt",t.title AS "taskTitle" FROM reputation r JOIN app.task t ON t.id=r.task_id WHERE r.mode='forge' AND r.status='published' ORDER BY r.created_at DESC,r.id DESC LIMIT 10) x),'[]'::jsonb),
             'ratingCount',(SELECT count(rating) FROM reputation WHERE mode='forge' AND status='published' AND subject_user_id=@id),
             'averageRating',(SELECT avg(rating) FROM reputation WHERE mode='forge' AND status='published' AND subject_user_id=@id),
             'ratingDistribution',(SELECT jsonb_agg(jsonb_build_object('label',stars::text,'value',(SELECT count(*) FROM reputation WHERE mode='forge' AND status='published' AND subject_user_id=@id AND rating=stars))) FROM generate_series(1,5) stars),
             'recent',coalesce((SELECT jsonb_agg(x) FROM (SELECT a.task_id AS "taskId",t.title,a.event_type AS event,a.occurred_at AS at FROM app.task_activity a JOIN tasks t ON t.id=a.task_id
              WHERE @publisher OR a.actor_user_id=@id OR EXISTS(SELECT 1 FROM assignments z WHERE z.task_id=t.id)
              ORDER BY a.occurred_at DESC,a.id DESC LIMIT 12) x),'[]'::jsonb))::text;
            """;
        q.Parameters.AddWithValue("id",p.AccountId);q.Parameters.AddWithValue("publisher",role=="publisher");
        return Results.Content((string)(await q.ExecuteScalarAsync(ct))!,"application/json");
    }

    internal static async Task<bool> Complete(NpgsqlConnection c, NpgsqlTransaction? tx, Guid id, string role, CancellationToken ct)
    {
        await using var q=c.CreateCommand();q.Transaction=tx;
        q.CommandText="""
            SELECT EXISTS(SELECT 1 FROM app.user_profile p JOIN app.forge_role_profile f ON f.user_id=p.user_id
              JOIN app.uploaded_asset a ON a.id=p.avatar_asset_id AND a.deleted_at IS NULL AND a.owner_user_id=p.user_id AND a.purpose='profile_avatar'
              WHERE p.user_id=@id AND f.role=@role AND nullif(btrim(p.full_name),'') IS NOT NULL
              AND nullif(btrim(p.phone),'') IS NOT NULL AND nullif(btrim(p.city),'') IS NOT NULL
              AND (f.role='publisher' OR (nullif(btrim(f.whatsapp),'') IS NOT NULL AND nullif(btrim(f.introduction),'') IS NOT NULL
                AND cardinality(f.category_ids)+cardinality(f.custom_categories)>0 AND cardinality(f.skill_ids)+cardinality(f.custom_skills)>0)));
            """;
        q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("role",role);
        return (bool)(await q.ExecuteScalarAsync(ct))!;
    }
    internal static IResult Required(string role) => Results.Problem(statusCode:409,title:"FORGE profile required",detail:$"Complete your {role} profile before continuing.",extensions:new Dictionary<string,object?>{{"profileRole",role}});
    private static async Task<AuthProfile?> Identity(ClaimsPrincipal user,ProfileStore profiles,CancellationToken ct)
    { var p=await profiles.EnsureAsync(user,ct);return p is null or {Status:"suspended" or "deleted"}?null:p; }

    private static async Task<IResult> Read(ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var p=await Identity(user,profiles,ct);if(p is null)return Results.Unauthorized();if(db.DataSource is null)return Results.StatusCode(503);
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var q=c.CreateCommand();q.CommandText="""
            SELECT jsonb_build_object('accountId',p.user_id,'email',u.email,'fullName',p.full_name,'phone',p.phone,'city',p.city,
              'hasPhoto',EXISTS(SELECT 1 FROM app.uploaded_asset a WHERE a.id=p.avatar_asset_id AND a.owner_user_id=p.user_id AND a.purpose='profile_avatar' AND a.deleted_at IS NULL),'roles',coalesce((SELECT jsonb_object_agg(f.role,to_jsonb(f)-'user_id') FROM app.forge_role_profile f WHERE f.user_id=p.user_id),'{}'::jsonb))::text
            FROM app.user_profile p JOIN app.app_user u ON u.id=p.user_id WHERE p.user_id=@id;
            """;q.Parameters.AddWithValue("id",p.AccountId);
        var json=(string?)(await q.ExecuteScalarAsync(ct));return json is null?Results.NotFound():Results.Content(json,"application/json");
    }
    private static string[] Clean(string[]? values,int max=40) => (values??[]).Select(x=>x?.Trim()??"").Where(x=>x.Length>0).Distinct(StringComparer.OrdinalIgnoreCase).Take(max+1).ToArray();
    private static bool Phone(string? value,bool required=false) => string.IsNullOrWhiteSpace(value)?!required:System.Text.RegularExpressions.Regex.IsMatch(value,@"^\+?[0-9 ()-]{7,30}$") && value.Count(char.IsAsciiDigit) is >=7 and <=15;
    private static bool Links(string[] values) => values.All(x=>x.Length<=1000&&Uri.TryCreate(x,UriKind.Absolute,out var uri)&&uri.Scheme is "http" or "https"&&string.IsNullOrEmpty(uri.UserInfo));
    private static async Task<IResult> Save(string role,ForgeProfileInput input,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        if(role is not ("publisher" or "solver"))return Results.NotFound();
        var p=await Identity(user,profiles,ct);if(p is null)return Results.Unauthorized();if(db.DataSource is null)return Results.StatusCode(503);
        var categories=(input.CategoryIds??[]).Distinct().ToArray();var skills=(input.SkillIds??[]).Distinct().ToArray();
        var customCategories=Clean(input.CustomCategories);var customSkills=Clean(input.CustomSkills);var portfolio=Clean(input.PortfolioLinks,15);var professional=Clean(input.ProfessionalLinks,15);
        var errors=new Dictionary<string,string[]>();void E(string k,string v)=>errors[k]=[v];
        if(input.FullName?.Trim().Length is not (>=2 and <=160))E("fullName","Enter your full name (2–160 characters).");
        if(input.City?.Trim().Length is not (>=2 and <=160))E("city","Enter your city or location (2–160 characters).");
        if(!Phone(input.Phone,true)||!Phone(input.SecondaryMobile)||!Phone(input.SecondaryWhatsapp))E("phone","Enter valid contact numbers.");
        if(input.Introduction?.Length>2000||input.Experience?.Length>4000||input.Availability?.Length>240)E("introduction","Profile text exceeds its supported length.");
        if(!string.IsNullOrWhiteSpace(input.ProfessionalEmail)&&(!MailAddress.TryCreate(input.ProfessionalEmail,out var email)||email.Address!=input.ProfessionalEmail.Trim()))E("professionalEmail","Enter a valid professional email.");
        if(categories.Length>40||skills.Length>80||customCategories.Length>40||customSkills.Length>40||customCategories.Concat(customSkills).Any(x=>x.Length>100))E("skills","Use at most 40 categories/custom entries and 80 existing skills, up to 100 characters per custom entry.");
        if(portfolio.Length>15||professional.Length>15||!Links(portfolio)||!Links(professional))E("links","Use up to 15 HTTP(S) links in each group.");
        if(role=="solver"){
            if(!Phone(input.Whatsapp,true))E("whatsapp","Enter your primary WhatsApp number; it may match your mobile.");
            if(string.IsNullOrWhiteSpace(input.Introduction))E("introduction","Add a professional introduction.");
            if(categories.Length+customCategories.Length==0||skills.Length+customSkills.Length==0)E("skills","Choose working categories and declared skills.");
        }
        if(errors.Count>0)return Results.ValidationProblem(errors);
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(ct);
        if(await GeographicSelection.Validate(c,tx,input.LocationId,ct) is {} geoError)return Results.ValidationProblem(new Dictionary<string,string[]>{{"locationId",[geoError]}});
        await using(var gate=c.CreateCommand()){
            gate.Transaction=tx;gate.CommandText="SELECT avatar_asset_id FROM app.user_profile WHERE user_id=@id FOR UPDATE;";gate.Parameters.AddWithValue("id",p.AccountId);
            var photo=await gate.ExecuteScalarAsync(ct);if(photo is null or DBNull)return Results.ValidationProblem(new Dictionary<string,string[]>{{"photo",["Upload a profile photograph first."]}});
        }
        await using(var refs=c.CreateCommand()){
            refs.Transaction=tx;refs.CommandText="SELECT (SELECT count(*) FROM ref.category WHERE mode='forge' AND is_active AND id=ANY(@categories))=@categoryCount AND (SELECT count(*) FROM ref.skill WHERE is_active AND id=ANY(@skills))=@skillCount;";
            refs.Parameters.AddWithValue("categories",categories);refs.Parameters.AddWithValue("skills",skills);refs.Parameters.AddWithValue("categoryCount",categories.Length);refs.Parameters.AddWithValue("skillCount",skills.Length);
            if(!(bool)(await refs.ExecuteScalarAsync(ct))!)return Results.BadRequest(new {error="Choose existing active FORGE categories and skills, or enter user-declared custom values."});
        }
        await using var q=c.CreateCommand();q.Transaction=tx;q.CommandText="""
            UPDATE app.user_profile SET full_name=@name,phone=@phone,city=@city,updated_at=now() WHERE user_id=@id;
            INSERT INTO app.forge_role_profile(user_id,role,introduction,whatsapp,professional_email,secondary_mobile,secondary_whatsapp,experience,availability,category_ids,skill_ids,custom_categories,custom_skills,portfolio_links,professional_links,location_id)
            VALUES(@id,@role,@intro,@whatsapp,@email,@mobile2,@whatsapp2,@experience,@availability,@categories,@skills,@customCategories,@customSkills,@portfolio,@professional,@geography)
            ON CONFLICT(user_id,role) DO UPDATE SET location_id=CASE WHEN @changeGeography THEN @geography ELSE app.forge_role_profile.location_id END,introduction=excluded.introduction,whatsapp=excluded.whatsapp,professional_email=excluded.professional_email,
             secondary_mobile=excluded.secondary_mobile,secondary_whatsapp=excluded.secondary_whatsapp,experience=excluded.experience,availability=excluded.availability,
             category_ids=excluded.category_ids,skill_ids=excluded.skill_ids,custom_categories=excluded.custom_categories,custom_skills=excluded.custom_skills,
             portfolio_links=excluded.portfolio_links,professional_links=excluded.professional_links,updated_at=now(),version=app.forge_role_profile.version+1;
            """;
        GeographicSelection.Bind(q,input.LocationId,input.ClearLocation);q.Parameters.AddWithValue("id",p.AccountId);q.Parameters.AddWithValue("role",role);q.Parameters.AddWithValue("name",input.FullName!.Trim());q.Parameters.AddWithValue("phone",input.Phone!.Trim());q.Parameters.AddWithValue("city",input.City!.Trim());
        void Text(string key,string? value)=>q.Parameters.Add(key,NpgsqlDbType.Text).Value=(object?)value?.Trim()??DBNull.Value;
        Text("intro",input.Introduction);Text("whatsapp",input.Whatsapp);Text("email",input.ProfessionalEmail);Text("mobile2",input.SecondaryMobile);Text("whatsapp2",input.SecondaryWhatsapp);Text("experience",input.Experience);Text("availability",input.Availability);
        q.Parameters.AddWithValue("categories",categories);q.Parameters.AddWithValue("skills",skills);q.Parameters.AddWithValue("customCategories",customCategories);q.Parameters.AddWithValue("customSkills",customSkills);q.Parameters.AddWithValue("portfolio",portfolio);q.Parameters.AddWithValue("professional",professional);
        await q.ExecuteNonQueryAsync(ct);await tx.CommitAsync(ct);return Results.Ok(new {role,complete=true});
    }
    private static async Task<IResult> Photo(IFormFile file,HttpContext context,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,IConfiguration config,CancellationToken ct)
    {
        var p=await Identity(user,profiles,ct);if(p is null)return Results.Unauthorized();if(db.DataSource is null)return Results.StatusCode(503);
        if(file.Length is <=0 or >5242880)return Results.BadRequest(new {error="Choose a photograph up to 5 MB."});
        using var buffer=new MemoryStream();await file.CopyToAsync(buffer,ct);var bytes=buffer.ToArray();var mime=TaskAttachmentEndpoints.Signature(bytes);
        if(mime is not ("image/png" or "image/jpeg" or "image/webp")||mime!=file.ContentType||!ProfilePhotoRules.Valid(bytes,mime))return Results.BadRequest(new {error="Choose a valid PNG, JPEG or WebP photograph."});
        var id=Guid.NewGuid();var path=$"{p.AuthUserId:D}/{id:D}";
        using var request=ForgePrivateStorage.CreateRequest(config,HttpMethod.Post,path,context.Request.Headers.Authorization.ToString(),"forge-profile-media");
        if(request is null)return Results.Problem(statusCode:503,title:"Profile storage is not configured");
        request.Content=new ByteArrayContent(bytes);request.Content.Headers.ContentType=new MediaTypeHeaderValue(mime);
        using var http=new HttpClient();using var response=await http.SendAsync(request,ct);if(!response.IsSuccessStatusCode)return Results.Problem(statusCode:503,title:"Photograph upload failed");
        try {
            await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(ct);await using var q=c.CreateCommand();q.Transaction=tx;
            q.CommandText="INSERT INTO app.uploaded_asset(id,owner_user_id,purpose,bucket,object_path,original_filename,mime_type,byte_size,visibility) VALUES(@id,@owner,'profile_avatar','forge-profile-media',@path,'profile-photo',@mime,@size,'private'); UPDATE app.user_profile SET avatar_asset_id=@id,updated_at=now() WHERE user_id=@owner;";
            q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("owner",p.AccountId);q.Parameters.AddWithValue("path",path);q.Parameters.AddWithValue("mime",mime);q.Parameters.AddWithValue("size",file.Length);await q.ExecuteNonQueryAsync(ct);await tx.CommitAsync(ct);
            return Results.Ok(new {hasPhoto=true});
        } catch {
            using var cleanup=ForgePrivateStorage.CreateRequest(config,HttpMethod.Delete,path,context.Request.Headers.Authorization.ToString(),"forge-profile-media");if(cleanup is not null)await http.SendAsync(cleanup,CancellationToken.None);throw;
        }
    }
    private static async Task<IResult> DownloadPhoto(Guid accountId,HttpContext context,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,IConfiguration config,IHttpClientFactory clients,CancellationToken ct)
    {
        var p=await Identity(user,profiles,ct);if(p is null)return Results.Unauthorized();if(db.DataSource is null)return Results.StatusCode(503);
        string path,mime;
        await using(var c=await db.DataSource.OpenObservedConnectionAsync(ct)){await using var q=c.CreateCommand();q.CommandText="""
            SELECT a.object_path,a.mime_type FROM app.user_profile u JOIN app.uploaded_asset a ON a.id=u.avatar_asset_id
            WHERE u.user_id=@id AND a.deleted_at IS NULL AND a.bucket='forge-profile-media' AND
            (@id=@viewer OR EXISTS(SELECT 1 FROM app.task_proposal p JOIN app.task t ON t.id=p.task_id WHERE p.solver_user_id=@id AND t.owner_user_id=@viewer)
             OR EXISTS(SELECT 1 FROM app.task_assignment a WHERE (a.owner_user_id=@id AND a.solver_user_id=@viewer) OR (a.solver_user_id=@id AND a.owner_user_id=@viewer)));
            """;q.Parameters.AddWithValue("id",accountId);q.Parameters.AddWithValue("viewer",p.AccountId);
        await using(var r=await q.ExecuteReaderAsync(ct)){if(!await r.ReadAsync(ct))return Results.NotFound();path=r.GetString(0);mime=r.GetString(1);}
        }
        using var request=ForgePrivateStorage.CreateRequest(config,HttpMethod.Get,path,null,"forge-profile-media");if(request is null)return Results.StatusCode(503);
        return await ForgePrivateStorage.DownloadAsync(clients.CreateClient(),request,mime,"profile-photo",context,ct);
    }
    private static async Task<IResult> Professional(Guid proposalId,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var p=await Identity(user,profiles,ct);if(p is null)return Results.Unauthorized();if(db.DataSource is null)return Results.StatusCode(503);
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);await using var q=c.CreateCommand();
        q.CommandText=$$"""
            WITH solver_feedback AS (SELECT r.* FROM app.review r JOIN app.task_assignment a ON a.task_id=r.task_id
              AND a.status='completed' AND r.subject_user_id=a.solver_user_id AND r.author_user_id=a.owner_user_id)
            SELECT jsonb_build_object('accountId',u.user_id,'name',u.display_name,'hasPhoto',u.avatar_asset_id IS NOT NULL,'introduction',f.introduction,
             'categories',coalesce((SELECT jsonb_agg(c.name) FROM ref.category c WHERE c.id=ANY(f.category_ids)),'[]'::jsonb),
             'skills',coalesce((SELECT jsonb_agg(s.name) FROM ref.skill s WHERE s.id=ANY(f.skill_ids)),'[]'::jsonb),
             'customCategories',coalesce(f.custom_categories,'{}'),'customSkills',coalesce(f.custom_skills,'{}'),
             'experience',f.experience,'portfolioLinks',coalesce(f.portfolio_links,'{}'),'professionalLinks',coalesce(f.professional_links,'{}'),
             'availability',f.availability,
             'requiredSkillCount',(SELECT count(*) FROM app.task_required_skill x WHERE x.task_id=t.id),
             'matchedSkillCount',({{ForgeTaskSkills.CoverageMatchSql}}),
             'reviewCount',(SELECT count(*) FROM solver_feedback r WHERE r.subject_user_id=u.user_id AND r.mode='forge' AND r.status='published'),
             'ratingCount',(SELECT count(r.rating) FROM solver_feedback r WHERE r.subject_user_id=u.user_id AND r.mode='forge' AND r.status='published'),
             'averageRating',(SELECT avg(r.rating) FROM solver_feedback r WHERE r.subject_user_id=u.user_id AND r.mode='forge' AND r.status='published'),
             'ratingDistribution',(SELECT jsonb_agg(jsonb_build_object('label',stars::text,'value',(SELECT count(*) FROM solver_feedback r WHERE r.mode='forge' AND r.status='published' AND r.subject_user_id=u.user_id AND r.rating=stars))) FROM generate_series(1,5) stars),
             'publishedFeedback',coalesce((SELECT jsonb_agg(x) FROM (SELECT r.rating,r.comment,r.created_at AS "createdAt" FROM solver_feedback r WHERE r.mode='forge' AND r.status='published' AND r.subject_user_id=u.user_id ORDER BY r.created_at DESC,r.id DESC LIMIT 10) x),'[]'::jsonb),
             'completedHistory',coalesce((SELECT jsonb_agg(x) FROM (SELECT t.title,a.ended_at AS "completedAt" FROM app.task_assignment a JOIN app.task t ON t.id=a.task_id WHERE a.solver_user_id=u.user_id AND a.status='completed' ORDER BY a.ended_at DESC,a.id DESC LIMIT 10) x),'[]'::jsonb),
             'completedTaskCount',(SELECT count(*) FROM app.task_assignment a WHERE a.solver_user_id=u.user_id AND a.status='completed'))::text
            FROM app.task_proposal p JOIN app.task t ON t.id=p.task_id JOIN app.user_profile u ON u.user_id=p.solver_user_id
            LEFT JOIN app.forge_role_profile f ON f.user_id=u.user_id AND f.role='solver'
            WHERE p.id=@proposal AND (t.owner_user_id=@viewer OR p.solver_user_id=@viewer);
            """;q.Parameters.AddWithValue("proposal",proposalId);q.Parameters.AddWithValue("viewer",p.AccountId);
        var json=(string?)(await q.ExecuteScalarAsync(ct));return json is null?Results.NotFound():Results.Content(json,"application/json");
    }
}

public sealed record ForgeProfileInput(string? FullName,string? Phone,string? City,string? Introduction,string? Whatsapp,
    string? ProfessionalEmail,string? SecondaryMobile,string? SecondaryWhatsapp,string? Experience,string? Availability,
    Guid[]? CategoryIds,Guid[]? SkillIds,string[]? CustomCategories,string[]? CustomSkills,string[]? PortfolioLinks,string[]? ProfessionalLinks,Guid? LocationId=null,bool ClearLocation=false);
