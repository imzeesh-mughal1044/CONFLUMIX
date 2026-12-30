using System.Globalization;
using System.Text;
using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

/// <summary>Public geographic metadata only. Private address records are never queried.</summary>
public static class LocationEndpoints
{
    public static void MapLocationEndpoints(this IEndpointRouteBuilder app)
    {
        var routes=app.MapGroup("/api/v1/locations").RequireRateLimiting("seller");
        routes.MapGet("/regions",(HttpRequest request,ConflumixDatabase db,CancellationToken ct)=>Read(request,db,null,true,ct));
        routes.MapGet("/search",(HttpRequest request,ConflumixDatabase db,CancellationToken ct)=>Read(request,db,null,false,ct));
        routes.MapGet("/{id}/children",(string id,HttpRequest request,ConflumixDatabase db,CancellationToken ct)=>Read(request,db,id,false,ct));
        routes.MapGet("/{id}",Detail);
    }

    public static string Normalize(string value)=>GeographicText.CaseFold(value.Normalize(NormalizationForm.FormKC)).Trim();
    public static string LiteralLike(string value)=>value.Replace("\\","\\\\").Replace("%","\\%").Replace("_","\\_");
    public sealed record Query(string Text,Guid? Region,Guid? Scope,int Limit,int Offset,string View);
    public static Query? Parse(IQueryCollection query)
    {
        var allowed=new HashSet<string>{"q","regionId","scopeId","limit","cursor","view"};
        if(query.Any(x=>!allowed.Contains(x.Key)||x.Value.Count!=1)||query["q"].ToString().Length>100||query["q"].ToString().Any(char.IsControl)||
           query["view"].ToString() is not("" or "marketplace" or "administrative"))return null;
        Guid? region=null,scope=null;
        foreach(var key in new[]{"regionId","scopeId"})if(query.TryGetValue(key,out var text)){
            if(!Guid.TryParse(text,out var id))return null;
            if(key=="regionId")region=id;else scope=id;
        }
        int limit=30,offset=0;
        if(query.ContainsKey("limit")&&(!int.TryParse(query["limit"],out limit)||limit is <1 or >100))return null;
        if(query.ContainsKey("cursor")&&(!int.TryParse(query["cursor"],NumberStyles.None,CultureInfo.InvariantCulture,out offset)||offset is <0 or >500000))return null;
        return new(Normalize(query["q"].ToString()),region,scope,limit,offset,query["view"].ToString()=="administrative"?"administrative":"marketplace");
    }

    private const string Projection="""
        jsonb_build_object('id',g.id,'name',g.name,'type',g.type,'featureCode',g.feature_code,
          'coverageStatus','source-derived administrative geography; city-area memberships require review',
          'breadcrumb',coalesce((WITH RECURSIVE chain AS (
            SELECT p.id,p.name,p.type,p.admin_parent_id,0 depth FROM ref.geo_location p WHERE p.id=g.id
            UNION ALL SELECT p.id,p.name,p.type,p.admin_parent_id,c.depth+1 FROM ref.geo_location p
              JOIN chain c ON p.id=c.admin_parent_id WHERE c.depth<32)
            SELECT jsonb_agg(jsonb_build_object('id',id,'name',name,'type',type) ORDER BY depth DESC) FROM chain),'[]'::jsonb),
          'hasChildren',EXISTS(SELECT 1 FROM ref.geo_location child WHERE child.admin_parent_id=g.id AND child.status='active')
            OR EXISTS(SELECT 1 FROM ref.geo_membership m JOIN ref.geo_location member ON member.id=m.member_id AND member.status='active' WHERE m.scope_id=g.id AND m.review_status='approved'))::text
        """;

    private static async Task<bool> Exists(NpgsqlConnection c,Guid id,CancellationToken ct)
    {
        await using var q=new NpgsqlCommand("SELECT EXISTS(SELECT 1 FROM ref.geo_location WHERE id=@id AND status='active')",c);
        q.Parameters.AddWithValue("id",id);return await q.ExecuteScalarAsync(ct) is true;
    }
    private static async Task<IResult> Detail(string id,ConflumixDatabase db,CancellationToken ct)
    {
        if(!Guid.TryParse(id,out var key))return Results.BadRequest(new{error="Invalid location identifier."});
        if(db.DataSource is null)return Results.Problem(statusCode:503,title:"Location catalogue unavailable");
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var q=new NpgsqlCommand("SELECT "+Projection+" FROM ref.geo_location g WHERE g.id=@id AND g.status='active'",c);
        q.Parameters.AddWithValue("id",key);var json=await q.ExecuteScalarAsync(ct) as string;
        return json is null?Results.NotFound(new{error="Location not found or retired. Clear the location and choose again."}):Results.Ok(JsonSerializer.Deserialize<JsonElement>(json));
    }
    private static async Task<IResult> Read(HttpRequest request,ConflumixDatabase db,string? parent,bool regions,CancellationToken ct)
    {
        var input=Parse(request.Query);if(input is null)return Results.BadRequest(new{error="Invalid location filters."});
        Guid? parentId=null;if(parent is not null){if(!Guid.TryParse(parent,out var id))return Results.BadRequest();parentId=id;}
        if(db.DataSource is null)return Results.Problem(statusCode:503,title:"Location catalogue unavailable");
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);
        foreach(var key in new[]{parentId,input.Region,input.Scope}.OfType<Guid>())if(!await Exists(c,key,ct))return Results.NotFound(new{error="Unknown or retired location scope."});
        await using var q=new NpgsqlCommand("SELECT "+Projection+"""
             FROM ref.geo_location g
             WHERE g.status='active' AND (NOT @regions OR g.type='region')
               AND (@parent IS NULL OR g.admin_parent_id=@parent OR EXISTS(SELECT 1 FROM ref.geo_membership m WHERE m.scope_id=@parent AND m.member_id=g.id AND m.review_status='approved' AND (@marketplace OR m.relation_type='administrative')))
               AND (@region IS NULL OR g.region_id=@region)
               AND (@scope IS NULL OR g.id IN(SELECT id FROM ref.geo_descendants(@scope)))
               AND (@text='' OR g.id IN (
                 SELECT named.id FROM ref.geo_location named WHERE named.normalized_name LIKE @contains ESCAPE '\'
                 UNION SELECT a.location_id FROM ref.geo_alias a WHERE a.normalized_alias LIKE @contains ESCAPE '\'))
             ORDER BY CASE WHEN g.normalized_name=@text THEN 0 WHEN g.normalized_name LIKE @prefix ESCAPE '\' THEN 1
               WHEN EXISTS(SELECT 1 FROM ref.geo_alias a WHERE a.location_id=g.id AND a.normalized_alias=@text) THEN 2
               WHEN EXISTS(SELECT 1 FROM ref.geo_alias a WHERE a.location_id=g.id AND a.normalized_alias LIKE @prefix ESCAPE '\') THEN 3 ELSE 4 END,
               g.population DESC NULLS LAST,g.normalized_name COLLATE "C",g.id LIMIT @take OFFSET @offset
            """,c);
        q.Parameters.AddWithValue("regions",regions);
        q.Parameters.AddWithValue("marketplace",input.View=="marketplace");
        q.Parameters.AddWithValue("parent",NpgsqlDbType.Uuid,(object?)parentId??DBNull.Value);
        q.Parameters.AddWithValue("region",NpgsqlDbType.Uuid,(object?)input.Region??DBNull.Value);
        q.Parameters.AddWithValue("scope",NpgsqlDbType.Uuid,(object?)input.Scope??DBNull.Value);
        q.Parameters.AddWithValue("text",input.Text);q.Parameters.AddWithValue("prefix",LiteralLike(input.Text)+"%");
        q.Parameters.AddWithValue("contains",(input.Text.EnumerateRunes().Count()<3?"":"%")+LiteralLike(input.Text)+"%");q.Parameters.AddWithValue("take",input.Limit+1);q.Parameters.AddWithValue("offset",input.Offset);
        var items=new List<JsonElement>();await using(var reader=await q.ExecuteReaderAsync(ct))while(await reader.ReadAsync(ct))items.Add(JsonSerializer.Deserialize<JsonElement>(reader.GetString(0)));
        bool more=items.Count>input.Limit;if(more)items.RemoveAt(items.Count-1);
        // Country provenance identifies the published catalogue without scanning all aliases/places.
        await using var versionQuery=new NpgsqlCommand("SELECT s.source_version FROM ref.geo_location root JOIN ref.geo_source s ON s.location_id=root.id WHERE root.admin_parent_id IS NULL AND root.type='country' AND root.status='active' ORDER BY s.provider,s.external_id LIMIT 1",c);
        var version=await versionQuery.ExecuteScalarAsync(ct) as string;
        if(version is null)return Results.Problem(statusCode:503,title:"Location catalogue not published");
        return Results.Ok(new{items,nextCursor=more?(input.Offset+input.Limit).ToString(CultureInfo.InvariantCulture):null,datasetVersion=version,
          relationship=parentId.HasValue?input.View=="administrative"?"Administrative children":"Administrative children plus evidence-reviewed memberships":"Geographic search",attribution="GeoNames CC BY 4.0"});
    }
}
