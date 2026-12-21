using System.Text.Json;
using Npgsql;
namespace Conflumix.Api;

/// <summary>Geographic evidence only; never establishes delivery, allocation or physical handover.</summary>
public static class GeographicMatching
{
    internal static Guid? NeedLocation(JsonElement need)=>need.TryGetProperty("effective_location_id",out var value)&&value.ValueKind==JsonValueKind.String?value.GetGuid():need.TryGetProperty("location_id",out value)&&value.ValueKind==JsonValueKind.String?value.GetGuid():null;
    public static async Task<Dictionary<Guid,decimal?>> Scores(NpgsqlConnection c,NpgsqlTransaction tx,Guid? need,IEnumerable<HavenMatchCandidate> candidates,CancellationToken ct)
    {
        var result=new Dictionary<Guid,decimal?>();if(need is null)return result;
        var known=candidates.Where(x=>x.LocationId.HasValue).DistinctBy(x=>x.Id).ToArray();if(known.Length==0)return result;
        await using var q=new NpgsqlCommand("""
            WITH RECURSIVE ancestors(id) AS (
              SELECT @need::uuid
              UNION SELECT edge.parent_id FROM ancestors a CROSS JOIN LATERAL (
                SELECT g.admin_parent_id parent_id FROM ref.geo_location g WHERE g.id=a.id
                UNION SELECT m.scope_id FROM ref.geo_membership m WHERE m.member_id=a.id AND m.review_status='approved'
              ) edge WHERE edge.parent_id IS NOT NULL
            ), selected_scope AS MATERIALIZED(SELECT id FROM ref.geo_descendants(@need))
            SELECT p.id,CASE WHEN NOT EXISTS(SELECT 1 FROM ref.geo_location g WHERE g.id=@need AND g.status='active') OR NOT EXISTS(SELECT 1 FROM ref.geo_location g WHERE g.id=p.location_id AND g.status='active') THEN NULL
              WHEN p.location_id IN(SELECT id FROM selected_scope) THEN 1::numeric
              WHEN p.location_id IN(SELECT id FROM ancestors) THEN NULL ELSE 0::numeric END
            FROM unnest(@ids::uuid[],@locations::uuid[]) AS p(id,location_id)
            """,c,tx);
        q.Parameters.AddWithValue("need",need.Value);q.Parameters.AddWithValue("ids",known.Select(x=>x.Id).ToArray());q.Parameters.AddWithValue("locations",known.Select(x=>x.LocationId!.Value).ToArray());
        await using var reader=await q.ExecuteReaderAsync(ct);while(await reader.ReadAsync(ct))result[reader.GetGuid(0)]=reader.IsDBNull(1)?null:reader.GetDecimal(1);
        return result;
    }
}
