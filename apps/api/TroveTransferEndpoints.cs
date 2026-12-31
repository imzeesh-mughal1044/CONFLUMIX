using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

public static class TroveTransferEndpoints
{
    public static void MapTroveTransferEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/seller/trove/transfers").RequireAuthorization().RequireRateLimiting("seller");
        group.MapPost("/imports/preview", PreviewImport);
        group.MapPost("/imports/execute", ExecuteImport);
        group.MapGet("/exports/products.csv", ExportProducts);
    }

    public sealed record ImportRow(int RowNumber, string? Title, string? Description, decimal? Price,
        int? Quantity, string? Sku, Guid? CategoryId,
        TroveProductEndpoints.ProductAttributeWriteRequest[]? Attributes = null);
    public sealed record ImportRequest(Guid OperationId, ImportRow[]? Rows,
        bool ImputeMissingPrice = false, bool ImputeMissingQuantity = false);
    private sealed record CheckedRow(ImportRow Source, string[] Issues, bool Duplicate,
        TroveProductEndpoints.ValidatedAttribute[] Attributes);

    private static async Task<IResult> PreviewImport(ImportRequest request, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, CancellationToken ct)
    {
        var seller = await TroveProductEndpoints.ResolveSeller(principal, profiles, database, ct);
        if (seller.Error is not null) return seller.Error;
        if (request.OperationId == Guid.Empty || request.Rows is null || request.Rows.Length is < 1 or > 500)
            return Results.BadRequest(new { error = "Provide an operation ID and between one and 500 rows." });
        var (imputedRows, imputation, imputationError) = ApplyImputation(request);
        if (imputationError is not null) return Results.BadRequest(new { error = imputationError });
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(ct);
        var checkedRows = await CheckRows(connection, seller.Value!.Value, imputedRows, ct);
        return Results.Ok(new { operationId = request.OperationId, rows = checkedRows.Select(x => new {
            rowNumber = x.Source.RowNumber, status = x.Duplicate ? "duplicate" : x.Issues.Length == 0 ? "valid" : "invalid",
            issues = x.Issues }), ready = checkedRows.Count(x => x.Issues.Length == 0 && !x.Duplicate),
            invalid = checkedRows.Count(x => x.Issues.Length > 0 && !x.Duplicate),
            duplicates = checkedRows.Count(x => x.Duplicate), imputation });
    }

    private static async Task<IResult> ExecuteImport(ImportRequest request, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, CancellationToken ct)
    {
        var seller = await TroveProductEndpoints.ResolveSeller(principal, profiles, database, ct);
        if (seller.Error is not null) return seller.Error;
        if (request.OperationId == Guid.Empty || request.Rows is null || request.Rows.Length is < 1 or > 500)
            return Results.BadRequest(new { error = "Provide an operation ID and between one and 500 rows." });
        var (imputedRows, imputation, imputationError) = ApplyImputation(request);
        if (imputationError is not null) return Results.BadRequest(new { error = imputationError });
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(ct);
        if (!await ImportSchemaReady(connection, ct))
            return Results.Problem(statusCode: 503, title: "The import-draft database migration has not been applied.");
        await using var transaction = await connection.BeginTransactionAsync(ct);
        await TroveProductEndpoints.LockOperation(connection, transaction, request.OperationId, ct);
        await using (var existing = connection.CreateCommand())
        {
            existing.Transaction = transaction;
            existing.CommandText = "select actor_user_id,store_id,status from app.bulk_operation where id=@id for update";
            existing.Parameters.AddWithValue("id", request.OperationId);
            await using var reader = await existing.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
            {
                if (reader.GetGuid(0) != seller.Value!.Value.UserId || reader.GetGuid(1) != seller.Value.Value.StoreId)
                    return Results.Forbid();
                var priorStatus = reader.GetString(2);
                await reader.DisposeAsync();
                await using var ids = connection.CreateCommand();
                ids.Transaction = transaction;
                ids.CommandText = "select id from app.product_listing where import_operation_id=@id order by import_source_row";
                ids.Parameters.AddWithValue("id", request.OperationId);
                var createdIds = new List<Guid>();
                await using var previous = await ids.ExecuteReaderAsync(ct);
                while (await previous.ReadAsync(ct)) createdIds.Add(previous.GetGuid(0));
                return Results.Ok(new { operationId = request.OperationId, alreadyExecuted = true,
                    createdIds, skipped = Array.Empty<object>(), status = priorStatus });
            }
        }
        var rows = await CheckRows(connection, seller.Value!.Value, imputedRows, ct);
        await using (var operation = connection.CreateCommand())
        {
            operation.Transaction = transaction;
            operation.CommandText = "insert into app.bulk_operation(id,actor_user_id,store_id,mode,operation_type,status,parameters,executed_at) values(@id,@actor,@store,'trove','import','completed',@parameters,now())";
            operation.Parameters.AddWithValue("id", request.OperationId);
            operation.Parameters.AddWithValue("actor", seller.Value.Value.UserId);
            operation.Parameters.AddWithValue("store", seller.Value.Value.StoreId);
            operation.Parameters.Add("parameters", NpgsqlDbType.Jsonb).Value = JsonSerializer.Serialize(new { rowCount = rows.Count, imputation });
            await operation.ExecuteNonQueryAsync(ct);
        }
        var created = new List<Guid>();
        var skipped = new List<object>();
        foreach (var item in rows)
        {
            var row = item.Source;
            if (item.Issues.Length != 0 || item.Duplicate)
            {
                skipped.Add(new { rowNumber = row.RowNumber, issues = item.Issues });
                continue;
            }
            var id = Guid.NewGuid();
            await using (var insert = connection.CreateCommand())
            {
                insert.Transaction = transaction;
                insert.CommandText = """
                    insert into app.product_listing(id,store_id,seller_profile_id,category_id,title,slug,description,
                        price,sku,stock_quantity,attributes,status,import_operation_id,import_source_row)
                    values(@id,@store,@seller,@category,@title,@slug,@description,@price,@sku,@quantity,'{}','draft',@operation,@row);
                    """;
                insert.Parameters.AddWithValue("id", id);
                insert.Parameters.AddWithValue("store", seller.Value.Value.StoreId);
                insert.Parameters.AddWithValue("seller", seller.Value.Value.SellerId);
                AddOptional(insert, "category", NpgsqlDbType.Uuid, row.CategoryId);
                insert.Parameters.AddWithValue("title", row.Title!.Trim());
                insert.Parameters.AddWithValue("slug", $"imported-{id:N}");
                insert.Parameters.AddWithValue("description", row.Description?.Trim() ?? "");
                AddOptional(insert, "price", NpgsqlDbType.Numeric, row.Price);
                AddOptional(insert, "sku", NpgsqlDbType.Text, string.IsNullOrWhiteSpace(row.Sku) ? null : row.Sku.Trim());
                AddOptional(insert, "quantity", NpgsqlDbType.Integer, row.Quantity);
                insert.Parameters.AddWithValue("operation", request.OperationId);
                insert.Parameters.AddWithValue("row", row.RowNumber);
                await insert.ExecuteNonQueryAsync(ct);
            }
            await using (var audit = connection.CreateCommand())
            {
                audit.Transaction = transaction;
                audit.CommandText = "insert into app.bulk_operation_item(bulk_operation_id,entity_type,entity_id,after_values,outcome) values(@operation,'product_listing',@id,@after,'applied')";
                audit.Parameters.AddWithValue("operation", request.OperationId);
                audit.Parameters.AddWithValue("id", id);
                audit.Parameters.Add("after", NpgsqlDbType.Jsonb).Value = JsonSerializer.Serialize(new { rowNumber = row.RowNumber, title = row.Title, status = "draft" });
                await audit.ExecuteNonQueryAsync(ct);
            }
            foreach (var attribute in item.Attributes)
            {
                await using var save = connection.CreateCommand();
                save.Transaction = transaction;
                save.CommandText = """
                    insert into app.product_attribute_value(listing_id,standard_attribute_id,custom_attribute_id,
                        value,definition_key,definition_label,definition_type,definition_unit)
                    values(@listing,@standard,@custom,@value,@key,@label,@type,@unit);
                    """;
                save.Parameters.AddWithValue("listing", id);
                AddOptional(save, "standard", NpgsqlDbType.Uuid, attribute.StandardId);
                AddOptional(save, "custom", NpgsqlDbType.Uuid, attribute.CustomId);
                save.Parameters.Add("value", NpgsqlDbType.Jsonb).Value = attribute.Value.GetRawText();
                save.Parameters.AddWithValue("key", attribute.Key);
                save.Parameters.AddWithValue("label", attribute.Label);
                save.Parameters.AddWithValue("type", attribute.Type);
                AddOptional(save, "unit", NpgsqlDbType.Text, attribute.Unit);
                await save.ExecuteNonQueryAsync(ct);
            }
            created.Add(id);
        }
        await using (var update = connection.CreateCommand())
        {
            update.Transaction = transaction;
            update.CommandText = "update app.bulk_operation set status=@status,parameters=@parameters,updated_at=now() where id=@id";
            update.Parameters.AddWithValue("id", request.OperationId);
            update.Parameters.AddWithValue("status", created.Count == 0 ? "failed" : skipped.Count > 0 ? "partially_failed" : "completed");
            update.Parameters.Add("parameters", NpgsqlDbType.Jsonb).Value = JsonSerializer.Serialize(new { rowCount = rows.Count, created = created.Count, skipped = skipped.Count, imputation });
            await update.ExecuteNonQueryAsync(ct);
        }
        await transaction.CommitAsync(ct);
        return Results.Ok(new { operationId = request.OperationId, alreadyExecuted = false, createdIds = created, skipped,
            status = created.Count == 0 ? "failed" : skipped.Count > 0 ? "partial" : "completed" });
    }

    private sealed record ImputationSummary(string Field, string Method, decimal Value, int FilledCount);

    private static (ImportRow[] Rows, ImputationSummary[] Summary, string? Error) ApplyImputation(ImportRequest request)
    {
        var rows = request.Rows!.ToArray();
        var summaries = new List<ImputationSummary>();
        if (request.ImputeMissingPrice)
        {
            var observed = rows.Where(row => row.Price is >= 0 and <= 999999999999.99m)
                .Select(row => row.Price!.Value).Order().ToArray();
            if (observed.Length == 0) return (rows, [], "Price imputation requires at least one observed valid price.");
            var median = decimal.Round(observed[(observed.Length - 1) / 2] / 2m + observed[observed.Length / 2] / 2m,
                2, MidpointRounding.AwayFromZero);
            var count = rows.Count(row => row.Price is null);
            rows = rows.Select(row => row.Price is null ? row with { Price = median } : row).ToArray();
            summaries.Add(new("price", "median", median, count));
        }
        if (request.ImputeMissingQuantity)
        {
            var observed = rows.Where(row => row.Quantity is >= 0 and <= 100000)
                .Select(row => (decimal)row.Quantity!.Value).Order().ToArray();
            if (observed.Length == 0) return (rows, [], "Quantity imputation requires at least one observed valid quantity.");
            var median = decimal.Round(observed[(observed.Length - 1) / 2] / 2m + observed[observed.Length / 2] / 2m,
                0, MidpointRounding.AwayFromZero);
            var count = rows.Count(row => row.Quantity is null);
            rows = rows.Select(row => row.Quantity is null ? row with { Quantity = (int)median } : row).ToArray();
            summaries.Add(new("quantity", "median", median, count));
        }
        return (rows, summaries.ToArray(), null);
    }

    private static async Task<List<CheckedRow>> CheckRows(NpgsqlConnection connection,
        TroveProductEndpoints.SellerContext seller, ImportRow[] source, CancellationToken ct)
    {
        var seenRows = new HashSet<int>();
        var seenSkus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<CheckedRow>(source.Length);
        foreach (var row in source)
        {
            var issues = new List<string>();
            if (row.RowNumber < 2 || !seenRows.Add(row.RowNumber)) issues.Add("Source row numbers must be unique and at least 2.");
            if (string.IsNullOrWhiteSpace(row.Title) || row.Title.Trim().Length > 100) issues.Add("Product name is required and must be at most 100 characters.");
            if (row.Description?.Trim().Length > 5000) issues.Add("Description exceeds 5,000 characters.");
            if (row.Price is < 0 or > 999999999999.99m ||
                row.Price.HasValue && decimal.Round(row.Price.Value, 2) != row.Price.Value)
                issues.Add("Price is outside the supported range or has more than two decimals.");
            if (row.Quantity is < 0 or > 100000) issues.Add("Quantity is outside the supported range.");
            if (row.Sku?.Trim().Length > 80) issues.Add("SKU exceeds 80 characters.");
            var validatedAttributes = new List<TroveProductEndpoints.ValidatedAttribute>();
            if (row.Attributes?.Length > 100) issues.Add("Too many mapped attributes.");
            if (row.Attributes?.Any(attribute => attribute.Value.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null ||
                attribute.Value.GetRawText().Length > 1000) is true)
                issues.Add("A mapped attribute is missing or too large.");
            if (row.Attributes is { Length: > 0 } && row.CategoryId is null)
                issues.Add("Choose a category before mapping typed attributes.");
            else if (row.Attributes is { Length: > 0 and <= 100 } &&
                !issues.Contains("A mapped attribute is missing or too large."))
            {
                var ids = new HashSet<Guid>();
                var reference = new TroveProductEndpoints.ProductWriteRequest(Guid.Empty, row.Title ?? "",
                    row.Description ?? "", row.Price, row.Quantity, row.Sku, null, row.CategoryId,
                    null, null, null, null, 1, row.Attributes);
                foreach (var attribute in row.Attributes)
                {
                    var attributeId = attribute.StandardAttributeId ?? attribute.CustomAttributeId;
                    if (attributeId is null || !ids.Add(attributeId.Value) ||
                        (attribute.StandardAttributeId is null) == (attribute.CustomAttributeId is null))
                    {
                        issues.Add("Mapped attributes must have distinct configured definitions.");
                        break;
                    }
                    var valid = await TroveProductEndpoints.ValidateAttribute(connection, null, seller, reference, attribute, ct);
                    if (valid is null) { issues.Add("A mapped attribute has an invalid definition or value for this category."); break; }
                    validatedAttributes.Add(valid);
                }
            }
            if (new[] { row.Title, row.Description, row.Sku }.Any(value => !string.IsNullOrEmpty(value) && "=+@".Contains(value[0])))
                issues.Add("Formula-like text is not accepted.");
            if (row.CategoryId is { } categoryId)
            {
                await using var category = connection.CreateCommand();
                category.CommandText = """
                    select exists(select 1 from app.seller_category_configuration c
                        join app.seller_category_selection s on s.configuration_id=c.id
                        join ref.category r on r.id=s.category_id
                        where c.seller_profile_id=@seller and c.store_id=@store and c.completed_at is not null
                        and s.category_id=@category and r.mode='trove' and r.is_active);
                    """;
                category.Parameters.AddWithValue("seller", seller.SellerId);
                category.Parameters.AddWithValue("store", seller.StoreId);
                category.Parameters.AddWithValue("category", categoryId);
                if (await category.ExecuteScalarAsync(ct) is not true) issues.Add("Category is not enabled for this store.");
            }
            var duplicate = false;
            if (!string.IsNullOrWhiteSpace(row.Sku))
            {
                var sku = row.Sku.Trim();
                duplicate = !seenSkus.Add(sku);
                await using var check = connection.CreateCommand();
                check.CommandText = "select exists(select 1 from app.product_listing where store_id=@store and lower(sku)=lower(@sku))";
                check.Parameters.AddWithValue("store", seller.StoreId);
                check.Parameters.AddWithValue("sku", sku);
                duplicate |= await check.ExecuteScalarAsync(ct) is true;
                if (duplicate) issues.Add("SKU already exists in this store or import file.");
            }
            result.Add(new CheckedRow(row, issues.ToArray(), duplicate, validatedAttributes.ToArray()));
        }
        return result;
    }

    private static async Task<IResult> ExportProducts(HttpRequest request, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, CancellationToken ct)
    {
        var seller = await TroveProductEndpoints.ResolveSeller(principal, profiles, database, ct);
        if (seller.Error is not null) return seller.Error;
        var status = request.Query["status"].ToString().Trim().ToLowerInvariant();
        var search = request.Query["search"].ToString().Trim();
        if (status is not ("" or "all" or "draft" or "published" or "deactivated" or "archived" or "sold_out") || search.Length > 120)
            return Results.BadRequest(new { error = "Invalid export filters." });
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            select listing.id,listing.sku,listing.title,listing.description,
                   coalesce(parent.name,category.name,custom.name,''),
                   case when parent.id is not null then category.name else '' end,
                   listing.price,listing.stock_quantity,listing.status,listing.updated_at
            from app.product_listing listing
            left join ref.category category on category.id=listing.category_id
            left join ref.category parent on parent.id=category.parent_id
            left join app.seller_custom_category custom on custom.id=listing.custom_category_id
            where listing.seller_profile_id=@seller and listing.store_id=@store
              and (@status='' or listing.status=@status)
              and (@search_pattern='%%' or listing.title ilike @search_pattern or coalesce(listing.sku,'') ilike @search_pattern)
            order by listing.updated_at desc,listing.id desc limit 10000;
            """;
        command.Parameters.AddWithValue("seller", seller.Value!.Value.SellerId);
        command.Parameters.AddWithValue("store", seller.Value.Value.StoreId);
        command.Parameters.AddWithValue("status", status == "all" ? "" : status);
        command.Parameters.AddWithValue("search_pattern", $"%{search}%");
        var csv = new StringBuilder("ID,SKU,Product Name,Description,Parent Category,Subcategory,Price,Quantity,Status,Last Updated\r\n");
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var cells = new[] { reader.GetGuid(0).ToString(), reader.IsDBNull(1) ? "" : reader.GetString(1),
                reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.GetString(5),
                reader.IsDBNull(6) ? "" : reader.GetDecimal(6).ToString(CultureInfo.InvariantCulture),
                reader.IsDBNull(7) ? "" : reader.GetInt32(7).ToString(CultureInfo.InvariantCulture),
                reader.GetString(8), reader.GetDateTime(9).ToString("O", CultureInfo.InvariantCulture) };
            csv.AppendJoin(',', cells.Select(CsvCell)).Append("\r\n");
        }
        return Results.File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv; charset=utf-8", $"trove-products-{DateTime.UtcNow:yyyy-MM-dd}.csv");
    }

    private static string CsvCell(string value)
    {
        var significant = value.TrimStart();
        if (value.Length > 0 && ("=+-@\t\r\n".Contains(value[0]) ||
            (significant.Length > 0 && "=+-@".Contains(significant[0])))) value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
    private static async Task<bool> ImportSchemaReady(NpgsqlConnection connection, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            select count(*) = 2 from information_schema.columns
            where table_schema='app' and table_name='product_listing'
              and column_name in ('import_operation_id','import_source_row');
            """;
        return await command.ExecuteScalarAsync(ct) is true;
    }
    private static void AddOptional(NpgsqlCommand command, string name, NpgsqlDbType type, object? value)
    {
        command.Parameters.Add(name, type).Value = value ?? DBNull.Value;
    }
}
