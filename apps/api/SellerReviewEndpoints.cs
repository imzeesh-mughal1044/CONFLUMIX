using System.Security.Claims;
using System.Net.Http.Headers;
using Npgsql;

namespace Conflumix.Api;

public static class SellerReviewEndpoints
{
    public static void MapSellerReviewEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/seller-verifications").RequireAuthorization().RequireRateLimiting("seller-review");
        group.MapGet("", ListPending);
        group.MapGet("/{requestId:guid}/documents/{kind}", GetEvidence);
        group.MapGet("/{requestId:guid}/history", GetHistory);
        group.MapPost("/{requestId:guid}/decision", Decide);
    }

    private static async Task<bool> IsReviewer(NpgsqlConnection connection, Guid accountId, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT EXISTS (SELECT 1 FROM app.user_role AS assignment
              JOIN ref.role AS role ON role.id = assignment.role_id
              WHERE assignment.user_id = @user_id AND role.key IN ('platform_admin', 'moderator'));
            """;
        command.Parameters.AddWithValue("user_id", accountId);
        return (bool)(await command.ExecuteScalarAsync(cancellationToken))!;
    }

    private static async Task<IResult> ListPending(ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var reviewer = await profiles.EnsureAsync(user, cancellationToken);
        if (reviewer is null) return Results.Unauthorized();
        if (reviewer.Status is "suspended" or "deleted") return Results.Forbid();
        if (database.DataSource is null) return Unavailable();
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        if (!await IsReviewer(connection, reviewer.AccountId, cancellationToken)) return Results.Forbid();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT request.id, request.subject_user_id, request.status, request.submitted_at,
                   seller.display_name, seller.seller_type
            FROM app.verification_request AS request
            JOIN app.seller_profile AS seller ON seller.user_id = request.subject_user_id
            WHERE request.verification_type = 'seller_identity'
              AND request.status IN ('pending', 'under_review', 'requires_changes')
              AND request.subject_user_id <> @reviewer_id
            ORDER BY request.submitted_at, request.id LIMIT 100;
            """;
        command.Parameters.AddWithValue("reviewer_id", reviewer.AccountId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var result = new List<object>();
        while (await reader.ReadAsync(cancellationToken))
            result.Add(new { id = reader.GetGuid(0), subjectUserId = reader.GetGuid(1),
                status = reader.GetString(2), submittedAt = reader.GetDateTime(3),
                sellerName = reader.GetString(4), sellerType = reader.GetString(5) });
        return Results.Ok(result);
    }

    private static async Task<IResult> GetEvidence(Guid requestId, string kind, HttpContext context, ClaimsPrincipal user,
        ProfileStore profiles, ConflumixDatabase database, IConfiguration config,
        IHttpClientFactory clients, CancellationToken cancellationToken)
    {
        if (kind is not ("cnic_front" or "cnic_back")) return Results.NotFound();
        var reviewer = await profiles.EnsureAsync(user, cancellationToken);
        if (reviewer is null) return Results.Unauthorized();
        if (reviewer.Status is "suspended" or "deleted") return Results.Forbid();
        if (database.DataSource is null) return Unavailable();
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        if (!await IsReviewer(connection, reviewer.AccountId, cancellationToken)) return Results.Forbid();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT asset.object_path, asset.mime_type
            FROM app.verification_request AS request
            JOIN app.verification_document AS document ON document.verification_request_id = request.id
            JOIN app.uploaded_asset AS asset ON asset.id = document.asset_id
            WHERE request.id = @request_id AND request.verification_type = 'seller_identity'
              AND request.subject_user_id <> @reviewer_id
              AND document.document_type = @kind
              AND asset.bucket = 'seller-verification'
              AND asset.purpose = 'verification_document'
              AND asset.visibility = 'private' AND asset.deleted_at IS NULL
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("request_id", requestId);
        command.Parameters.AddWithValue("reviewer_id", reviewer.AccountId);
        command.Parameters.AddWithValue("kind", kind);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return Results.NotFound();
        var path = reader.GetString(0);
        var mime = reader.GetString(1);
        if (mime is not ("image/jpeg" or "image/png" or "image/webp") ||
            !SellerDocumentVerifier.ValidObjectPath(path))
            return Results.NotFound();
        var key = config["Supabase:SecretKey"];
        var url = config["Supabase:Url"];
        if (string.IsNullOrWhiteSpace(key) || !Uri.TryCreate(url, UriKind.Absolute, out var project) ||
            project.Scheme != Uri.UriSchemeHttps) return Unavailable();
        using var request = new HttpRequestMessage(HttpMethod.Get,
            $"{url!.TrimEnd('/')}/storage/v1/object/seller-verification/{path}");
        request.Headers.Add("apikey", key);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        using var response = await clients.CreateClient().SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode) return Results.NotFound();
        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        if (bytes.Length is < 1 or > 5242880) return Results.NotFound();
        context.Response.Headers.CacheControl = "no-store, private";
        context.Response.Headers.XContentTypeOptions = "nosniff";
        return Results.File(bytes, mime, enableRangeProcessing: false);
    }

    private static async Task<IResult> GetHistory(Guid requestId, ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var reviewer = await profiles.EnsureAsync(user, cancellationToken);
        if (reviewer is null) return Results.Unauthorized();
        if (reviewer.Status is "suspended" or "deleted") return Results.Forbid();
        if (database.DataSource is null) return Unavailable();
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        if (!await IsReviewer(connection, reviewer.AccountId, cancellationToken)) return Results.Forbid();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT event.previous_status, event.new_status, event.reason, event.created_at,
                   event.reviewer_user_id
            FROM app.seller_verification_review_event AS event
            JOIN app.verification_request AS request ON request.id = event.request_id
            WHERE event.request_id = @request_id AND request.verification_type = 'seller_identity'
              AND request.subject_user_id <> @reviewer_id
            ORDER BY event.created_at, event.id;
            """;
        command.Parameters.AddWithValue("request_id", requestId);
        command.Parameters.AddWithValue("reviewer_id", reviewer.AccountId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var events = new List<object>();
        while (await reader.ReadAsync(cancellationToken))
            events.Add(new { previousStatus = reader.GetString(0), status = reader.GetString(1),
                reason = reader.GetString(2), at = reader.GetDateTime(3), reviewerId = reader.GetGuid(4) });
        return Results.Ok(events);
    }

    private static async Task<IResult> Decide(Guid requestId, ReviewDecision input, ClaimsPrincipal user,
        ProfileStore profiles, ConflumixDatabase database, CancellationToken cancellationToken)
    {
        if (input.Status is not ("approved" or "rejected" or "requires_changes") ||
            string.IsNullOrWhiteSpace(input.Reason) || input.Reason.Length > 2000)
            return Results.BadRequest(new { error = "Choose a valid decision and provide a reason of at most 2000 characters." });
        var reviewer = await profiles.EnsureAsync(user, cancellationToken);
        if (reviewer is null) return Results.Unauthorized();
        if (reviewer.Status is "suspended" or "deleted") return Results.Forbid();
        if (database.DataSource is null) return Unavailable();
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        if (!await IsReviewer(connection, reviewer.AccountId, cancellationToken)) return Results.Forbid();
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        Guid subjectId;
        string previous;
        string sellerType;
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                SELECT request.subject_user_id, request.status, seller.seller_type
                FROM app.verification_request AS request
                JOIN app.seller_profile AS seller ON seller.user_id = request.subject_user_id
                WHERE request.id = @request_id AND request.verification_type = 'seller_identity'
                FOR UPDATE OF request, seller;
                """;
            command.Parameters.AddWithValue("request_id", requestId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken)) return Results.NotFound();
            subjectId = reader.GetGuid(0); previous = reader.GetString(1); sellerType = reader.GetString(2);
        }
        if (subjectId == reviewer.AccountId) return Results.Forbid();
        if (previous is not ("pending" or "under_review" or "requires_changes"))
            return Results.Conflict(new { error = "This verification has already been decided." });
        if (previous == "requires_changes" && input.Status == "approved")
            return Results.Conflict(new { error = "Corrections must be resubmitted before approval." });
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                UPDATE app.verification_request
                SET status = @status, reviewed_by = @reviewer_id, reviewed_at = now(),
                    decision_reason = @reason, updated_at = now()
                WHERE id = @request_id;
                UPDATE app.seller_profile
                SET identity_status = @identity_status, updated_at = now()
                WHERE user_id = @subject_id;
                UPDATE app.seller_participation AS participation
                SET verification_status = @participation_status, updated_at = now()
                FROM app.seller_profile AS seller
                WHERE participation.seller_profile_id = seller.id AND seller.user_id = @subject_id
                  AND participation.status = 'active';
                INSERT INTO app.seller_verification_review_event
                    (request_id, reviewer_user_id, previous_status, new_status, reason)
                VALUES (@request_id, @reviewer_id, @previous_status, @status, @reason);
                """;
            command.Parameters.AddWithValue("request_id", requestId);
            command.Parameters.AddWithValue("reviewer_id", reviewer.AccountId);
            command.Parameters.AddWithValue("subject_id", subjectId);
            command.Parameters.AddWithValue("status", input.Status);
            command.Parameters.AddWithValue("identity_status", input.Status == "approved" ? "accepted" : input.Status);
            command.Parameters.AddWithValue("participation_status", input.Status == "approved"
                ? sellerType == "business" ? "local_business_verified" : "basic_verified_citizen"
                : input.Status == "rejected" ? "rejected" : "unverified");
            command.Parameters.AddWithValue("previous_status", previous);
            command.Parameters.AddWithValue("reason", input.Reason.Trim());
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
        return Results.Ok(new { status = input.Status, reviewedAt = DateTimeOffset.UtcNow });
    }

    private static IResult Unavailable() => Results.Problem(statusCode: 503, title: "Seller review unavailable");
}

public sealed record ReviewDecision(string Status, string Reason);
