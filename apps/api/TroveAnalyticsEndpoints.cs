using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

public static class TroveAnalyticsEndpoints
{
    public static IEndpointRouteBuilder MapTroveAnalyticsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/analytics/trove");
        group.MapGet("/browse", BrowseAsync);
        group.MapGet("/products/{identifier}", ProductAsync);
        app.MapGet("/api/seller/trove/dashboard/analytics", SellerDashboardAsync)
            .RequireAuthorization().RequireRateLimiting(AnalyticsRateLimiting.Policy);
        app.MapPost("/api/seller/trove/import-quality", ImportQualityAsync)
            .RequireAuthorization().RequireRateLimiting("seller");
        app.MapGet("/api/seller/trove/orders/analytics", OrderAnalysisAsync)
            .RequireAuthorization().RequireRateLimiting(AnalyticsRateLimiting.Policy);
        app.MapGet("/api/seller/trove/returns/analytics", ReturnAnalysisAsync)
            .RequireAuthorization().RequireRateLimiting(AnalyticsRateLimiting.Policy);
        return app;
    }

    private static async Task<IResult> ReturnAnalysisAsync(HttpRequest request,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase database,IHttpClientFactory clients,
        IConfiguration configuration,CancellationToken ct)
    {
        var seller=await TroveProductEndpoints.ResolveSeller(principal,profiles,database,ct);
        if(seller.Error is not null)return seller.Error;
        var reason=request.Query["reason"].ToString().Trim();
        var fromText=request.Query["from"].ToString();var toText=request.Query["to"].ToString();
        var validReasons=new HashSet<string>{"","wrong_size","compatibility_problem","description_mismatch",
            "wrong_product","damaged_product","quality_issue","missing_feature","changed_mind","other"};
        if(!validReasons.Contains(reason)||fromText.Length>0&&!DateOnly.TryParse(fromText,out _)||
            toText.Length>0&&!DateOnly.TryParse(toText,out _))
            return Results.BadRequest(new{error="Invalid return-analysis filters."});
        var from=fromText.Length>0?DateOnly.Parse(fromText):(DateOnly?)null;
        var to=toText.Length>0?DateOnly.Parse(toText):(DateOnly?)null;
        if(from>to)return Results.BadRequest(new{error="End date must not precede start date."});
        await using var connection=await database.DataSource!.OpenObservedConnectionAsync(ct);
        var completed=new List<object>();
        await using(var command=new NpgsqlCommand("""
            SELECT DISTINCT o.id,i.category_name_snapshot
            FROM app.sales_order o JOIN app.sales_order_item i ON i.order_id=o.id
            WHERE o.store_id=@store AND o.completed_at IS NOT NULL
              AND o.status IN ('completed','return_requested','return_approved','return_rejected','returned')
              AND (@from IS NULL OR o.completed_at>=@from)
              AND (@to IS NULL OR o.completed_at<@to + interval '1 day')
            ORDER BY o.id,i.category_name_snapshot LIMIT 20000
            """,connection))
        {
            command.Parameters.AddWithValue("store",seller.Value!.Value.StoreId);
            command.Parameters.Add("from",NpgsqlDbType.Date).Value=(object?)from??DBNull.Value;
            command.Parameters.Add("to",NpgsqlDbType.Date).Value=(object?)to??DBNull.Value;
            await using var reader=await command.ExecuteReaderAsync(ct);
            while(await reader.ReadAsync(ct))completed.Add(new{order_id=reader.GetGuid(0).ToString(),
                category=reader.IsDBNull(1)?"Uncategorized":reader.GetString(1)});
        }
        var returns=new List<object>();
        await using(var command=new NpgsqlCommand("""
            SELECT rr.id,rr.order_id,rr.order_item_id,rr.reason_code,rr.status,rr.requested_at,
                   COALESCE(i.category_name_snapshot,'Uncategorized'),i.listing_id
            FROM app.return_request rr JOIN app.sales_order o ON o.id=rr.order_id
            JOIN app.sales_order_item i ON i.id=rr.order_item_id
            WHERE o.store_id=@store AND (@reason='' OR rr.reason_code=@reason)
              AND (@from IS NULL OR rr.requested_at>=@from)
              AND (@to IS NULL OR rr.requested_at<@to + interval '1 day')
            ORDER BY rr.requested_at DESC,rr.id DESC LIMIT 20000
            """,connection))
        {
            command.Parameters.AddWithValue("store",seller.Value!.Value.StoreId);
            command.Parameters.AddWithValue("reason",reason);
            command.Parameters.Add("from",NpgsqlDbType.Date).Value=(object?)from??DBNull.Value;
            command.Parameters.Add("to",NpgsqlDbType.Date).Value=(object?)to??DBNull.Value;
            await using var reader=await command.ExecuteReaderAsync(ct);
            while(await reader.ReadAsync(ct))returns.Add(new{id=reader.GetGuid(0).ToString(),
                order_id=reader.GetGuid(1).ToString(),item_id=reader.GetGuid(2).ToString(),
                reason=reader.GetString(3),status=reader.GetString(4),
                requested_at=reader.GetDateTime(5).ToUniversalTime().ToString("O"),
                category=reader.GetString(6),product_id=reader.IsDBNull(7)?null:reader.GetGuid(7).ToString()});
        }
        await connection.DisposeAsync();
        return await ForwardAsync(clients,configuration,"/v1/trove/return-analysis",
            new{completed_orders=completed,returns},ct);
    }

    private sealed record ImportQualityPayload(JsonElement Rows, string? IdentifierColumn, string[] ValidationStatuses, string[]? NumericColumns);

    private static async Task<IResult> OrderAnalysisAsync(
        ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database,
        IHttpClientFactory clients, IConfiguration configuration, CancellationToken ct)
    {
        var seller = await TroveProductEndpoints.ResolveSeller(principal, profiles, database, ct);
        if (seller.Error is not null) return seller.Error;
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command = new NpgsqlCommand("""
            SELECT o.id,o.placed_at,o.status,o.total,COALESCE(sum(i.quantity),0)
            FROM app.sales_order o LEFT JOIN app.sales_order_item i ON i.order_id=o.id
            WHERE o.store_id=@store
            GROUP BY o.id ORDER BY o.placed_at DESC,o.id DESC LIMIT 20000
            """, connection);
        command.Parameters.AddWithValue("store", seller.Value!.Value.StoreId);
        var orders = new List<object>();
        await using (var reader = await command.ExecuteReaderAsync(ct))
            while (await reader.ReadAsync(ct))
                orders.Add(new { id=reader.GetGuid(0).ToString(),
                    placed_at=reader.GetDateTime(1).ToUniversalTime().ToString("O"),
                    status=reader.GetString(2),total=reader.GetDecimal(3),quantity=reader.GetInt64(4) });
        await command.DisposeAsync();
        await connection.DisposeAsync();
        return await ForwardAsync(clients, configuration, "/v1/trove/order-analysis", new { orders }, ct);
    }

    private static async Task<IResult> ImportQualityAsync(
        ClaimsPrincipal user, ProfileStore profiles, IHttpClientFactory clients,
        IConfiguration configuration, ImportQualityPayload payload, CancellationToken cancellationToken)
    {
        var profile = await profiles.EnsureAsync(user, cancellationToken);
        if (profile is null) return Results.Unauthorized();
        if (profile.Status is "suspended" or "deleted" || !profile.SellerAccess.HasSellerWorkspace)
            return Results.Forbid();
        if (payload.Rows.ValueKind != JsonValueKind.Array || payload.Rows.GetArrayLength() > 500 ||
            payload.ValidationStatuses.Length > 500 || payload.IdentifierColumn?.Length > 120 ||
            payload.NumericColumns?.Length > 20 || payload.NumericColumns?.Any(column => column.Length > 120) is true)
            return Results.BadRequest(new { error = "Invalid import dataset." });
        return await ForwardAsync(clients, configuration, "/v1/trove/import-quality", new {
            rows = payload.Rows,
            identifier_column = payload.IdentifierColumn,
            validation_statuses = payload.ValidationStatuses,
            numeric_columns = payload.NumericColumns ?? [],
        }, cancellationToken);
    }

    private static async Task<IResult> SellerDashboardAsync(
        ClaimsPrincipal user, ProfileStore profiles, ConflumixDatabase database,
        IHttpClientFactory clients, IConfiguration configuration, DateTimeOffset? from,
        DateTimeOffset? to, string? category, CancellationToken cancellationToken)
    {
        var profile = await profiles.EnsureAsync(user, cancellationToken);
        if (profile is null) return Results.Unauthorized();
        if (profile.Status is "suspended" or "deleted") return Results.Forbid();
        if (!profile.SellerAccess.HasSellerWorkspace) return Results.Forbid();
        if (database.DataSource is null) return Unavailable("database_unavailable");
        if (from > to || (from is not null && to is not null && to - from > TimeSpan.FromDays(731)) || category?.Length > 120)
            return Results.BadRequest(new { status = "invalid_request", error = "Invalid dashboard filters." });

        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        Guid storeId;
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT store.id
                FROM app.store AS store
                JOIN app.seller_profile AS seller ON seller.id = store.seller_profile_id
                JOIN app.seller_participation AS participation
                  ON participation.seller_profile_id = seller.id AND participation.mode = 'trove'
                WHERE seller.user_id = @user_id AND store.mode = 'trove'
                  AND store.status IN ('draft','active')
                  AND participation.status IN ('onboarding','active')
                  AND seller.identity_status IN ('profile_complete','pending_review','accepted')
                LIMIT 1;
                """;
            command.Parameters.AddWithValue("user_id", profile.AccountId);
            if (await command.ExecuteScalarAsync(cancellationToken) is not Guid ownedStoreId) return Results.Forbid();
            storeId = ownedStoreId;
        }

        var orders = new List<object>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT DISTINCT orders.id, orders.status, orders.total, orders.placed_at
                FROM app.sales_order AS orders
                WHERE orders.store_id = @store_id
                  AND (@from IS NULL OR orders.placed_at >= @from)
                  AND (@to IS NULL OR orders.placed_at < @to + interval '1 day')
                  AND (@category IS NULL OR EXISTS (
                    SELECT 1 FROM app.sales_order_item AS item
                    WHERE item.order_id = orders.id AND item.category_name_snapshot = @category))
                ORDER BY orders.placed_at, orders.id;
                """;
            AddDashboardParameters(command, storeId, from, to, category);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                orders.Add(new { id = reader.GetGuid(0).ToString(), status = reader.GetString(1),
                    total = reader.GetDecimal(2), placed_at = reader.GetFieldValue<DateTime>(3).ToUniversalTime() });
        }

        var items = new List<object>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT DISTINCT item.id, item.order_id, item.listing_id,
                       COALESCE(item.category_name_snapshot, category.name, 'Unknown'), item.quantity
                FROM app.sales_order_item AS item
                JOIN app.sales_order AS orders ON orders.id = item.order_id AND orders.store_id = @store_id
                LEFT JOIN app.product_listing AS listing ON listing.id = item.listing_id
                LEFT JOIN ref.category AS category ON category.id = listing.category_id
                WHERE (@from IS NULL OR orders.placed_at >= @from)
                  AND (@to IS NULL OR orders.placed_at < @to + interval '1 day')
                  AND (@category IS NULL OR COALESCE(item.category_name_snapshot, category.name) = @category)
                ORDER BY item.id;
                """;
            AddDashboardParameters(command, storeId, from, to, category);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                items.Add(new { id = reader.GetGuid(0).ToString(), order_id = reader.GetGuid(1).ToString(),
                    listing_id = reader.IsDBNull(2) ? null : reader.GetGuid(2).ToString(), category = reader.GetString(3),
                    quantity = reader.GetInt32(4) });
        }

        var products = new List<object>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT listing.id, listing.status,
                  coalesce((SELECT sum(v.stock_quantity)::integer FROM app.listing_variant v
                    WHERE v.listing_id=listing.id AND v.is_active HAVING count(*)>0),listing.stock_quantity), category.name
                FROM app.product_listing AS listing
                JOIN ref.category AS category ON category.id = listing.category_id
                WHERE listing.store_id = @store_id AND (@category IS NULL OR category.name = @category)
                ORDER BY listing.id;
                """;
            command.Parameters.AddWithValue("store_id", storeId);
            AddNullable(command, "category", NpgsqlDbType.Text, category?.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                products.Add(new { id = reader.GetGuid(0).ToString(), status = reader.GetString(1),
                    stock_quantity = reader.IsDBNull(2) ? (int?)null : reader.GetInt32(2), category = reader.GetString(3) });
        }

        var returns = new List<object>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT DISTINCT request.id, request.order_id, request.status
                FROM app.return_request AS request
                JOIN app.sales_order AS orders ON orders.id = request.order_id AND orders.store_id = @store_id
                WHERE (@from IS NULL OR orders.placed_at >= @from)
                  AND (@to IS NULL OR orders.placed_at < @to + interval '1 day')
                  AND (@category IS NULL OR EXISTS (
                    SELECT 1 FROM app.sales_order_item AS item
                    WHERE item.id = request.order_item_id AND item.category_name_snapshot = @category))
                ORDER BY request.id;
                """;
            AddDashboardParameters(command, storeId, from, to, category);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                returns.Add(new { id = reader.GetGuid(0).ToString(), order_id = reader.GetGuid(1).ToString(), status = reader.GetString(2) });
        }

        await connection.DisposeAsync();
        return await ForwardAsync(clients, configuration, "/v1/trove/seller-dashboard-analysis", new {
            orders, items, products, returns,
            filters = new { from = from?.ToString("O"), to = to?.ToString("O"), category = category?.Trim() }
        }, cancellationToken);
    }

    private static void AddDashboardParameters(NpgsqlCommand command, Guid storeId, DateTimeOffset? from,
        DateTimeOffset? to, string? category)
    {
        command.Parameters.AddWithValue("store_id", storeId);
        AddNullable(command, "from", NpgsqlDbType.TimestampTz, from);
        AddNullable(command, "to", NpgsqlDbType.TimestampTz, to);
        AddNullable(command, "category", NpgsqlDbType.Text, category?.Trim());
    }

    private static async Task<IResult> BrowseAsync(
        string? q, string? category, decimal? min, decimal? max, string? availability,
        string? seller, string? locality, string? attribute, HttpRequest request, ConflumixDatabase database, IHttpClientFactory clients,
        IConfiguration configuration, CancellationToken cancellationToken)
    {
        if (database.DataSource is null) return Unavailable("database_unavailable");
        if (min < 0 || max < 0 || min > max || availability is not (null or "in-stock" or "out-of-stock") ||
            new[] { q, category, seller, locality, attribute }.Any(value => value?.Length > 120))
            return Results.BadRequest(new { status = "invalid_request", error = "Invalid analytical filters." });

        const string sql = """
            WITH RECURSIVE category_tree AS (
              SELECT id FROM ref.category WHERE mode='trove' AND is_active AND name=@category
              UNION ALL SELECT child.id FROM ref.category child JOIN category_tree parent ON child.parent_id=parent.id
              WHERE child.mode='trove' AND child.is_active
            )
            SELECT listing.id, COALESCE(offer.price,listing.price), COALESCE(category.name,custom.name),
                   listing.status='published' AND coalesce(variant_stock.quantity,listing.stock_quantity) > 0
            FROM app.product_listing listing
            LEFT JOIN ref.category category ON category.id = listing.category_id AND category.mode = 'trove' AND category.is_active
            LEFT JOIN app.seller_custom_category custom ON custom.id=listing.custom_category_id AND custom.is_active
            LEFT JOIN ref.locality locality ON locality.id = listing.locality_id
            LEFT JOIN LATERAL (SELECT sum(v.stock_quantity)::integer AS quantity FROM app.listing_variant v
              WHERE v.listing_id=listing.id AND v.is_active HAVING count(*)>0) variant_stock ON true
            JOIN app.store store ON store.id = listing.store_id AND store.status='active' AND store.mode='trove'
            JOIN app.seller_participation sp ON sp.seller_profile_id=listing.seller_profile_id
              AND sp.mode='trove' AND sp.status='active'
            LEFT JOIN LATERAL (
              WITH candidate AS (
                SELECT DISTINCT promotion.id,round(case when promotion.discount_type='percentage'
                  then listing.price*(1-promotion.discount_value/100)
                  else listing.price-promotion.discount_value end,0) AS price
                FROM app.promotion promotion JOIN app.promotion_scope scope
                  ON scope.promotion_id=promotion.id AND scope.store_id=listing.store_id
                WHERE promotion.store_id=listing.store_id AND promotion.enabled
                  AND (now() at time zone 'Asia/Karachi')::date between promotion.start_date and promotion.end_date
                  AND (scope.product_listing_id=listing.id OR scope.category_id=listing.category_id)
                  AND listing.price>0 AND (promotion.discount_type<>'fixed' OR promotion.discount_value<listing.price)
              ) SELECT price FROM candidate WHERE (SELECT count(*) FROM candidate)=1
            ) offer ON true
            WHERE listing.status IN ('published','sold_out') AND listing.published_at IS NOT NULL AND listing.price IS NOT NULL AND listing.stock_quantity IS NOT NULL
              AND EXISTS(SELECT 1 FROM app.seller_profile owner_profile JOIN app.app_user owner_account ON owner_account.id=owner_profile.user_id AND owner_account.status='active' WHERE owner_profile.id=listing.seller_profile_id)
              AND (@q IS NULL OR listing.title ILIKE @pattern OR listing.description ILIKE @pattern
                   OR store.name ILIKE @pattern OR category.name ILIKE @pattern OR custom.name ILIKE @pattern
                   OR EXISTS (SELECT 1 FROM app.product_attribute_value a WHERE a.listing_id=listing.id
                       AND (a.definition_label ILIKE @pattern OR a.value::text ILIKE @pattern)))
              AND (@category IS NULL OR listing.category_id IN (SELECT id FROM category_tree) OR custom.name=@category)
              AND (@min IS NULL OR COALESCE(offer.price,listing.price) >= @min)
              AND (@max IS NULL OR COALESCE(offer.price,listing.price) <= @max)
              AND (@availability IS NULL OR (@availability = 'in-stock' AND listing.status='published' AND coalesce(variant_stock.quantity,listing.stock_quantity) > 0)
                OR (@availability = 'out-of-stock' AND (listing.status='sold_out' OR coalesce(variant_stock.quantity,listing.stock_quantity) = 0)))
              AND (@seller IS NULL OR store.name = @seller)
              AND (@locality IS NULL OR locality.name = @locality)
              AND (@attribute IS NULL OR EXISTS (SELECT 1 FROM app.product_attribute_value a
                   WHERE a.listing_id=listing.id AND ((a.value #>> '{}') ILIKE @attribute
                     OR (jsonb_typeof(a.value)='array' AND EXISTS
                       (SELECT 1 FROM jsonb_array_elements_text(a.value) v WHERE v.value ILIKE @attribute)))))
            ORDER BY listing.id
            LIMIT 10000;
            """;
        var records = new List<object>();
        {
            await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
            await using var command = new NpgsqlCommand(GeographicScope.InsertPredicate(sql,"AND (@locality IS NULL OR locality.name = @locality)","listing"), connection);
            command.CommandText=SpecificationRange.Insert(command.CommandText,"AND (@locality IS NULL OR locality.name = @locality)",SpecificationRange.Trove("listing"));
            if(!SpecificationRange.Bind(request.Query,command))return Results.BadRequest(new{error="Invalid numeric specification filter."});
            if(!GeographicScope.Bind(request.Query,command))return Results.BadRequest(new{error="Invalid location identifier."});
            if(!await GeographicScope.Valid(command,cancellationToken))return Results.NotFound(new{error="Unknown or retired location."});
            q = q is null ? null : System.Text.RegularExpressions.Regex.Replace(q.Trim(), @"\s+", " ");
            AddNullable(command, "q", NpgsqlDbType.Text, q);
            AddNullable(command, "pattern", NpgsqlDbType.Text, q is null ? null : "%" + q.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%");
            AddNullable(command, "category", NpgsqlDbType.Text, category?.Trim());
            AddNullable(command, "min", NpgsqlDbType.Numeric, min); AddNullable(command, "max", NpgsqlDbType.Numeric, max);
            AddNullable(command, "availability", NpgsqlDbType.Text, availability); AddNullable(command, "seller", NpgsqlDbType.Text, seller?.Trim());
            AddNullable(command, "locality", NpgsqlDbType.Text, locality?.Trim()); AddNullable(command, "attribute", NpgsqlDbType.Text, attribute?.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                records.Add(new { id = reader.GetGuid(0).ToString(), price = reader.GetDecimal(1), category = reader.GetString(2), available = reader.GetBoolean(3) });
            // Dispose each reader exactly once before returning the connection to
            // the pool. Npgsql can reuse a reader on that connector; a later second
            // disposal must not close a different request's active reader.
        }
        return await ForwardAsync(clients, configuration, "/v1/trove/browse-analysis", new {
            records, filters = new { q, category, min, max, availability, seller, locality, attribute }
        }, cancellationToken);
    }

    private static async Task<IResult> ProductAsync(
        string identifier, ConflumixDatabase database, IHttpClientFactory clients,
        IConfiguration configuration, CancellationToken cancellationToken)
    {
        if (database.DataSource is null) return Unavailable("database_unavailable");
        const string listingSql = """
            SELECT listing.id, listing.title <> '', listing.description <> '', listing.price >= 0,
                   EXISTS(SELECT 1 FROM app.product_attribute_value a WHERE a.listing_id=listing.id),
                   EXISTS(SELECT 1 FROM app.product_media media JOIN app.uploaded_asset asset ON asset.id=media.asset_id
                     AND asset.deleted_at IS NULL AND asset.bucket='product-media' WHERE media.listing_id = listing.id),
                   listing.delivery_terms IS NOT NULL, listing.return_terms IS NOT NULL
            FROM app.product_listing listing
            JOIN app.store store ON store.id = listing.store_id AND store.status='active' AND store.mode='trove'
            JOIN app.seller_participation sp ON sp.seller_profile_id=listing.seller_profile_id
              AND sp.mode='trove' AND sp.status='active'
            WHERE listing.status IN ('published','sold_out')
              AND (listing.slug = @identifier OR listing.id = @listing_id)
            LIMIT 1;
            """;
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        Guid listingId;
        Dictionary<string, bool> fields;
        await using (var command = new NpgsqlCommand(listingSql, connection))
        {
            command.Parameters.AddWithValue("identifier", identifier.Trim());
            AddNullable(command, "listing_id", NpgsqlDbType.Uuid, Guid.TryParse(identifier, out var parsedId) ? parsedId : null);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken)) return Results.NotFound(new { status = "no_data" });
            listingId = reader.GetGuid(0);
            fields = new Dictionary<string, bool> {
                ["title"] = reader.GetBoolean(1), ["description"] = reader.GetBoolean(2), ["price"] = reader.GetBoolean(3),
                ["specifications"] = reader.GetBoolean(4), ["media"] = reader.GetBoolean(5),
                ["deliveryTerms"] = reader.GetBoolean(6), ["returnTerms"] = reader.GetBoolean(7)
            };
        }
        const string evidenceSql = """
            SELECT review.rating, NULL::text
            FROM app.review review
            WHERE review.product_listing_id = @listing AND review.mode = 'trove' AND review.status = 'published'
            UNION ALL
            SELECT NULL::smallint, request.reason_code
            FROM app.return_request request
            JOIN app.sales_order_item item ON item.id = request.order_item_id
            WHERE item.listing_id = @listing AND request.status IN ('approved', 'completed');
            """;
        var ratings = new List<int>(); var reasons = new List<string>();
        await using (var command = new NpgsqlCommand(evidenceSql, connection))
        {
            command.Parameters.AddWithValue("listing", listingId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken)) {
                if (!reader.IsDBNull(0)) ratings.Add(reader.GetInt16(0));
                if (!reader.IsDBNull(1)) reasons.Add(reader.GetString(1));
            }
        }
        await connection.DisposeAsync();
        return await ForwardAsync(clients, configuration, "/v1/trove/product-analysis", new {
            product_id = listingId, applicable_fields = fields, ratings, return_reasons = reasons
        }, cancellationToken);
    }

    internal static async Task<IResult> ForwardAsync(IHttpClientFactory clients, IConfiguration configuration, string path, object payload, CancellationToken token)
    {
        var options = configuration.GetSection(AnalyticsOptions.SectionName).Get<AnalyticsOptions>() ?? new();
        if (!Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri)) return Unavailable("analytics_not_configured");
        try {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(options.TimeoutSeconds, 2, 30)));
            using var response = await clients.CreateClient(ProductionDeployment.AnalyticsClient).PostAsJsonAsync(new Uri(baseUri, path), payload, timeout.Token);
            if (!response.IsSuccessStatusCode) return Unavailable("analytics_service_error");
            var result = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: timeout.Token);
            return Results.Json(result);
        } catch (Exception error) when (error is HttpRequestException or TaskCanceledException or JsonException) {
            return Unavailable("analytics_service_unavailable");
        }
    }

    private static IResult Unavailable(string reason) => Results.Json(new { status = "unavailable", reason }, statusCode: StatusCodes.Status503ServiceUnavailable);
    private static void AddNullable(NpgsqlCommand command, string name, NpgsqlDbType type, object? value) => command.Parameters.AddWithValue(name, type, value ?? DBNull.Value);
}
