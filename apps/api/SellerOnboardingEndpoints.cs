using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

public static class SellerOnboardingEndpoints
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static void MapSellerOnboardingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/seller/onboarding").RequireAuthorization().RequireRateLimiting("seller");
        group.MapGet("", GetDraft).RequireRateLimiting(AnalyticsRateLimiting.WorkspacePolicy);
        group.MapPost("/intent", SaveIntent);
        group.MapPatch("", SaveDraft);
        group.MapPost("/documents", AttachDocuments);
        group.MapPost("/submit", Submit);
        group.MapPost("/revise", ReopenForCorrection);
    }

    private static async Task<IResult> GetDraft(ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var profile = await profiles.EnsureAsync(user, cancellationToken);
        if (profile is null) return Results.Unauthorized();
        if (profile.Status is "suspended" or "deleted") return Results.Forbid();
        if (database.DataSource is null) return Unavailable();
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT draft.intent, draft.current_step, draft.data, draft.status, draft.version,
                   draft.created_at, draft.updated_at, draft.submitted_at,
                   front.object_path, back.object_path
            FROM app.seller_onboarding_draft AS draft
            LEFT JOIN app.uploaded_asset AS front ON front.id = draft.cnic_front_asset_id
                AND front.owner_user_id = draft.user_id AND front.bucket = 'seller-verification'
                AND front.purpose = 'verification_document' AND front.visibility = 'private'
                AND front.deleted_at IS NULL
            LEFT JOIN app.uploaded_asset AS back ON back.id = draft.cnic_back_asset_id
                AND back.owner_user_id = draft.user_id AND back.bucket = 'seller-verification'
                AND back.purpose = 'verification_document' AND back.visibility = 'private'
                AND back.deleted_at IS NULL
            WHERE draft.user_id = @user_id;
            """;
        command.Parameters.AddWithValue("user_id", profile.AccountId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return Results.NotFound();
        return Results.Ok(new SellerDraftResponse(reader.GetString(0), reader.GetInt16(1),
            JsonSerializer.Deserialize<SellerDraftData>(reader.GetString(2), JsonOptions) ?? new(),
            reader.GetString(3), reader.GetInt32(4), reader.GetDateTime(5), reader.GetDateTime(6),
            reader.IsDBNull(7) ? null : reader.GetDateTime(7),
            reader.IsDBNull(8) ? null : reader.GetString(8),
            reader.IsDBNull(9) ? null : reader.GetString(9)));
    }

    private static async Task<IResult> SaveIntent(ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, SellerIntentInput input, CancellationToken cancellationToken)
    {
        if (input.Intent is not ("trove" or "reuse" or "both"))
            return Results.BadRequest(new { error = "Choose TROVE, RELAY, or both." });
        var profile = await profiles.EnsureAsync(user, cancellationToken);
        if (profile is null) return Results.Unauthorized();
        if (profile.Status is "suspended" or "deleted") return Results.Forbid();
        if (profile.SellerAccess.HasSellerProfile)
            return Results.Conflict(new { error = "A seller profile already exists. Resume its current workflow." });
        if (database.DataSource is null) return Unavailable();
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO app.seller_onboarding_draft (user_id, intent)
            VALUES (@user_id, @intent)
            ON CONFLICT (user_id) DO UPDATE
              SET intent = EXCLUDED.intent, version = app.seller_onboarding_draft.version + 1,
                  updated_at = now()
              WHERE app.seller_onboarding_draft.status = 'draft'
            RETURNING version;
            """;
        command.Parameters.AddWithValue("user_id", profile.AccountId);
        command.Parameters.AddWithValue("intent", input.Intent);
        return await command.ExecuteScalarAsync(cancellationToken) is int version
            ? Results.Ok(new { intent = input.Intent, version })
            : Results.Conflict(new { error = "A submitted onboarding record cannot be restarted." });
    }

    private static async Task<IResult> SaveDraft(ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, SellerDraftInput input, CancellationToken cancellationToken)
    {
        if (input.CurrentStep is < 0 or > 3 || input.Version < 1 || !ValidData(input.Data))
            return Results.BadRequest(new { error = "Seller draft contains invalid or unsupported fields." });
        var profile = await profiles.EnsureAsync(user, cancellationToken);
        if (profile is null) return Results.Unauthorized();
        if (profile.Status is "suspended" or "deleted") return Results.Forbid();
        if (database.DataSource is null) return Unavailable();
        var json = JsonSerializer.Serialize(input.Data, JsonOptions);
        if (json.Length > 32768) return Results.BadRequest(new { error = "Seller draft is too large." });
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        if(await GeographicSelection.Validate(connection,null,input.Data.LocationId,cancellationToken) is {} geoError)return Results.BadRequest(new{error=geoError});
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE app.seller_onboarding_draft
            SET data = @data, current_step = @current_step, version = version + 1,
                updated_at = now()
            WHERE user_id = @user_id AND status = 'draft' AND version = @version
            RETURNING version;
            """;
        command.Parameters.AddWithValue("user_id", profile.AccountId);
        command.Parameters.AddWithValue("current_step", (short)input.CurrentStep);
        command.Parameters.AddWithValue("version", input.Version);
        command.Parameters.Add("data", NpgsqlDbType.Jsonb).Value = json;
        return await command.ExecuteScalarAsync(cancellationToken) is int version
            ? Results.Ok(new { version })
            : Results.Conflict(new { error = "The draft changed in another tab or is no longer editable. Refresh and try again." });
    }

    private static bool ValidData(SellerDraftData? data)
    {
        if (data is null) return false;
        static bool Within(string? value, int limit) => value is null || value.Length <= limit;
        return (data.SellerType is null or "individual" or "business") &&
               (data.BusinessType is null or "" or "retailer" or "wholesaler" or "manufacturer" or "distributor" or "other") &&
               (data.RepresentativePosition is null or "" or "owner" or "manager" or "authorized-representative") &&
               (data.PaymentMethod is null or "" or "cash-on-delivery" or "bank-transfer" or "cash-on-pickup") &&
               (data.DeliveryOptions is null || data.DeliveryOptions.Length <= 3 &&
                data.DeliveryOptions.All(value => value is "pickup" or "local-delivery" or "shipping")) &&
               Within(data.SellerName, 120) && Within(data.Email, 254) && Within(data.Phone, 32) &&
               Within(data.StoreName, 120) && Within(data.Description, 600) &&
               Within(data.PublicContact, 80) && Within(data.StoreAddress, 300) &&
               Within(data.City, 100) && Within(data.Locality, 100) &&
               Within(data.BusinessName, 120) && Within(data.BusinessEmail, 254) &&
               Within(data.BusinessPhone, 32) && Within(data.BusinessAddress, 300) &&
               Within(data.BusinessRegistration, 120) && Within(data.ReturnPolicy, 2000);
    }

    private static async Task<IResult> AttachDocuments(HttpContext context, ClaimsPrincipal user,
        ProfileStore profiles, ConflumixDatabase database, SellerDocumentVerifier verifier,
        SellerDocumentsInput input, CancellationToken cancellationToken)
    {
        var profile = await profiles.EnsureAsync(user, cancellationToken);
        if (profile is null) return Results.Unauthorized();
        if (profile.Status is "suspended" or "deleted") return Results.Forbid();
        if (database.DataSource is null || !verifier.IsConfigured) return Unavailable();
        if (input.Version < 1 ||
            (input.FrontPath is not null && !SellerDocumentVerifier.ValidObjectPath(input.FrontPath)) ||
            (input.BackPath is not null && !SellerDocumentVerifier.ValidObjectPath(input.BackPath)) ||
            (input.FrontPath is not null && input.FrontPath == input.BackPath))
            return Results.BadRequest(new { error = "Select distinct, valid private identity images." });

        var authorization = context.Request.Headers.Authorization.ToString();
        if (!authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return Results.Unauthorized();
        var accessToken = authorization[7..].Trim();
        if (accessToken.Length == 0) return Results.Unauthorized();

        VerifiedSellerDocument? front;
        VerifiedSellerDocument? back;
        try
        {
            front = input.FrontPath is null ? null : await verifier.VerifyAsync(profile.AuthUserId, input.FrontPath, accessToken, cancellationToken);
            back = input.BackPath is null ? null : await verifier.VerifyAsync(profile.AuthUserId, input.BackPath, accessToken, cancellationToken);
        }
        catch (HttpRequestException)
        {
            return Results.Problem(statusCode: 503, title: "Document storage unavailable",
                detail: "The private document service could not be reached. Try again.");
        }
        if ((input.FrontPath is not null && front is null) || (input.BackPath is not null && back is null))
            return Results.BadRequest(new { error = "A private image could not be verified. Try again." });

        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using (var lockDraft = connection.CreateCommand())
        {
            lockDraft.Transaction = transaction;
            lockDraft.CommandText = """
                SELECT 1 FROM app.seller_onboarding_draft
                WHERE user_id = @user_id AND status = 'draft' AND version = @version FOR UPDATE;
                """;
            lockDraft.Parameters.AddWithValue("user_id", profile.AccountId);
            lockDraft.Parameters.AddWithValue("version", input.Version);
            if (await lockDraft.ExecuteScalarAsync(cancellationToken) is null)
                return Results.Conflict(new { error = "The draft changed or is no longer editable. Refresh and try again." });
        }
        var frontId = front is null ? (Guid?)null : await SaveVerifiedAsset(connection, transaction, profile.AccountId, front, cancellationToken);
        var backId = back is null ? (Guid?)null : await SaveVerifiedAsset(connection, transaction, profile.AccountId, back, cancellationToken);
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE app.seller_onboarding_draft
            SET cnic_front_asset_id = @front_id, cnic_back_asset_id = @back_id,
                version = version + 1, updated_at = now()
            WHERE user_id = @user_id AND status = 'draft'
            RETURNING version;
            """;
        command.Parameters.Add("front_id", NpgsqlDbType.Uuid).Value = (object?)frontId ?? DBNull.Value;
        command.Parameters.Add("back_id", NpgsqlDbType.Uuid).Value = (object?)backId ?? DBNull.Value;
        command.Parameters.AddWithValue("user_id", profile.AccountId);
        var version = (int)(await command.ExecuteScalarAsync(cancellationToken))!;
        await transaction.CommitAsync(cancellationToken);
        return Results.Ok(new { version, documentsReceived = frontId is not null && backId is not null });
    }

    private static async Task<Guid> SaveVerifiedAsset(NpgsqlConnection connection, NpgsqlTransaction transaction,
        Guid accountId, VerifiedSellerDocument document, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO app.uploaded_asset
                (owner_user_id, purpose, bucket, object_path, mime_type, byte_size, visibility)
            VALUES (@user_id, 'verification_document', 'seller-verification',
                    @object_path, @mime_type, @byte_size, 'private')
            ON CONFLICT (bucket, object_path) DO UPDATE
              SET updated_at = now()
              WHERE app.uploaded_asset.owner_user_id = @user_id
                AND app.uploaded_asset.purpose = 'verification_document'
                AND app.uploaded_asset.visibility = 'private'
                AND app.uploaded_asset.deleted_at IS NULL
            RETURNING id;
            """;
        command.Parameters.AddWithValue("user_id", accountId);
        command.Parameters.AddWithValue("object_path", document.ObjectPath);
        command.Parameters.AddWithValue("mime_type", document.MimeType);
        command.Parameters.AddWithValue("byte_size", document.ByteSize);
        return await command.ExecuteScalarAsync(cancellationToken) is Guid id
            ? id : throw new InvalidOperationException("A verification document belongs to another record.");
    }

    private static async Task<IResult> Submit(ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, SellerSubmitInput input, CancellationToken cancellationToken)
    {
        var profile = await profiles.EnsureAsync(user, cancellationToken);
        if (profile is null) return Results.Unauthorized();
        if (profile.Status is "suspended" or "deleted") return Results.Forbid();
        if (database.DataSource is null) return Unavailable();
        if (input.Version < 1 || !Regex.IsMatch(input.CnicNumber ?? "", @"\A\d{5}-\d{7}-\d\z"))
            return Results.BadRequest(new { error = "Enter a valid CNIC number before submitting." });

        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        string intent;
        SellerDraftData data;
        Guid frontId;
        Guid backId;
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                SELECT intent, data, cnic_front_asset_id, cnic_back_asset_id, status, version
                FROM app.seller_onboarding_draft WHERE user_id = @user_id FOR UPDATE;
                """;
            command.Parameters.AddWithValue("user_id", profile.AccountId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
                return Results.Conflict(new { error = "Start a seller draft before submitting." });
            if (reader.GetString(4) == "submitted")
                return Results.Conflict(new { error = "This seller onboarding has already been submitted." });
            if (reader.GetInt32(5) != input.Version)
                return Results.Conflict(new { error = "This draft changed. Refresh it before submitting." });
            if (reader.IsDBNull(2) || reader.IsDBNull(3))
                return Results.BadRequest(new { error = "Upload and verify both private CNIC images first." });
            intent = reader.GetString(0);
            data = JsonSerializer.Deserialize<SellerDraftData>(reader.GetString(1), JsonOptions) ?? new();
            frontId = reader.GetGuid(2);
            backId = reader.GetGuid(3);
        }
        if(await GeographicSelection.Validate(connection,transaction,data.LocationId,cancellationToken) is {} geoError)return Results.BadRequest(new{error=geoError});
        if (!ValidCompletedData(data))
            return Results.BadRequest(new { error = "Complete the required seller, shop, and agreement fields." });

        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                SELECT count(*) FROM app.uploaded_asset
                WHERE id IN (@front_id, @back_id) AND owner_user_id = @user_id
                  AND purpose = 'verification_document' AND bucket = 'seller-verification'
                  AND visibility = 'private' AND deleted_at IS NULL;
                """;
            command.Parameters.AddWithValue("front_id", frontId);
            command.Parameters.AddWithValue("back_id", backId);
            command.Parameters.AddWithValue("user_id", profile.AccountId);
            if ((long)(await command.ExecuteScalarAsync(cancellationToken))! != 2)
                return Results.BadRequest(new { error = "The private identity documents are no longer valid." });
        }

        if (profile.SellerAccess.HasSellerProfile)
        {
            if (profile.SellerAccess.IdentityStatus != "requires_changes")
                return Results.Conflict(new { error = "A seller profile already exists for this account." });
            return await SubmitCorrection(connection, transaction, profile.AccountId, intent, data,
                frontId, backId, input.Version, cancellationToken);
        }

        Guid sellerId;
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO app.seller_profile
                    (user_id, seller_type, legal_name, display_name, business_type,
                     registration_reference, identity_status, contact_email, contact_phone)
                VALUES (@user_id, @seller_type, @legal_name, @display_name, @business_type,
                        @registration, 'profile_complete', @email, @phone)
                ON CONFLICT (user_id) DO NOTHING RETURNING id;
                """;
            command.Parameters.AddWithValue("user_id", profile.AccountId);
            command.Parameters.AddWithValue("seller_type", data.SellerType!);
            command.Parameters.AddWithValue("legal_name", data.SellerType == "business" ? data.BusinessName!.Trim() : data.SellerName!.Trim());
            command.Parameters.AddWithValue("display_name", data.SellerType == "business" ? data.BusinessName!.Trim() : data.SellerName!.Trim());
            command.Parameters.AddWithValue("business_type", data.SellerType == "business" ? data.BusinessType! : DBNull.Value);
            command.Parameters.AddWithValue("registration", (object?)data.BusinessRegistration?.Trim() ?? DBNull.Value);
            command.Parameters.AddWithValue("email", data.Email!.Trim());
            command.Parameters.AddWithValue("phone", data.Phone!.Trim());
            if (await command.ExecuteScalarAsync(cancellationToken) is not Guid id)
                return Results.Conflict(new { error = "A seller profile already exists for this account." });
            sellerId = id;
        }

        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO app.seller_participation
                    (seller_profile_id, mode, status, verification_status, started_at)
                VALUES (@seller_id, @mode, 'active', 'unverified', now());
                """;
            command.Parameters.AddWithValue("seller_id", sellerId);
            command.Parameters.AddWithValue("mode", intent == "reuse" ? "reuse" : "trove");
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        if (intent == "both")
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO app.seller_participation
                    (seller_profile_id, mode, status, verification_status, reuse_interest_at)
                VALUES (@seller_id, 'reuse', 'interested', 'unverified', now());
                """;
            command.Parameters.AddWithValue("seller_id", sellerId);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        Guid storeId;
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO app.store
                    (seller_profile_id, mode, name, slug, description, public_contact,
                     store_address, delivery_options, payment_method, return_policy, status,location_id)
                VALUES (@seller_id, @mode, @name, @slug, @description, @public_contact,
                        @store_address, @delivery_options, @payment_method, @return_policy, 'active',@geography)
                RETURNING id;
                """;
            command.Parameters.AddWithValue("seller_id", sellerId);
            command.Parameters.AddWithValue("mode", intent == "reuse" ? "reuse" : "trove");
            command.Parameters.AddWithValue("name", data.StoreName!.Trim());
            command.Parameters.AddWithValue("slug", $"{(intent == "reuse" ? "reuse" : "trove")}-{sellerId:N}");
            command.Parameters.AddWithValue("description", (object?)data.Description?.Trim() ?? DBNull.Value);
            command.Parameters.AddWithValue("public_contact", data.PublicContact!.Trim());
            GeographicSelection.Bind(command,data.LocationId,data.ClearLocation);
            command.Parameters.AddWithValue("store_address", data.StoreAddress!.Trim());
            command.Parameters.AddWithValue("delivery_options", data.DeliveryOptions!);
            command.Parameters.AddWithValue("payment_method", data.PaymentMethod!);
            command.Parameters.AddWithValue("return_policy", data.ReturnPolicy!.Trim());
            storeId = (Guid)(await command.ExecuteScalarAsync(cancellationToken))!;
        }

        Guid requestId;
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO app.verification_request
                    (subject_user_id, verification_type, status)
                VALUES (@user_id, 'seller_identity', 'pending') RETURNING id;
                """;
            command.Parameters.AddWithValue("user_id", profile.AccountId);
            requestId = (Guid)(await command.ExecuteScalarAsync(cancellationToken))!;
        }
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO app.verification_document (verification_request_id, asset_id, document_type)
                VALUES (@request_id, @front_id, 'cnic_front'), (@request_id, @back_id, 'cnic_back');
                UPDATE app.seller_onboarding_draft
                SET status = 'submitted', submitted_at = now(), version = version + 1, updated_at = now()
                WHERE user_id = @user_id AND status = 'draft' AND version = @version;
                """;
            command.Parameters.AddWithValue("request_id", requestId);
            command.Parameters.AddWithValue("front_id", frontId);
            command.Parameters.AddWithValue("back_id", backId);
            command.Parameters.AddWithValue("user_id", profile.AccountId);
            command.Parameters.AddWithValue("version", input.Version);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
        return Results.Ok(new {
            sellerId, storeId, activationStatus = "active",
            identityVerificationStatus = "unverified", hasSellerWorkspace = true
        });
    }

    private static async Task<IResult> ReopenForCorrection(ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var profile = await profiles.EnsureAsync(user, cancellationToken);
        if (profile is null) return Results.Unauthorized();
        if (profile.Status is "suspended" or "deleted") return Results.Forbid();
        if (profile.SellerAccess.IdentityStatus != "requires_changes")
            return Results.Conflict(new { error = "No correction request is open for this seller." });
        if (database.DataSource is null) return Unavailable();
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE app.seller_onboarding_draft AS draft
            SET status = 'draft', submitted_at = NULL, version = version + 1, updated_at = now()
            WHERE draft.user_id = @user_id AND draft.status = 'submitted'
              AND EXISTS (SELECT 1 FROM app.verification_request AS request
                WHERE request.subject_user_id = @user_id
                  AND request.verification_type = 'seller_identity'
                  AND request.status = 'requires_changes')
            RETURNING version;
            """;
        command.Parameters.AddWithValue("user_id", profile.AccountId);
        return await command.ExecuteScalarAsync(cancellationToken) is int version
            ? Results.Ok(new { version })
            : Results.Conflict(new { error = "This correction draft is already open or unavailable." });
    }

    private static async Task<IResult> SubmitCorrection(NpgsqlConnection connection, NpgsqlTransaction transaction,
        Guid accountId, string intent, SellerDraftData data, Guid frontId, Guid backId, int version,
        CancellationToken cancellationToken)
    {
        Guid sellerId;
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                UPDATE app.seller_profile
                SET seller_type = @type, legal_name = @legal_name, display_name = @display_name,
                    business_type = @business_type, registration_reference = @registration,
                    contact_email = @email, contact_phone = @phone,
                    identity_status = 'profile_complete', updated_at = now()
                WHERE user_id = @user_id AND identity_status = 'requires_changes'
                RETURNING id;
                """;
            command.Parameters.AddWithValue("user_id", accountId);
            command.Parameters.AddWithValue("type", data.SellerType!);
            command.Parameters.AddWithValue("legal_name", data.SellerType == "business" ? data.BusinessName!.Trim() : data.SellerName!.Trim());
            command.Parameters.AddWithValue("display_name", data.SellerType == "business" ? data.BusinessName!.Trim() : data.SellerName!.Trim());
            command.Parameters.AddWithValue("business_type", data.SellerType == "business" ? data.BusinessType! : DBNull.Value);
            command.Parameters.AddWithValue("registration", (object?)data.BusinessRegistration?.Trim() ?? DBNull.Value);
            command.Parameters.AddWithValue("email", data.Email!.Trim());
            command.Parameters.AddWithValue("phone", data.Phone!.Trim());
            if (await command.ExecuteScalarAsync(cancellationToken) is not Guid id)
                return Results.Conflict(new { error = "The seller correction state changed. Refresh and try again." });
            sellerId = id;
        }
        Guid storeId;
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                UPDATE app.store
                SET name = @name, description = @description, public_contact = @public_contact,
                    store_address = @address, delivery_options = @delivery,
                    payment_method = @payment, return_policy = @returns, location_id=CASE WHEN @changeGeography THEN @geography ELSE location_id END,updated_at = now()
                WHERE seller_profile_id = @seller_id AND mode = @mode
                RETURNING id;
                """;
            command.Parameters.AddWithValue("seller_id", sellerId);
            command.Parameters.AddWithValue("mode", intent == "reuse" ? "reuse" : "trove");
            command.Parameters.AddWithValue("name", data.StoreName!.Trim());
            command.Parameters.AddWithValue("description", (object?)data.Description?.Trim() ?? DBNull.Value);
            command.Parameters.AddWithValue("public_contact", data.PublicContact!.Trim());
            GeographicSelection.Bind(command,data.LocationId,data.ClearLocation);
            command.Parameters.AddWithValue("address", data.StoreAddress!.Trim());
            command.Parameters.AddWithValue("delivery", data.DeliveryOptions!);
            command.Parameters.AddWithValue("payment", data.PaymentMethod!);
            command.Parameters.AddWithValue("returns", data.ReturnPolicy!.Trim());
            if (await command.ExecuteScalarAsync(cancellationToken) is not Guid id)
                return Results.Conflict(new { error = "The seller shop could not be found." });
            storeId = id;
        }
        Guid requestId;
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                UPDATE app.verification_request
                SET status = 'pending', reviewed_by = NULL, reviewed_at = NULL,
                    decision_reason = NULL, submitted_at = now(), updated_at = now()
                WHERE id = (SELECT id FROM app.verification_request
                    WHERE subject_user_id = @user_id AND verification_type = 'seller_identity'
                      AND status = 'requires_changes'
                    ORDER BY submitted_at DESC LIMIT 1 FOR UPDATE)
                RETURNING id;
                """;
            command.Parameters.AddWithValue("user_id", accountId);
            if (await command.ExecuteScalarAsync(cancellationToken) is not Guid id)
                return Results.Conflict(new { error = "The correction request is no longer open." });
            requestId = id;
        }
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                DELETE FROM app.verification_document WHERE verification_request_id = @request_id;
                INSERT INTO app.verification_document (verification_request_id, asset_id, document_type)
                VALUES (@request_id, @front_id, 'cnic_front'), (@request_id, @back_id, 'cnic_back');
                UPDATE app.seller_onboarding_draft
                SET status = 'submitted', submitted_at = now(), version = version + 1, updated_at = now()
                WHERE user_id = @user_id AND status = 'draft' AND version = @version;
                """;
            command.Parameters.AddWithValue("request_id", requestId);
            command.Parameters.AddWithValue("front_id", frontId);
            command.Parameters.AddWithValue("back_id", backId);
            command.Parameters.AddWithValue("user_id", accountId);
            command.Parameters.AddWithValue("version", version);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
        return Results.Ok(new {
            sellerId, storeId, activationStatus = "active",
            identityVerificationStatus = "unverified", hasSellerWorkspace = true
        });
    }

    private static bool ValidCompletedData(SellerDraftData data)
    {
        static bool Present(string? value) => !string.IsNullOrWhiteSpace(value);
        static bool Email(string? value) => Present(value) && Regex.IsMatch(value!, @"\A[^\s@]+@[^\s@]+\.[^\s@]+\z");
        static bool Phone(string? value) => Present(value) &&
            Regex.IsMatch(value!.Replace(" ", "").Replace("-", ""), @"\A(?:\+92|0)?3\d{9}\z");
        if (!ValidData(data) || data.SellerType is not ("individual" or "business") ||
            !Present(data.SellerName) || !Email(data.Email) || !Phone(data.Phone) ||
            !Present(data.StoreName) || !Present(data.StoreAddress) || (data.LocationId is null&&!Present(data.City)) ||
            (data.LocationId is null&&!Present(data.Locality)) || !Present(data.PublicContact) ||
            data.DeliveryOptions is not { Length: > 0 } || !Present(data.ReturnPolicy) ||
            !Present(data.PaymentMethod) || !data.TermsAccepted || !data.DeclarationAccepted)
            return false;
        return data.SellerType != "business" ||
               (Present(data.BusinessName) && Present(data.BusinessType) &&
                Present(data.RepresentativePosition) && Email(data.BusinessEmail) &&
                Phone(data.BusinessPhone) && Present(data.BusinessAddress));
    }

    private static IResult Unavailable() => Results.Problem(statusCode: 503,
        title: "Seller service unavailable", detail: "The database is not configured.");
}

public sealed record SellerIntentInput(string Intent);
public sealed record SellerDraftInput(int CurrentStep, int Version, SellerDraftData Data);
public sealed record SellerDocumentsInput(string? FrontPath, string? BackPath, int Version);
public sealed record SellerSubmitInput(int Version, string CnicNumber);
public sealed record SellerDraftResponse(string Intent, int CurrentStep, SellerDraftData Data,
    string Status, int Version, DateTime CreatedAt, DateTime UpdatedAt, DateTime? SubmittedAt,
    string? FrontPath, string? BackPath)
{
    public bool DocumentsReceived => FrontPath is not null && BackPath is not null;
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SellerDraftData
{
    public Guid? LocationId {get;init;}
    public bool ClearLocation {get;init;}
    public string? SellerType { get; init; }
    public string? SellerName { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string? StoreName { get; init; }
    public string? Description { get; init; }
    public string? PublicContact { get; init; }
    public string? StoreAddress { get; init; }
    public string? City { get; init; }
    public string? Locality { get; init; }
    public string? BusinessName { get; init; }
    public string? BusinessType { get; init; }
    public string? RepresentativePosition { get; init; }
    public string? BusinessEmail { get; init; }
    public string? BusinessPhone { get; init; }
    public string? BusinessAddress { get; init; }
    public string? BusinessRegistration { get; init; }
    public string[]? DeliveryOptions { get; init; }
    public string? ReturnPolicy { get; init; }
    public string? PaymentMethod { get; init; }
    public bool TermsAccepted { get; init; }
    public bool DeclarationAccepted { get; init; }
}
