using System.Security.Claims;
using Npgsql;

namespace Conflumix.Api;

public static class ReuseEngagementEndpoints
{
    public static void MapReuseEngagementEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/reuse/listings/{id:guid}/view", View)
            .RequireAuthorization().RequireRateLimiting("seller");
    }

    private static async Task<IResult> View(Guid id, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, IConfiguration configuration, CancellationToken ct)
    {
        // Preserve legacy history without dual-writing prospective detail views.
        if (configuration.GetValue<bool>("Intelligence:EngagementEnabled")) return Results.NoContent();
        if (database.DataSource is null) return Results.StatusCode(503);
        var profile = await profiles.EnsureAsync(principal, ct);
        if (profile is not { Status: "active" }) return Results.Unauthorized();
        await using var db = await database.DataSource.OpenObservedConnectionAsync(ct);
        await using var tx = await db.BeginTransactionAsync(ct);
        if (!await MarketplaceIntelligenceEndpoints.CanObserve(db, tx, "reuse_listing", id, profile.AccountId, ct))
            return Results.NoContent();
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO app.reuse_engagement_event(listing_id,actor_user_id,event_type)
            SELECT l.id,@actor,'view' FROM app.reuse_listing l
            LEFT JOIN app.seller_profile seller ON seller.id=l.seller_profile_id
            WHERE l.id=@listing AND l.status IN ('active','reserved','sold')
              AND coalesce(seller.user_id,l.owner_user_id)<>@actor
            ON CONFLICT(listing_id,actor_user_id,event_type,event_day) DO NOTHING
            """, db, tx);
        cmd.Parameters.AddWithValue("actor", profile.AccountId);
        cmd.Parameters.AddWithValue("listing", id);
        try { await cmd.ExecuteNonQueryAsync(ct); }
        catch (PostgresException error) when (error.SqlState == PostgresErrorCodes.UndefinedTable) { return Results.StatusCode(503); }
        await tx.CommitAsync(ct);
        return Results.NoContent();
    }

    internal static async Task RecordAsync(NpgsqlConnection db, NpgsqlTransaction? tx,
        Guid listingId, Guid actorId, string eventType, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO app.reuse_engagement_event(listing_id,actor_user_id,event_type)
            VALUES(@listing,@actor,@type)
            ON CONFLICT(listing_id,actor_user_id,event_type,event_day) DO NOTHING
            """, db, tx);
        cmd.Parameters.AddWithValue("listing", listingId);
        cmd.Parameters.AddWithValue("actor", actorId);
        cmd.Parameters.AddWithValue("type", eventType);
        try { await cmd.ExecuteNonQueryAsync(ct); }
        catch (PostgresException error) when (error.SqlState == PostgresErrorCodes.UndefinedTable) { /* Migration pending: preserve checkout and cart availability. */ }
    }
}
