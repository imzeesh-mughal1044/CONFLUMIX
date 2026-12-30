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
        group.MapGet("", ListOwned).RequireRateLimiting(AnalyticsRateLimiting.WorkspacePolicy);
        group.MapGet("/section-counts", SectionCounts);
        group.MapGet("/{id:guid}", Get);
        group.MapDelete("/{id:guid}",DeleteDraft);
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
        group.MapPost("/bulk/preview", BulkPreview);
        group.MapPost("/bulk/execute", BulkExecute);
        group.MapGet("/bulk/history", BulkHistory);
        group.MapGet("/bulk/{operationId:guid}/history", BulkHistoryDetail);
        group.MapGet("/bulk/{operationId:guid}/rollback-preview", BulkRollbackPreview);
        group.MapPost("/bulk/{operationId:guid}/rollback", BulkRollback);
    }

    private static async Task<IResult> BulkPreview(BulkRequest request, ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, CancellationToken ct)
    {
        var seller = await ResolveSeller(principal, profiles, database, ct); if (seller.Error is not null) return seller.Error;
        if (request.ProductIds is null || request.ProductIds.Length == 0 || request.ProductIds.Length > 100 || request.ProductIds.Distinct().Count()!=request.ProductIds.Length) return Bad("Select between one and 100 distinct products.");
        if (request.Operation is not ("set_price" or "set_quantity" or "deactivate" or "archive")) return Bad("Unsupported bulk operation.");
        if (request.Operation == "set_price" && (!request.Value.HasValue || request.Value < 0 || !ValidAdjustment(request.Adjustment))) return Bad("Invalid price adjustment.");
        if (request.Operation == "set_quantity" && (!request.Value.HasValue || request.Value < 0 || request.Value > 100000 || request.Value != decimal.Truncate(request.Value.Value))) return Bad("Quantity must be a whole number from 0 to 100,000.");
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "select id,title,price,stock_quantity,status,version from app.product_listing where id=any(@ids) and seller_profile_id=@seller and store_id=@store order by id";
        command.Parameters.AddWithValue("ids", request.ProductIds); command.Parameters.AddWithValue("seller", seller.Value!.Value.SellerId); command.Parameters.AddWithValue("store", seller.Value.Value.StoreId);
        var rows = new List<object>(); await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) { var currentStatus=reader.GetString(4);if(reader.IsDBNull(2)||reader.IsDBNull(3))continue;if(request.Operation is "deactivate" or "archive" && currentStatus!="published")continue;var price=reader.GetDecimal(2);decimal proposed=0;if(request.Operation=="set_price" && !TryPriceAfter(price,request.Value!.Value,request.Adjustment,out proposed)) return Bad("A resulting price is outside the supported range."); object before = request.Operation == "set_price" ? price : request.Operation == "set_quantity" ? reader.GetInt32(3) : currentStatus; object after = request.Operation == "set_price" ? proposed : request.Operation == "set_quantity" ? request.Value!.Value : request.Operation == "archive" ? "archived" : "deactivated"; rows.Add(new { productId = reader.GetGuid(0), title = reader.GetString(1), before, after, version = reader.GetInt32(5), status = currentStatus }); }
        return Results.Ok(new { operation = request.Operation, selected = request.ProductIds.Length, eligible = rows.Count, excluded = request.ProductIds.Length - rows.Count, items = rows, readOnly = true });
    }

    private static async Task<IResult> BulkExecute(BulkRequest request, ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, CancellationToken ct)
    {
        var seller = await ResolveSeller(principal, profiles, database, ct); if (seller.Error is not null) return seller.Error;
        if (request.Operation is not ("set_price" or "set_quantity" or "deactivate" or "archive")) return Bad("Unsupported bulk operation.");
        if (request.ProductIds is null || request.ProductIds.Length == 0 || request.ProductIds.Length > 100 || request.ProductIds.Distinct().Count()!=request.ProductIds.Length) return Bad("Select between one and 100 distinct products.");
        if (request.Operation == "set_price" && (!request.Value.HasValue || request.Value < 0 || !ValidAdjustment(request.Adjustment))) return Bad("Invalid price adjustment.");
        if (request.Operation == "set_quantity" && (!request.Value.HasValue || request.Value < 0 || request.Value > 100000 || request.Value != decimal.Truncate(request.Value.Value))) return Bad("Quantity must be a whole number from 0 to 100,000.");
        if (!request.OperationId.HasValue || request.OperationId==Guid.Empty || request.Versions is null || request.ProductIds.Any(id=>!request.Versions.ContainsKey(id))) return Bad("A preview operation ID and current product versions are required.");
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(ct); await using var tx = await connection.BeginTransactionAsync(ct);
        var operationId = request.OperationId.Value;
        await LockOperation(connection, tx, operationId, ct);
        await using (var check=connection.CreateCommand()) { check.Transaction=tx; check.CommandText="select actor_user_id,store_id,status from app.bulk_operation where id=@id for update"; check.Parameters.AddWithValue("id",operationId); await using var existing=await check.ExecuteReaderAsync(ct); if(await existing.ReadAsync(ct)){if(existing.GetGuid(0)!=seller.Value!.Value.UserId || existing.GetGuid(1)!=seller.Value.Value.StoreId)return Results.Forbid();return Results.Ok(new { operationId,changed=0,selected=request.ProductIds.Length,status=existing.GetString(2),alreadyExecuted=true });} }
        var changes=new List<(Guid Id,decimal? Price,int? Quantity,string? Status,decimal OldPrice,int OldQuantity,string OldStatus,int Version)>();
        foreach(var id in request.ProductIds){await using var read=connection.CreateCommand();read.Transaction=tx;read.CommandText="select price,stock_quantity,status,version from app.product_listing where id=@id and seller_profile_id=@seller and store_id=@store for update";read.Parameters.AddWithValue("id",id);read.Parameters.AddWithValue("seller",seller.Value!.Value.SellerId);read.Parameters.AddWithValue("store",seller.Value.Value.StoreId);await using var row=await read.ExecuteReaderAsync(ct);if(!await row.ReadAsync(ct))return Bad("A selected product is unavailable.");if(row.IsDBNull(0)||row.IsDBNull(1))return Bad("Complete missing draft price and quantity before this bulk operation.");var oldPrice=row.GetDecimal(0);var oldQuantity=row.GetInt32(1);var oldStatus=row.GetString(2);var version=row.GetInt32(3);if(version!=request.Versions[id])return Results.Conflict(new {error="The preview is stale. Generate it again."});decimal? price=null;if(request.Operation=="set_price"){if(!TryPriceAfter(oldPrice,request.Value!.Value,request.Adjustment,out var computed))return Bad("A resulting price is outside the supported range.");price=computed;}if(request.Operation is "deactivate" or "archive" && oldStatus!="published")return Bad("Only published products can be deactivated or archived.");changes.Add((id,price,request.Operation=="set_quantity"?(int)request.Value!.Value:null,request.Operation is "deactivate" or "archive"?(request.Operation=="archive"?"archived":"deactivated"):null,oldPrice,oldQuantity,oldStatus,version));}
        await using (var op = connection.CreateCommand()) { op.Transaction = tx; op.CommandText = "insert into app.bulk_operation(id,actor_user_id,store_id,mode,operation_type,status,parameters,executed_at) values(@id,@actor,@store,'trove',@type,'completed',@params,now()) on conflict(id) do nothing"; op.Parameters.AddWithValue("id", operationId); op.Parameters.AddWithValue("actor", seller.Value!.Value.UserId); op.Parameters.AddWithValue("store", seller.Value.Value.StoreId); op.Parameters.AddWithValue("type", request.Operation); op.Parameters.Add("params",NpgsqlDbType.Jsonb).Value=JsonSerializer.Serialize(new { request.Value,request.Adjustment }); if(await op.ExecuteNonQueryAsync(ct)==0)return Results.Conflict(new {error="This operation has already been executed."}); }
        foreach(var change in changes){await using var cmd=connection.CreateCommand();cmd.Transaction=tx;cmd.CommandText=request.Operation switch{"set_price"=>"update app.product_listing set price=@price,version=version+1,updated_at=now() where id=@id","set_quantity"=>"update app.product_listing set stock_quantity=@quantity,version=version+1,updated_at=now() where id=@id",_=>"update app.product_listing set status=@status,version=version+1,updated_at=now() where id=@id"};cmd.Parameters.AddWithValue("id",change.Id);if(change.Price.HasValue)cmd.Parameters.AddWithValue("price",change.Price.Value);if(change.Quantity.HasValue)cmd.Parameters.AddWithValue("quantity",change.Quantity.Value);if(change.Status is not null)cmd.Parameters.AddWithValue("status",change.Status);await cmd.ExecuteNonQueryAsync(ct);await using var audit=connection.CreateCommand();audit.Transaction=tx;audit.CommandText="insert into app.bulk_operation_item(bulk_operation_id,entity_type,entity_id,before_values,after_values,before_version,outcome) values(@operation,'product_listing',@id,@before,@after,@version,'applied')";audit.Parameters.AddWithValue("operation",operationId);audit.Parameters.AddWithValue("id",change.Id);audit.Parameters.Add("before",NpgsqlDbType.Jsonb).Value=JsonSerializer.Serialize(new{price=change.OldPrice,quantity=change.OldQuantity,status=change.OldStatus});audit.Parameters.Add("after",NpgsqlDbType.Jsonb).Value=JsonSerializer.Serialize(new{price=change.Price??change.OldPrice,quantity=change.Quantity??change.OldQuantity,status=change.Status??change.OldStatus});audit.Parameters.AddWithValue("version",change.Version);await audit.ExecuteNonQueryAsync(ct);}
        await tx.CommitAsync(ct); return Results.Ok(new { operationId, changed=changes.Count,selected=request.ProductIds.Length,status="completed",alreadyExecuted=false });
    }

    private static async Task<IResult> BulkHistory(ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, CancellationToken ct)
    {
        var seller = await ResolveSeller(principal, profiles, database, ct); if (seller.Error is not null) return seller.Error;
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            select operation.id,operation.operation_type,operation.status,operation.parameters,
                   operation.created_at,operation.executed_at,operation.parent_operation_id,
                   (select count(*) from app.bulk_operation_item item where item.bulk_operation_id=operation.id and item.outcome='applied') as changed,
                   exists(select 1 from app.bulk_operation child where child.parent_operation_id=operation.id and child.operation_type='rollback') as rolled_back
            from app.bulk_operation operation
            where operation.actor_user_id=@actor and operation.store_id=@store
            order by operation.created_at desc limit 100;
            """;
        command.Parameters.AddWithValue("actor", seller.Value!.Value.UserId); command.Parameters.AddWithValue("store", seller.Value.Value.StoreId);
        var result = new List<object>(); await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) result.Add(new { operationId = reader.GetGuid(0), operationType = reader.GetString(1), status = reader.GetString(2), parameters = reader.GetFieldValue<JsonDocument>(3).RootElement.Clone(), createdAt = reader.GetDateTime(4), executedAt = reader.IsDBNull(5) ? (DateTime?)null : reader.GetDateTime(5), parentOperationId = reader.IsDBNull(6) ? (Guid?)null : reader.GetGuid(6), changed = reader.GetInt64(7), rolledBack = reader.GetBoolean(8) });
        return Results.Ok(result);
    }

    private sealed record RollbackRequest(Guid RollbackOperationId);

    private static async Task<IResult> BulkHistoryDetail(Guid operationId, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, CancellationToken ct)
    {
        var seller = await ResolveSeller(principal, profiles, database, ct);
        if (seller.Error is not null) return seller.Error;
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(ct);
        var operation = await ReadBulkOperation(connection, null, operationId, seller.Value!.Value, false, ct);
        if (operation is null) return Results.NotFound();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            select item.entity_id,coalesce(listing.title,'Unavailable listing'),item.outcome,
                   item.before_values::text,item.after_values::text,item.before_version,item.reason
            from app.bulk_operation_item item
            left join app.product_listing listing on listing.id=item.entity_id
              and listing.seller_profile_id=@seller and listing.store_id=@store
            where item.bulk_operation_id=@operation and item.entity_type='product_listing'
            order by item.created_at,item.id;
            """;
        command.Parameters.AddWithValue("operation", operationId);
        command.Parameters.AddWithValue("seller", seller.Value.Value.SellerId);
        command.Parameters.AddWithValue("store", seller.Value.Value.StoreId);
        var items = new List<object>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) {
            using var before = reader.IsDBNull(3) ? null : JsonDocument.Parse(reader.GetString(3));
            using var after = reader.IsDBNull(4) ? null : JsonDocument.Parse(reader.GetString(4));
            items.Add(new { productId = reader.GetGuid(0), title = reader.GetString(1), outcome = reader.GetString(2),
                before = before?.RootElement.Clone(), after = after?.RootElement.Clone(),
                beforeVersion = reader.IsDBNull(5) ? (int?)null : reader.GetInt32(5),
                reason = reader.IsDBNull(6) ? null : reader.GetString(6) });
        }
        return Results.Ok(new { operationId, operationType = operation.Value.Type, status = operation.Value.Status, items });
    }
    private sealed record RollbackEntry(Guid ProductId, string Title, int Version, int BeforeVersion,
        decimal? Price, int? Quantity, string Status, JsonElement Before, JsonElement After);

    private static async Task<IResult> BulkRollbackPreview(Guid operationId, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, CancellationToken ct)
    {
        var seller = await ResolveSeller(principal, profiles, database, ct);
        if (seller.Error is not null) return seller.Error;
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(ct);
        var operation = await ReadBulkOperation(connection, null, operationId, seller.Value!.Value, false, ct);
        if (operation is null) return Results.NotFound();
        if (operation.Value.Type is not ("set_price" or "set_quantity" or "deactivate" or "archive") || operation.Value.Status != "completed")
            return Bad("This operation cannot be rolled back.");
        var consumed = await HasRollback(connection, null, operationId, ct);
        var entries = await ReadRollbackEntries(connection, null, operationId, seller.Value.Value, false, ct);
        var field = RollbackField(operation.Value.Type);
        var items = entries.Select(entry => new {
            productId = entry.ProductId, title = entry.Title, field,
            before = SnapshotValue(entry.Before, field), after = SnapshotValue(entry.After, field),
            current = CurrentValue(entry, field), version = entry.Version,
            eligible = !consumed && RollbackEligible(entry, field),
            reason = consumed ? "Already rolled back" : RollbackEligible(entry, field) ? null : "Listing changed since the original operation"
        }).ToArray();
        return Results.Ok(new { operationId, consumed, selected = entries.Count,
            eligible = items.Count(item => item.eligible), excluded = items.Count(item => !item.eligible), items });
    }

    private static async Task<IResult> BulkRollback(Guid operationId, RollbackRequest request,
        ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, CancellationToken ct)
    {
        if (request.RollbackOperationId == Guid.Empty || request.RollbackOperationId == operationId)
            return Bad("A unique rollback operation ID is required.");
        var seller = await ResolveSeller(principal, profiles, database, ct);
        if (seller.Error is not null) return seller.Error;
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        await LockOperation(connection, tx, request.RollbackOperationId, ct);
        var existing = await ReadBulkOperation(connection, tx, request.RollbackOperationId, seller.Value!.Value, false, ct);
        if (existing is not null)
        {
            if (existing.Value.Type != "rollback" || existing.Value.ParentId != operationId)
                return Results.Conflict(new { error = "This operation ID is already in use." });
            await using var count = connection.CreateCommand();
            count.Transaction = tx;
            count.CommandText = "select count(*) from app.bulk_operation_item where bulk_operation_id=@id and outcome='restored'";
            count.Parameters.AddWithValue("id", request.RollbackOperationId);
            var restored = (long)(await count.ExecuteScalarAsync(ct) ?? 0L);
            return Results.Ok(new { operationId = request.RollbackOperationId, alreadyExecuted = true, restored, skipped = 0 });
        }
        var source = await ReadBulkOperation(connection, tx, operationId, seller.Value.Value, true, ct);
        if (source is null) return Results.NotFound();
        if (source.Value.Type is not ("set_price" or "set_quantity" or "deactivate" or "archive") || source.Value.Status != "completed")
            return Bad("This operation cannot be rolled back.");
        if (await HasRollback(connection, tx, operationId, ct))
            return Results.Conflict(new { error = "This operation has already been rolled back." });
        var entries = await ReadRollbackEntries(connection, tx, operationId, seller.Value.Value, true, ct);
        var field = RollbackField(source.Value.Type);
        var eligible = entries.Where(entry => RollbackEligible(entry, field)).ToArray();
        if (eligible.Length == 0) return Results.Conflict(new { error = "No product values can be safely restored." });
        await using (var insert = connection.CreateCommand()) {
            insert.Transaction = tx;
            insert.CommandText = "insert into app.bulk_operation(id,actor_user_id,store_id,mode,operation_type,status,parent_operation_id,parameters,executed_at) values(@id,@actor,@store,'trove','rollback','completed',@parent,@parameters,now())";
            insert.Parameters.AddWithValue("id", request.RollbackOperationId);
            insert.Parameters.AddWithValue("actor", seller.Value.Value.UserId);
            insert.Parameters.AddWithValue("store", seller.Value.Value.StoreId);
            insert.Parameters.AddWithValue("parent", operationId);
            insert.Parameters.Add("parameters", NpgsqlDbType.Jsonb).Value = JsonSerializer.Serialize(new { originalOperationId = operationId });
            await insert.ExecuteNonQueryAsync(ct);
        }
        foreach (var entry in eligible) {
            var original = SnapshotValue(entry.Before, field);
            await using var update = connection.CreateCommand(); update.Transaction = tx;
            update.CommandText = field switch {
                "price" => "update app.product_listing set price=@value,version=version+1,updated_at=now() where id=@id and version=@version",
                "quantity" => "update app.product_listing set stock_quantity=@value,version=version+1,updated_at=now() where id=@id and version=@version",
                _ => "update app.product_listing set status=@value,version=version+1,updated_at=now() where id=@id and version=@version"
            };
            update.Parameters.AddWithValue("id", entry.ProductId);
            update.Parameters.AddWithValue("version", entry.Version);
            update.Parameters.AddWithValue("value", field == "status" ? original.GetString()! : field == "quantity" ? original.GetInt32() : original.GetDecimal());
            if (await update.ExecuteNonQueryAsync(ct) != 1) return Results.Conflict(new { error = "A product changed during rollback. Review again." });
            await using var audit = connection.CreateCommand(); audit.Transaction = tx;
            audit.CommandText = "insert into app.bulk_operation_item(bulk_operation_id,entity_type,entity_id,before_values,after_values,before_version,outcome) values(@operation,'product_listing',@id,@before,@after,@version,'restored')";
            audit.Parameters.AddWithValue("operation", request.RollbackOperationId);
            audit.Parameters.AddWithValue("id", entry.ProductId);
            audit.Parameters.Add("before", NpgsqlDbType.Jsonb).Value = entry.After.GetRawText();
            audit.Parameters.Add("after", NpgsqlDbType.Jsonb).Value = entry.Before.GetRawText();
            audit.Parameters.AddWithValue("version", entry.Version);
            await audit.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
        return Results.Ok(new { operationId = request.RollbackOperationId, alreadyExecuted = false,
            restored = eligible.Length, skipped = entries.Count - eligible.Length });
    }

    private static async Task<(string Type, string Status, Guid? ParentId)?> ReadBulkOperation(
        NpgsqlConnection connection, NpgsqlTransaction? tx, Guid operationId, SellerContext seller, bool lockRow, CancellationToken ct)
    {
        await using var command = connection.CreateCommand(); command.Transaction = tx;
        command.CommandText = $"select operation_type,status,parent_operation_id from app.bulk_operation where id=@id and actor_user_id=@actor and store_id=@store {(lockRow ? "for update" : "")}";
        command.Parameters.AddWithValue("id", operationId);
        command.Parameters.AddWithValue("actor", seller.UserId);
        command.Parameters.AddWithValue("store", seller.StoreId);
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct)
            ? (reader.GetString(0), reader.GetString(1), reader.IsDBNull(2) ? null : reader.GetGuid(2))
            : null;
    }

    private static async Task<bool> HasRollback(NpgsqlConnection connection, NpgsqlTransaction? tx, Guid parent, CancellationToken ct)
    {
        await using var command = connection.CreateCommand(); command.Transaction = tx;
        command.CommandText = "select exists(select 1 from app.bulk_operation where parent_operation_id=@parent and operation_type='rollback')";
        command.Parameters.AddWithValue("parent", parent);
        return await command.ExecuteScalarAsync(ct) is true;
    }

    private static async Task<List<RollbackEntry>> ReadRollbackEntries(NpgsqlConnection connection, NpgsqlTransaction? tx,
        Guid operationId, SellerContext seller, bool lockRows, CancellationToken ct)
    {
        await using var command = connection.CreateCommand(); command.Transaction = tx;
        command.CommandText = $"""
            select listing.id,listing.title,listing.version,item.before_version,
                   listing.price,listing.stock_quantity,listing.status,
                   item.before_values::text,item.after_values::text
            from app.bulk_operation_item item
            join app.product_listing listing on listing.id=item.entity_id
              and listing.seller_profile_id=@seller and listing.store_id=@store
            where item.bulk_operation_id=@operation and item.entity_type='product_listing'
              and item.outcome='applied'
            order by listing.id {(lockRows ? "for update of listing" : "")}
            """;
        command.Parameters.AddWithValue("operation", operationId);
        command.Parameters.AddWithValue("seller", seller.SellerId);
        command.Parameters.AddWithValue("store", seller.StoreId);
        var entries = new List<RollbackEntry>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) {
            using var before = JsonDocument.Parse(reader.GetString(7));
            using var after = JsonDocument.Parse(reader.GetString(8));
            entries.Add(new(reader.GetGuid(0), reader.GetString(1), reader.GetInt32(2), reader.GetInt32(3),
                reader.IsDBNull(4) ? null : reader.GetDecimal(4), reader.IsDBNull(5) ? null : reader.GetInt32(5),
                reader.GetString(6), before.RootElement.Clone(), after.RootElement.Clone()));
        }
        return entries;
    }

    private static string RollbackField(string type) => type == "set_price" ? "price" : type == "set_quantity" ? "quantity" : "status";
    private static JsonElement SnapshotValue(JsonElement snapshot, string field) => snapshot.GetProperty(field);
    private static object? CurrentValue(RollbackEntry entry, string field) => field switch {
        "price" => entry.Price, "quantity" => entry.Quantity, _ => entry.Status
    };
    private static bool RollbackEligible(RollbackEntry entry, string field)
    {
        if (entry.Version != entry.BeforeVersion + 1) return false;
        var after = SnapshotValue(entry.After, field);
        return field switch {
            "price" => after.ValueKind == JsonValueKind.Number && entry.Price == after.GetDecimal(),
            "quantity" => after.ValueKind == JsonValueKind.Number && entry.Quantity == after.GetInt32(),
            _ => after.ValueKind == JsonValueKind.String && entry.Status == after.GetString()
        };
    }

    private static async Task<IResult> Create(ProductWriteRequest request, ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var seller = await ResolveSeller(principal, profiles, database, cancellationToken);
        if (seller.Error is not null) return seller.Error;
        if (request.ClientId == Guid.Empty) return Bad("A valid client product identifier is required.");
        if (ValidateDraft(request) is { } error) return Bad(error);
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(cancellationToken);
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
        if(await TroveVariants.Save(connection,transaction,request.ClientId,request.Variants,cancellationToken) is {} variantError)return Bad(variantError);
        if(await ListingSpecifications.Save(connection,transaction,request.ClientId,request.ListingSpecs,cancellationToken) is {} specsError)return Bad(specsError);
        await transaction.CommitAsync(cancellationToken);
        var created = await Read(connection, null, seller.Value.Value, request.ClientId, cancellationToken);
        return Results.Created($"/api/seller/trove/products/{request.ClientId}", created);
    }

    private static async Task<IResult> ListOwned(HttpRequest request, ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var seller = await ResolveSeller(principal, profiles, database, cancellationToken);
        if (seller.Error is not null) return seller.Error;
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        var search = request.Query["search"].ToString().Trim();
        var status = request.Query["status"].ToString().Trim().ToLowerInvariant();
        var section = request.Query["section"].ToString().Trim().ToLowerInvariant();
        var availability = request.Query["availability"].ToString().Trim().ToLowerInvariant();
        var sort = request.Query["sort"].ToString().Trim().ToLowerInvariant();
        var page = int.TryParse(request.Query["page"], out var parsedPage) ? Math.Max(1, parsedPage) : 1;
        var pageSize = int.TryParse(request.Query["pageSize"], out var parsedSize) ? Math.Clamp(parsedSize, 1, 100) : 50;
        var clauses = new List<string> { "seller_profile_id=@seller", "store_id=@store" };
        if (!string.IsNullOrWhiteSpace(search)) clauses.Add("(title ilike @search or coalesce(sku,'') ilike @search)");
        if(section is not ("" or "all" or "published" or "drafts" or "sold_out" or "deactivated" or "archived"))
            return Bad("Unsupported product section.");
        if(status is not ("" or "draft" or "published" or "deactivated" or "archived" or "sold_out"))
            return Bad("Unsupported listing status.");
        if(section is "published")clauses.Add("status='published' and stock_quantity>0");
        else if(section is "drafts")clauses.Add("status='draft'");
        else if(section is "sold_out")clauses.Add("status in ('published','sold_out') and stock_quantity=0");
        else if(section is "deactivated")clauses.Add("status='deactivated'");
        else if(section is "archived")clauses.Add("status='archived'");
        if (status.Length>0) { clauses.Add("status=@status"); }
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
        if (status.Length>0) command.Parameters.AddWithValue("status", status);
        command.Parameters.AddWithValue("limit", pageSize); command.Parameters.AddWithValue("offset", (page - 1) * pageSize);
        var ids = new List<Guid>();
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
            while (await reader.ReadAsync(cancellationToken)) ids.Add(reader.GetGuid(0));
        var products = new List<ProductResponse>();
        foreach (var id in ids)
            if (await Read(connection, null, seller.Value.Value, id, cancellationToken) is { } product) products.Add(product);
        return Results.Ok(products);
    }

    private static async Task<IResult> SectionCounts(ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase database,CancellationToken ct)
    {
        var seller=await ResolveSeller(principal,profiles,database,ct);
        if(seller.Error is not null)return seller.Error;
        await using var connection=await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            SELECT count(*),count(*) FILTER(WHERE status='published' AND stock_quantity>0),
              count(*) FILTER(WHERE status='draft'),
              count(*) FILTER(WHERE status IN ('published','sold_out') AND stock_quantity=0),
              count(*) FILTER(WHERE status='deactivated'),
              count(*) FILTER(WHERE status='archived')
            FROM app.product_listing WHERE seller_profile_id=@seller AND store_id=@store
            """,connection);
        command.Parameters.AddWithValue("seller",seller.Value!.Value.SellerId);
        command.Parameters.AddWithValue("store",seller.Value.Value.StoreId);
        await using var row=await command.ExecuteReaderAsync(ct);await row.ReadAsync(ct);
        return Results.Ok(new{all=row.GetInt64(0),published=row.GetInt64(1),drafts=row.GetInt64(2),
            soldOut=row.GetInt64(3),deactivated=row.GetInt64(4),archived=row.GetInt64(5)});
    }

    private static async Task<IResult> Get(Guid id, ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var seller = await ResolveSeller(principal, profiles, database, cancellationToken);
        if (seller.Error is not null) return seller.Error;
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(cancellationToken);
        var product = await Read(connection, null, seller.Value!.Value, id, cancellationToken);
        return product is null ? Results.NotFound() : Results.Ok(product);
    }

    private static async Task<IResult> DeleteDraft(Guid id,int version,ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase database,CancellationToken ct)
    {
        if(version<1)return Bad("A valid listing version is required.");
        var seller=await ResolveSeller(principal,profiles,database,ct);
        if(seller.Error is not null)return seller.Error;
        await using var connection=await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(ct);
        await using var guard=new NpgsqlCommand("""
            SELECT 1 FROM app.product_listing p WHERE p.id=@id AND p.store_id=@store
              AND p.seller_profile_id=@seller AND p.status='draft' AND p.published_at IS NULL
              AND p.version=@version
              AND NOT EXISTS(SELECT 1 FROM app.sales_order_item i WHERE i.listing_id=p.id)
              AND NOT EXISTS(SELECT 1 FROM app.review r WHERE r.product_listing_id=p.id)
            FOR UPDATE OF p
            """,connection,tx);
        guard.Parameters.AddWithValue("id",id);guard.Parameters.AddWithValue("store",seller.Value!.Value.StoreId);
        guard.Parameters.AddWithValue("seller",seller.Value.Value.SellerId);guard.Parameters.AddWithValue("version",version);
        if(await guard.ExecuteScalarAsync(ct) is null)
            return Results.Conflict(new{error="Only an unchanged, never-published draft without purchase or review history can be deleted."});
        await using(var assets=new NpgsqlCommand("""
            UPDATE app.uploaded_asset a SET deleted_at=now(),updated_at=now()
            FROM app.product_media m WHERE m.asset_id=a.id AND m.listing_id=@id
              AND a.owner_user_id=@actor AND a.deleted_at IS NULL
            """,connection,tx))
        {
            assets.Parameters.AddWithValue("id",id);assets.Parameters.AddWithValue("actor",seller.Value.Value.UserId);
            await assets.ExecuteNonQueryAsync(ct);
        }
        await using var delete=new NpgsqlCommand("""
            DELETE FROM app.product_listing WHERE id=@id AND status='draft' AND version=@version
            """,connection,tx);
        delete.Parameters.AddWithValue("id",id);delete.Parameters.AddWithValue("version",version);
        if(await delete.ExecuteNonQueryAsync(ct)!=1)return Results.Conflict(new{error="The draft changed before deletion."});
        await tx.CommitAsync(ct);return Results.NoContent();
    }

    private static async Task<IResult> Update(Guid id, ProductWriteRequest request, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var seller = await ResolveSeller(principal, profiles, database, cancellationToken);
        if (seller.Error is not null) return seller.Error;
        if (ValidateDraft(request) is { } error) return Bad(error);
        if (request.Version < 1) return Bad("A valid listing version is required.");
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var before = await Read(connection, transaction, seller.Value!.Value, id, cancellationToken, lockRow: true);
        if (before is null) return Results.NotFound();
        if (await ValidateReferences(connection, transaction, seller.Value!.Value, request, cancellationToken) is { } referenceError) return Bad(referenceError);
        if (!await Write(connection, transaction, seller.Value.Value, id, request, insert: false, cancellationToken))
            return await Exists(connection, transaction, seller.Value.Value, id, cancellationToken)
                ? Results.Conflict(new { error = "This listing changed in another session. Refresh it before saving again." })
                : Results.NotFound();
        if (await ReplaceAttributes(connection, transaction, seller.Value.Value, id, request, cancellationToken) is { } attributeError) return Bad(attributeError);
        if(await TroveVariants.Save(connection,transaction,id,request.Variants,cancellationToken) is {} variantError)return Bad(variantError);
        if(await ListingSpecifications.Save(connection,transaction,id,request.ListingSpecs,cancellationToken) is {} specsError)return Bad(specsError);
        if (before.Status == "published")
        {
            var changed = await Read(connection, transaction, seller.Value.Value, id, cancellationToken);
            var quality = await Assess(connection, transaction, changed!, cancellationToken);
            if (!quality.CanPublish) return Results.BadRequest(new { error = "Resolve the blocking listing issues before saving a published product.", quality });
        }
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
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(ct);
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
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(ct);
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
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(ct); await using var command=connection.CreateCommand();
        var reactivateLegacySoldOut=column=="stock_quantity"?"status=case when status='sold_out' and @value>0 then 'published' else status end,":"";
        command.CommandText=$"update app.product_listing set {column}=@value,{reactivateLegacySoldOut}version=version+1,updated_at=now() where id=@id and seller_profile_id=@seller and store_id=@store and version=@version returning version;";
        command.Parameters.AddWithValue("value",value); command.Parameters.AddWithValue("id",id); command.Parameters.AddWithValue("seller",seller.Value!.Value.SellerId); command.Parameters.AddWithValue("store",seller.Value.Value.StoreId); command.Parameters.AddWithValue("version",version);
        if (await command.ExecuteScalarAsync(ct) is null) return Results.Conflict(new { error="The listing changed. Refresh before updating it." });
        return Results.Ok(await Read(connection,null,seller.Value.Value,id,ct));
    }

    private static async Task<IResult> Quality(Guid id, ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var seller = await ResolveSeller(principal, profiles, database, cancellationToken);
        if (seller.Error is not null) return seller.Error;
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(cancellationToken);
        var product = await Read(connection, null, seller.Value!.Value, id, cancellationToken);
        return product is null ? Results.NotFound() : Results.Ok(await Assess(connection, null, product, cancellationToken));
    }

    private static async Task<IResult> Publish(Guid id, PublishRequest request, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var seller = await ResolveSeller(principal, profiles, database, cancellationToken);
        if (seller.Error is not null) return seller.Error;
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(cancellationToken);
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
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(cancellationToken);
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
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(cancellationToken);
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
        await using var connection = await database.DataSource!.OpenObservedConnectionAsync(cancellationToken);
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
        if(TroveVariants.Validate(request.Variants) is {} variantsError)return variantsError;
        if(ListingSpecifications.Validate(request.ListingSpecs) is {} specsError)return specsError;
        if (request.Title is null || request.Title.Trim().Length > 100) return "Product title cannot exceed 100 characters.";
        if (request.Description is null || request.Description.Trim().Length > 5000) return "Product description cannot exceed 5,000 characters.";
        if (request.Price is < 0 or > 999999999999.99m) return "Price must be a valid non-negative amount.";
        if (request.Quantity is < 0 or > 100000) return "Quantity must be from 0 to 100,000.";
        if (request.StandardCategoryId is not null && request.CustomCategoryId is not null) return "Choose only one configured category.";
        if (request.Sku?.Trim().Length > 80) return "SKU cannot exceed 80 characters.";
        if (request.Delivery?.Trim().Length > 1000 || request.Cancellation?.Trim().Length > 1000 || request.Returns?.Trim().Length > 1000) return "Delivery and policy text cannot exceed 1,000 characters per field.";
        if (request.Attributes is null || request.Attributes.Length > 100) return "A listing can contain at most 100 attribute values.";
        if (request.Attributes.Any(x => x is null || (x.StandardAttributeId is null) == (x.CustomAttributeId is null) || x.Value.ValueKind==JsonValueKind.Undefined || x.Value.GetRawText().Length>20000)) return "Each attribute must reference exactly one configured definition.";
        return null;
    }

    internal static async Task<(SellerContext? Value, IResult? Error)> ResolveSeller(ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
    {
        if (database.DataSource is null) return (null, Results.Problem(statusCode: 503, title: "Product service unavailable"));
        var profile = await profiles.EnsureAsync(principal, cancellationToken);
        if (profile is null) return (null, Results.Unauthorized());
        if (!profile.SellerAccess.CanPublishProducts) return (null, Results.Forbid());
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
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
        if(await GeographicSelection.Validate(connection,transaction,request.LocationId,cancellationToken) is {} geographyError)return geographyError;
        if (request.StandardCategoryId is null && request.CustomCategoryId is null)
            return request.SectionId is null ? null : "Choose a category before assigning a shop section.";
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
            insert into app.product_listing(id,store_id,seller_profile_id,section_id,category_id,custom_category_id,title,slug,description,price,sku,stock_quantity,attributes,delivery_terms,cancellation_terms,return_terms,location_id)
            values(@id,@store,@seller,@section,@category,@custom,@title,@slug,@description,@price,@sku,@quantity,'{}',@delivery,@cancellation,@returns,@geography);
            """ : """
            update app.product_listing set location_id=CASE WHEN @changeGeography THEN @geography ELSE location_id END,section_id=@section,category_id=@category,custom_category_id=@custom,title=@title,slug=@slug,description=@description,price=@price,sku=@sku,stock_quantity=@quantity,delivery_terms=@delivery,cancellation_terms=@cancellation,return_terms=@returns,version=version+1,updated_at=now()
            where id=@id and seller_profile_id=@seller and store_id=@store and version=@version;
            """;
        command.Parameters.AddWithValue("id", id); command.Parameters.AddWithValue("store", seller.StoreId); command.Parameters.AddWithValue("seller", seller.SellerId);
        AddNullable(command, "section", NpgsqlDbType.Uuid, request.SectionId); AddNullable(command, "category", NpgsqlDbType.Uuid, request.StandardCategoryId); AddNullable(command, "custom", NpgsqlDbType.Uuid, request.CustomCategoryId);
        var slug = Slug(request.Title); command.Parameters.AddWithValue("title", request.Title.Trim()); command.Parameters.AddWithValue("slug", $"{(slug.Length == 0 ? "product" : slug)}-{id.ToString("N")[..8]}");
        command.Parameters.AddWithValue("description", request.Description.Trim()); AddNullable(command, "price", NpgsqlDbType.Numeric, request.Price); AddNullable(command, "sku", NpgsqlDbType.Text, NullIfBlank(request.Sku)); AddNullable(command, "quantity", NpgsqlDbType.Integer, request.Quantity);
        AddNullable(command, "delivery", NpgsqlDbType.Text, NullIfBlank(request.Delivery)); AddNullable(command, "cancellation", NpgsqlDbType.Text, NullIfBlank(request.Cancellation)); AddNullable(command, "returns", NpgsqlDbType.Text, NullIfBlank(request.Returns));
        GeographicSelection.Bind(command,request.LocationId,request.ClearLocation);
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
            var result = await ValidateAttribute(connection, transaction, seller, request, attribute, cancellationToken,listingId);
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

    internal static async Task<ValidatedAttribute?> ValidateAttribute(NpgsqlConnection connection, NpgsqlTransaction? transaction,
        SellerContext seller, ProductWriteRequest request, ProductAttributeWriteRequest attribute, CancellationToken cancellationToken,Guid? existingListingId=null)
    {
        await using var command = connection.CreateCommand(); command.Transaction = transaction;
        command.CommandText = CategoryInheritance.Cte("@category","@custom_category","@seller","@store","'trove'")+"""
            ,definition as (
              select d.id standard_id,null::uuid custom_id,d.key,d.label,d.data_type,d.unit,d.allowed_values,d.validation from ref.category_attribute_definition d
              where @standard is not null and d.id=@standard and d.is_active and d.category_id IN(SELECT id FROM category_ancestors)
              union all
              select null,d.id,d.key,d.label,d.data_type,d.unit,d.allowed_values,d.validation from app.seller_custom_attribute_definition d
              where @custom is not null and d.id=@custom and d.is_active and d.configuration_id IN(SELECT id FROM owned_configuration)
                and(d.category_id IN(SELECT id FROM category_ancestors) OR d.custom_category_id IN(SELECT id FROM custom_ancestors))
            )
            select standard_id,custom_id,key,label,data_type,unit,validation::text,
              (SELECT saved.value::text FROM app.product_attribute_value saved JOIN app.product_listing listing ON listing.id=saved.listing_id
                WHERE listing.id=@existing AND listing.seller_profile_id=@seller AND listing.store_id=@store
                  AND coalesce(saved.standard_attribute_id,saved.custom_attribute_id)=coalesce(definition.standard_id,definition.custom_id)
                  ) AS saved_value from definition
            where (validation ? 'typed') OR ( ((data_type in('text','single_choice') and jsonb_typeof(@value)='string') or (data_type='number' and jsonb_typeof(@value)='number') or (data_type='boolean' and jsonb_typeof(@value)='boolean') or (data_type='multi_choice' and jsonb_typeof(@value)='array'))
              and (allowed_values is null or (data_type='single_choice' and allowed_values ? (@value #>> '{}')) or (data_type='multi_choice' and not exists(select 1 from jsonb_array_elements_text(@value) as option(value) where not(allowed_values ? option.value)))));
            """;
        AddNullable(command, "standard", NpgsqlDbType.Uuid, attribute.StandardAttributeId); AddNullable(command, "custom", NpgsqlDbType.Uuid, attribute.CustomAttributeId); AddNullable(command, "category", NpgsqlDbType.Uuid, request.StandardCategoryId); AddNullable(command, "custom_category", NpgsqlDbType.Uuid, request.CustomCategoryId);
        command.Parameters.AddWithValue("seller", seller.SellerId); command.Parameters.AddWithValue("store", seller.StoreId); command.Parameters.AddWithValue("value", NpgsqlDbType.Jsonb, attribute.Value.GetRawText());
        AddNullable(command,"existing",NpgsqlDbType.Uuid,existingListingId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if(!await reader.ReadAsync(cancellationToken))return null;
        var result=new ValidatedAttribute(reader.IsDBNull(0)?null:reader.GetGuid(0),reader.IsDBNull(1)?null:reader.GetGuid(1),reader.GetString(2),reader.GetString(3),reader.GetString(4),reader.IsDBNull(5)?null:reader.GetString(5),attribute.Value.Clone());
        var metadata=reader.IsDBNull(6)?null:reader.GetString(6);
        var savedValue=reader.IsDBNull(7)?(JsonElement?)null:JsonSerializer.Deserialize<JsonElement>(reader.GetString(7));
        var unchanged=savedValue.HasValue&&JsonAttributeValues.Equivalent(savedValue.Value,attribute.Value);
        await reader.DisposeAsync();
        if(unchanged)return result with{Value=savedValue!.Value}; // Keep exact existing representation; no silent legacy conversion.
        try{
            if(!AttributeContract.TryRead(result.Key,metadata,out var contract))return result;
            if(TypedAttributes.Validate(contract!,attribute.Value) is null)return result with{Value=TypedAttributes.CanonicalValue(contract!,attribute.Value)};
        }catch(Exception ex)when(ex is JsonException or InvalidOperationException){return null;}
        return null;
    }

    private static async Task<ProductResponse?> Read(NpgsqlConnection connection, NpgsqlTransaction? transaction,
        SellerContext seller, Guid id, CancellationToken cancellationToken, bool lockRow = false)
    {
        ProductRow row;
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction; command.CommandText = $"select id,title,description,price,stock_quantity,sku,section_id,category_id,custom_category_id,status,version,delivery_terms,cancellation_terms,return_terms,created_at,updated_at,location_id from app.product_listing where id=@id and seller_profile_id=@seller and store_id=@store {(lockRow ? "for update" : "")};";
            command.Parameters.AddWithValue("id", id); command.Parameters.AddWithValue("seller", seller.SellerId); command.Parameters.AddWithValue("store", seller.StoreId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken); if (!await reader.ReadAsync(cancellationToken)) return null;
            row = new(reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.IsDBNull(3) ? null : reader.GetDecimal(3), reader.IsDBNull(4) ? null : reader.GetInt32(4), reader.IsDBNull(5) ? null : reader.GetString(5), reader.IsDBNull(6) ? null : reader.GetGuid(6), reader.IsDBNull(7) ? null : reader.GetGuid(7), reader.IsDBNull(8) ? null : reader.GetGuid(8), reader.GetString(9), reader.GetInt32(10), reader.IsDBNull(11) ? null : reader.GetString(11), reader.IsDBNull(12) ? null : reader.GetString(12), reader.IsDBNull(13) ? null : reader.GetString(13), reader.GetDateTime(14), reader.GetDateTime(15),reader.IsDBNull(16)?null:reader.GetGuid(16));
        }
        var attributes = new List<ProductAttributeResponse>();
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction; command.CommandText = "select standard_attribute_id,custom_attribute_id,value::text,definition_key,definition_label,definition_type,definition_unit from app.product_attribute_value where listing_id=@id order by definition_label,id;"; command.Parameters.AddWithValue("id", id);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken); while (await reader.ReadAsync(cancellationToken)) { using var json = JsonDocument.Parse(reader.GetString(2)); attributes.Add(new(reader.IsDBNull(0) ? null : reader.GetGuid(0), reader.IsDBNull(1) ? null : reader.GetGuid(1), JsonAttributeValues.Wire(json.RootElement), reader.GetString(3), reader.GetString(4), reader.GetString(5), reader.IsDBNull(6) ? null : reader.GetString(6))); }
        }
        var media = new List<ProductMediaResponse>();
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction; command.CommandText = "select m.id,a.object_path,a.original_filename,a.mime_type,m.sort_order,m.is_primary from app.product_media m join app.uploaded_asset a on a.id=m.asset_id and a.deleted_at is null where m.listing_id=@id order by m.sort_order,m.id;"; command.Parameters.AddWithValue("id", id);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken); while (await reader.ReadAsync(cancellationToken)) media.Add(new(reader.GetGuid(0), reader.GetString(1), reader.IsDBNull(2) ? null : reader.GetString(2), reader.GetString(3), reader.GetInt32(4), reader.GetBoolean(5)));
        }
        return new(row.Id,row.Title,row.Description,row.Price,row.Quantity,row.Sku,row.SectionId,row.StandardCategoryId,row.CustomCategoryId,row.Status,row.Version,row.Delivery,row.Cancellation,row.Returns,row.CreatedAt,row.UpdatedAt,attributes.ToArray(),media.ToArray()){LocationId=row.LocationId,Variants=await TroveVariants.Read(connection,transaction,id,cancellationToken),ListingSpecs=await ListingSpecifications.Read(connection,transaction,id,cancellationToken)};
    }

    private static async Task<ProductQualityResponse> Assess(NpgsqlConnection connection, NpgsqlTransaction? transaction,
        ProductResponse product, CancellationToken cancellationToken)
    {
        long required; long complete;
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction; command.CommandText = CategoryInheritance.Cte("@category","@custom","(SELECT seller_profile_id FROM app.product_listing WHERE id=@listing)","(SELECT store_id FROM app.product_listing WHERE id=@listing)","'trove'")+"""
                ,d as (select x.id,true standard,x.is_required from ref.category_attribute_definition x where x.category_id IN(SELECT id FROM category_ancestors) and x.is_active
                  union all select x.id,false,x.is_required from app.seller_custom_attribute_definition x where x.configuration_id IN(SELECT id FROM owned_configuration) and(x.category_id IN(SELECT id FROM category_ancestors) OR x.custom_category_id IN(SELECT id FROM custom_ancestors)) and x.is_active)
                select count(*) filter(where d.is_required),count(*) filter(where d.is_required and v.id is not null and v.value is distinct from 'null'::jsonb and case jsonb_typeof(v.value) when 'string' then length(btrim(v.value #>> '{}'))>0 when 'array' then jsonb_array_length(v.value)>0 else true end) from d left join app.product_attribute_value v on v.listing_id=@listing and ((d.standard and v.standard_attribute_id=d.id) or (not d.standard and v.custom_attribute_id=d.id));
                """;
            command.Parameters.AddWithValue("listing", product.Id); AddNullable(command, "category", NpgsqlDbType.Uuid, product.StandardCategoryId); AddNullable(command, "custom", NpgsqlDbType.Uuid, product.CustomCategoryId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken); await reader.ReadAsync(cancellationToken); required = reader.GetInt64(0); complete = reader.GetInt64(1);
        }
        var errors = new List<string>();
        if (product.StandardCategoryId is null && product.CustomCategoryId is null) errors.Add("Choose a configured category.");
        if (product.Title.Trim().Length < 3) errors.Add("Use a title of at least 3 characters."); if (product.Description.Trim().Length < 20) errors.Add("Describe the product in at least 20 characters."); if (product.Price is null or <= 0) errors.Add("Enter a price greater than zero."); if ((product.Variants.Length>0?product.Variants.Sum(v=>(long)v.Stock):(long?)product.Quantity) is null or < 1) errors.Add("Stock must be at least one before publishing.");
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

    internal static async Task LockOperation(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid id, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "select pg_advisory_xact_lock(hashtextextended(cast(@id as text), 0))";
        command.Parameters.AddWithValue("id", id);
        await command.ExecuteNonQueryAsync(ct);
    }

    internal readonly record struct SellerContext(Guid UserId, Guid SellerId, Guid StoreId);
    private sealed record ProductRow(Guid Id,string Title,string Description,decimal? Price,int? Quantity,string? Sku,Guid? SectionId,Guid? StandardCategoryId,Guid? CustomCategoryId,string Status,int Version,string? Delivery,string? Cancellation,string? Returns,DateTime CreatedAt,DateTime UpdatedAt,Guid? LocationId);
    internal sealed record ValidatedAttribute(Guid? StandardId,Guid? CustomId,string Key,string Label,string Type,string? Unit,JsonElement Value);
    public sealed record ProductWriteRequest(Guid ClientId,string Title,string Description,decimal? Price,int? Quantity,string? Sku,Guid? SectionId,Guid? StandardCategoryId,Guid? CustomCategoryId,string? Delivery,string? Cancellation,string? Returns,int Version,ProductAttributeWriteRequest[] Attributes,Guid? LocationId=null,bool ClearLocation=false,TroveVariantInput[]? Variants=null,ListingSpecification[]? ListingSpecs=null);
    public sealed record ProductAttributeWriteRequest(Guid? StandardAttributeId,Guid? CustomAttributeId,JsonElement Value);
    public sealed record PublishRequest(int Version);
    public sealed record PriceUpdate(decimal Price,int Version);
    public sealed record QuantityUpdate(int Quantity,int Version);
    public sealed record SectionUpdate(Guid? SectionId,int Version);
    public sealed record StatusUpdate(string Status,int Version);
    private static bool ValidAdjustment(string? adjustment) => adjustment is null or "fixed" or "increase_percent" or "decrease_percent" or "increase_amount" or "decrease_amount";
    private static bool TryPriceAfter(decimal current,decimal value,string? adjustment,out decimal result)
    {
        result=0;
        try {
            var calculated=adjustment switch {
                "increase_percent"=>current*(1+value/100),
                "decrease_percent"=>current*(1-value/100),
                "increase_amount"=>current+value,
                "decrease_amount"=>current-value,
                _=>value
            };
            result=decimal.Round(calculated,2,MidpointRounding.AwayFromZero);
            return result>0 && result<=999999999999.99m && (adjustment is not "increase_percent" and not "decrease_percent" || value<=10000);
        } catch(OverflowException) { return false; }
    }
    public sealed record BulkRequest(string Operation, Guid[] ProductIds, decimal? Value, Dictionary<Guid,int>? Versions,Guid? OperationId=null,string? Adjustment=null);
    public sealed record ProductMediaRequest(string ObjectPath,string? OriginalFilename);
    public sealed record ProductMediaOrderRequest(Guid[] MediaIds);
    public sealed record ProductResponse(Guid Id,string Title,string Description,decimal? Price,int? Quantity,string? Sku,Guid? SectionId,Guid? StandardCategoryId,Guid? CustomCategoryId,string Status,int Version,string? Delivery,string? Cancellation,string? Returns,DateTime CreatedAt,DateTime UpdatedAt,ProductAttributeResponse[] Attributes,ProductMediaResponse[] Media){public Guid? LocationId{get;init;} public TroveVariantInput[] Variants{get;init;}=[];public ListingSpecification[] ListingSpecs{get;init;}=[];}
    public sealed record ProductAttributeResponse(Guid? StandardAttributeId,Guid? CustomAttributeId,JsonElement Value,string Key,string Label,string Type,string? Unit);
    public sealed record ProductMediaResponse(Guid Id,string ObjectPath,string? OriginalFilename,string MimeType,int SortOrder,bool IsPrimary);
    public sealed record ProductQualityResponse(int Score,bool CanPublish,string[] BlockingErrors,int ImageCount,long RequiredAttributeCount,long CompletedRequiredAttributeCount);
}
