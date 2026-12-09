using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

public static class TroveProductEndpoints
{
    private const int MaxImages = 20;

    public static void MapTroveProductEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/seller/trove/products").RequireAuthorization().RequireRateLimiting("seller");
        group.MapPost("", Create);
        group.MapGet("", ListOwned);
        group.MapGet("/{id:guid}", Get);
        group.MapPut("/{id:guid}", Update);
        group.MapPatch("/{id:guid}/price", UpdatePrice);
        group.MapPatch("/{id:guid}/quantity", UpdateQuantity);
        group.MapPatch("/{id:guid}/section", UpdateSection);
        group.MapPatch("/{id:guid}/status", UpdateStatus);
        group.MapGet("/{id:guid}/quality", Quality);
        group.MapPost("/{id:guid}/publish", Publish);
        group.MapPost("/{id:guid}/media", AttachMedia);
        group.MapPut("/{id:guid}/media/order", ReorderMedia);
        group.MapDelete("/{id:guid}/media/{mediaId:guid}", DeleteMedia);
    }

    private static async Task<IResult> Create(ProductWriteRequest request, ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var seller = await ResolveSeller(principal, profiles, database, cancellationToken);
        if (seller.Error is not null) return seller.Error;
        if (request.ClientId == Guid.Empty) return Bad("A valid client product identifier is required.");
        if (ValidateDraft(request) is { } error) return Bad(error);
        await using var connection = await database.DataSource!.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var existing = await Read(connection, transaction, seller.Value!.Value, request.ClientId, cancellationToken);
        if (existing is not null) { await transaction.CommitAsync(cancellationToken); return Results.Ok(existing); }
        if (await ValidateReferences(connection, transaction, seller.Value.Value, request, cancellationToken) is { } referenceError) return Bad(referenceError);
        try
        {
            await Write(connection, transaction, seller.Value.Value, request.ClientId, request, insert: true, cancellationToken);
        }
        catch (PostgresException conflict) when (conflict.SqlState == PostgresErrorCodes.UniqueViolation && conflict.ConstraintName == "uq_product_store_sku")
        {
            return Results.Conflict(new { error = "This SKU is already used by another product in your store. Open the existing draft or choose a different SKU for a genuinely new product.", code = "duplicate_sku" });
        }
        if (await ReplaceAttributes(connection, transaction, seller.Value.Value, request.ClientId, request, cancellationToken) is { } attributeError) return Bad(attributeError);
        await transaction.CommitAsync(cancellationToken);
        var created = await Read(connection, null, seller.Value.Value, request.ClientId, cancellationToken);
        return Results.Created($"/api/seller/trove/products/{request.ClientId}", created);
    }

    private static async Task<IResult> ListOwned(HttpRequest request, ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var seller = await ResolveSeller(principal, profiles, database, cancellationToken);
        if (seller.Error is not null) return seller.Error;
        await using var connection = await database.DataSource!.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var search = request.Query["search"].ToString().Trim();
        var status = request.Query["status"].ToString().Trim().ToLowerInvariant();
        var availability = request.Query["availability"].ToString().Trim().ToLowerInvariant();
        var sort = request.Query["sort"].ToString().Trim().ToLowerInvariant();
        var page = int.TryParse(request.Query["page"], out var parsedPage) ? Math.Max(1, parsedPage) : 1;
        var pageSize = int.TryParse(request.Query["pageSize"], out var parsedSize) ? Math.Clamp(parsedSize, 1, 100) : 50;
        var clauses = new List<string> { "seller_profile_id=@seller", "store_id=@store" };
        if (!string.IsNullOrWhiteSpace(search)) clauses.Add("(title ilike @search or coalesce(sku,'') ilike @search)");
        if (status is "draft" or "published") { clauses.Add("status=@status"); }
        if (availability == "out_of_stock") clauses.Add("stock_quantity=0");
        else if (availability == "in_stock") clauses.Add("stock_quantity>0");
        else if (availability == "low_stock") clauses.Add("stock_quantity between 1 and 5");
        var order = sort switch
        {
            "created_asc" => "created_at asc,id asc",
            "name" => "title asc,id asc",
            "price_asc" => "price asc,id asc",
            "price_desc" => "price desc,id asc",
            "quantity_asc" => "stock_quantity asc,id asc",
            "quantity_desc" => "stock_quantity desc,id asc",
            _ => "updated_at desc,id desc"
        };
        command.CommandText = $"select id from app.product_listing where {string.Join(" and ", clauses)} order by {order} limit @limit offset @offset;";
        command.Parameters.AddWithValue("seller", seller.Value!.Value.SellerId);
        command.Parameters.AddWithValue("store", seller.Value.Value.StoreId);
        if (!string.IsNullOrWhiteSpace(search)) command.Parameters.AddWithValue("search", $"%{search}%");
        if (status is "draft" or "published") command.Parameters.AddWithValue("status", status);
        command.Parameters.AddWithValue("limit", pageSize); command.Parameters.AddWithValue("offset", (page - 1) * pageSize);
        var ids = new List<Guid>();
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
            while (await reader.ReadAsync(cancellationToken)) ids.Add(reader.GetGuid(0));
        var products = new List<ProductResponse>();
        foreach (var id in ids)
            if (await Read(connection, null, seller.Value.Value, id, cancellationToken) is { } product) products.Add(product);
        return Results.Ok(products);
    }

    private static async Task<IResult> Get(Guid id, ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var seller = await ResolveSeller(principal, profiles, database, cancellationToken);
        if (seller.Error is not null) return seller.Error;
        await using var connection = await database.DataSource!.OpenConnectionAsync(cancellationToken);
        var product = await Read(connection, null, seller.Value!.Value, id, cancellationToken);
        return product is null ? Results.NotFound() : Results.Ok(product);
    }

    private static async Task<IResult> Update(Guid id, ProductWriteRequest request, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var seller = await ResolveSeller(principal, profiles, database, cancellationToken);
        if (seller.Error is not null) return seller.Error;
        if (ValidateDraft(request) is { } error) return Bad(error);
        if (request.Version < 1) return Bad("A valid listing version is required.");
        await using var connection = await database.DataSource!.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        if (await ValidateReferences(connection, transaction, seller.Value!.Value, request, cancellationToken) is { } referenceError) return Bad(referenceError);
        if (!await Write(connection, transaction, seller.Value.Value, id, request, insert: false, cancellationToken))
            return await Exists(connection, transaction, seller.Value.Value, id, cancellationToken)
                ? Results.Conflict(new { error = "This listing changed in another session. Refresh it before saving again." })
                : Results.NotFound();
        if (await ReplaceAttributes(connection, transaction, seller.Value.Value, id, request, cancellationToken) is { } attributeError) return Bad(attributeError);
        await transaction.CommitAsync(cancellationToken);
        return Results.Ok(await Read(connection, null, seller.Value.Value, id, cancellationToken));
    }

    private static Task<IResult> UpdatePrice(Guid id, PriceUpdate request, ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, CancellationToken ct)
        => UpdateScalar(id, request.Version, request.Price >= 0 && request.Price <= 999999999999.99m, "price", request.Price, principal, profiles, database, ct);

    private static Task<IResult> UpdateQuantity(Guid id, QuantityUpdate request, ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, CancellationToken ct)
        => UpdateScalar(id, request.Version, request.Quantity >= 0 && request.Quantity <= 100000, "stock_quantity", request.Quantity, principal, profiles, database, ct);

    private static async Task<IResult> UpdateSection(Guid id, SectionUpdate request, ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, CancellationToken ct)
    {
        var seller = await ResolveSeller(principal, profiles, database, ct); if (seller.Error is not null) return seller.Error;
        await using var connection = await database.DataSource!.OpenConnectionAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "update app.product_listing set section_id=@section,version=version+1,updated_at=now() where id=@id and seller_profile_id=@seller and store_id=@store and version=@version returning version;";
        AddNullable(command, "section", NpgsqlDbType.Uuid, request.SectionId); command.Parameters.AddWithValue("id", id); command.Parameters.AddWithValue("seller", seller.Value!.Value.SellerId); command.Parameters.AddWithValue("store", seller.Value.Value.StoreId); command.Parameters.AddWithValue("version", request.Version);
        if (request.SectionId is not null) { await using var check=connection.CreateCommand(); check.CommandText="select exists(select 1 from app.shop_section where id=@section and store_id=@store);"; check.Parameters.AddWithValue("section",request.SectionId.Value); check.Parameters.AddWithValue("store",seller.Value.Value.StoreId); if (await check.ExecuteScalarAsync(ct) is not true) return Bad("The selected section does not belong to this store."); }
        if (await command.ExecuteScalarAsync(ct) is null) return Results.Conflict(new { error="The listing changed. Refresh before updating its section." });
        return Results.Ok(await Read(connection,null,seller.Value.Value,id,ct));
    }

    private static async Task<IResult> UpdateStatus(Guid id, StatusUpdate request, ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, CancellationToken ct)
    {
        if (request.Status is not ("draft" or "published" or "deactivated" or "archived" or "sold_out")) return Bad("Unsupported listing status.");
        var seller = await ResolveSeller(principal, profiles, database, ct); if (seller.Error is not null) return seller.Error;
        await using var connection = await database.DataSource!.OpenConnectionAsync(ct);
        if (request.Status == "published")
        {
            var current = await Read(connection, null, seller.Value!.Value, id, ct);
            if (current is null) return Results.NotFound();
            var quality = await Assess(connection, null, current, ct);
            if (!quality.CanPublish) return Results.BadRequest(new { error = "Resolve the blocking listing issues before publishing.", quality });
        }
        await using var command = connection.CreateCommand();
        command.CommandText="update app.product_listing set status=@status,published_at=case when @status='published' then coalesce(published_at,now()) else published_at end,version=version+1,updated_at=now() where id=@id and seller_profile_id=@seller and store_id=@store and version=@version returning version;";
        command.Parameters.AddWithValue("status",request.Status); command.Parameters.AddWithValue("id",id); command.Parameters.AddWithValue("seller",seller.Value!.Value.SellerId); command.Parameters.AddWithValue("store",seller.Value.Value.StoreId); command.Parameters.AddWithValue("version",request.Version);
        if (await command.ExecuteScalarAsync(ct) is null) return Results.Conflict(new { error="The listing changed or cannot make that status transition." });
        return Results.Ok(await Read(connection,null,seller.Value.Value,id,ct));
    }

    private static async Task<IResult> UpdateScalar(Guid id, int version, bool valid, string column, object value, ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, CancellationToken ct)
    {
        if (!valid || version < 1) return Bad("The supplied value or version is invalid.");
        var seller = await ResolveSeller(principal, profiles, database, ct); if (seller.Error is not null) return seller.Error;
        await using var connection = await database.DataSource!.OpenConnectionAsync(ct); await using var command=connection.CreateCommand();
        command.CommandText=$"update app.product_listing set {column}=@value,version=version+1,updated_at=now() where id=@id and seller_profile_id=@seller and store_id=@store and version=@version returning version;";
        command.Parameters.AddWithValue("value",value); command.Parameters.AddWithValue("id",id); command.Parameters.AddWithValue("seller",seller.Value!.Value.SellerId); command.Parameters.AddWithValue("store",seller.Value.Value.StoreId); command.Parameters.AddWithValue("version",version);
        if (await command.ExecuteScalarAsync(ct) is null) return Results.Conflict(new { error="The listing changed. Refresh before updating it." });
        return Results.Ok(await Read(connection,null,seller.Value.Value,id,ct));
    }

    private static async Task<IResult> Quality(Guid id, ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var seller = await ResolveSeller(principal, profiles, database, cancellationToken);
        if (seller.Error is not null) return seller.Error;
        await using var connection = await database.DataSource!.OpenConnectionAsync(cancellationToken);
        var product = await Read(connection, null, seller.Value!.Value, id, cancellationToken);
        return product is null ? Results.NotFound() : Results.Ok(await Assess(connection, null, product, cancellationToken));
    }

    private static async Task<IResult> Publish(Guid id, PublishRequest request, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var seller = await ResolveSeller(principal, profiles, database, cancellationToken);
        if (seller.Error is not null) return seller.Error;
        await using var connection = await database.DataSource!.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var product = await Read(connection, transaction, seller.Value!.Value, id, cancellationToken, lockRow: true);
        if (product is null) return Results.NotFound();
        if (product.Status == "published") { await transaction.CommitAsync(cancellationToken); return Results.Ok(product); }
        if (request.Version != product.Version) return Results.Conflict(new { error = "This listing changed in another session. Refresh it before publishing." });
        var quality = await Assess(connection, transaction, product, cancellationToken);
        if (!quality.CanPublish) return Results.BadRequest(new { error = "Resolve the blocking listing issues before publishing.", quality });
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            update app.product_listing set status='published', published_at=now(), version=version+1, updated_at=now()
            where id=@id and seller_profile_id=@seller and store_id=@store and version=@version;
            """;
        command.Parameters.AddWithValue("id", id); command.Parameters.AddWithValue("seller", seller.Value.Value.SellerId);
        command.Parameters.AddWithValue("store", seller.Value.Value.StoreId); command.Parameters.AddWithValue("version", request.Version);
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1) return Results.Conflict(new { error = "The listing changed before publication completed." });
        await transaction.CommitAsync(cancellationToken);
        return Results.Ok(await Read(connection, null, seller.Value.Value, id, cancellationToken));
    }

    private static async Task<IResult> AttachMedia(Guid id, ProductMediaRequest request, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, SellerDocumentVerifier verifier, HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var seller = await ResolveSeller(principal, profiles, database, cancellationToken);
        if (seller.Error is not null) return seller.Error;
        if (string.IsNullOrWhiteSpace(request.ObjectPath) || request.ObjectPath.Length > 300) return Bad("A valid product image path is required.");
        if (request.OriginalFilename?.Trim().Length > 255) return Bad("The product image filename is too long.");
        var authUserId = Guid.TryParse(principal.FindFirstValue("sub"), out var parsed) ? parsed : Guid.Empty;
        var token = httpContext.Request.Headers.Authorization.ToString().Replace("Bearer ", "", StringComparison.OrdinalIgnoreCase);
        var verified = await verifier.VerifyProductMediaAsync(authUserId, request.ObjectPath.Trim(), token, cancellationToken);
        if (verified is null) return Bad("The uploaded product image could not be verified.");
        await using var connection = await database.DataSource!.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        if (await Read(connection, transaction, seller.Value!.Value, id, cancellationToken, lockRow: true) is null) return Results.NotFound();
        await using var count = connection.CreateCommand(); count.Transaction = transaction;
        count.CommandText = "select count(*) from app.product_media where listing_id=@listing;"; count.Parameters.AddWithValue("listing", id);
        if (Convert.ToInt32(await count.ExecuteScalarAsync(cancellationToken)) >= MaxImages) return Bad($"A listing can contain at most {MaxImages} images.");
        Guid assetId;
        await using (var asset = connection.CreateCommand())
        {
            asset.Transaction = transaction;
            asset.CommandText = """
                insert into app.uploaded_asset(owner_user_id,purpose,bucket,object_path,original_filename,mime_type,byte_size,visibility)
                values(@user,'product_image','product-media',@path,@filename,@mime,@size,'private')
                on conflict(bucket,object_path) do update set updated_at=now()
                where app.uploaded_asset.owner_user_id=excluded.owner_user_id and app.uploaded_asset.deleted_at is null
                returning id;
                """;
            asset.Parameters.AddWithValue("user", seller.Value.Value.UserId); asset.Parameters.AddWithValue("path", verified.ObjectPath);
            AddNullable(asset, "filename", NpgsqlDbType.Text, NullIfBlank(request.OriginalFilename));
            asset.Parameters.AddWithValue("mime", verified.MimeType); asset.Parameters.AddWithValue("size", verified.ByteSize);
            if (await asset.ExecuteScalarAsync(cancellationToken) is not Guid value) return Bad("The product image is not available to this account.");
            assetId = value;
        }
        Guid mediaId;
        await using (var media = connection.CreateCommand())
        {
            media.Transaction = transaction;
            media.CommandText = """
                insert into app.product_media(listing_id,asset_id,sort_order,is_primary)
                select @listing,@asset,coalesce(max(sort_order),-1)+1,count(*)=0 from app.product_media where listing_id=@listing
                on conflict(listing_id,asset_id) do update set asset_id=excluded.asset_id returning id;
                """;
            media.Parameters.AddWithValue("listing", id); media.Parameters.AddWithValue("asset", assetId);
            mediaId = (Guid)(await media.ExecuteScalarAsync(cancellationToken))!;
        }
        await transaction.CommitAsync(cancellationToken);
        var product = await Read(connection, null, seller.Value.Value, id, cancellationToken);
        return Results.Ok(product!.Media.Single(item => item.Id == mediaId));
    }

    private static async Task<IResult> ReorderMedia(Guid id, ProductMediaOrderRequest request, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, CancellationToken cancellationToken)
    {
        if (request.MediaIds is null || request.MediaIds.Length is < 1 or > MaxImages || request.MediaIds.Any(x => x == Guid.Empty) || request.MediaIds.Distinct().Count() != request.MediaIds.Length)
            return Bad("Provide every product image exactly once in the intended display order.");
        var seller = await ResolveSeller(principal, profiles, database, cancellationToken);
        if (seller.Error is not null) return seller.Error;
        await using var connection = await database.DataSource!.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        if (!await Exists(connection, transaction, seller.Value!.Value, id, cancellationToken)) return Results.NotFound();
        await using var guard = connection.CreateCommand(); guard.Transaction = transaction;
        guard.CommandText = "select count(*)=@count and count(*)=(select count(*) from app.product_media where listing_id=@listing) from app.product_media where listing_id=@listing and id=any(@ids);";
        guard.Parameters.AddWithValue("count", request.MediaIds.Length); guard.Parameters.AddWithValue("listing", id); guard.Parameters.AddWithValue("ids", request.MediaIds);
        if (await guard.ExecuteScalarAsync(cancellationToken) is not true) return Bad("The image order contains an unavailable or missing image.");
        await using (var offset = connection.CreateCommand()) { offset.Transaction = transaction; offset.CommandText = "update app.product_media set sort_order=sort_order+1000,is_primary=false where listing_id=@listing;"; offset.Parameters.AddWithValue("listing", id); await offset.ExecuteNonQueryAsync(cancellationToken); }
        await using var reorder = connection.CreateCommand(); reorder.Transaction = transaction;
        reorder.CommandText = """
            update app.product_media media set sort_order=ordered.ordinality-1,is_primary=ordered.ordinality=1
            from unnest(@ids::uuid[]) with ordinality ordered(id,ordinality)
            where media.listing_id=@listing and media.id=ordered.id;
            """;
        reorder.Parameters.AddWithValue("listing", id); reorder.Parameters.AddWithValue("ids", request.MediaIds);
        await reorder.ExecuteNonQueryAsync(cancellationToken); await transaction.CommitAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> DeleteMedia(Guid id, Guid mediaId, ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var seller = await ResolveSeller(principal, profiles, database, cancellationToken);
        if (seller.Error is not null) return seller.Error;
        await using var connection = await database.DataSource!.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using var delete = connection.CreateCommand(); delete.Transaction = transaction;
        delete.CommandText = """
            delete from app.product_media media using app.product_listing listing
            where media.id=@media and media.listing_id=listing.id and listing.id=@listing
              and listing.seller_profile_id=@seller and listing.store_id=@store returning media.asset_id;
            """;
        delete.Parameters.AddWithValue("media", mediaId); delete.Parameters.AddWithValue("listing", id);
        delete.Parameters.AddWithValue("seller", seller.Value!.Value.SellerId); delete.Parameters.AddWithValue("store", seller.Value.Value.StoreId);
        if (await delete.ExecuteScalarAsync(cancellationToken) is not Guid assetId) return Results.NotFound();
        await using var mark = connection.CreateCommand(); mark.Transaction = transaction;
        mark.CommandText = "update app.uploaded_asset set deleted_at=now(),updated_at=now() where id=@asset and owner_user_id=@user returning object_path;";
        mark.Parameters.AddWithValue("asset", assetId); mark.Parameters.AddWithValue("user", seller.Value.Value.UserId);
        var objectPath = await mark.ExecuteScalarAsync(cancellationToken) as string;
        await NormalizeMedia(connection, transaction, id, cancellationToken);
        await transaction.CommitAsync(cancellationToken); return Results.Ok(new { objectPath });
    }

    private static string? ValidateDraft(ProductWriteRequest request)
    {
        if (request.Title is null || request.Title.Trim().Length > 100) return "Product title cannot exceed 100 characters.";
        if (request.Description is null || request.Description.Trim().Length > 5000) return "Product description cannot exceed 5,000 characters.";
        if (request.Price is < 0 or > 999999999999.99m) return "Price must be a valid non-negative amount.";
        if (request.Quantity is < 0 or > 100000) return "Quantity must be from 0 to 100,000.";
        if ((request.StandardCategoryId is null) == (request.CustomCategoryId is null)) return "Choose exactly one configured category.";
        if (request.Sku?.Trim().Length > 80) return "SKU cannot exceed 80 characters.";
        if (request.Delivery?.Trim().Length > 1000 || request.Cancellation?.Trim().Length > 1000 || request.Returns?.Trim().Length > 1000) return "Delivery and policy text cannot exceed 1,000 characters per field.";
        if (request.Attributes is null || request.Attributes.Length > 100) return "A listing can contain at most 100 attribute values.";
        if (request.Attributes.Any(x => (x.StandardAttributeId is null) == (x.CustomAttributeId is null))) return "Each attribute must reference exactly one configured definition.";
        return null;
    }

    private static async Task<(SellerContext? Value, IResult? Error)> ResolveSeller(ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
    {
        if (database.DataSource is null) return (null, Results.Problem(statusCode: 503, title: "Product service unavailable"));
        var profile = await profiles.EnsureAsync(principal, cancellationToken);
        if (profile is null) return (null, Results.Unauthorized());
        if (!profile.SellerAccess.CanPublishProducts) return (null, Results.Forbid());
        await using var connection = await database.DataSource.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            select seller.id,store.id from app.seller_profile seller
            join app.seller_participation participation on participation.seller_profile_id=seller.id and participation.mode='trove' and participation.status='active'
            join app.store store on store.seller_profile_id=seller.id and store.mode='trove' and store.status='active'
            join app.seller_category_configuration configuration on configuration.seller_profile_id=seller.id and configuration.store_id=store.id and configuration.mode='trove' and configuration.completed_at is not null
            where seller.user_id=@user limit 1;
            """;
        command.Parameters.AddWithValue("user", profile.AccountId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? (new SellerContext(profile.AccountId, reader.GetGuid(0), reader.GetGuid(1)), null) : (null, Results.Forbid());
    }

    private static async Task<string?> ValidateReferences(NpgsqlConnection connection, NpgsqlTransaction transaction,
        SellerContext seller, ProductWriteRequest request, CancellationToken cancellationToken)
    {
        await using var category = connection.CreateCommand(); category.Transaction = transaction;
        category.CommandText = request.StandardCategoryId is not null
            ? "select exists(select 1 from app.seller_category_configuration c join app.seller_category_selection s on s.configuration_id=c.id join ref.category r on r.id=s.category_id where c.seller_profile_id=@seller and c.store_id=@store and c.completed_at is not null and s.category_id=@category and r.mode='trove' and r.is_active);"
            : "select exists(select 1 from app.seller_custom_category r join app.seller_category_configuration c on c.id=r.configuration_id where c.seller_profile_id=@seller and c.store_id=@store and c.completed_at is not null and r.id=@category and r.is_active);";
        category.Parameters.AddWithValue("seller", seller.SellerId); category.Parameters.AddWithValue("store", seller.StoreId);
        category.Parameters.AddWithValue("category", (object?)request.StandardCategoryId ?? request.CustomCategoryId!.Value);
        if (await category.ExecuteScalarAsync(cancellationToken) is not true) return "The selected category is not enabled for this store.";
        if (request.SectionId is null) return null;
        await using var section = connection.CreateCommand(); section.Transaction = transaction;
        section.CommandText = "select exists(select 1 from app.shop_section where id=@section and store_id=@store);";
        section.Parameters.AddWithValue("section", request.SectionId.Value); section.Parameters.AddWithValue("store", seller.StoreId);
        return await section.ExecuteScalarAsync(cancellationToken) is true ? null : "The selected shop section does not belong to this store.";
    }

    private static async Task<bool> Write(NpgsqlConnection connection, NpgsqlTransaction transaction, SellerContext seller,
        Guid id, ProductWriteRequest request, bool insert, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand(); command.Transaction = transaction;
        command.CommandText = insert ? """
            insert into app.product_listing(id,store_id,seller_profile_id,section_id,category_id,custom_category_id,title,slug,description,price,sku,stock_quantity,attributes,delivery_terms,cancellation_terms,return_terms)
            values(@id,@store,@seller,@section,@category,@custom,@title,@slug,@description,@price,@sku,@quantity,'{}',@delivery,@cancellation,@returns);
            """ : """
            update app.product_listing set section_id=@section,category_id=@category,custom_category_id=@custom,title=@title,slug=@slug,description=@description,price=@price,sku=@sku,stock_quantity=@quantity,delivery_terms=@delivery,cancellation_terms=@cancellation,return_terms=@returns,status='draft',published_at=null,version=version+1,updated_at=now()
            where id=@id and seller_profile_id=@seller and store_id=@store and version=@version;
            """;
        command.Parameters.AddWithValue("id", id); command.Parameters.AddWithValue("store", seller.StoreId); command.Parameters.AddWithValue("seller", seller.SellerId);
        AddNullable(command, "section", NpgsqlDbType.Uuid, request.SectionId); AddNullable(command, "category", NpgsqlDbType.Uuid, request.StandardCategoryId); AddNullable(command, "custom", NpgsqlDbType.Uuid, request.CustomCategoryId);
        var slug = Slug(request.Title); command.Parameters.AddWithValue("title", request.Title.Trim()); command.Parameters.AddWithValue("slug", $"{(slug.Length == 0 ? "product" : slug)}-{id.ToString("N")[..8]}");
        command.Parameters.AddWithValue("description", request.Description.Trim()); command.Parameters.AddWithValue("price", request.Price); AddNullable(command, "sku", NpgsqlDbType.Text, NullIfBlank(request.Sku)); command.Parameters.AddWithValue("quantity", request.Quantity);
        AddNullable(command, "delivery", NpgsqlDbType.Text, NullIfBlank(request.Delivery)); AddNullable(command, "cancellation", NpgsqlDbType.Text, NullIfBlank(request.Cancellation)); AddNullable(command, "returns", NpgsqlDbType.Text, NullIfBlank(request.Returns));
        if (!insert) command.Parameters.AddWithValue("version", request.Version);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private static async Task<string?> ReplaceAttributes(NpgsqlConnection connection, NpgsqlTransaction transaction,
        SellerContext seller, Guid listingId, ProductWriteRequest request, CancellationToken cancellationToken)
    {
        var references = request.Attributes.Select(x => x.StandardAttributeId ?? x.CustomAttributeId!.Value).ToArray();
        if (references.Distinct().Count() != references.Length) return "Each product attribute can be provided only once.";
        var valid = new List<ValidatedAttribute>();
        foreach (var attribute in request.Attributes)
        {
            var result = await ValidateAttribute(connection, transaction, seller, request, attribute, cancellationToken);
            if (result is null) return "An attribute value, option, or ownership reference is invalid for the selected category.";
            valid.Add(result);
        }
        await using (var delete = connection.CreateCommand()) { delete.Transaction = transaction; delete.CommandText = "delete from app.product_attribute_value where listing_id=@listing;"; delete.Parameters.AddWithValue("listing", listingId); await delete.ExecuteNonQueryAsync(cancellationToken); }
        foreach (var attribute in valid)
        {
            await using var insert = connection.CreateCommand(); insert.Transaction = transaction;
            insert.CommandText = "insert into app.product_attribute_value(listing_id,standard_attribute_id,custom_attribute_id,value,definition_key,definition_label,definition_type,definition_unit) values(@listing,@standard,@custom,@value,@key,@label,@type,@unit);";
            insert.Parameters.AddWithValue("listing", listingId); AddNullable(insert, "standard", NpgsqlDbType.Uuid, attribute.StandardId); AddNullable(insert, "custom", NpgsqlDbType.Uuid, attribute.CustomId);
            insert.Parameters.AddWithValue("value", NpgsqlDbType.Jsonb, attribute.Value.GetRawText()); insert.Parameters.AddWithValue("key", attribute.Key); insert.Parameters.AddWithValue("label", attribute.Label); insert.Parameters.AddWithValue("type", attribute.Type); AddNullable(insert, "unit", NpgsqlDbType.Text, attribute.Unit);
            await insert.ExecuteNonQueryAsync(cancellationToken);
        }
        return null;
    }

    private static async Task<ValidatedAttribute?> ValidateAttribute(NpgsqlConnection connection, NpgsqlTransaction transaction,
        SellerContext seller, ProductWriteRequest request, ProductAttributeWriteRequest attribute, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand(); command.Transaction = transaction;
        command.CommandText = """
            with definition as (
              select d.id standard_id,null::uuid custom_id,d.key,d.label,d.data_type,d.unit,d.allowed_values from ref.category_attribute_definition d join ref.category c on c.id=@category where @standard is not null and d.id=@standard and d.is_active and d.category_id in(c.id,c.parent_id)
              union all
              select null,d.id,d.key,d.label,d.data_type,d.unit,d.allowed_values from app.seller_custom_attribute_definition d join app.seller_category_configuration c on c.id=d.configuration_id where @custom is not null and d.id=@custom and d.is_active and c.seller_profile_id=@seller and c.store_id=@store and ((@category is not null and d.category_id=@category) or (@custom_category is not null and d.custom_category_id=@custom_category))
            )
            select standard_id,custom_id,key,label,data_type,unit from definition
            where ((data_type in('text','single_choice') and jsonb_typeof(@value)='string') or (data_type='number' and jsonb_typeof(@value)='number') or (data_type='boolean' and jsonb_typeof(@value)='boolean') or (data_type='multi_choice' and jsonb_typeof(@value)='array'))
              and (allowed_values is null or (data_type='single_choice' and allowed_values ? (@value #>> '{}')) or (data_type='multi_choice' and not exists(select 1 from jsonb_array_elements_text(@value) as option(value) where not(allowed_values ? option.value))));
            """;
        AddNullable(command, "standard", NpgsqlDbType.Uuid, attribute.StandardAttributeId); AddNullable(command, "custom", NpgsqlDbType.Uuid, attribute.CustomAttributeId); AddNullable(command, "category", NpgsqlDbType.Uuid, request.StandardCategoryId); AddNullable(command, "custom_category", NpgsqlDbType.Uuid, request.CustomCategoryId);
        command.Parameters.AddWithValue("seller", seller.SellerId); command.Parameters.AddWithValue("store", seller.StoreId); command.Parameters.AddWithValue("value", NpgsqlDbType.Jsonb, attribute.Value.GetRawText());
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? new(reader.IsDBNull(0) ? null : reader.GetGuid(0), reader.IsDBNull(1) ? null : reader.GetGuid(1), reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.IsDBNull(5) ? null : reader.GetString(5), attribute.Value.Clone()) : null;
    }

    private static async Task<ProductResponse?> Read(NpgsqlConnection connection, NpgsqlTransaction? transaction,
        SellerContext seller, Guid id, CancellationToken cancellationToken, bool lockRow = false)
    {
        ProductRow row;
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction; command.CommandText = $"select id,title,description,price,stock_quantity,sku,section_id,category_id,custom_category_id,status,version,delivery_terms,cancellation_terms,return_terms,created_at,updated_at from app.product_listing where id=@id and seller_profile_id=@seller and store_id=@store {(lockRow ? "for update" : "")};";
            command.Parameters.AddWithValue("id", id); command.Parameters.AddWithValue("seller", seller.SellerId); command.Parameters.AddWithValue("store", seller.StoreId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken); if (!await reader.ReadAsync(cancellationToken)) return null;
            row = new(reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetDecimal(3), reader.GetInt32(4), reader.IsDBNull(5) ? null : reader.GetString(5), reader.IsDBNull(6) ? null : reader.GetGuid(6), reader.IsDBNull(7) ? null : reader.GetGuid(7), reader.IsDBNull(8) ? null : reader.GetGuid(8), reader.GetString(9), reader.GetInt32(10), reader.IsDBNull(11) ? null : reader.GetString(11), reader.IsDBNull(12) ? null : reader.GetString(12), reader.IsDBNull(13) ? null : reader.GetString(13), reader.GetDateTime(14), reader.GetDateTime(15));
        }
        var attributes = new List<ProductAttributeResponse>();
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction; command.CommandText = "select standard_attribute_id,custom_attribute_id,value::text,definition_key,definition_label,definition_type,definition_unit from app.product_attribute_value where listing_id=@id order by definition_label,id;"; command.Parameters.AddWithValue("id", id);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken); while (await reader.ReadAsync(cancellationToken)) { using var json = JsonDocument.Parse(reader.GetString(2)); attributes.Add(new(reader.IsDBNull(0) ? null : reader.GetGuid(0), reader.IsDBNull(1) ? null : reader.GetGuid(1), json.RootElement.Clone(), reader.GetString(3), reader.GetString(4), reader.GetString(5), reader.IsDBNull(6) ? null : reader.GetString(6))); }
        }
        var media = new List<ProductMediaResponse>();
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction; command.CommandText = "select m.id,a.object_path,a.original_filename,a.mime_type,m.sort_order,m.is_primary from app.product_media m join app.uploaded_asset a on a.id=m.asset_id and a.deleted_at is null where m.listing_id=@id order by m.sort_order,m.id;"; command.Parameters.AddWithValue("id", id);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken); while (await reader.ReadAsync(cancellationToken)) media.Add(new(reader.GetGuid(0), reader.GetString(1), reader.IsDBNull(2) ? null : reader.GetString(2), reader.GetString(3), reader.GetInt32(4), reader.GetBoolean(5)));
        }
        return new(row.Id,row.Title,row.Description,row.Price,row.Quantity,row.Sku,row.SectionId,row.StandardCategoryId,row.CustomCategoryId,row.Status,row.Version,row.Delivery,row.Cancellation,row.Returns,row.CreatedAt,row.UpdatedAt,attributes.ToArray(),media.ToArray());
    }

    private static async Task<ProductQualityResponse> Assess(NpgsqlConnection connection, NpgsqlTransaction? transaction,
        ProductResponse product, CancellationToken cancellationToken)
    {
        long required; long complete;
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction; command.CommandText = """
                with d as (select x.id,true standard,x.is_required from ref.category_attribute_definition x join ref.category c on c.id=@category where x.category_id in(c.id,c.parent_id) and x.is_active union all select x.id,false,x.is_required from app.seller_custom_attribute_definition x where ((@category is not null and x.category_id=@category) or (@custom is not null and x.custom_category_id=@custom)) and x.is_active)
                select count(*) filter(where d.is_required),count(*) filter(where d.is_required and v.id is not null) from d left join app.product_attribute_value v on v.listing_id=@listing and ((d.standard and v.standard_attribute_id=d.id) or (not d.standard and v.custom_attribute_id=d.id));
                """;
            command.Parameters.AddWithValue("listing", product.Id); AddNullable(command, "category", NpgsqlDbType.Uuid, product.StandardCategoryId); AddNullable(command, "custom", NpgsqlDbType.Uuid, product.CustomCategoryId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken); await reader.ReadAsync(cancellationToken); required = reader.GetInt64(0); complete = reader.GetInt64(1);
        }
        var errors = new List<string>();
        if (product.Title.Trim().Length < 3) errors.Add("Use a title of at least 3 characters."); if (product.Description.Trim().Length < 20) errors.Add("Describe the product in at least 20 characters."); if (product.Price <= 0) errors.Add("Enter a price greater than zero."); if (product.Quantity < 1) errors.Add("Stock must be at least one before publishing.");
        if (product.Media.Length < 1) errors.Add("Add at least one product image."); else if (product.Media.Count(x => x.IsPrimary) != 1 || !product.Media.OrderBy(x => x.SortOrder).First().IsPrimary) errors.Add("Choose one front image for the listing.");
        if (complete < required) errors.Add($"Complete {required - complete} required attribute(s)."); if (string.IsNullOrWhiteSpace(product.Delivery)) errors.Add("Add delivery information."); if (string.IsNullOrWhiteSpace(product.Cancellation)) errors.Add("Add a cancellation policy."); if (string.IsNullOrWhiteSpace(product.Returns)) errors.Add("Add a return policy.");
        var total = 8 + (int)required; var score = (int)Math.Round(100d * Math.Max(0, total - errors.Count) / Math.Max(1, total));
        return new(score, errors.Count == 0, errors.ToArray(), product.Media.Length, required, complete);
    }

    private static async Task<bool> Exists(NpgsqlConnection connection, NpgsqlTransaction transaction, SellerContext seller,
        Guid id, CancellationToken cancellationToken)
    { await using var command = connection.CreateCommand(); command.Transaction = transaction; command.CommandText = "select exists(select 1 from app.product_listing where id=@id and seller_profile_id=@seller and store_id=@store);"; command.Parameters.AddWithValue("id", id); command.Parameters.AddWithValue("seller", seller.SellerId); command.Parameters.AddWithValue("store", seller.StoreId); return await command.ExecuteScalarAsync(cancellationToken) is true; }

    private static async Task NormalizeMedia(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid listingId,
        CancellationToken cancellationToken)
    {
        await using (var offset = connection.CreateCommand())
        {
            offset.Transaction = transaction;
            offset.CommandText = "update app.product_media set sort_order=sort_order+1000,is_primary=false where listing_id=@listing;";
            offset.Parameters.AddWithValue("listing", listingId);
            await offset.ExecuteNonQueryAsync(cancellationToken);
        }
        await using var normalize = connection.CreateCommand();
        normalize.Transaction = transaction;
        normalize.CommandText = """
            with ordered as (
              select id,row_number() over(order by sort_order,id)-1 position
              from app.product_media where listing_id=@listing
            )
            update app.product_media media
            set sort_order=ordered.position,is_primary=ordered.position=0
            from ordered where media.id=ordered.id;
            """;
        normalize.Parameters.AddWithValue("listing", listingId);
        await normalize.ExecuteNonQueryAsync(cancellationToken);
    }

    private static IResult Bad(string error) => Results.BadRequest(new { error });
    private static string Slug(string value) => Regex.Replace(value.Trim().ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static void AddNullable(NpgsqlCommand command, string name, NpgsqlDbType type, object? value) { var p = command.Parameters.Add(name, type); p.Value = value ?? DBNull.Value; }

    private readonly record struct SellerContext(Guid UserId, Guid SellerId, Guid StoreId);
    private sealed record ProductRow(Guid Id,string Title,string Description,decimal Price,int Quantity,string? Sku,Guid? SectionId,Guid? StandardCategoryId,Guid? CustomCategoryId,string Status,int Version,string? Delivery,string? Cancellation,string? Returns,DateTime CreatedAt,DateTime UpdatedAt);
    private sealed record ValidatedAttribute(Guid? StandardId,Guid? CustomId,string Key,string Label,string Type,string? Unit,JsonElement Value);
    public sealed record ProductWriteRequest(Guid ClientId,string Title,string Description,decimal Price,int Quantity,string? Sku,Guid? SectionId,Guid? StandardCategoryId,Guid? CustomCategoryId,string? Delivery,string? Cancellation,string? Returns,int Version,ProductAttributeWriteRequest[] Attributes);
    public sealed record ProductAttributeWriteRequest(Guid? StandardAttributeId,Guid? CustomAttributeId,JsonElement Value);
    public sealed record PublishRequest(int Version);
    public sealed record PriceUpdate(decimal Price,int Version);
    public sealed record QuantityUpdate(int Quantity,int Version);
    public sealed record SectionUpdate(Guid? SectionId,int Version);
    public sealed record StatusUpdate(string Status,int Version);
    public sealed record ProductMediaRequest(string ObjectPath,string? OriginalFilename);
    public sealed record ProductMediaOrderRequest(Guid[] MediaIds);
    public sealed record ProductResponse(Guid Id,string Title,string Description,decimal Price,int Quantity,string? Sku,Guid? SectionId,Guid? StandardCategoryId,Guid? CustomCategoryId,string Status,int Version,string? Delivery,string? Cancellation,string? Returns,DateTime CreatedAt,DateTime UpdatedAt,ProductAttributeResponse[] Attributes,ProductMediaResponse[] Media);
    public sealed record ProductAttributeResponse(Guid? StandardAttributeId,Guid? CustomAttributeId,JsonElement Value,string Key,string Label,string Type,string? Unit);
    public sealed record ProductMediaResponse(Guid Id,string ObjectPath,string? OriginalFilename,string MimeType,int SortOrder,bool IsPrimary);
    public sealed record ProductQualityResponse(int Score,bool CanPublish,string[] BlockingErrors,int ImageCount,long RequiredAttributeCount,long CompletedRequiredAttributeCount);
}
