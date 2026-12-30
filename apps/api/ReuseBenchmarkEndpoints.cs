using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using System.Globalization;
using Npgsql;

namespace Conflumix.Api;

public static class ReuseBenchmarkEndpoints
{
    public static IEndpointRouteBuilder MapReuseBenchmarkEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/reuse/listings/{id:guid}/benchmark", Get).RequireRateLimiting("seller");
        app.MapGet("/api/seller/reuse/listings/{id:guid}/benchmark", GetSeller)
            .RequireAuthorization().RequireRateLimiting("seller");
        app.MapGet("/api/account/reuse/listings/{id:guid}/benchmark", GetPersonal)
            .RequireAuthorization().RequireRateLimiting("seller");
        return app;
    }

    private static Task<IResult> Get(Guid id, HttpRequest request, ConflumixDatabase database,
        IHttpClientFactory clients, IConfiguration configuration, CancellationToken ct)
        => GetCore(id, request, database, clients, configuration, null, ct);

    private static async Task<IResult> GetSeller(Guid id, HttpRequest request, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, IHttpClientFactory clients,
        IConfiguration configuration, CancellationToken ct)
    {
        var profile = await profiles.EnsureAsync(principal, ct);
        if (profile is null) return Results.Unauthorized();
        if (profile.Status != "active" || !profile.SellerAccess.HasSellerWorkspace) return Results.Forbid();
        return await GetCore(id, request, database, clients, configuration, profile.AccountId, ct);
    }

    private static async Task<IResult> GetPersonal(Guid id, HttpRequest request, ClaimsPrincipal principal,
        ProfileStore profiles, ConflumixDatabase database, IHttpClientFactory clients,
        IConfiguration configuration, CancellationToken ct)
    {
        var profile = await profiles.EnsureAsync(principal, ct);
        if (profile is not { Status: "active" }) return Results.Unauthorized();
        return await GetCore(id, request, database, clients, configuration, profile.AccountId, ct);
    }

    private static async Task<IResult> GetCore(Guid id, HttpRequest request, ConflumixDatabase database,
        IHttpClientFactory clients, IConfiguration configuration, Guid? actorId, CancellationToken ct)
    {
        if (request.Query.Count > 5 || request.Query.Any(x => x.Value.Count != 1 || x.Key is not ("source" or "scope" or "condition" or "location" or "days")))
            return Results.BadRequest(new { error = "Invalid benchmark filters." });
        var source = request.Query["source"].ToString();
        var scope = request.Query["scope"].ToString();
        var conditionFilter = request.Query["condition"].ToString();
        var locationFilter = request.Query["location"].ToString();
        var daysText = request.Query["days"].ToString();
        if (source == "") source = "asking";
        if (scope == "") scope = "exact";
        if (conditionFilter == "") conditionFilter = "same";
        if (locationFilter == "") locationFilter = "all";
        if (daysText == "") daysText = "365";
        if (source is not ("asking" or "completed") || scope is not ("exact" or "model" or "brand") ||
            conditionFilter is not ("same" or "all") || locationFilter is not ("same" or "all") ||
            daysText is not ("90" or "365" or "0"))
            return Results.BadRequest(new { error = "Invalid benchmark filters." });
        if (database.DataSource is null) return Results.StatusCode(503);
        await using var db = await database.DataSource.OpenObservedConnectionAsync(ct);
        const string targetSql = """
            select l.asking_price,l.category_id,l.custom_category_id,l.brand,l.model,l.condition,
              (l.attributes - ARRAY(SELECT id::text FROM ref.category_attribute_definition WHERE key='condition')
                - ARRAY(SELECT id::text FROM app.seller_custom_attribute_definition WHERE key='condition'))::text,
              l.locality_id,l.community_region,l.community_city,l.owner_user_id is not null,l.currency
            from app.reuse_listing l
            left join app.app_user owner on owner.id=l.owner_user_id and owner.status='active'
            left join app.seller_profile seller on seller.id=l.seller_profile_id
            left join app.seller_participation participation on participation.seller_profile_id=seller.id
              and participation.mode='reuse' and participation.status='active'
            left join app.store store on store.seller_profile_id=seller.id and store.mode='reuse' and store.status='active'
            where l.id=@id and ((l.status in ('active','reserved','sold')
              and (owner.id is not null or (participation.id is not null and store.id is not null)))
              or (l.status='draft' and @actor::uuid is not null and
                (owner.id is not null and l.owner_user_id=@actor or
                 seller.user_id=@actor and participation.id is not null and store.id is not null)))
            """;
        decimal asking; Guid? category, custom, locality; string? brand, model, communityRegion, communityCity; string condition, attributes, currency; bool personal;
        await using (var target = new NpgsqlCommand(targetSql, db))
        {
            target.Parameters.AddWithValue("id", id);
            target.Parameters.AddWithValue("actor", (object?)actorId ?? DBNull.Value);
            await using var row = await target.ExecuteReaderAsync(ct);
            if (!await row.ReadAsync(ct)) return Results.NotFound();
            asking = row.GetDecimal(0); category = row.IsDBNull(1) ? null : row.GetGuid(1);
            custom = row.IsDBNull(2) ? null : row.GetGuid(2);
            brand = row.IsDBNull(3) ? null : row.GetString(3);
            model = row.IsDBNull(4) ? null : row.GetString(4);
            condition = row.GetString(5);
            attributes = row.GetString(6);
            locality = row.IsDBNull(7) ? null : row.GetGuid(7);
            communityRegion = row.IsDBNull(8) ? null : row.GetString(8);
            communityCity = row.IsDBNull(9) ? null : row.GetString(9);
            personal = row.GetBoolean(10); currency = row.GetString(11);
        }
        if (string.IsNullOrWhiteSpace(brand) || (scope is "model" or "exact") && string.IsNullOrWhiteSpace(model))
            return Results.Ok(new { source, scope, comparableDefinition = "Missing brand or model",
                comparableListings = Array.Empty<object>(), analysis = new { status = "insufficient", count = 0,
                    minimumCount = source == "completed" ? 10 : 5,
                    reason = "The listing needs a brand and model for a meaningful comparison." } });
        var specification = SpecificationKey(attributes);
        if (scope == "exact" && specification is null || currency != "PKR")
            return Results.Ok(new { source, scope, comparableDefinition = "No recorded specifications",
                comparableListings = Array.Empty<object>(), analysis = new { status = "insufficient", count = 0,
                    minimumCount = source == "completed" ? 10 : 5,
                    reason = "No recorded specifications are available for an exact comparison." } });
        // The category and brand predicates bound the scan. A model comparison never broadens silently.
        var sql = source == "asking" ? """
            select l.asking_price,l.condition,coalesce(locality.name,''),l.published_at,
              l.id,l.title,media.id,labeled.attributes::text,null::numeric,null::boolean,
              case when owner.id is not null then 'personal' else 'professional' end,
              (l.attributes - ARRAY(SELECT id::text FROM ref.category_attribute_definition WHERE key='condition')
                - ARRAY(SELECT id::text FROM app.seller_custom_attribute_definition WHERE key='condition'))::text
            from app.reuse_listing l
            left join app.app_user owner on owner.id=l.owner_user_id and owner.status='active'
            left join app.seller_profile seller on seller.id=l.seller_profile_id
            left join app.seller_participation participation on participation.seller_profile_id=seller.id
              and participation.mode='reuse' and participation.status='active'
            left join app.store store on store.seller_profile_id=seller.id and store.mode='reuse' and store.status='active'
            left join ref.locality locality on locality.id=l.locality_id
            left join lateral (select m.id from app.reuse_media m
              join app.uploaded_asset asset on asset.id=m.asset_id and asset.deleted_at is null
                and asset.bucket='product-media' and asset.mime_type like 'image/%'
              where m.listing_id=l.id order by m.is_primary desc,m.sort_order,m.id limit 1) media on true
            left join lateral (select coalesce(jsonb_object_agg(coalesce(reference.label,custom.label),field_value.value)
              filter (where coalesce(reference.label,custom.label) is not null),'{}'::jsonb) as attributes
              from jsonb_each_text(l.attributes) field_value
              left join ref.category_attribute_definition reference on reference.id::text=field_value.key
              left join app.seller_custom_attribute_definition custom on custom.id::text=field_value.key) labeled on true
            where l.id<>@id and l.status='active' and l.asking_price>0
              and l.currency='PKR' and (l.owner_user_id is not null)=@personal
              and l.title !~* 'RELAY-DEMO-[0-9]{3} sample$'
              and (owner.id is not null or (participation.id is not null and store.id is not null))
              and l.category_id is not distinct from @category and l.custom_category_id is not distinct from @custom
              and lower(trim(l.brand))=lower(trim(@brand))
              and (@model::text is null or lower(trim(l.model))=lower(trim(@model::text)))
              and (@condition_filter='all' or l.condition=@condition)
              and (@location_filter='all' or (@community_region::text is not null
                and l.community_region=@community_region and l.community_city=@community_city)
                or (@community_region::text is null and l.locality_id is not distinct from @locality))
              and (@days=0 or l.published_at>=now()-make_interval(days=>@days))
            order by l.published_at desc nulls last,l.id desc limit 1001
            """ : """
            select t.agreed_price,l.condition,coalesce(locality.name,''),t.completed_at,
              null::uuid,null::text,null::uuid,labeled.attributes::text,
              t.original_asking_price,t.offer_id is not null,'professional'::text,
              (l.attributes - ARRAY(SELECT id::text FROM ref.category_attribute_definition WHERE key='condition')
                - ARRAY(SELECT id::text FROM app.seller_custom_attribute_definition WHERE key='condition'))::text
            from app.reuse_transaction t
            join app.reuse_listing l on l.id=t.listing_id
            left join ref.locality locality on locality.id=l.locality_id
            left join lateral (select coalesce(jsonb_object_agg(coalesce(reference.label,custom.label),field_value.value)
              filter (where coalesce(reference.label,custom.label) is not null),'{}'::jsonb) as attributes
              from jsonb_each_text(l.attributes) field_value
              left join ref.category_attribute_definition reference on reference.id::text=field_value.key
              left join app.seller_custom_attribute_definition custom on custom.id::text=field_value.key) labeled on true
            where l.id<>@id and l.seller_profile_id is not null and t.status='completed' and t.agreed_price>0
              and t.currency='PKR' and l.currency='PKR' and l.updated_at<=t.completed_at
              and l.title !~* 'RELAY-DEMO-[0-9]{3} sample$'
              and t.payment_state in ('sandbox_confirmed','offline_recorded')
              and exists(select 1 from app.payment p where p.subject_type='reuse_transaction' and p.subject_id=t.id
                and p.state=t.payment_state and p.currency=t.currency and p.amount_minor=t.total*100)
              and l.category_id is not distinct from @category and l.custom_category_id is not distinct from @custom
              and lower(trim(l.brand))=lower(trim(@brand))
              and (@model::text is null or lower(trim(l.model))=lower(trim(@model::text)))
              and (@condition_filter='all' or l.condition=@condition)
              and (@location_filter='all' or (@community_region::text is not null
                and l.community_region=@community_region and l.community_city=@community_city)
                or (@community_region::text is null and l.locality_id is not distinct from @locality))
              and (@days=0 or t.completed_at>=now()-make_interval(days=>@days))
              and not exists(select 1 from app.reuse_refund_resolution refund where refund.transaction_id=t.id
                and refund.state in ('offline_recorded','provider_confirmed'))
            order by t.completed_at desc nulls last,t.id desc limit 1001
            """;
        var observations = new List<object>();
        var publicComparables = new List<object>();
        var candidateIds = new List<Guid>();
        await using (var cmd = new NpgsqlCommand(sql, db))
        {
            cmd.Parameters.AddWithValue("id", id);
            cmd.Parameters.AddWithValue("category", NpgsqlTypes.NpgsqlDbType.Uuid).Value = (object?)category ?? DBNull.Value;
            cmd.Parameters.AddWithValue("custom", NpgsqlTypes.NpgsqlDbType.Uuid).Value = (object?)custom ?? DBNull.Value;
            cmd.Parameters.AddWithValue("personal", personal);
            cmd.Parameters.AddWithValue("brand", brand!);
            cmd.Parameters.AddWithValue("model", scope is "model" or "exact" ? model! : DBNull.Value);
            cmd.Parameters.AddWithValue("scope", scope);
            cmd.Parameters.AddWithValue("attributes", attributes);
            cmd.Parameters.AddWithValue("condition", condition);
            cmd.Parameters.AddWithValue("condition_filter", conditionFilter);
            cmd.Parameters.AddWithValue("location_filter", locationFilter);
            cmd.Parameters.AddWithValue("locality", NpgsqlTypes.NpgsqlDbType.Uuid).Value = (object?)locality ?? DBNull.Value;
            cmd.Parameters.AddWithValue("community_region", (object?)communityRegion ?? DBNull.Value);
            cmd.Parameters.AddWithValue("community_city", (object?)communityCity ?? DBNull.Value);
            cmd.Parameters.AddWithValue("days", int.Parse(daysText));
            await using var rows = await cmd.ExecuteReaderAsync(ct);
            var candidates = 0;
            while (await rows.ReadAsync(ct))
            {
                if (++candidates > 1000) return Results.Json(new { error = "Price source exceeds its safe bound; narrow the period or scope." }, statusCode: 503);
                if (scope == "exact" && SpecificationKey(rows.GetString(11)) != specification) continue;
                observations.Add(new { price = rows.GetDecimal(0), condition = rows.GetString(1),
                    locality = rows.GetString(2), date = rows.IsDBNull(3) ? "" : rows.GetDateTime(3).ToString("yyyy-MM-dd"),
                    attributes = JsonSerializer.Deserialize<Dictionary<string,string>>(rows.GetString(7)) ?? [],
                    originalAskingPrice = rows.IsDBNull(8) ? (decimal?)null : rows.GetDecimal(8),
                    negotiated = rows.IsDBNull(9) ? (bool?)null : rows.GetBoolean(9) });
                if (source == "asking" && publicComparables.Count < 12)
                {
                    var listingId = rows.GetGuid(4);
                    publicComparables.Add(new { id = listingId, title = rows.GetString(5), sellerPathway = rows.GetString(10),
                        askingPrice = rows.GetDecimal(0), condition = rows.GetString(1), locality = rows.GetString(2),
                        imageUrl = rows.IsDBNull(6) ? null : $"/api/reuse/listings/{listingId}/images/{rows.GetGuid(6)}" });
                }
                if (source == "asking") candidateIds.Add(rows.GetGuid(4));
            }
        }
        var historyObservations = new List<object>();
        if (candidateIds.Count > 0)
        {
            await using var history = new NpgsqlCommand("""
                select listing_id,asking_price,changed_at
                from app.reuse_price_history
                where listing_id=any(@ids) and asking_price>0
                  and (@days=0 or changed_at>=now()-make_interval(days=>@days))
                order by changed_at desc,id desc limit 5001
                """, db);
            history.Parameters.AddWithValue("ids", candidateIds.ToArray());
            history.Parameters.AddWithValue("days", int.Parse(daysText));
            await using var rows = await history.ExecuteReaderAsync(ct);
            while (await rows.ReadAsync(ct)) historyObservations.Add(new {
                listingId = rows.GetGuid(0).ToString(), price = rows.GetDecimal(1),
                date = rows.GetDateTime(2).ToString("yyyy-MM-dd") });
            if (historyObservations.Count > 5000) return Results.StatusCode(503);
        }
        await db.CloseAsync(); // Do not occupy a database session during Python computation.
        if (!Uri.TryCreate(configuration["Analytics:BaseUrl"], UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
            return Results.StatusCode(503);
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            using var response = await clients.CreateClient(ProductionDeployment.AnalyticsClient).PostAsJsonAsync(new Uri(uri, "/v1/reuse/price-benchmark"),
                new { askingPrice = asking, source, controlledModel = scope != "brand", observations, historyObservations }, timeout.Token);
            if (!response.IsSuccessStatusCode) return Results.StatusCode(503);
            var analysis = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: timeout.Token);
            return Results.Ok(new { source, scope, conditionFilter, locationFilter, days = int.Parse(daysText), population = source == "completed" ? "Professional completed settled per-item merchandise" : personal ? "Community active per-item asking prices" : "Professional active per-item asking prices",
                condition, comparableDefinition = scope switch {
                "exact" => "Same category, brand, model and full known typed specifications; PKR per item. Condition and location follow the selected controls. Asking populations are separated by pathway.",
                "model" => "Same category, brand, model and condition; specifications may differ",
                _ => "Same category and brand; models and specifications may differ" },
                comparableListings = publicComparables, analysis });
        }
        catch (HttpRequestException) { return Results.StatusCode(503); }
        catch (JsonException) { return Results.StatusCode(503); }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested) { return Results.StatusCode(503); }
    }

    // Reuse the platform unit catalogue. Unknown/null/empty specifications never
    // form an exact cohort; inventory quantity is not a package-size inference.
    public static string? SpecificationKey(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.EnumerateObject().Any()) return null;
            object Canonical(JsonElement value)
            {
                switch (value.ValueKind)
                {
                    case JsonValueKind.String:
                        var text = string.Join(' ', (value.GetString() ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();
                        if (text.Length == 0 || text is "unknown" or "not specified" or "n/a") throw new FormatException();
                        return text;
                    case JsonValueKind.Number: return new { number = value.GetDecimal().ToString("G29", CultureInfo.InvariantCulture) };
                    case JsonValueKind.True: return true;
                    case JsonValueKind.False: return false;
                    case JsonValueKind.Array:
                        var array = value.EnumerateArray().Select(Canonical).ToArray(); if (array.Length == 0) throw new FormatException(); return array;
                    case JsonValueKind.Object:
                        if (value.TryGetProperty("unit", out var unit))
                        {
                            if (!TypedAttributes.Units.TryGetValue(unit.GetString() ?? "", out var metadata)) throw new FormatException();
                            var result = new SortedDictionary<string, object> { ["unit"] = metadata.Canonical };
                            foreach (var field in value.EnumerateObject().Where(p => p.Name != "unit"))
                                result[field.Name] = checked(field.Value.GetDecimal()*metadata.Factor).ToString("G29", CultureInfo.InvariantCulture);
                            if (result.Count == 1) throw new FormatException();
                            return result;
                        }
                        var fields = new SortedDictionary<string, object>();
                        foreach (var field in value.EnumerateObject()) fields[field.Name] = Canonical(field.Value);
                        if (fields.Count == 0) throw new FormatException(); return fields;
                    default: throw new FormatException();
                }
            }
            return JsonSerializer.Serialize(Canonical(doc.RootElement));
        }
        catch (Exception error) when (error is JsonException or FormatException or InvalidOperationException or OverflowException) { return null; }
    }
}
