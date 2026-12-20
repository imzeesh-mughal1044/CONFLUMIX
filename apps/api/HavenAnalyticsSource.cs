using System.Text.Json;
using Npgsql;

namespace Conflumix.Api;

internal static class HavenAnalyticsSource
{
    // Natural-grain extraction avoids multiplying resources/quantities by claim/event joins.
    internal static async Task<Dictionary<string,List<JsonElement>>?> Read(NpgsqlConnection c,NpgsqlTransaction tx,Guid org,CancellationToken ct)
    {
        // The approved participant reader deliberately bounds its workspace result.
        // Refuse an ambiguous truncated snapshot instead of reporting partial totals.
        await using(var bound=new NpgsqlCommand("SELECT count(*) FROM app.haven_handover_records('organization')",c,tx))
            if((long)(await bound.ExecuteScalarAsync(ct))!>=1001)return null;
        var queries=new Dictionary<string,string> {
            ["resources"]="""
                SELECT jsonb_build_object('id',r.id,'category',r.category_id,'categoryName',cat.name,'unit',r.unit,
                  'total',r.total_quantity,'available',r.available_quantity,'status',r.status,'availability',r.availability,'createdAt',r.created_at)::text
                FROM app.donation_resource r JOIN ref.category cat ON cat.id=r.category_id WHERE r.donor_organization_id=@org ORDER BY r.id LIMIT 10001
                """,
            ["needs"]="""
                SELECT jsonb_build_object('id',n.id,'category',n.category_id,'categoryName',cat.name,'unit',n.unit,
                  'required',n.quantity_required,'fulfilled',n.quantity_fulfilled,'status',n.status,'createdAt',n.created_at,'publishedAt',n.published_at,'urgency',n.urgency,'locationId',n.location_id,'locationContext',(SELECT parent.name FROM ref.geo_location g JOIN ref.geo_location parent ON parent.id=g.admin_parent_id WHERE g.id=n.location_id),'localityId',n.locality_id,'locality',coalesce((SELECT name FROM ref.geo_location WHERE id=n.location_id),(SELECT name FROM ref.locality WHERE id=n.locality_id)),
                  'matched',EXISTS(SELECT 1 FROM app.donation_match m JOIN app.donation_resource r ON r.id=m.resource_id
                    WHERE m.need_id=n.id AND m.is_active AND m.category_compatibility='compatible' AND m.locality_compatibility='compatible'
                    AND m.handover_compatibility='compatible' AND m.quantity_coverage IN ('full','partial')
                    AND r.status='active' AND r.availability IN ('available','limited') AND r.available_quantity>0))::text
                FROM app.donation_need n JOIN ref.category cat ON cat.id=n.category_id WHERE n.organization_id=@org ORDER BY n.id LIMIT 10001
                """,
            ["claims"]="""
                SELECT jsonb_build_object('id',cl.id,'status',cl.status,'createdAt',cl.created_at,'decidedAt',cl.decided_at)::text
                FROM app.donation_claim cl LEFT JOIN app.donation_resource r ON r.id=cl.resource_id
                WHERE cl.organization_id=@org OR r.donor_organization_id=@org ORDER BY cl.id LIMIT 10001
                """,
            ["handovers"]="""
                SELECT jsonb_build_object('id',h.record->>'id','status',h.record->>'status',
                  'category',coalesce(r.category_id,n.category_id),'categoryName',cat.name,
                  'createdAt',h.record->>'createdAt','completedAt',h.record->>'completedAt','startAt',cl.created_at)::text
                FROM app.haven_handover_records('organization') h(record)
                LEFT JOIN app.donation_claim cl ON cl.id=(h.record->>'claimId')::uuid
                LEFT JOIN app.donation_resource r ON r.id=cl.resource_id
                LEFT JOIN app.donation_need n ON n.id=(h.record->>'needId')::uuid
                LEFT JOIN ref.category cat ON cat.id=coalesce(r.category_id,n.category_id)
                WHERE h.record->>'organizationId'=@org::text AND (h.record->>'started')::boolean
                ORDER BY h.record->>'id' LIMIT 10001
                """,
            ["allocations"]="""
                SELECT jsonb_build_object('id',a.id,'resourceId',a.resource_id,'quantity',a.quantity,'status',a.status)::text
                FROM app.donation_allocation a LEFT JOIN app.donation_resource r ON r.id=a.resource_id
                WHERE r.donor_organization_id=@org ORDER BY a.id LIMIT 10001
                """
        };
        await using(var ready=new NpgsqlCommand("SELECT to_regprocedure('app.haven_handover_records(text)') IS NOT NULL",c,tx))if(await ready.ExecuteScalarAsync(ct) is true)queries["handovers"]="""
            SELECT jsonb_build_object('id',h->>'id','status',h->>'status','category',n.category_id,'categoryName',cat.name,
              'createdAt',h->>'createdAt','completedAt',h->>'completedAt','startAt',h->>'createdAt')::text
            FROM app.haven_handover_records('organization') h JOIN app.donation_need n ON n.id=(h->>'needId')::uuid
            JOIN ref.category cat ON cat.id=n.category_id WHERE n.organization_id=@org AND (h->>'started')::boolean
            """;
        var result=new Dictionary<string,List<JsonElement>>();
        foreach(var (key,sql) in queries) {
            await using var q=new NpgsqlCommand(sql,c,tx);q.Parameters.AddWithValue("org",org);
            await using var r=await q.ExecuteReaderAsync(ct);var rows=new List<JsonElement>();
            while(await r.ReadAsync(ct))rows.Add(JsonSerializer.Deserialize<JsonElement>(r.GetString(0)));
            if(rows.Count>10000)return null;result[key]=rows;
        }
        return result;
    }
}
