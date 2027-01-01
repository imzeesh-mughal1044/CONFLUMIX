using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;
using Npgsql;

namespace Conflumix.Api;

/// <summary>Existing HAVEN participants only; no administrator role or user-editable JWT metadata.</summary>
internal static class HavenMatchingRefreshAdmission
{
    internal static RateLimitPartition<string> Partition(HttpContext context) =>
        RateLimitPartition.GetFixedWindowLimiter(context.User.FindFirst("sub")?.Value ?? "unverified", _ => new FixedWindowRateLimiterOptions {
            PermitLimit=1, Window=TimeSpan.FromMinutes(2), QueueLimit=0
        });

    internal const string EligibleSql = """
        SELECT
          EXISTS(SELECT 1 FROM app.haven_organization_profile p
            JOIN app.organization o ON o.id=p.organization_id
            JOIN app.organization_member m ON m.organization_id=o.id AND m.user_id=p.owner_user_id AND m.role='owner' AND m.status='active'
            WHERE p.owner_user_id=@actor AND o.created_by=@actor AND p.completed_at IS NOT NULL
              AND app.haven_public_organization_eligible(o.id))
          OR EXISTS(SELECT 1 FROM app.seller_profile s
            JOIN app.seller_participation p ON p.seller_profile_id=s.id AND p.status='active' AND p.mode IN ('trove','reuse')
            JOIN app.store t ON t.seller_profile_id=s.id AND t.mode=p.mode AND t.status='active'
            WHERE s.user_id=@actor)
          OR EXISTS(SELECT 1 FROM app.reuse_listing l WHERE l.owner_user_id=@actor AND l.published_at IS NOT NULL AND l.status='active')
          OR EXISTS(SELECT 1 FROM app.donation_resource r WHERE r.donor_user_id=@actor AND r.published_at IS NOT NULL AND r.status='active')
        """;

    internal static async Task<bool> Eligible(NpgsqlConnection connection,NpgsqlTransaction transaction,Guid actor,CancellationToken ct)
    {
        await HavenOrganizationEndpoints.Actor(connection,transaction,actor,ct);
        await using var query=new NpgsqlCommand(EligibleSql,connection,transaction);
        query.Parameters.AddWithValue("actor",actor);
        return await query.ExecuteScalarAsync(ct) is true;
    }
}
