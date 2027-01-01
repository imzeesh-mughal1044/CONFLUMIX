using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

public static partial class SellerCategoryEndpoints
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static void MapSellerCategoryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/seller/trove/categories")
            .RequireAuthorization().RequireRateLimiting("seller");
        group.MapGet("", Get).RequireRateLimiting(AnalyticsRateLimiting.WorkspacePolicy);
        group.MapGet("/status", (HttpContext context,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase database,CancellationToken token)=>GetStatus("trove",context,user,profiles,database,token)).RequireRateLimiting(AnalyticsRateLimiting.WorkspacePolicy);
        group.MapPut("/configuration", Save);
        group.MapGet("/effective/{categoryId:guid}", GetEffective);
        var reuse = app.MapGroup("/api/seller/reuse/categories")
            .RequireAuthorization().RequireRateLimiting("seller");
        reuse.MapGet("", (ClaimsPrincipal user, ProfileStore profiles, ConflumixDatabase database, CancellationToken token) => GetForMode("reuse", user, profiles, database, token)).RequireRateLimiting(AnalyticsRateLimiting.WorkspacePolicy);
        reuse.MapGet("/status", (HttpContext context,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase database,CancellationToken token)=>GetStatus("reuse",context,user,profiles,database,token)).RequireRateLimiting(AnalyticsRateLimiting.WorkspacePolicy);
        reuse.MapPut("/configuration", (CategoryConfigurationInput input, ClaimsPrincipal user, ProfileStore profiles, ConflumixDatabase database, CancellationToken token) => SaveForMode("reuse", input, user, profiles, database, token));
        reuse.MapGet("/effective/{categoryId:guid}", (Guid categoryId, ClaimsPrincipal user, ProfileStore profiles, ConflumixDatabase database, CancellationToken token) => GetEffectiveForMode("reuse", categoryId, user, profiles, database, token));
    }

    private static async Task<IResult> Get(ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
        => await GetForMode("trove", user, profiles, database, cancellationToken);

    private static async Task<IResult> GetForMode(string mode, ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var context = await ResolveSeller(mode, user, profiles, database, cancellationToken);
        if (context.Result is not null) return context.Result;
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(cancellationToken);
        var taxonomy = await ReadTaxonomy(connection, mode, cancellationToken);
        var configuration = await ReadConfiguration(connection, context.Seller!.Value, mode, cancellationToken);
        return Results.Ok(new CategoryConfigurationResponse(taxonomy, configuration));
    }

    private static async Task<IResult> GetStatus(string mode,HttpContext http,ClaimsPrincipal user,
        ProfileStore profiles,ConflumixDatabase database,CancellationToken ct)
    {
        http.Response.Headers.CacheControl="private, no-store";
        if(http.Request.Query.Count!=0)return Results.BadRequest(new{error="Category completion status accepts no query filters."});
        var context=await ResolveSeller(mode,user,profiles,database,ct);
        if(context.Result is not null)return context.Result;
        await using var connection=await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            SELECT version,completed_at FROM app.seller_category_configuration
            WHERE seller_profile_id=@seller AND store_id=@store AND mode=@mode LIMIT 1
            """,connection);
        command.Parameters.AddWithValue("seller",context.Seller!.Value.SellerId);
        command.Parameters.AddWithValue("store",context.Seller.Value.StoreId);
        command.Parameters.AddWithValue("mode",mode);
        await using var reader=await command.ExecuteReaderAsync(ct);
        var found=await reader.ReadAsync(ct);
        return Results.Ok(new{configuration=new{version=found?reader.GetInt32(0):0,completedAt=found&&!reader.IsDBNull(1)?reader.GetDateTime(1):(DateTime?)null}});
    }

    private static async Task<IResult> GetEffective(Guid categoryId, ClaimsPrincipal user,
        ProfileStore profiles, ConflumixDatabase database, CancellationToken cancellationToken)
        => await GetEffectiveForMode("trove", categoryId, user, profiles, database, cancellationToken);

    private static async Task<IResult> GetEffectiveForMode(string mode, Guid categoryId, ClaimsPrincipal user,
        ProfileStore profiles, ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var context = await ResolveSeller(mode, user, profiles, database, cancellationToken);
        if (context.Result is not null) return context.Result;
        var seller = context.Seller!.Value;
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = CategoryInheritance.EffectiveSql;
        command.Parameters.AddWithValue("category_id", categoryId);
        command.Parameters.AddWithValue("mode", mode);
        command.Parameters.AddWithValue("seller_id", seller.SellerId);
        command.Parameters.AddWithValue("store_id", seller.StoreId);
        var attributes = new List<CategoryAttributeDto>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) attributes.Add(ReadAttribute(reader));
        await reader.CloseAsync();
        if(attributes.Count==0){
            await using var valid=new NpgsqlCommand("SELECT EXISTS(SELECT 1 FROM ref.category WHERE id=@id AND mode=@mode AND is_active) OR EXISTS(SELECT 1 FROM app.seller_custom_category c JOIN app.seller_category_configuration cfg ON cfg.id=c.configuration_id WHERE c.id=@id AND c.is_active AND cfg.seller_profile_id=@seller AND cfg.store_id=@store AND cfg.mode=@mode)",connection);
            valid.Parameters.AddWithValue("id",categoryId);valid.Parameters.AddWithValue("mode",mode);valid.Parameters.AddWithValue("seller",seller.SellerId);valid.Parameters.AddWithValue("store",seller.StoreId);
            if(await valid.ExecuteScalarAsync(cancellationToken) is not true)return Results.NotFound();
        }
        return Results.Ok(attributes);
    }

    private static async Task<IResult> Save(CategoryConfigurationInput input, ClaimsPrincipal user,
        ProfileStore profiles, ConflumixDatabase database, CancellationToken cancellationToken)
        => await SaveForMode("trove", input, user, profiles, database, cancellationToken);

    private static async Task<IResult> SaveForMode(string mode, CategoryConfigurationInput input, ClaimsPrincipal user,
        ProfileStore profiles, ConflumixDatabase database, CancellationToken cancellationToken)
    {
        if (input.Version < 0 || input.CategoryIds.Length > 160 || input.AttributeIds.Length > 600 ||
            input.CustomCategories.Length > 60 || input.CustomAttributes.Length > 300)
            return Results.BadRequest(new { error = "The category configuration is too large or invalid." });
        var validationError = ValidateCustom(input);
        if (validationError is not null) return Results.BadRequest(new { error = validationError });
        if (mode == "reuse" && input.CustomCategories.Any(x => x.ParentCategoryId.HasValue || x.ParentCustomCategoryId.HasValue))
            return Results.BadRequest(new { error = "RELAY uses one category per listing and has no subcategories." });
        var context = await ResolveSeller(mode, user, profiles, database, cancellationToken);
        if (context.Result is not null) return context.Result;

        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var seller = context.Seller!.Value;
        var configurationId = await LockConfiguration(connection, transaction, seller, mode, input.Version, cancellationToken);
        if (configurationId is null)
            return Results.Conflict(new { error = "Category settings changed in another session. Refresh and try again." });

        var referencedCategoryIds = input.CategoryIds
            .Concat(input.CustomCategories.Where(x => x.ParentCategoryId.HasValue).Select(x => x.ParentCategoryId!.Value))
            .Concat(input.CustomAttributes.Where(x => x.CategoryId.HasValue).Select(x => x.CategoryId!.Value))
            .Distinct().ToArray();
        if (!await ValidTaxonomyIds(connection, transaction, mode, referencedCategoryIds, input.AttributeIds, cancellationToken))
            return Results.BadRequest(new { error = "One or more category or attribute identifiers are invalid for this marketplace." });
        if (input.Complete && (mode == "trove" ? !await HasSelectedSubcategory(connection, transaction, mode, input.CategoryIds, cancellationToken) : input.CategoryIds.Length == 0))
            return Results.BadRequest(new { error = "Select at least one category before completing setup." });
        if (mode == "reuse" && !await ReuseListingCategoriesRetained(connection, transaction, seller.SellerId, input.CategoryIds, cancellationToken))
            return Results.Conflict(new { error = "A RELAY listing still references a category you removed." });
        if (mode == "reuse" && !await ReuseCustomListingCategoriesRetained(connection, transaction, seller.SellerId, input.CustomCategories.Where(x => x.Id.HasValue).Select(x => x.Id!.Value).ToArray(), cancellationToken))
            return Results.Conflict(new { error = "A RELAY listing still references a custom category you removed." });

        await ReplaceSelections(connection, transaction, configurationId.Value, input, cancellationToken);
        var customResult = await ReplaceCustomDefinitions(connection, transaction, configurationId.Value, mode, input, cancellationToken);
        if (customResult is not null) return Results.Conflict(new { error = customResult });

        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                UPDATE app.seller_category_configuration
                SET completed_at = CASE WHEN @complete THEN coalesce(completed_at, now()) ELSE NULL END,
                    version = version + 1, updated_at = now()
                WHERE id = @id RETURNING version, completed_at, updated_at;
                """;
            command.Parameters.AddWithValue("id", configurationId.Value);
            command.Parameters.AddWithValue("complete", input.Complete);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            await reader.ReadAsync(cancellationToken);
            var response = new SaveCategoryConfigurationResponse(reader.GetInt32(0),
                reader.IsDBNull(1) ? null : reader.GetDateTime(1), reader.GetDateTime(2));
            await reader.DisposeAsync();
            await transaction.CommitAsync(cancellationToken);
            return Results.Ok(response);
        }
    }

    private static async Task<(SellerContext? Seller, IResult? Result)> ResolveSeller(
        string mode, ClaimsPrincipal user, ProfileStore profiles, ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var profile = await profiles.EnsureAsync(user, cancellationToken);
        if (profile is null) return (null, Results.Unauthorized());
        if (profile.Status is "suspended" or "deleted" || !profile.SellerAccess.HasSellerWorkspace)
            return (null, Results.Forbid());
        if (database.DataSource is null) return (null, Unavailable());
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT seller.id, store.id
            FROM app.seller_profile AS seller
            JOIN app.seller_participation AS participation ON participation.seller_profile_id = seller.id
            JOIN app.store AS store ON store.seller_profile_id = seller.id AND store.mode = participation.mode
            WHERE seller.user_id = @user_id AND participation.mode = @mode
              AND participation.status = 'active' AND store.status IN ('draft','active')
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("user_id", profile.AccountId);
        command.Parameters.AddWithValue("mode", mode);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken)
            ? (new SellerContext(reader.GetGuid(0), reader.GetGuid(1)), null)
            : (null, Results.Forbid());
    }

    private static async Task<CategoryDto[]> ReadTaxonomy(NpgsqlConnection connection, string mode, CancellationToken token)
    {
        const string sql = """
            SELECT category.id, category.parent_id, category.name, category.slug,
                   category.sort_order, definition.id, definition.key, definition.label,
                   definition.data_type, definition.unit, definition.is_required,
                   definition.allowed_values, definition.validation, definition.sort_order
            FROM ref.category AS category
            LEFT JOIN ref.category_attribute_definition AS definition
              ON definition.category_id = category.id AND definition.is_active
            WHERE category.mode = @mode AND category.is_active
            ORDER BY category.parent_id NULLS FIRST, category.sort_order, category.name,
                     definition.sort_order, definition.label;
            """;
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("mode", mode);
        await using var reader = await command.ExecuteReaderAsync(token);
        var map = new Dictionary<Guid, MutableCategory>();
        while (await reader.ReadAsync(token))
        {
            var id = reader.GetGuid(0);
            if (!map.TryGetValue(id, out var category))
            {
                category = new MutableCategory(id, reader.IsDBNull(1) ? null : reader.GetGuid(1),
                    reader.GetString(2), reader.GetString(3), reader.GetInt32(4));
                map[id] = category;
            }
            if (!reader.IsDBNull(5)) category.Attributes.Add(ReadAttribute(reader, 5));
        }
        return map.Values.Where(x => x.ParentId is null).OrderBy(x => x.SortOrder)
            .Select(parent => parent.ToDto(map.Values.Where(x => x.ParentId == parent.Id)
                .OrderBy(x => x.SortOrder).Select(x => x.ToDto([])).ToArray())).ToArray();
    }

    private static async Task<SellerCategoryConfigurationDto> ReadConfiguration(NpgsqlConnection connection,
        SellerContext seller, string mode, CancellationToken token)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT configuration.id, configuration.version, configuration.completed_at
            FROM app.seller_category_configuration AS configuration
            WHERE configuration.seller_profile_id = @seller_id AND configuration.store_id = @store_id
              AND configuration.mode = @mode;
            SELECT selection.category_id
            FROM app.seller_category_configuration configuration
            JOIN app.seller_category_selection selection ON selection.configuration_id=configuration.id
            WHERE configuration.seller_profile_id=@seller_id AND configuration.store_id=@store_id AND configuration.mode=@mode;
            SELECT attribute.attribute_id
            FROM app.seller_category_configuration configuration
            JOIN app.seller_attribute_selection attribute ON attribute.configuration_id=configuration.id
            WHERE configuration.seller_profile_id=@seller_id AND configuration.store_id=@store_id AND configuration.mode=@mode;
            """;
        command.Parameters.AddWithValue("seller_id", seller.SellerId);
        command.Parameters.AddWithValue("store_id", seller.StoreId);
        command.Parameters.AddWithValue("mode", mode);
        Guid? id = null; var version = 0; DateTime? completed = null;
        var categories = new HashSet<Guid>(); var attributes = new HashSet<Guid>();
        await using (var reader = await command.ExecuteReaderAsync(token))
        {
            while (await reader.ReadAsync(token))
            {
                id = reader.GetGuid(0); version = reader.GetInt32(1);
                completed = reader.IsDBNull(2) ? null : reader.GetDateTime(2);
            }
            // Independent selections are sets, not a category x attribute join.
            await reader.NextResultAsync(token);
            while(await reader.ReadAsync(token))categories.Add(reader.GetGuid(0));
            await reader.NextResultAsync(token);
            while(await reader.ReadAsync(token))attributes.Add(reader.GetGuid(0));
        }
        if (id is null) return new(0, null, [], [], [], []);
        var customCategories = new List<CustomCategoryDto>();
        var customAttributes = new List<CustomAttributeDto>();
        await using var custom = connection.CreateCommand();
        custom.CommandText = """
            SELECT id, parent_category_id, parent_custom_category_id, name, description, sort_order
            FROM app.seller_custom_category WHERE configuration_id = @id AND is_active ORDER BY sort_order, name;
            SELECT id, category_id, custom_category_id, key, label, data_type, unit, is_required,
                   allowed_values, validation, sort_order
            FROM app.seller_custom_attribute_definition WHERE configuration_id = @id AND is_active
            ORDER BY sort_order, label;
            """;
        custom.Parameters.AddWithValue("id", id.Value);
        await using var customReader = await custom.ExecuteReaderAsync(token);
        while (await customReader.ReadAsync(token)) customCategories.Add(new(customReader.GetGuid(0),
            customReader.IsDBNull(1) ? null : customReader.GetGuid(1), customReader.IsDBNull(2) ? null : customReader.GetGuid(2),
            customReader.GetString(3), customReader.IsDBNull(4) ? null : customReader.GetString(4), customReader.GetInt32(5)));
        await customReader.NextResultAsync(token);
        while (await customReader.ReadAsync(token)) customAttributes.Add(ReadCustomAttribute(customReader));
        return new(version, completed, [.. categories], [.. attributes], [.. customCategories], [.. customAttributes]);
    }

    private static async Task<Guid?> LockConfiguration(NpgsqlConnection connection, NpgsqlTransaction transaction,
        SellerContext seller, string mode, int version, CancellationToken token)
    {
        await using var command = connection.CreateCommand(); command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO app.seller_category_configuration (seller_profile_id, store_id, mode)
            VALUES (@seller_id, @store_id, @mode) ON CONFLICT (seller_profile_id, store_id, mode) DO NOTHING;
            SELECT id FROM app.seller_category_configuration
            WHERE seller_profile_id = @seller_id AND store_id = @store_id AND mode = @mode
              AND version = CASE WHEN @version = 0 THEN 1 ELSE @version END FOR UPDATE;
            """;
        command.Parameters.AddWithValue("seller_id", seller.SellerId);
        command.Parameters.AddWithValue("store_id", seller.StoreId);
        command.Parameters.AddWithValue("mode", mode);
        command.Parameters.AddWithValue("version", version);
        return await command.ExecuteScalarAsync(token) is Guid id ? id : null;
    }

    private static async Task<bool> ValidTaxonomyIds(NpgsqlConnection c, NpgsqlTransaction t,
        string mode, Guid[] categories, Guid[] attributes, CancellationToken token)
    {
        await using var command = c.CreateCommand(); command.Transaction = t;
        command.CommandText = """
            SELECT (SELECT count(*) FROM ref.category WHERE id = ANY(@categories) AND mode = @mode AND is_active),
                   (SELECT count(*) FROM ref.category_attribute_definition AS attribute
                    JOIN ref.category AS category ON category.id = attribute.category_id
                    WHERE attribute.id = ANY(@attributes) AND attribute.is_active
                      AND category.id = ANY(@categories)
                      AND category.mode = @mode AND category.is_active),
                   NOT EXISTS (
                       SELECT 1 FROM ref.category child
                       WHERE child.id = ANY(@categories) AND child.parent_id IS NOT NULL
                         AND NOT (child.parent_id = ANY(@categories))
                   );
            """;
        command.Parameters.AddWithValue("categories", categories.Distinct().ToArray());
        command.Parameters.AddWithValue("mode", mode);
        command.Parameters.AddWithValue("attributes", attributes.Distinct().ToArray());
        await using var reader = await command.ExecuteReaderAsync(token); await reader.ReadAsync(token);
        return reader.GetInt64(0) == categories.Distinct().Count() &&
            reader.GetInt64(1) == attributes.Distinct().Count() && reader.GetBoolean(2);
    }

    private static async Task<bool> HasSelectedSubcategory(NpgsqlConnection c, NpgsqlTransaction t,
        string mode, Guid[] categories, CancellationToken token)
    {
        await using var command = c.CreateCommand(); command.Transaction = t;
        command.CommandText = "SELECT EXISTS (SELECT 1 FROM ref.category WHERE id = ANY(@ids) AND mode=@mode AND parent_id IS NOT NULL AND is_active);";
        command.Parameters.AddWithValue("ids", categories);
        command.Parameters.AddWithValue("mode", mode);
        return (bool)(await command.ExecuteScalarAsync(token))!;
    }

    private static async Task ReplaceSelections(NpgsqlConnection c, NpgsqlTransaction t, Guid id,
        CategoryConfigurationInput input, CancellationToken token)
    {
        await using var command = c.CreateCommand(); command.Transaction = t;
        command.CommandText = """
            DELETE FROM app.seller_category_selection WHERE configuration_id = @id;
            INSERT INTO app.seller_category_selection (configuration_id, category_id)
            SELECT @id, value FROM unnest(@categories::uuid[]) value ON CONFLICT DO NOTHING;
            DELETE FROM app.seller_attribute_selection WHERE configuration_id = @id;
            INSERT INTO app.seller_attribute_selection (configuration_id, attribute_id)
            SELECT @id, value FROM unnest(@attributes::uuid[]) value ON CONFLICT DO NOTHING;
            """;
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("categories", input.CategoryIds.Distinct().ToArray());
        command.Parameters.AddWithValue("attributes", input.AttributeIds.Distinct().ToArray());
        await command.ExecuteNonQueryAsync(token);
    }

    private static async Task<bool> ReuseListingCategoriesRetained(NpgsqlConnection c, NpgsqlTransaction t,
        Guid sellerId, Guid[] categories, CancellationToken token)
    {
        await using var command = c.CreateCommand(); command.Transaction = t;
        command.CommandText = """
            SELECT NOT EXISTS (SELECT 1 FROM app.reuse_listing listing
                WHERE listing.seller_profile_id = @seller_id
                  AND NOT (listing.category_id = ANY(@categories)));
            """;
        command.Parameters.AddWithValue("seller_id", sellerId);
        command.Parameters.AddWithValue("categories", categories);
        return (bool)(await command.ExecuteScalarAsync(token))!;
    }

    private static async Task<bool> ReuseCustomListingCategoriesRetained(NpgsqlConnection c, NpgsqlTransaction t,
        Guid sellerId, Guid[] categories, CancellationToken token)
    {
        await using var command = c.CreateCommand(); command.Transaction = t;
        command.CommandText = "select not exists(select 1 from app.reuse_listing where seller_profile_id=@seller and custom_category_id is not null and not (custom_category_id=any(@categories)))";
        command.Parameters.AddWithValue("seller", sellerId);
        command.Parameters.AddWithValue("categories", categories);
        return await command.ExecuteScalarAsync(token) is true;
    }

    private static async Task<string?> ReplaceCustomDefinitions(NpgsqlConnection c, NpgsqlTransaction t, Guid id,
        string mode, CategoryConfigurationInput input, CancellationToken token)
    {
        var suppliedAttributeIds = input.CustomAttributes.Where(x => x.Id.HasValue).Select(x => x.Id!.Value).ToArray();
        await using (var guard = c.CreateCommand())
        {
            guard.Transaction = t;
            guard.CommandText = mode == "reuse" ? """
                SELECT custom.label FROM app.seller_custom_attribute_definition custom
                JOIN app.seller_category_configuration config ON config.id = custom.configuration_id
                JOIN app.reuse_listing listing ON listing.category_id = custom.category_id
                  AND listing.seller_profile_id = config.seller_profile_id
                WHERE custom.configuration_id = @id AND custom.is_active
                  AND NOT (custom.id = ANY(@kept)) AND listing.attributes ? custom.key LIMIT 1;
                """ : """
                SELECT custom.label FROM app.seller_custom_attribute_definition custom
                JOIN app.product_listing listing ON listing.category_id = custom.category_id
                WHERE custom.configuration_id = @id AND custom.is_active
                  AND NOT (custom.id = ANY(@kept)) AND listing.attributes ? custom.key LIMIT 1;
                """;
            guard.Parameters.AddWithValue("id", id);
            guard.Parameters.AddWithValue("kept", suppliedAttributeIds);
            if (await guard.ExecuteScalarAsync(token) is string used)
                return $"“{used}” is used by an existing listing and cannot be removed.";
        }
        await using var deactivate = c.CreateCommand(); deactivate.Transaction = t;
        deactivate.CommandText = """
            UPDATE app.seller_custom_category SET is_active = false
            WHERE configuration_id = @id AND NOT (id = ANY(@category_ids));
            UPDATE app.seller_custom_attribute_definition SET is_active = false
            WHERE configuration_id = @id AND NOT (id = ANY(@attribute_ids));
            """;
        deactivate.Parameters.AddWithValue("id", id);
        deactivate.Parameters.AddWithValue("category_ids", input.CustomCategories.Where(x => x.Id.HasValue).Select(x => x.Id!.Value).ToArray());
        deactivate.Parameters.AddWithValue("attribute_ids", suppliedAttributeIds);
        await deactivate.ExecuteNonQueryAsync(token);
        foreach (var category in input.CustomCategories)
        {
            await using var command = c.CreateCommand(); command.Transaction = t;
            command.CommandText = """
                INSERT INTO app.seller_custom_category
                    (id, configuration_id, parent_category_id, parent_custom_category_id, name, description, sort_order, is_active)
                VALUES (coalesce(@id, gen_random_uuid()), @configuration_id, @parent_category_id,
                        @parent_custom_category_id, @name, @description, @sort_order, true)
                ON CONFLICT (id) DO UPDATE SET name=EXCLUDED.name, description=EXCLUDED.description,
                    sort_order=EXCLUDED.sort_order, is_active=true
                WHERE app.seller_custom_category.configuration_id = @configuration_id;
                """;
            command.Parameters.Add("id", NpgsqlDbType.Uuid).Value = (object?)category.Id ?? DBNull.Value;
            command.Parameters.AddWithValue("configuration_id", id);
            command.Parameters.Add("parent_category_id", NpgsqlDbType.Uuid).Value = (object?)category.ParentCategoryId ?? DBNull.Value;
            command.Parameters.Add("parent_custom_category_id", NpgsqlDbType.Uuid).Value = (object?)category.ParentCustomCategoryId ?? DBNull.Value;
            command.Parameters.AddWithValue("name", category.Name.Trim());
            command.Parameters.AddWithValue("description", (object?)category.Description?.Trim() ?? DBNull.Value);
            command.Parameters.AddWithValue("sort_order", category.SortOrder);
            await command.ExecuteNonQueryAsync(token);
        }
        foreach (var attribute in input.CustomAttributes)
        {
            if(attribute.Validation is {} validation&&(validation.ValueKind!=JsonValueKind.Object||validation.GetRawText().Length>20000))return "Use bounded object metadata for custom fields.";
            if(AttributeContract.ValidateDefinition(attribute.Validation?.GetRawText()) is {} typedError)return typedError;
            var normalizedKey = Slug(attribute.Label);
            var valuesJson = attribute.AllowedValues is null ? null : JsonSerializer.Serialize(attribute.AllowedValues, JsonOptions);
            if (attribute.Id.HasValue)
            {
                await using var compatibility = c.CreateCommand(); compatibility.Transaction = t;
                compatibility.CommandText = mode == "reuse" ? """
                    SELECT EXISTS (
                        SELECT 1 FROM app.reuse_listing listing
                        JOIN app.seller_category_configuration config ON config.id = @configuration_id
                        WHERE listing.category_id = custom.category_id
                          AND listing.seller_profile_id = config.seller_profile_id
                          AND listing.attributes ? custom.key
                    ) AND (custom.key <> @key OR custom.data_type <> @data_type
                        OR custom.unit IS DISTINCT FROM @unit
                        OR custom.allowed_values IS DISTINCT FROM @values)
                    FROM app.seller_custom_attribute_definition custom
                    WHERE custom.id = @id AND custom.configuration_id = @configuration_id;
                    """ : """
                    SELECT EXISTS (
                        SELECT 1 FROM app.product_listing listing
                        WHERE listing.category_id = custom.category_id AND listing.attributes ? custom.key
                    ) AND (custom.key <> @key OR custom.data_type <> @data_type
                        OR custom.unit IS DISTINCT FROM @unit
                        OR custom.allowed_values IS DISTINCT FROM @values)
                    FROM app.seller_custom_attribute_definition custom
                    WHERE custom.id = @id AND custom.configuration_id = @configuration_id;
                    """;
                compatibility.Parameters.AddWithValue("id", attribute.Id.Value);
                compatibility.Parameters.AddWithValue("configuration_id", id);
                compatibility.Parameters.AddWithValue("key", normalizedKey);
                compatibility.Parameters.AddWithValue("data_type", attribute.DataType);
                compatibility.Parameters.AddWithValue("unit", (object?)attribute.Unit?.Trim() ?? DBNull.Value);
                compatibility.Parameters.Add("values", NpgsqlDbType.Jsonb).Value = (object?)valuesJson ?? DBNull.Value;
                if (await compatibility.ExecuteScalarAsync(token) is true)
                    return $"“{attribute.Label.Trim()}” is used by an existing listing. Its name, type, unit, and options cannot be changed.";
            }
            await using var command = c.CreateCommand(); command.Transaction = t;
            command.CommandText = """
                INSERT INTO app.seller_custom_attribute_definition
                    (id, configuration_id, category_id, custom_category_id, key, label, data_type,
                     unit, is_required, allowed_values, validation, sort_order, is_active)
                VALUES (coalesce(@id, gen_random_uuid()), @configuration_id, @category_id, @custom_category_id,
                        @key, @label, @data_type, @unit, @required, @values, @validation, @sort_order, true)
                ON CONFLICT (id) DO UPDATE SET key=EXCLUDED.key, label=EXCLUDED.label,
                    data_type=EXCLUDED.data_type, unit=EXCLUDED.unit, is_required=EXCLUDED.is_required,
                    allowed_values=EXCLUDED.allowed_values, validation=EXCLUDED.validation,
                    sort_order=EXCLUDED.sort_order, is_active=true
                WHERE app.seller_custom_attribute_definition.configuration_id = @configuration_id;
                """;
            command.Parameters.Add("id", NpgsqlDbType.Uuid).Value = (object?)attribute.Id ?? DBNull.Value;
            command.Parameters.AddWithValue("configuration_id", id);
            command.Parameters.Add("category_id", NpgsqlDbType.Uuid).Value = (object?)attribute.CategoryId ?? DBNull.Value;
            command.Parameters.Add("custom_category_id", NpgsqlDbType.Uuid).Value = (object?)attribute.CustomCategoryId ?? DBNull.Value;
            command.Parameters.AddWithValue("key", normalizedKey);
            command.Parameters.AddWithValue("label", attribute.Label.Trim());
            command.Parameters.AddWithValue("data_type", attribute.DataType);
            command.Parameters.AddWithValue("unit", (object?)attribute.Unit?.Trim() ?? DBNull.Value);
            command.Parameters.AddWithValue("required", attribute.IsRequired);
            command.Parameters.Add("values", NpgsqlDbType.Jsonb).Value = (object?)valuesJson ?? DBNull.Value;
            command.Parameters.Add("validation", NpgsqlDbType.Jsonb).Value = attribute.Validation is null ? DBNull.Value : JsonSerializer.Serialize(attribute.Validation, JsonOptions);
            command.Parameters.AddWithValue("sort_order", attribute.SortOrder);
            await command.ExecuteNonQueryAsync(token);
        }
        return null;
    }

    private static string? ValidateCustom(CategoryConfigurationInput input)
    {
        var customCategoryIds = input.CustomCategories.Where(x => x.Id.HasValue).Select(x => x.Id!.Value).ToHashSet();
        foreach (var category in input.CustomCategories)
            if (string.IsNullOrWhiteSpace(category.Name) || category.Name.Trim().Length > 80 ||
                (category.ParentCustomCategoryId.HasValue && !customCategoryIds.Contains(category.ParentCustomCategoryId.Value)))
                return "Custom category names must contain 1 to 80 characters.";
        foreach (var group in input.CustomAttributes.GroupBy(x => (x.CategoryId, x.CustomCategoryId)))
            if (group.Select(x => x.Label.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != group.Count())
                return "Custom attribute names must be unique within a category.";
        foreach (var attribute in input.CustomAttributes)
        {
            if (string.IsNullOrWhiteSpace(attribute.Label) || attribute.Label.Trim().Length > 80 ||
                attribute.DataType is not ("text" or "number" or "boolean" or "single_choice" or "multi_choice") ||
                (attribute.CategoryId is null) == (attribute.CustomCategoryId is null) ||
                (attribute.CustomCategoryId.HasValue && !customCategoryIds.Contains(attribute.CustomCategoryId.Value))) return "A custom attribute is invalid.";
            if (attribute.DataType is "single_choice" or "multi_choice")
            {
                var values = attribute.AllowedValues?.Select(x => x.Trim()).Where(x => x.Length > 0).ToArray() ?? [];
                if (values.Length is <2 or >100 || values.Any(v=>v.Length>1000) || values.Distinct(StringComparer.OrdinalIgnoreCase).Count() != values.Length)
                    return "Selection attributes require at least two unique options.";
            }
        }
        return null;
    }

    private static CategoryAttributeDto ReadAttribute(NpgsqlDataReader r, int offset = 0) => new(
        r.GetGuid(offset), r.GetString(offset + 1), r.GetString(offset + 2), r.GetString(offset + 3),
        r.IsDBNull(offset + 4) ? null : r.GetString(offset + 4), r.GetBoolean(offset + 5),
        ReadStringArray(r, offset + 6), ReadJson(r, offset + 7), r.GetInt32(offset + 8),
        offset == 0 ? r.GetString(offset + 9) : "standard");
    private static CustomAttributeDto ReadCustomAttribute(NpgsqlDataReader r) => new(r.GetGuid(0),
        r.IsDBNull(1) ? null : r.GetGuid(1), r.IsDBNull(2) ? null : r.GetGuid(2), r.GetString(3),
        r.GetString(4), r.GetString(5), r.IsDBNull(6) ? null : r.GetString(6), r.GetBoolean(7),
        ReadStringArray(r, 8), ReadJson(r, 9), r.GetInt32(10));
    private static string[]? ReadStringArray(NpgsqlDataReader r, int i) => r.IsDBNull(i)
        ? null : JsonSerializer.Deserialize<string[]>(r.GetString(i), JsonOptions);
    private static JsonElement? ReadJson(NpgsqlDataReader r, int i) => r.IsDBNull(i)
        ? null : JsonSerializer.Deserialize<JsonElement>(r.GetString(i), JsonOptions);
    private static string Slug(string value) => KeyRegex().Replace(value.Trim().ToLowerInvariant(), "_").Trim('_');
    private static IResult Unavailable() => Results.Problem(statusCode: 503,
        title: "Category service unavailable", detail: "The database is not configured.");

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex KeyRegex();
    private readonly record struct SellerContext(Guid SellerId, Guid StoreId);
    private sealed class MutableCategory(Guid id, Guid? parentId, string name, string slug, int sortOrder)
    {
        public Guid Id { get; } = id; public Guid? ParentId { get; } = parentId;
        public string Name { get; } = name; public string Slug { get; } = slug; public int SortOrder { get; } = sortOrder;
        public List<CategoryAttributeDto> Attributes { get; } = [];
        public CategoryDto ToDto(CategoryDto[] children) => new(Id, ParentId, Name, Slug, SortOrder, [.. Attributes], children);
    }
}

public sealed record CategoryConfigurationResponse(CategoryDto[] Taxonomy, SellerCategoryConfigurationDto Configuration);
public sealed record CategoryDto(Guid Id, Guid? ParentId, string Name, string Slug, int SortOrder,
    CategoryAttributeDto[] Attributes, CategoryDto[] Children);
public sealed record CategoryAttributeDto(Guid Id, string Key, string Label, string DataType, string? Unit,
    bool IsRequired, string[]? AllowedValues, JsonElement? Validation, int SortOrder, string Source);
public sealed record SellerCategoryConfigurationDto(int Version, DateTime? CompletedAt, Guid[] CategoryIds,
    Guid[] AttributeIds, CustomCategoryDto[] CustomCategories, CustomAttributeDto[] CustomAttributes);
public sealed record CustomCategoryDto(Guid Id, Guid? ParentCategoryId, Guid? ParentCustomCategoryId,
    string Name, string? Description, int SortOrder);
public sealed record CustomAttributeDto(Guid Id, Guid? CategoryId, Guid? CustomCategoryId, string Key,
    string Label, string DataType, string? Unit, bool IsRequired, string[]? AllowedValues,
    JsonElement? Validation, int SortOrder);
public sealed record CategoryConfigurationInput(int Version, bool Complete, Guid[] CategoryIds,
    Guid[] AttributeIds, CustomCategoryInput[] CustomCategories, CustomAttributeInput[] CustomAttributes);
public sealed record CustomCategoryInput(Guid? Id, Guid? ParentCategoryId, Guid? ParentCustomCategoryId,
    string Name, string? Description, int SortOrder);
public sealed record CustomAttributeInput(Guid? Id, Guid? CategoryId, Guid? CustomCategoryId, string Label,
    string DataType, string? Unit, bool IsRequired, string[]? AllowedValues, JsonElement? Validation, int SortOrder);
public sealed record SaveCategoryConfigurationResponse(int Version, DateTime? CompletedAt, DateTime UpdatedAt);
