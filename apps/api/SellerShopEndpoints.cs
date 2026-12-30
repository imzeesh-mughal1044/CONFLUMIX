using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Npgsql;

namespace Conflumix.Api;

public static class SellerShopEndpoints
{
    private static async Task<IResult> AttachTroveStoreMedia(HttpContext context, ClaimsPrincipal user,
        ProfileStore profiles, ConflumixDatabase database, SellerDocumentVerifier verifier,
        StoreMediaInput input, CancellationToken cancellationToken)
        => await AttachStoreMedia(context, user, profiles, database, verifier, input, "trove", cancellationToken);

    private static async Task<IResult> AttachReuseStoreMedia(HttpContext context, ClaimsPrincipal user,
        ProfileStore profiles, ConflumixDatabase database, SellerDocumentVerifier verifier,
        StoreMediaInput input, CancellationToken cancellationToken)
        => await AttachStoreMedia(context, user, profiles, database, verifier, input, "reuse", cancellationToken);

    private static async Task<IResult> AttachStoreMedia(HttpContext context, ClaimsPrincipal user,
        ProfileStore profiles, ConflumixDatabase database, SellerDocumentVerifier verifier,
        StoreMediaInput input, string mode, CancellationToken cancellationToken)
    {
        if (input.Kind is not ("logo" or "banner") || string.IsNullOrWhiteSpace(input.ObjectPath))
            return Results.BadRequest(new { error = "Choose a store logo or banner image." });
        var profile = await profiles.EnsureAsync(user, cancellationToken);
        if (profile is null) return Results.Unauthorized();
        if (!profile.SellerAccess.HasSellerWorkspace) return Results.Forbid();
        if (database.DataSource is null || !verifier.IsConfigured) return Unavailable();
        var header = context.Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return Results.Unauthorized();
        VerifiedSellerDocument? media;
        try {
            media = await verifier.VerifyPublicMediaAsync(profile.AuthUserId, input.ObjectPath,
                header[7..].Trim(), cancellationToken);
        } catch (HttpRequestException) {
            return Results.Problem(statusCode: 503, title: "Shop media unavailable");
        }
        if (media is null) return Results.BadRequest(new { error = "The uploaded image could not be verified." });
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var storeId = await LockOwnStore(connection, transaction, profile.AccountId, cancellationToken, mode);
        if (storeId is null) return Results.NotFound();
        Guid assetId;
        await using (var command = connection.CreateCommand()) {
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO app.uploaded_asset
                    (owner_user_id, purpose, bucket, object_path, mime_type, byte_size, visibility)
                VALUES (@user_id, @purpose, 'seller-shop-media', @path, @mime, @size, 'public')
                ON CONFLICT (bucket, object_path) DO UPDATE SET updated_at = now()
                WHERE app.uploaded_asset.owner_user_id = @user_id
                  AND app.uploaded_asset.purpose = @purpose
                  AND app.uploaded_asset.deleted_at IS NULL
                RETURNING id;
                """;
            command.Parameters.AddWithValue("user_id", profile.AccountId);
            command.Parameters.AddWithValue("purpose", input.Kind == "logo" ? "store_logo" : "store_banner");
            command.Parameters.AddWithValue("path", media.ObjectPath);
            command.Parameters.AddWithValue("mime", media.MimeType);
            command.Parameters.AddWithValue("size", media.ByteSize);
            if (await command.ExecuteScalarAsync(cancellationToken) is not Guid id)
                return Results.Conflict(new { error = "This image is already associated with another record." });
            assetId = id;
        }
        string? previousPath;
        await using (var command = connection.CreateCommand()) {
            command.Transaction = transaction;
            var column = input.Kind == "logo" ? "logo_asset_id" : "banner_asset_id";
            command.CommandText = $"""
                SELECT previous.object_path FROM app.store AS store
                LEFT JOIN app.uploaded_asset AS previous ON previous.id = store.{column}
                WHERE store.id = @store_id;
                """;
            command.Parameters.AddWithValue("store_id", storeId.Value);
            previousPath = await command.ExecuteScalarAsync(cancellationToken) as string;
        }
        await using (var command = connection.CreateCommand()) {
            command.Transaction = transaction;
            var column = input.Kind == "logo" ? "logo_asset_id" : "banner_asset_id";
            command.CommandText = $"UPDATE app.store SET {column} = @asset_id, updated_at = now() WHERE id = @store_id;";
            command.Parameters.AddWithValue("asset_id", assetId);
            command.Parameters.AddWithValue("store_id", storeId.Value);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
        return Results.Ok(new { objectPath = media.ObjectPath,
            previousPath = previousPath == media.ObjectPath ? null : previousPath });
    }

    private static async Task<IResult> GetPublicSections(Guid storeId, ConflumixDatabase database,
        CancellationToken cancellationToken)
    {
        if (database.DataSource is null) return Unavailable();
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT section.id, section.name, section.sort_order
            FROM app.shop_section AS section
            JOIN app.store AS store ON store.id = section.store_id
            JOIN app.seller_profile AS seller ON seller.id = store.seller_profile_id
            JOIN app.seller_participation AS participation
              ON participation.seller_profile_id = seller.id AND participation.mode = store.mode
             AND participation.status = 'active'
            WHERE store.id = @store_id AND store.mode = 'trove' AND store.status = 'active'
              AND seller.identity_status IN ('profile_complete', 'pending_review', 'accepted')
            ORDER BY section.sort_order, section.id;
            """;
        command.Parameters.AddWithValue("store_id", storeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var sections = new List<object>();
        while (await reader.ReadAsync(cancellationToken))
            sections.Add(new { id = reader.GetGuid(0), name = reader.GetString(1), order = reader.GetInt16(2) });
        return Results.Ok(sections);
    }

    public static void MapSellerShopEndpoints(this IEndpointRouteBuilder app)
    {
        var seller = app.MapGroup("/api/seller/trove").RequireAuthorization().RequireRateLimiting("seller");
        seller.MapGet("/store", GetOwnStore).RequireRateLimiting(AnalyticsRateLimiting.WorkspacePolicy);
        seller.MapPatch("/store", UpdateOwnStore);
        seller.MapPost("/store/media", AttachTroveStoreMedia);
        seller.MapGet("/sections", GetSections);
        seller.MapPost("/sections", CreateSection);
        seller.MapPatch("/sections/{sectionId:guid}", RenameSection);
        seller.MapPut("/sections/order", ReorderSections);
        seller.MapDelete("/sections/{sectionId:guid}", DeleteSection);
        var reuse = app.MapGroup("/api/seller/reuse").RequireAuthorization().RequireRateLimiting("seller");
        reuse.MapGet("/store", GetOwnReuseStore).RequireRateLimiting(AnalyticsRateLimiting.WorkspacePolicy);
        reuse.MapPatch("/store", UpdateOwnReuseStore);
        reuse.MapPost("/store/media", AttachReuseStoreMedia);
        var marketplaces = app.MapGroup("/api/seller/marketplaces")
            .RequireAuthorization().RequireRateLimiting("seller");
        marketplaces.MapGet("", GetSellerMarketplaces).RequireRateLimiting(AnalyticsRateLimiting.WorkspacePolicy);
        marketplaces.MapPost("/{mode}/activate", ActivateAdditionalMarketplace);
        app.MapGet("/api/stores/{storeId:guid}", GetPublicStore);
        app.MapGet("/api/stores/{storeId:guid}/sections", GetPublicSections);
    }

    private static async Task<IResult> GetOwnStore(ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
        => await GetStoreForMode(user, profiles, database, "trove", cancellationToken);

    private static async Task<IResult> GetSellerMarketplaces(ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var profile = await profiles.EnsureAsync(user, cancellationToken);
        if (profile is null) return Results.Unauthorized();
        if (database.DataSource is null) return Unavailable();
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT participation.mode FROM app.seller_profile seller
            JOIN app.seller_participation participation ON participation.seller_profile_id = seller.id
            JOIN app.store store ON store.seller_profile_id = seller.id AND store.mode = participation.mode
            WHERE seller.user_id = @user_id AND participation.status = 'active'
              AND store.status IN ('draft','active')
            ORDER BY participation.mode;
            """;
        command.Parameters.AddWithValue("user_id", profile.AccountId);
        var modes = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) modes.Add(reader.GetString(0));
        return Results.Ok(modes);
    }

    private static async Task<IResult> ActivateAdditionalMarketplace(string mode, StoreUpdate input,
        ClaimsPrincipal user, ProfileStore profiles, ConflumixDatabase database, CancellationToken cancellationToken)
    {
        if (mode is not ("trove" or "reuse") || !ValidStoreUpdate(input) ||
            string.IsNullOrWhiteSpace(input.StoreAddress) || string.IsNullOrWhiteSpace(input.PublicContact) ||
            string.IsNullOrWhiteSpace(input.ReturnPolicy) || input.DeliveryOptions is not { Length: > 0 } ||
            input.PaymentMethod is null)
            return Results.BadRequest(new { error = "Complete the marketplace store information before activation." });
        var profile = await profiles.EnsureAsync(user, cancellationToken);
        if (profile is null) return Results.Unauthorized();
        if (profile.Status is "suspended" or "deleted" || !profile.SellerAccess.HasSellerWorkspace)
            return Results.Forbid();
        if (database.DataSource is null) return Unavailable();
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        Guid sellerId;
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                SELECT seller.id FROM app.seller_profile seller
                WHERE seller.user_id = @user_id
                  AND seller.identity_status IN ('profile_complete','pending_review','accepted')
                FOR UPDATE;
                """;
            command.Parameters.AddWithValue("user_id", profile.AccountId);
            if (await command.ExecuteScalarAsync(cancellationToken) is not Guid id) return Results.Forbid();
            sellerId = id;
        }
        await using (var check = connection.CreateCommand())
        {
            check.Transaction = transaction;
            check.CommandText = """
                SELECT EXISTS (SELECT 1 FROM app.seller_participation participation
                    JOIN app.store store ON store.seller_profile_id = participation.seller_profile_id
                      AND store.mode = participation.mode AND store.status IN ('draft','active')
                    WHERE participation.seller_profile_id = @seller_id
                      AND participation.mode <> @mode AND participation.status = 'active'),
                       EXISTS (SELECT 1 FROM app.seller_participation
                    WHERE seller_profile_id = @seller_id AND mode = @mode
                      AND status IN ('suspended','withdrawn'));
                """;
            check.Parameters.AddWithValue("seller_id", sellerId);
            check.Parameters.AddWithValue("mode", mode);
            await using var reader = await check.ExecuteReaderAsync(cancellationToken);
            await reader.ReadAsync(cancellationToken);
            if (!reader.GetBoolean(0) || reader.GetBoolean(1)) return Results.Forbid();
        }
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO app.seller_participation
                    (seller_profile_id, mode, status, verification_status, started_at, completed_at)
                VALUES (@seller_id, @mode, 'active', 'unverified', now(), now())
                ON CONFLICT (seller_profile_id, mode) DO UPDATE
                SET status = 'active', completed_at = coalesce(app.seller_participation.completed_at, now()),
                    started_at = coalesce(app.seller_participation.started_at, now())
                WHERE app.seller_participation.status IN ('interested','onboarding');
                INSERT INTO app.store
                    (seller_profile_id, mode, name, slug, description, public_contact,
                     store_address, delivery_options, payment_method, return_policy, status)
                VALUES (@seller_id, @mode, @name, @slug, @description, @public_contact,
                        @store_address, @delivery_options, @payment_method, @return_policy, 'active')
                ON CONFLICT (mode, slug) DO NOTHING;
                """;
            command.Parameters.AddWithValue("seller_id", sellerId);
            command.Parameters.AddWithValue("mode", mode);
            command.Parameters.AddWithValue("name", input.Name.Trim());
            command.Parameters.AddWithValue("slug", $"{mode}-{sellerId:N}");
            command.Parameters.AddWithValue("description", (object?)input.Description?.Trim() ?? DBNull.Value);
            command.Parameters.AddWithValue("public_contact", input.PublicContact!.Trim());
            command.Parameters.AddWithValue("store_address", input.StoreAddress!.Trim());
            command.Parameters.AddWithValue("delivery_options", input.DeliveryOptions!);
            command.Parameters.AddWithValue("payment_method", input.PaymentMethod!);
            command.Parameters.AddWithValue("return_policy", input.ReturnPolicy!.Trim());
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
        var store = await ReadOwnStore(connection, profile.AccountId, cancellationToken, mode);
        return store is null ? Results.Conflict(new { error = "Marketplace store could not be activated." }) : Results.Ok(store);
    }

    private static async Task<IResult> GetOwnReuseStore(ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
        => await GetStoreForMode(user, profiles, database, "reuse", cancellationToken);

    private static async Task<IResult> GetStoreForMode(ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, string mode, CancellationToken cancellationToken)
    {
        var profile = await profiles.EnsureAsync(user, cancellationToken);
        if (profile is null) return Results.Unauthorized();
        if (!profile.SellerAccess.HasSellerWorkspace) return Results.Forbid();
        if (database.DataSource is null) return Unavailable();
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        var store = await ReadOwnStore(connection, profile.AccountId, cancellationToken, mode);
        return store is null ? Results.NotFound() : Results.Ok(store);
    }

    private static async Task<IResult> UpdateOwnStore(ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, StoreUpdate input, CancellationToken cancellationToken)
        => await UpdateStoreForMode(user, profiles, database, input, "trove", cancellationToken);

    private static async Task<IResult> UpdateOwnReuseStore(ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, StoreUpdate input, CancellationToken cancellationToken)
        => await UpdateStoreForMode(user, profiles, database, input, "reuse", cancellationToken);

    private static async Task<IResult> UpdateStoreForMode(ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, StoreUpdate input, string mode, CancellationToken cancellationToken)
    {
        var profile = await profiles.EnsureAsync(user, cancellationToken);
        if (profile is null) return Results.Unauthorized();
        if (!profile.SellerAccess.HasSellerWorkspace) return Results.Forbid();
        if (database.DataSource is null) return Unavailable();
        if (!ValidStoreUpdate(input)) return Results.BadRequest(new { error = "Invalid store information." });
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        if(await GeographicSelection.Validate(connection,null,input.LocationId,cancellationToken) is {} geoError)return Results.BadRequest(new{error=geoError});
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE app.store AS store
            SET location_id=CASE WHEN @changeGeography THEN @geography ELSE store.location_id END,name = @name, description = @description, public_contact = @public_contact,
                store_address = @store_address, return_policy = @return_policy,
                delivery_options = @delivery_options, payment_method = @payment_method,
                updated_at = now()
            FROM app.seller_profile AS seller
            JOIN app.seller_participation AS participation
              ON participation.seller_profile_id = seller.id
             AND participation.mode = @mode AND participation.status = 'active'
            WHERE store.seller_profile_id = seller.id AND seller.user_id = @user_id
              AND store.mode = @mode AND store.status IN ('draft', 'active')
              AND seller.identity_status IN ('profile_complete', 'pending_review', 'accepted')
            RETURNING store.id;
            """;
        command.Parameters.AddWithValue("user_id", profile.AccountId);
        command.Parameters.AddWithValue("mode", mode);
        GeographicSelection.Bind(command,input.LocationId,input.ClearLocation);
        command.Parameters.AddWithValue("name", input.Name.Trim());
        command.Parameters.AddWithValue("description", (object?)input.Description?.Trim() ?? DBNull.Value);
        command.Parameters.AddWithValue("public_contact", (object?)input.PublicContact?.Trim() ?? DBNull.Value);
        command.Parameters.AddWithValue("store_address", (object?)input.StoreAddress?.Trim() ?? DBNull.Value);
        command.Parameters.AddWithValue("return_policy", (object?)input.ReturnPolicy?.Trim() ?? DBNull.Value);
        command.Parameters.AddWithValue("delivery_options", input.DeliveryOptions ?? []);
        command.Parameters.AddWithValue("payment_method", (object?)input.PaymentMethod ?? DBNull.Value);
        try
        {
            if (await command.ExecuteScalarAsync(cancellationToken) is null) return Results.NotFound();
            var store = await ReadOwnStore(connection, profile.AccountId, cancellationToken, mode);
            return Results.Ok(store);
        }
        catch (PostgresException error) when (error.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return Results.Conflict(new { error = "A store with this identity already exists." });
        }
    }

    private static async Task<IResult> GetSections(ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var profile = await profiles.EnsureAsync(user, cancellationToken);
        if (profile is null) return Results.Unauthorized();
        if (!profile.SellerAccess.HasSellerWorkspace) return Results.Forbid();
        if (database.DataSource is null) return Unavailable();
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        var store = await ReadOwnStore(connection, profile.AccountId, cancellationToken);
        if (store is null) return Results.NotFound();
        return Results.Ok(await ReadSections(connection, store.Id, cancellationToken));
    }

    private static async Task<IResult> CreateSection(ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, SectionNameInput input, CancellationToken cancellationToken)
    {
        var profile = await profiles.EnsureAsync(user, cancellationToken);
        if (profile is null) return Results.Unauthorized();
        if (!profile.SellerAccess.HasSellerWorkspace) return Results.Forbid();
        if (database.DataSource is null) return Unavailable();
        var name = input.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 50)
            return Results.BadRequest(new { error = "Section names must contain 1 to 50 characters." });

        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var storeId = await LockOwnStore(connection, transaction, profile.AccountId, cancellationToken);
        if (storeId is null) return Results.NotFound();
        var sections = await ReadSections(connection, storeId.Value, cancellationToken, transaction);
        if (sections.Count >= 30) return Results.Conflict(new { error = "A shop can have at most 30 sections." });
        var slot = Enumerable.Range(1, 30).First(value => sections.All(section => section.Order != value));
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO app.shop_section (store_id, name, sort_order)
            VALUES (@store_id, @name, @sort_order)
            RETURNING id, created_at, updated_at;
            """;
        command.Parameters.AddWithValue("store_id", storeId.Value);
        command.Parameters.AddWithValue("name", name);
        command.Parameters.AddWithValue("sort_order", (short)slot);
        try
        {
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            await reader.ReadAsync(cancellationToken);
            var section = new ShopSectionDto(reader.GetGuid(0), storeId.Value, name, slot,
                reader.GetDateTime(1), reader.GetDateTime(2));
            await reader.CloseAsync();
            await transaction.CommitAsync(cancellationToken);
            return Results.Created($"/api/seller/trove/sections/{section.Id}", section);
        }
        catch (PostgresException error) when (error.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return Results.Conflict(new { error = "A section with this name already exists." });
        }
    }

    private static async Task<IResult> RenameSection(Guid sectionId, ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, SectionNameInput input, CancellationToken cancellationToken)
    {
        var profile = await profiles.EnsureAsync(user, cancellationToken);
        if (profile is null) return Results.Unauthorized();
        if (!profile.SellerAccess.HasSellerWorkspace) return Results.Forbid();
        if (database.DataSource is null) return Unavailable();
        var name = input.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 50)
            return Results.BadRequest(new { error = "Section names must contain 1 to 50 characters." });
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE app.shop_section AS section SET name = @name, updated_at = now()
            FROM app.store AS store
            JOIN app.seller_profile AS seller ON seller.id = store.seller_profile_id
            JOIN app.seller_participation AS participation
              ON participation.seller_profile_id = seller.id
             AND participation.mode = 'trove' AND participation.status = 'active'
            WHERE section.id = @section_id AND section.store_id = store.id
              AND seller.user_id = @user_id AND store.mode = 'trove'
              AND store.status IN ('draft', 'active')
              AND seller.identity_status IN ('profile_complete', 'pending_review', 'accepted')
            RETURNING section.store_id, section.sort_order, section.created_at, section.updated_at;
            """;
        command.Parameters.AddWithValue("section_id", sectionId);
        command.Parameters.AddWithValue("user_id", profile.AccountId);
        command.Parameters.AddWithValue("name", name);
        try
        {
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken)) return Results.NotFound();
            return Results.Ok(new ShopSectionDto(sectionId, reader.GetGuid(0), name, reader.GetInt16(1),
                reader.GetDateTime(2), reader.GetDateTime(3)));
        }
        catch (PostgresException error) when (error.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return Results.Conflict(new { error = "A section with this name already exists." });
        }
    }

    private static async Task<IResult> DeleteSection(Guid sectionId, ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var profile = await profiles.EnsureAsync(user, cancellationToken);
        if (profile is null) return Results.Unauthorized();
        if (!profile.SellerAccess.HasSellerWorkspace) return Results.Forbid();
        if (database.DataSource is null) return Unavailable();
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var storeId = await LockOwnStore(connection, transaction, profile.AccountId, cancellationToken);
        if (storeId is null) return Results.NotFound();
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "DELETE FROM app.shop_section WHERE id = @section_id AND store_id = @store_id;";
        command.Parameters.AddWithValue("section_id", sectionId);
        command.Parameters.AddWithValue("store_id", storeId.Value);
        if (await command.ExecuteNonQueryAsync(cancellationToken) == 0) return Results.NotFound();
        await transaction.CommitAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> ReorderSections(ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, SectionOrderInput input, CancellationToken cancellationToken)
    {
        var profile = await profiles.EnsureAsync(user, cancellationToken);
        if (profile is null) return Results.Unauthorized();
        if (!profile.SellerAccess.HasSellerWorkspace) return Results.Forbid();
        if (database.DataSource is null) return Unavailable();
        if (input.OrderedIds is null || input.OrderedIds.Length > 30 ||
            input.OrderedIds.Distinct().Count() != input.OrderedIds.Length)
            return Results.BadRequest(new { error = "Provide each shop section exactly once." });
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var storeId = await LockOwnStore(connection, transaction, profile.AccountId, cancellationToken);
        if (storeId is null) return Results.NotFound();
        var existing = await ReadSections(connection, storeId.Value, cancellationToken, transaction);
        if (existing.Count != input.OrderedIds.Length ||
            existing.Any(section => !input.OrderedIds.Contains(section.Id)))
            return Results.Conflict(new { error = "Shop sections changed. Refresh before reordering." });
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SET CONSTRAINTS uq_shop_section_order DEFERRED;
            UPDATE app.shop_section AS section
            SET sort_order = ordered.position::smallint, updated_at = now()
            FROM unnest(@ordered_ids::uuid[]) WITH ORDINALITY AS ordered(id, position)
            WHERE section.id = ordered.id AND section.store_id = @store_id;
            """;
        command.Parameters.AddWithValue("ordered_ids", input.OrderedIds);
        command.Parameters.AddWithValue("store_id", storeId.Value);
        await command.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.Ok(await ReadSections(connection, storeId.Value, cancellationToken));
    }

    private static async Task<IResult> GetPublicStore(Guid storeId, ConflumixDatabase database,
        CancellationToken cancellationToken)
    {
        if (database.DataSource is null) return Unavailable();
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT store.id, store.name, store.description, store.public_contact,
                   store.delivery_options, store.payment_method, store.return_policy,
                   store.created_at, seller.display_name, seller.seller_type,
                   (seller.identity_status = 'accepted' AND
                    participation.verification_status IN ('basic_verified_citizen', 'local_business_verified')),
                   logo.object_path, banner.object_path
            FROM app.store AS store
            JOIN app.seller_profile AS seller ON seller.id = store.seller_profile_id
            LEFT JOIN app.uploaded_asset AS logo ON logo.id = store.logo_asset_id
              AND logo.bucket = 'seller-shop-media' AND logo.deleted_at IS NULL
            LEFT JOIN app.uploaded_asset AS banner ON banner.id = store.banner_asset_id
              AND banner.bucket = 'seller-shop-media' AND banner.deleted_at IS NULL
            JOIN app.seller_participation AS participation
              ON participation.seller_profile_id = seller.id
             AND participation.mode = 'trove' AND participation.status = 'active'
            WHERE store.id = @store_id AND store.mode = 'trove' AND store.status = 'active'
              AND seller.identity_status IN ('profile_complete', 'pending_review', 'accepted');
            """;
        command.Parameters.AddWithValue("store_id", storeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return Results.NotFound();
        return Results.Ok(new
        {
            id = reader.GetGuid(0), name = reader.GetString(1),
            description = reader.IsDBNull(2) ? null : reader.GetString(2),
            publicContact = reader.IsDBNull(3) ? null : reader.GetString(3),
            deliveryOptions = reader.GetFieldValue<string[]>(4),
            paymentMethod = reader.IsDBNull(5) ? null : reader.GetString(5),
            returnPolicy = reader.IsDBNull(6) ? null : reader.GetString(6),
            createdAt = reader.GetDateTime(7), sellerName = reader.GetString(8),
            sellerType = reader.GetString(9), verified = reader.GetBoolean(10),
            logoPath = reader.IsDBNull(11) ? null : reader.GetString(11),
            bannerPath = reader.IsDBNull(12) ? null : reader.GetString(12),
        });
    }

    private static async Task<StoreDto?> ReadOwnStore(NpgsqlConnection connection, Guid accountId,
        CancellationToken cancellationToken, string mode = "trove")
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT store.id, store.name, store.slug, store.description,
                   store.public_contact, store.store_address, store.delivery_options,
                   store.payment_method, store.return_policy, store.status,
                   store.created_at, store.updated_at, logo.object_path, banner.object_path,store.location_id
            FROM app.store AS store
            JOIN app.seller_profile AS seller ON seller.id = store.seller_profile_id
            LEFT JOIN app.uploaded_asset AS logo ON logo.id = store.logo_asset_id
              AND logo.bucket = 'seller-shop-media' AND logo.deleted_at IS NULL
            LEFT JOIN app.uploaded_asset AS banner ON banner.id = store.banner_asset_id
              AND banner.bucket = 'seller-shop-media' AND banner.deleted_at IS NULL
            WHERE seller.user_id = @user_id AND store.mode = @mode
              AND store.status IN ('draft', 'active')
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("user_id", accountId);
        command.Parameters.AddWithValue("mode", mode);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return new StoreDto(reader.GetGuid(0), reader.GetString(1), reader.GetString(2),
            reader.IsDBNull(3) ? null : reader.GetString(3),
            reader.IsDBNull(4) ? null : reader.GetString(4),
            reader.IsDBNull(5) ? null : reader.GetString(5), reader.GetFieldValue<string[]>(6),
            reader.IsDBNull(7) ? null : reader.GetString(7),
            reader.IsDBNull(8) ? null : reader.GetString(8), reader.GetString(9),
            reader.GetDateTime(10), reader.GetDateTime(11),
            reader.IsDBNull(12) ? null : reader.GetString(12),
            reader.IsDBNull(13) ? null : reader.GetString(13),reader.IsDBNull(14)?null:reader.GetGuid(14));
    }

    private static async Task<Guid?> LockOwnStore(NpgsqlConnection connection, NpgsqlTransaction transaction,
        Guid accountId, CancellationToken cancellationToken, string mode = "trove")
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT store.id FROM app.store AS store
            JOIN app.seller_profile AS seller ON seller.id = store.seller_profile_id
            JOIN app.seller_participation AS participation
              ON participation.seller_profile_id = seller.id
             AND participation.mode = @mode AND participation.status = 'active'
            WHERE seller.user_id = @user_id AND store.mode = @mode
              AND store.status IN ('draft', 'active')
              AND seller.identity_status IN ('profile_complete', 'pending_review', 'accepted')
            FOR UPDATE OF store;
            """;
        command.Parameters.AddWithValue("user_id", accountId);
        command.Parameters.AddWithValue("mode", mode);
        return await command.ExecuteScalarAsync(cancellationToken) is Guid id ? id : null;
    }

    private static async Task<List<ShopSectionDto>> ReadSections(NpgsqlConnection connection, Guid storeId,
        CancellationToken cancellationToken, NpgsqlTransaction? transaction = null)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT id, name, sort_order, created_at, updated_at
            FROM app.shop_section WHERE store_id = @store_id ORDER BY sort_order, id;
            """;
        command.Parameters.AddWithValue("store_id", storeId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var result = new List<ShopSectionDto>();
        while (await reader.ReadAsync(cancellationToken))
            result.Add(new ShopSectionDto(reader.GetGuid(0), storeId, reader.GetString(1),
                reader.GetInt16(2), reader.GetDateTime(3), reader.GetDateTime(4)));
        return result;
    }

    private static bool ValidStoreUpdate(StoreUpdate input) =>
        !string.IsNullOrWhiteSpace(input.Name) && input.Name.Length <= 120 &&
        input.Description?.Length <= 600 && input.PublicContact?.Length <= 80 &&
        input.StoreAddress?.Length <= 300 && input.ReturnPolicy?.Length <= 2000 &&
        (input.DeliveryOptions?.Length ?? 0) <= 3 &&
        (input.DeliveryOptions ?? []).All(value => value is "pickup" or "local-delivery" or "shipping") &&
        input.PaymentMethod is null or "cash-on-delivery" or "bank-transfer" or "cash-on-pickup";

    private static IResult Unavailable() => Results.Problem(statusCode: 503,
        title: "Seller service unavailable", detail: "The database is not configured.");
}

public sealed record StoreUpdate(string Name, string? Description, string? PublicContact,
    string? StoreAddress, string[]? DeliveryOptions, string? PaymentMethod, string? ReturnPolicy,Guid? LocationId=null,bool ClearLocation=false);
public sealed record SectionNameInput(string? Name);
public sealed record StoreMediaInput(string Kind, string ObjectPath);
public sealed record SectionOrderInput(Guid[]? OrderedIds);
public sealed record StoreDto(Guid Id, string Name, string Slug, string? Description,
    string? PublicContact, string? StoreAddress, string[] DeliveryOptions,
    string? PaymentMethod, string? ReturnPolicy, string Status,
    DateTime CreatedAt, DateTime UpdatedAt, string? LogoPath, string? BannerPath,Guid? LocationId=null);
public sealed record ShopSectionDto(Guid Id, Guid StoreId, string Name, int Order,
    DateTime CreatedAt, DateTime UpdatedAt);
