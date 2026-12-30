using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

public static class TaskEndpoints
{
    public static IEndpointRouteBuilder MapTaskEndpoints(this IEndpointRouteBuilder app)
    {
        var tasks = app.MapGroup("/api/tasks");
        tasks.MapGet("/categories", GetCategories);
        tasks.MapGet("/skills", GetSkills);
        tasks.MapGet("/skill-entry", async (ConflumixDatabase db, CancellationToken ct) => {
            if (db.DataSource is null) return Results.StatusCode(503);
            await using var c = await db.DataSource.OpenObservedConnectionAsync(ct);
            await using var q = c.CreateCommand(); q.CommandText = "SELECT to_regclass('app.task_custom_skill') IS NOT NULL AND to_regclass('app.task_required_skill') IS NOT NULL";
            return Results.Ok(new { customSkills = (bool)(await q.ExecuteScalarAsync(ct))! });
        });
        tasks.MapPost("", Create).RequireAuthorization();
        tasks.MapGet("/{taskId:guid}/edit", GetForEdit).RequireAuthorization();
        tasks.MapPut("/{taskId:guid}", Update).RequireAuthorization();
        return app;
    }

    private static async Task<IResult> GetCategories(ConflumixDatabase database, CancellationToken cancellationToken)
    {
        if (database.DataSource is null) return Unavailable();
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT c.id,c.name,c.slug,c.parent_id,c.sort_order,
              coalesce((SELECT jsonb_agg(jsonb_build_object('id',a.id,'key',a.key,'label',a.label,'dataType',a.data_type,'unit',a.unit,'isRequired',a.is_required,'allowedValues',a.allowed_values,'validation',a.validation,'sortOrder',a.sort_order,'source','standard') ORDER BY a.sort_order,a.id) FROM ref.category_attribute_definition a WHERE a.category_id=c.id AND a.is_active),'[]'::jsonb)::text
            FROM ref.category c WHERE c.mode='forge' AND c.is_active
            ORDER BY sort_order, name;
            """;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var categories = new List<object>();
        while (await reader.ReadAsync(cancellationToken)) categories.Add(new {
            id = reader.GetGuid(0), name = reader.GetString(1), slug = reader.GetString(2),
            parentId = reader.IsDBNull(3) ? (Guid?)null : reader.GetGuid(3), sortOrder = reader.GetInt32(4), attributes=JsonSerializer.Deserialize<JsonElement>(reader.GetString(5))
        });
        return Results.Ok(categories);
    }

    private static async Task<IResult> GetSkills(ConflumixDatabase database, CancellationToken cancellationToken)
    {
        if (database.DataSource is null) return Unavailable();
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, name, slug, group_name FROM ref.skill WHERE is_active ORDER BY group_name, name;";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var skills = new List<object>();
        while (await reader.ReadAsync(cancellationToken)) skills.Add(new {
            id = reader.GetGuid(0), name = reader.GetString(1), slug = reader.GetString(2),
            groupName = reader.IsDBNull(3) ? null : reader.GetString(3)
        });
        return Results.Ok(skills);
    }

    private static async Task<IResult> Create(TaskWriteInput input, ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var profile = await profiles.EnsureAsync(user, cancellationToken);
        if (profile is null) return Results.Unauthorized();
        if (profile.Status is "suspended" or "deleted") return Results.Forbid();
        if (database.DataSource is null) return Unavailable();
        var error = Validate(input, false);
        if (error is not null) return Results.ValidationProblem(error);

        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        try
        {
            if (input.PublicationState == "published" && !await ForgeProfileEndpoints.Complete(connection, transaction, profile.AccountId, "publisher", cancellationToken)) return ForgeProfileEndpoints.Required("publisher");
            var references = await ResolveReferences(connection, transaction, input, cancellationToken);
            if (references.Error is not null) return Results.ValidationProblem(references.Error);
            var slug = await UniqueSlug(connection, transaction, profile.AccountId, input.Title!, cancellationToken);
            var status = input.PublicationState == "published" ? "published" : "draft";
            var task = await WriteTask(connection, transaction, null, profile.AccountId, slug, status, input, references, cancellationToken);
            await WriteActivity(connection, transaction, task.Id, profile.AccountId, status == "published" ? "published" : "draft_created", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Results.Created($"/api/tasks/{task.Id}", task with{CategoryFields=JsonAttributeValues.WireMap(task.CategoryFields)});
        }
        catch (PostgresException) { await transaction.RollbackAsync(cancellationToken); return DatabaseFailure(); }
    }

    private static async Task<IResult> GetForEdit(Guid taskId, ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var profile = await profiles.EnsureAsync(user, cancellationToken);
        if (profile is null) return Results.Unauthorized();
        if (database.DataSource is null) return Unavailable();
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        var task = await ReadTask(connection, null, taskId, profile.AccountId, cancellationToken);
        return task is null ? Results.NotFound() : Results.Ok(task with{CategoryFields=JsonAttributeValues.WireMap(task.CategoryFields)});
    }

    private static async Task<IResult> Update(Guid taskId, TaskWriteInput input, ClaimsPrincipal user, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken cancellationToken)
    {
        var profile = await profiles.EnsureAsync(user, cancellationToken);
        if (profile is null) return Results.Unauthorized();
        if (profile.Status is "suspended" or "deleted") return Results.Forbid();
        if (database.DataSource is null) return Unavailable();
        Dictionary<string, string[]>? error;
        await using var connection = await database.DataSource.OpenObservedConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        try
        {
            var existing = await ReadTask(connection, transaction, taskId, profile.AccountId, cancellationToken, true);
            if (existing is null) return Results.NotFound();
            input = input with { CustomSkills = input.CustomSkills ?? existing.CustomSkills, CategoryFields=input.CategoryFields??existing.CategoryFields };
            error = Validate(input, true);
            if (error is not null) return Results.ValidationProblem(error);
            await using var assignmentCheck = connection.CreateCommand(); assignmentCheck.Transaction = transaction;
            assignmentCheck.CommandText = "SELECT EXISTS(SELECT 1 FROM app.task_assignment WHERE task_id=@id);";
            assignmentCheck.Parameters.AddWithValue("id",taskId);
            var assigned = (bool)(await assignmentCheck.ExecuteScalarAsync(cancellationToken))!;
            if (!TaskPublisherRules.CanAuthor(existing.Status, assigned))
                return Results.Conflict(new { error = "This task can no longer be edited in its current lifecycle state." });
            if (input.Version != existing.Version)
                return Results.Conflict(new { error = "This task changed. Refresh before saving.", currentVersion = existing.Version });
            if (existing.Status == "draft" && input.PublicationState == "published" && !await ForgeProfileEndpoints.Complete(connection, transaction, profile.AccountId, "publisher", cancellationToken)) return ForgeProfileEndpoints.Required("publisher");
            var references = await ResolveReferences(connection, transaction, input, cancellationToken,existing);
            if (references.Error is not null) return Results.ValidationProblem(references.Error);
            var requested = input.PublicationState ?? existing.Status;
            var status = requested == "published" ? "published" : "draft";
            if (existing.Status != "draft" && status == "draft")
                return Results.Conflict(new { error = "A published task cannot be returned to draft." });
            var task = await WriteTask(connection, transaction, existing, profile.AccountId, existing.Slug, status, input, references, cancellationToken);
            await WriteActivity(connection, transaction, task.Id, profile.AccountId, "updated", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Results.Ok(task with{CategoryFields=JsonAttributeValues.WireMap(task.CategoryFields)});
        }
        catch (PostgresException) { await transaction.RollbackAsync(cancellationToken); return DatabaseFailure(); }
    }

    private static Dictionary<string, string[]>? Validate(TaskWriteInput input, bool updating)
    {
        var errors = new Dictionary<string, string[]>();
        void Add(string field, string text) => errors[field] = [text];
        if (string.IsNullOrWhiteSpace(input.Title) || input.Title.Trim().Length is < 10 or > 160) Add("title", "Title must be 10 to 160 characters.");
        if (string.IsNullOrWhiteSpace(input.Description) || input.Description.Trim().Length is < 30 or > 8000) Add("description", "Description must be 30 to 8000 characters.");
        if (string.IsNullOrWhiteSpace(input.ExpectedDeliverable) || input.ExpectedDeliverable.Trim().Length is < 10 or > 4000) Add("expectedDeliverable", "Expected deliverable must be 10 to 4000 characters.");
        if (string.IsNullOrWhiteSpace(input.CategoryId)) Add("categoryId", "Choose an approved task category.");
        if (!ForgeTaskSkills.Valid(input)) Add("skillIds", "Provide 1 to 12 distinct required skills; custom skills must be at most 100 characters.");
        if (!ForgePricingRules.ValidAmount(input.BudgetAmount)) Add("budgetAmount", "Budget must be a positive supported amount.");
        if ((!updating && input.BudgetType != "fixed") || input.BudgetType is not ("fixed" or "hourly")) Add("budgetType", "Budget type must be fixed or hourly.");
        if (!string.Equals(input.Currency, "PKR", StringComparison.OrdinalIgnoreCase)) Add("currency", "PKR is the currently supported currency.");
        if (input.Deadline is null || input.Deadline <= DateTimeOffset.UtcNow) Add("deadline", "Deadline must be in the future.");
        if (input.ExperienceLevel is not (null or "beginner" or "intermediate" or "expert")) Add("experienceLevel", "Experience level is invalid.");
        if (input.Arrangement is not (null or "remote" or "local" or "hybrid")) Add("arrangement", "Arrangement is invalid.");
        if (input.PublicationState is not (null or "draft" or "published")) Add("publicationState", "Publication state is invalid.");
        if (input.CompensationConditions?.Length > 4000) Add("compensationConditions", "Conditions must be at most 4000 characters.");
        if (input.CategoryFields is not null && (input.CategoryFields.Count > 30 || input.CategoryFields.Any(x => x.Key.Length > 80 || x.Value.ValueKind==JsonValueKind.Undefined || x.Value.GetRawText().Length > 4000))) Add("categoryFields", "Category details exceed supported limits.");
        if ((input.Requirements ?? []).Any(x => string.IsNullOrWhiteSpace(x) || x.Length > 1000) || (input.Requirements?.Length ?? 0) > 20) Add("requirements", "Requirements contain an unsupported value.");
        return errors.Count == 0 ? null : errors;
    }

    private static async Task<(Guid CategoryId, Guid[] SkillIds, Dictionary<string,string[]>? Error)> ResolveReferences(NpgsqlConnection connection, NpgsqlTransaction transaction, TaskWriteInput input, CancellationToken ct,TaskDto? previous=null)
    {
        if(await GeographicSelection.Validate(connection,transaction,input.LocationId,ct) is {} geoError)return (Guid.Empty,[],new(){["locationId"]=[geoError]});
        await using var category = connection.CreateCommand(); category.Transaction = transaction;
        category.CommandText = "SELECT id FROM ref.category WHERE mode = 'forge' AND is_active AND (id::text = @id OR slug = @id) LIMIT 1;";
        category.Parameters.AddWithValue("id", input.CategoryId!.Trim());
        var categoryId = await category.ExecuteScalarAsync(ct) as Guid?;
        if (categoryId is null) return (Guid.Empty, [], new() { ["categoryId"] = ["Category is unavailable."] });
        var attributeDefinitions=await AttributeMapValidation.Definitions(connection,transaction,categoryId.Value,ct);
        if(attributeDefinitions.Any(d=>AttributeContract.TryRead(d.Key,d.Validation,out _))){
            var attributeErrors=AttributeMapValidation.Validate(input.CategoryFields??[],attributeDefinitions,input.PublicationState=="published","categoryFields",previous?.CategoryId==categoryId?previous.CategoryFields:null,true);
            if(attributeErrors.Count>0)return (Guid.Empty,[],attributeErrors);
        }
        if(!attributeDefinitions.Any(d=>AttributeContract.TryRead(d.Key,d.Validation,out _))&&input.CategoryFields?.Any(x=>x.Value.ValueKind!=JsonValueKind.String)==true)
            return (Guid.Empty,[],new(){["categoryFields"]=["Structured category values require an available category definition."]});
        await using var skills = connection.CreateCommand(); skills.Transaction = transaction;
        skills.CommandText = "SELECT id, name FROM ref.skill WHERE is_active AND (id::text = ANY(@values) OR lower(regexp_replace(btrim(name), '\\s+', ' ', 'g')) = ANY(@names));";
        var requested = input.SkillIds ?? [];
        skills.Parameters.AddWithValue("values", NpgsqlDbType.Array | NpgsqlDbType.Text, requested);
        skills.Parameters.AddWithValue("names", NpgsqlDbType.Array | NpgsqlDbType.Text, requested.Concat(input.CustomSkills ?? []).Select(ForgeTaskSkills.Normalize).ToArray());
        var found = new List<(Guid Id, string Name)>();
        await using (var reader = await skills.ExecuteReaderAsync(ct)) while (await reader.ReadAsync(ct)) found.Add((reader.GetGuid(0), reader.GetString(1)));
        var keys = new HashSet<string>();
        foreach (var value in requested) {
            var matches = found.Where(item => item.Id.ToString().Equals(value.Trim(), StringComparison.OrdinalIgnoreCase) || ForgeTaskSkills.Normalize(item.Name) == ForgeTaskSkills.Normalize(value)).ToArray();
            if (matches.Length != 1 || !keys.Add("ref:" + matches[0].Id)) return (Guid.Empty, [], new() { ["skillIds"] = ["One or more reference skills are unavailable or duplicated."] });
        }
        foreach (var value in input.CustomSkills ?? []) {
            var matches = found.Where(item => ForgeTaskSkills.Normalize(item.Name) == ForgeTaskSkills.Normalize(value)).ToArray();
            if (matches.Length > 1 || !keys.Add(matches.Length == 1 ? "ref:" + matches[0].Id : "custom:" + ForgeTaskSkills.Normalize(value)))
                return (Guid.Empty, [], new() { ["customSkills"] = ["Required skills must be distinct."] });
        }
        return (categoryId.Value, found.Select(item => item.Id).Distinct().ToArray(), null);
    }

    private static async Task<TaskDto> WriteTask(NpgsqlConnection connection, NpgsqlTransaction transaction, TaskDto? existing, Guid ownerId, string slug, string status, TaskWriteInput input, (Guid CategoryId, Guid[] SkillIds, Dictionary<string,string[]>? Error) refs, CancellationToken ct)
    {
        await using var command = connection.CreateCommand(); command.Transaction = transaction;
        command.CommandText = existing is null ? """
            INSERT INTO app.task (owner_user_id, category_id, title, slug, description, expected_outcome, expected_deliverable, requirements, submission_expectation, budget_type, budget_amount, currency, deadline, duration, experience_level, arrangement, status, published_at, pricing_contract_version)
            VALUES (@owner, @category, @title, @slug, @description, @outcome, @deliverable, @requirements, @submission, @budget_type, @budget_amount, 'PKR', @deadline, @duration, @experience, @arrangement, @status, CASE WHEN @status = 'published' THEN now() END, 1)
            RETURNING id;
            """ : """
            UPDATE app.task SET category_id = @category, title = @title, description = @description, expected_outcome = @outcome, expected_deliverable = @deliverable, requirements = @requirements, submission_expectation = @submission, budget_type = @budget_type, budget_amount = @budget_amount, currency = 'PKR', deadline = @deadline, duration = @duration, experience_level = @experience, arrangement = @arrangement, status = @status, published_at = CASE WHEN @status = 'published' THEN COALESCE(published_at, now()) ELSE published_at END, version = version + 1, updated_at = now()
            WHERE id = @id AND owner_user_id = @owner RETURNING id;
            """;
        command.Parameters.AddWithValue("owner", ownerId); command.Parameters.AddWithValue("category", refs.CategoryId); command.Parameters.AddWithValue("title", input.Title!.Trim()); command.Parameters.AddWithValue("slug", slug); command.Parameters.AddWithValue("description", input.Description!.Trim()); command.Parameters.AddWithValue("outcome", input.ExpectedDeliverable!.Trim()); command.Parameters.AddWithValue("deliverable", input.ExpectedDeliverable.Trim()); command.Parameters.AddWithValue("requirements", input.Requirements ?? []); command.Parameters.AddWithValue("submission", (object?)input.SubmissionExpectation?.Trim() ?? DBNull.Value); command.Parameters.AddWithValue("budget_type", input.BudgetType!); command.Parameters.AddWithValue("budget_amount", input.BudgetAmount!.Value); command.Parameters.AddWithValue("deadline", input.Deadline!.Value); command.Parameters.AddWithValue("duration", (object?)input.Duration?.Trim() ?? DBNull.Value); command.Parameters.AddWithValue("experience", (object?)input.ExperienceLevel ?? DBNull.Value); command.Parameters.AddWithValue("arrangement", input.Arrangement ?? "remote"); command.Parameters.AddWithValue("status", status);
        if (existing is not null) command.Parameters.AddWithValue("id", existing.Id);
        var id = (Guid)(await command.ExecuteScalarAsync(ct))!;
        await using var details = connection.CreateCommand(); details.Transaction = transaction;
        details.CommandText = "UPDATE app.task SET location_id=CASE WHEN @changeGeography THEN @geography ELSE location_id END,category_fields = COALESCE(@fields, category_fields), compensation_conditions = COALESCE(@conditions, compensation_conditions) WHERE id=@id AND owner_user_id=@owner;";
        GeographicSelection.Bind(details,input.LocationId,input.ClearLocation);
        details.Parameters.AddWithValue("fields", NpgsqlDbType.Jsonb, input.CategoryFields is null ? DBNull.Value : System.Text.Json.JsonSerializer.Serialize(input.CategoryFields));
        details.Parameters.AddWithValue("conditions", NpgsqlDbType.Text, (object?)input.CompensationConditions ?? DBNull.Value);
        details.Parameters.AddWithValue("id", id); details.Parameters.AddWithValue("owner", ownerId);
        await details.ExecuteNonQueryAsync(ct);
        await using var replace = connection.CreateCommand(); replace.Transaction = transaction;
        replace.CommandText = "DELETE FROM app.task_skill WHERE task_id = @task; INSERT INTO app.task_skill (task_id, skill_id) SELECT @task, unnest(@skills::uuid[]);";
        replace.Parameters.AddWithValue("task", id); replace.Parameters.AddWithValue("skills", refs.SkillIds); await replace.ExecuteNonQueryAsync(ct);
        await using var custom = connection.CreateCommand(); custom.Transaction = transaction;
        custom.CommandText = "DELETE FROM app.task_custom_skill WHERE task_id=@task; INSERT INTO app.task_custom_skill(task_id,name) SELECT @task, value FROM unnest(@names::text[]) value WHERE NOT EXISTS(SELECT 1 FROM ref.skill s WHERE s.is_active AND lower(regexp_replace(btrim(s.name), '\\s+', ' ', 'g'))=lower(value));";
        custom.Parameters.AddWithValue("task", id);
        custom.Parameters.AddWithValue("names", NpgsqlDbType.Array | NpgsqlDbType.Text, (input.CustomSkills ?? existing?.CustomSkills ?? []).Select(ForgeTaskSkills.Clean).ToArray());
        await custom.ExecuteNonQueryAsync(ct);
        return (await ReadTask(connection, transaction, id, ownerId, ct))!;
    }

    private static async Task<TaskDto?> ReadTask(NpgsqlConnection connection, NpgsqlTransaction? transaction, Guid taskId, Guid ownerId, CancellationToken ct, bool lockRow = false)
    {
        await using var command = connection.CreateCommand(); command.Transaction = transaction;
        command.CommandText = $"""SELECT t.id, t.slug, t.title, t.description, t.expected_deliverable, t.requirements, t.submission_expectation, t.budget_type, t.budget_amount, t.currency, t.deadline, t.duration, t.experience_level, t.arrangement, t.status, t.version, t.created_at, t.updated_at, c.id, c.name, c.slug FROM app.task t JOIN ref.category c ON c.id=t.category_id WHERE t.id=@id AND t.owner_user_id=@owner {(lockRow ? "FOR UPDATE OF t" : "")};""";
        command.Parameters.AddWithValue("id", taskId); command.Parameters.AddWithValue("owner", ownerId);
        await using var reader = await command.ExecuteReaderAsync(ct); if (!await reader.ReadAsync(ct)) return null;
        var value = new TaskDto(reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.IsDBNull(4) ? null : reader.GetString(4), reader.GetFieldValue<string[]>(5), reader.IsDBNull(6) ? null : reader.GetString(6), reader.GetString(7), reader.IsDBNull(8) ? null : reader.GetDecimal(8), reader.GetString(9), reader.IsDBNull(10) ? null : reader.GetFieldValue<DateTimeOffset>(10), reader.IsDBNull(11) ? null : reader.GetString(11), reader.IsDBNull(12) ? null : reader.GetString(12), reader.GetString(13), reader.GetString(14), reader.GetInt32(15), reader.GetFieldValue<DateTimeOffset>(16), reader.GetFieldValue<DateTimeOffset>(17), reader.GetGuid(18), reader.GetString(19), reader.GetString(20), []);
        await reader.CloseAsync();
        await using var details = connection.CreateCommand(); details.Transaction = transaction;
        details.CommandText = "SELECT category_fields::text, compensation_conditions,location_id FROM app.task WHERE id=@id AND owner_user_id=@owner;";
        details.Parameters.AddWithValue("id", taskId); details.Parameters.AddWithValue("owner", ownerId);
        await using (var detailReader = await details.ExecuteReaderAsync(ct))
        {
            if (await detailReader.ReadAsync(ct)) value = value with {
                CategoryFields = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string,JsonElement>>(detailReader.GetString(0)) ?? new(),
                CompensationConditions = detailReader.GetString(1),LocationId=detailReader.IsDBNull(2)?null:detailReader.GetGuid(2)
            };
        }
        await using var skills = connection.CreateCommand(); skills.Transaction = transaction; skills.CommandText = "SELECT s.id, s.name, s.slug FROM app.task_skill ts JOIN ref.skill s ON s.id=ts.skill_id WHERE ts.task_id=@id ORDER BY s.name;"; skills.Parameters.AddWithValue("id", taskId);
        var values = new List<SkillDto>();
        await using (var skillReader = await skills.ExecuteReaderAsync(ct)) while (await skillReader.ReadAsync(ct)) values.Add(new SkillDto(skillReader.GetGuid(0), skillReader.GetString(1), skillReader.GetString(2)));
        await using var custom = connection.CreateCommand(); custom.Transaction = transaction;
        custom.CommandText = "SELECT name FROM app.task_custom_skill WHERE task_id=@id ORDER BY normalized_name"; custom.Parameters.AddWithValue("id",taskId);
        var customNames = new List<string>(); await using (var customReader = await custom.ExecuteReaderAsync(ct)) while (await customReader.ReadAsync(ct)) customNames.Add(customReader.GetString(0));
        return value with { Skills = values, CustomSkills = customNames.ToArray() };
    }

    private static async Task<string> UniqueSlug(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid ownerId, string title, CancellationToken ct)
    {
        var words = new string(title.Trim().ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : ' ').ToArray())
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var normalized = string.Join('-', words);
        normalized = string.IsNullOrWhiteSpace(normalized) ? "task" : normalized[..Math.Min(normalized.Length, 100)];
        var slug = normalized; var sequence = 2;
        while (true) { await using var check=connection.CreateCommand(); check.Transaction=transaction; check.CommandText="SELECT EXISTS (SELECT 1 FROM app.task WHERE owner_user_id=@owner AND slug=@slug);"; check.Parameters.AddWithValue("owner", ownerId); check.Parameters.AddWithValue("slug", slug); if (!(bool)(await check.ExecuteScalarAsync(ct))!) return slug; slug=$"{normalized}-{sequence++}"; }
    }

    private static async Task WriteActivity(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid taskId, Guid actor, string type, CancellationToken ct) { await using var command=connection.CreateCommand(); command.Transaction=transaction; command.CommandText="INSERT INTO app.task_activity (task_id,event_type,actor_user_id) VALUES (@task,@type,@actor);"; command.Parameters.AddWithValue("task",taskId); command.Parameters.AddWithValue("type",type); command.Parameters.AddWithValue("actor",actor); await command.ExecuteNonQueryAsync(ct); }
    private static IResult Unavailable() => Results.Problem(statusCode: 503, title: "Task service unavailable", detail: "The database is not configured.");
    private static IResult DatabaseFailure() => Results.Problem(statusCode: 503, title: "Task service unavailable", detail: "The task could not be saved. Try again.");
}

public sealed record TaskWriteInput(string? Title, string? CategoryId, string[]? SkillIds, string? Description, string? ExpectedDeliverable, string[]? Requirements, string? SubmissionExpectation, string? BudgetType, decimal? BudgetAmount, string? Currency, DateTimeOffset? Deadline, string? Duration, string? ExperienceLevel, string? Arrangement, string? PublicationState, int? Version)
{
    public Guid? LocationId { get; init; }
    public bool ClearLocation { get; init; }
    public string[]? CustomSkills { get; init; }
    public Dictionary<string,JsonElement>? CategoryFields { get; init; }
    public string? CompensationConditions { get; init; }
}
public sealed record SkillDto(Guid Id, string Name, string Slug);
public sealed record TaskDto(Guid Id, string Slug, string Title, string Description, string? ExpectedDeliverable, string[] Requirements, string? SubmissionExpectation, string BudgetType, decimal? BudgetAmount, string Currency, DateTimeOffset? Deadline, string? Duration, string? ExperienceLevel, string Arrangement, string Status, int Version, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, Guid CategoryId, string CategoryName, string CategorySlug, IReadOnlyList<SkillDto> Skills)
{
    public Guid? LocationId { get; init; }
    public string[] CustomSkills { get; init; } = [];
    public Dictionary<string,JsonElement> CategoryFields { get; init; } = new();
    public string CompensationConditions { get; init; } = "";
}
