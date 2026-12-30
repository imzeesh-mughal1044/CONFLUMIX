using System.Security.Claims;
using System.Text.Json;
using System.Globalization;
using System.Net.Mail;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

public static class ReuseListingEndpoints
{
    private const int MaxImages = 20;
    private static readonly HashSet<string> Conditions = ["new", "like_new", "good", "fair", "needs_repair", "refurbished"];
    private static readonly HashSet<string> Classifications = ["pre_owned", "refurbished", "surplus"];
    private static readonly HashSet<string> HandoverOptions = ["pickup", "meetup", "delivery"];
    private static readonly HashSet<string> PaymentOptions = ["cod", "safepay", "cash_handover"];
    private static readonly HashSet<string> CommercialPaymentOptions = ["cod", "safepay"];
    private static readonly HashSet<string> PakistanRegions = ["Punjab", "Sindh", "Khyber Pakhtunkhwa", "Balochistan", "Islamabad Capital Territory", "Gilgit-Baltistan", "Azad Jammu and Kashmir"];

    public static void MapReuseListingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/seller/reuse/listings").RequireAuthorization().RequireRateLimiting("seller");
        group.MapGet("", List).RequireRateLimiting(AnalyticsRateLimiting.WorkspacePolicy);
        group.MapGet("/management", Management).RequireRateLimiting(AnalyticsRateLimiting.WorkspacePolicy);
        group.MapGet("/analytics", Analytics).RequireRateLimiting(AnalyticsRateLimiting.Policy);
        group.MapGet("/intelligence", ReuseResaleIntelligenceEndpoints.Get).RequireRateLimiting(AnalyticsRateLimiting.Policy);
        group.MapGet("/{id:guid}", Get);
        group.MapPost("", Create);
        group.MapPut("/{id:guid}", Update);
        group.MapPatch("/{id:guid}/commercial-settings", SaveCommercialSettings);
        group.MapPost("/{id:guid}/publish", Publish);
        group.MapPost("/{id:guid}/deactivate", Deactivate);
        group.MapPost("/{id:guid}/reactivate", Reactivate);
        group.MapDelete("/{id:guid}", RemoveDraft);
        group.MapPost("/{id:guid}/media", AddMedia);
        group.MapPut("/{id:guid}/media/order", OrderMedia);
        group.MapDelete("/{id:guid}/media/{mediaId:guid}", RemoveMedia);

        var personal = app.MapGroup("/api/account/reuse/listings").RequireAuthorization().RequireRateLimiting("seller");
        personal.MapGet("", List).RequireRateLimiting(AnalyticsRateLimiting.WorkspacePolicy);
        personal.MapGet("/management", Management).RequireRateLimiting(AnalyticsRateLimiting.WorkspacePolicy);
        personal.MapGet("/intelligence", ReuseResaleIntelligenceEndpoints.Get).RequireRateLimiting(AnalyticsRateLimiting.Policy);
        personal.MapGet("/categories", PersonalCategories);
        personal.MapGet("/location-suggestion", PersonalLocationSuggestion);
        personal.MapGet("/{id:guid}", Get);
        personal.MapPost("", Create);
        personal.MapPut("/{id:guid}", Update);
        personal.MapPost("/{id:guid}/publish", Publish);
        personal.MapPost("/{id:guid}/deactivate", Deactivate);
        personal.MapPost("/{id:guid}/reactivate", Reactivate);
        personal.MapPost("/{id:guid}/sold", MarkSold);
        personal.MapDelete("/{id:guid}", RemoveDraft);
        personal.MapPost("/{id:guid}/media", AddMedia);
        personal.MapPut("/{id:guid}/media/order", OrderMedia);
        personal.MapDelete("/{id:guid}/media/{mediaId:guid}", RemoveMedia);
    }

    internal static async Task<(Context? Value, IResult? Error)> Authorize(ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, HttpContext http, CancellationToken ct)
    {
        if (database.DataSource is null) return (null, Results.Problem(statusCode: 503, title: "RELAY listing service unavailable"));
        var profile = await profiles.EnsureAsync(principal, ct);
        if (profile is null) return (null, Results.Unauthorized());
        if (profile.Status != "active") return (null, Results.Forbid());
        if (http.Request.Path.StartsWithSegments("/api/account/reuse/listings"))
            return (new Context(profile.AccountId, profile.AccountId, "individual", Guid.Empty, true), null);
        if (!profile.SellerAccess.HasSellerWorkspace) return (null, Results.Forbid());
        await using var db = await database.DataSource.OpenObservedConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            select s.id,s.user_id,s.seller_type,st.id from app.seller_profile s
            join app.seller_participation p on p.seller_profile_id=s.id and p.mode='reuse' and p.status='active'
            join app.store st on st.seller_profile_id=s.id and st.mode='reuse' and st.status='active'
            join app.seller_category_configuration c on c.seller_profile_id=s.id and c.store_id=st.id and c.mode='reuse' and c.completed_at is not null
            where s.user_id=@user limit 1
            """, db);
        cmd.Parameters.AddWithValue("user", profile.AccountId);
        await using var row = await cmd.ExecuteReaderAsync(ct);
        return await row.ReadAsync(ct)
            ? (new Context(row.GetGuid(0), row.GetGuid(1), row.GetString(2), row.GetGuid(3), false), null)
            : (null, Results.Forbid());
    }

    private static async Task<IResult> List(ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, HttpContext http, CancellationToken ct)
    {
        var auth = await Authorize(principal, profiles, database, http, ct); if (auth.Error is not null) return auth.Error;
        await using var db = await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("select id from app.reuse_listing where ((not @personal and seller_profile_id=@seller) or (@personal and owner_user_id=@seller)) order by updated_at desc,id desc limit 200", db);
        cmd.Parameters.AddWithValue("seller", auth.Value!.Value.SellerId);
        cmd.Parameters.AddWithValue("personal", auth.Value.Value.Personal);
        var ids = new List<Guid>(); await using (var row = await cmd.ExecuteReaderAsync(ct)) while (await row.ReadAsync(ct)) ids.Add(row.GetGuid(0));
        var items = new List<ListingResponse>();
        foreach (var id in ids) if (await Read(db, null, auth.Value.Value, id, false, ct) is { } item) items.Add(item);
        return Results.Ok(items);
    }

    private static async Task<IResult> PersonalCategories(ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, CancellationToken ct)
    {
        if (database.DataSource is null) return Results.StatusCode(503);
        var profile = await profiles.EnsureAsync(principal, ct);
        if (profile is not { Status: "active" }) return Results.Forbid();
        await using var db = await database.DataSource.OpenObservedConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            select c.id,c.name,d.id,d.label,d.data_type,d.is_required,d.allowed_values::text,d.sort_order,d.unit,d.validation::text
            from ref.category c
            left join ref.category_attribute_definition d on d.category_id=c.id and d.is_active
            where c.mode='reuse' and c.is_active and c.parent_id is null
            order by c.sort_order,c.name,d.sort_order,d.label
            """, db);
        var categories = new List<object>();
        Guid? current = null; string? name = null;
        var fields = new List<object>();
        await using var rows = await cmd.ExecuteReaderAsync(ct);
        while (await rows.ReadAsync(ct))
        {
            var id = rows.GetGuid(0);
            if (current != id)
            {
                if (current.HasValue) categories.Add(new { id = current.Value, name, attributes = fields.ToArray() });
                current = id; name = rows.GetString(1); fields = [];
            }
            if (!rows.IsDBNull(2)) fields.Add(new { id = rows.GetGuid(2), label = rows.GetString(3), dataType = rows.GetString(4), required = rows.GetBoolean(5), allowedValues = rows.IsDBNull(6) ? Array.Empty<string>() : JsonSerializer.Deserialize<string[]>(rows.GetString(6)) ?? [], sortOrder = rows.GetInt32(7), unit=rows.IsDBNull(8)?null:rows.GetString(8), validation=rows.IsDBNull(9)?(JsonElement?)null:JsonSerializer.Deserialize<JsonElement>(rows.GetString(9)) });
        }
        if (current.HasValue) categories.Add(new { id = current.Value, name, attributes = fields.ToArray() });
        return Results.Ok(categories);
    }

    private static async Task<IResult> PersonalLocationSuggestion(ClaimsPrincipal principal, ProfileStore profiles,
        ConflumixDatabase database, CancellationToken ct)
    {
        if (database.DataSource is null) return Results.StatusCode(503);
        var account = await profiles.EnsureAsync(principal, ct);
        if (account is not { Status: "active" }) return Results.Unauthorized();
        await using var db = await database.DataSource.OpenObservedConnectionAsync(ct);
        await using var command = new NpgsqlCommand("""
            select coalesce(nullif(p.city,''),loc.city),loc.name
            from app.user_profile p left join ref.locality loc on loc.id=p.locality_id
            where p.user_id=@owner
            """, db);
        command.Parameters.AddWithValue("owner", account.AccountId);
        await using var row = await command.ExecuteReaderAsync(ct);
        return await row.ReadAsync(ct)
            ? Results.Ok(new { city = row.IsDBNull(0) ? null : row.GetString(0), area = row.IsDBNull(1) ? null : row.GetString(1) })
            : Results.Ok(new { city = (string?)null, area = (string?)null });
    }

    private static async Task<IResult> Management(string? section, string? search, Guid? categoryId, string? condition, decimal? minPrice, decimal? maxPrice, bool? negotiable, string? sort, int? page, int? pageSize, ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, HttpContext http, CancellationToken ct)
    {
        var auth = await Authorize(principal, profiles, database, http, ct); if (auth.Error is not null) return auth.Error;
        section ??= "all"; sort ??= "updated";
        if (section is not ("all" or "published" or "drafts" or "reserved" or "sold" or "deactivated") ||
            sort is not ("updated" or "newest" or "oldest" or "price_asc" or "price_desc" or "title") ||
            condition is not null && !Conditions.Contains(condition) ||
            page is < 1 or > 100000 || pageSize is < 1 or > 50 ||
            minPrice is < 0 || maxPrice is < 0 || minPrice > maxPrice || search?.Length > 120)
            return Bad("Invalid listing filters or pagination.");
        var offset = ((page ?? 1) - 1) * (pageSize ?? 20);
        var status = section switch { "published" => "active", "drafts" => "draft", "reserved" => "reserved", "sold" => "sold", "deactivated" => "removed", _ => null };
        var order = sort switch { "newest" => "created_at desc,id desc", "oldest" => "created_at asc,id asc", "price_asc" => "asking_price asc,id asc", "price_desc" => "asking_price desc,id desc", "title" => "lower(title) asc,id asc", _ => "updated_at desc,id desc" };
        await using var db = await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand($"""
            with owned as (select * from app.reuse_listing where ((not @personal and seller_profile_id=@seller) or (@personal and owner_user_id=@seller)) and (status<>'removed' or published_at is not null)),
            filtered as (select * from owned where (@status is null or status=@status)
                and (@search='' or title ilike '%' || @search || '%' or brand ilike '%' || @search || '%' or model ilike '%' || @search || '%' or exists(select 1 from ref.category c where c.id=category_id and c.name ilike '%' || @search || '%') or exists(select 1 from app.seller_custom_category c where c.id=custom_category_id and c.name ilike '%' || @search || '%'))
                and (@category is null or category_id=@category or custom_category_id=@category)
                and (@condition is null or condition=@condition)
                and (@min is null or asking_price>=@min) and (@max is null or asking_price<=@max)
                and (@negotiable is null or negotiable=@negotiable))
            select page.id,(select count(*) from filtered) total,
                (select count(*) from owned) all_count,
                (select count(*) from owned where status='active') published_count,
                (select count(*) from owned where status='draft') draft_count,
                (select count(*) from owned where status='reserved') reserved_count,
                (select count(*) from owned where status='sold') sold_count,
                (select count(*) from owned where status='removed' and published_at is not null) deactivated_count,
                (select count(*) from owned where status in ('active','reserved')
                  and (not ('delivery'=any(handover_methods)) or
                    not ('cod'=any(payment_methods) or 'safepay'=any(payment_methods)))) checkout_setup_needed,
                exists(select 1 from app.store_shipping_policy where store_id=@store) shipping_configured
            from (select 1) anchor left join lateral (select id from filtered order by {order} limit @limit offset @offset) page on true
            """, db);
        cmd.Parameters.AddWithValue("seller", auth.Value!.Value.SellerId);
        cmd.Parameters.AddWithValue("store", auth.Value.Value.StoreId);
        cmd.Parameters.AddWithValue("personal", auth.Value.Value.Personal);
        Nullable(cmd, "status", NpgsqlDbType.Text, status); cmd.Parameters.AddWithValue("search", search?.Trim() ?? "");
        Nullable(cmd, "category", NpgsqlDbType.Uuid, categoryId); Nullable(cmd, "condition", NpgsqlDbType.Text, condition);
        Nullable(cmd, "min", NpgsqlDbType.Numeric, minPrice); Nullable(cmd, "max", NpgsqlDbType.Numeric, maxPrice);
        Nullable(cmd, "negotiable", NpgsqlDbType.Boolean, negotiable); cmd.Parameters.AddWithValue("limit", pageSize ?? 20); cmd.Parameters.AddWithValue("offset", offset);
        var ids = new List<Guid>(); long total = 0, all = 0, published = 0, drafts = 0, reserved = 0, sold = 0, deactivated = 0, checkoutSetupNeeded = 0;
        var shippingConfigured = false;
        await using (var rows = await cmd.ExecuteReaderAsync(ct)) while (await rows.ReadAsync(ct))
        {
            if (!rows.IsDBNull(0)) ids.Add(rows.GetGuid(0)); total = rows.GetInt64(1); all = rows.GetInt64(2); published = rows.GetInt64(3);
            drafts = rows.GetInt64(4); reserved = rows.GetInt64(5); sold = rows.GetInt64(6); deactivated = rows.GetInt64(7);
            checkoutSetupNeeded = rows.GetInt64(8); shippingConfigured = rows.GetBoolean(9);
        }
        var items = new List<ListingResponse>();
        foreach (var id in ids) if (await Read(db, null, auth.Value.Value, id, false, ct) is { } item) items.Add(item);
        return Results.Ok(new { items, total, page = page ?? 1, pageSize = pageSize ?? 20,
            counts = new { all, published, drafts, reserved, sold, deactivated },
            commercialSetup = new { shippingConfigured, checkoutSetupNeeded } });
    }

    private static async Task<IResult> Analytics(HttpRequest request, ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, IHttpClientFactory clients, IConfiguration configuration, CancellationToken ct)
    {
        var auth = await Authorize(principal, profiles, database, request.HttpContext, ct); if (auth.Error is not null) return auth.Error;
        if (request.Query.Keys.Any(key => key is not ("from" or "to" or "category" or "condition" or "listingStatus" or "productId"))) return Bad("Unsupported analytics filter.");
        var fromText = request.Query["from"].ToString(); var toText = request.Query["to"].ToString();
        if ((fromText.Length > 0 && !DateOnly.TryParseExact(fromText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)) ||
            (toText.Length > 0 && !DateOnly.TryParseExact(toText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)))
            return Bad("Invalid analytics date range.");
        DateOnly? from = fromText.Length > 0 ? DateOnly.ParseExact(fromText, "yyyy-MM-dd", CultureInfo.InvariantCulture) : null;
        DateOnly? to = toText.Length > 0 ? DateOnly.ParseExact(toText, "yyyy-MM-dd", CultureInfo.InvariantCulture) : null;
        if (from > to || (from is not null && to is not null && to.Value.DayNumber - from.Value.DayNumber > 731)) return Bad("Date range must be ordered and at most two years.");
        var category = request.Query["category"].ToString();
        var condition = request.Query["condition"].ToString();
        var listingStatus = request.Query["listingStatus"].ToString();
        var productId = request.Query["productId"].ToString();
        if (category.Length > 100 || condition.Length > 40 || listingStatus.Length > 40 ||
            (productId.Length > 0 && !Guid.TryParse(productId, out _))) return Bad("Invalid analytics filter.");
        await using var db = await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            select l.id,l.status,l.availability,l.asking_price,l.condition,
              coalesce(c.name,cc.name,'Uncategorized') category,l.created_at,l.published_at,
              l.title,l.quantity,coalesce(saves.count,0) saved_count,cover.id cover_media_id
            from app.reuse_listing l
            left join ref.category c on c.id=l.category_id
            left join app.seller_custom_category cc on cc.id=l.custom_category_id
            left join lateral (select count(*) count from app.saved_item s where s.reuse_listing_id=l.id) saves on true
            left join lateral (select m.id from app.reuse_media m join app.uploaded_asset a on a.id=m.asset_id and a.deleted_at is null and a.bucket='product-media' and a.mime_type like 'image/%' where m.listing_id=l.id order by m.sort_order,m.id limit 1) cover on true
            where l.seller_profile_id=@seller and (l.status<>'removed' or l.published_at is not null)
            order by l.id limit 10001
            """, db);
        cmd.Parameters.AddWithValue("seller", auth.Value!.Value.SellerId);
        var listings = new List<object>();
        await using (var rows = await cmd.ExecuteReaderAsync(ct)) while (await rows.ReadAsync(ct))
            listings.Add(new { id=rows.GetGuid(0), status=rows.GetString(1), availability=rows.GetString(2),
                asking_price=rows.GetDecimal(3).ToString(CultureInfo.InvariantCulture), condition=rows.GetString(4),
                category=rows.GetString(5), created_at=rows.GetDateTime(6).ToUniversalTime(),
                published_at=rows.IsDBNull(7)?(DateTime?)null:rows.GetDateTime(7).ToUniversalTime(),
                title=rows.GetString(8),quantity=rows.GetInt32(9),saved_count=rows.GetInt64(10),
                image_url=rows.IsDBNull(11) || rows.GetString(1) is not ("active" or "reserved" or "sold")
                    ? null : $"/api/reuse/listings/{rows.GetGuid(0)}/images/{rows.GetGuid(11)}" });
        if (listings.Count > 10000) return Results.Json(new { status="unavailable", error="Analytical source exceeds the bounded request size." }, statusCode:503);
        var offers = new List<object>();
        await using (var offerCmd = new NpgsqlCommand("""
            select n.id,n.status,n.created_at,n.accepted_offer_id is not null accepted,
              o.amount,o.created_at proposal_at,o.kind,o.id
              ,n.listing_id
            from app.reuse_negotiation n
            join app.reuse_listing l on l.id=n.listing_id
            join app.reuse_offer o on o.negotiation_id=n.id
            where l.seller_profile_id=@seller
            order by n.id,o.sequence limit 10001
            """, db))
        {
            offerCmd.Parameters.AddWithValue("seller", auth.Value.Value.SellerId);
            await using var rows = await offerCmd.ExecuteReaderAsync(ct);
            while (await rows.ReadAsync(ct)) offers.Add(new { negotiation_id=rows.GetGuid(0), status=rows.GetString(1),
                created_at=rows.GetDateTime(2).ToUniversalTime(), ever_accepted=rows.GetBoolean(3),
                amount=rows.GetDecimal(4).ToString(CultureInfo.InvariantCulture), proposal_at=rows.GetDateTime(5).ToUniversalTime(),
                kind=rows.GetString(6),offer_id=rows.GetGuid(7),listing_id=rows.GetGuid(8) });
        }
        if (offers.Count > 10000) return Results.Json(new { status="unavailable", error="Analytical offer source exceeds the bounded request size." }, statusCode:503);
        var transactions = new List<object>();
        await using (var transactionCmd = new NpgsqlCommand("""
            select t.id,t.total,t.agreed_price,t.quantity,t.completed_at,l.published_at,
              exists(select 1 from app.return_request r where r.reuse_transaction_id=t.id) has_return,
              t.listing_id,t.original_asking_price,t.delivery_charge,t.payment_method,t.payment_state,
              coalesce(c.name,cc.name,'Uncategorized') category,l.condition,
              coalesce(refunds.amount_minor,0)::bigint refund_minor,offer.negotiation_id
            from app.reuse_transaction t
            join app.reuse_listing l on l.id=t.listing_id
            left join ref.category c on c.id=l.category_id
            left join app.seller_custom_category cc on cc.id=l.custom_category_id
            left join app.reuse_offer offer on offer.id=t.offer_id
            left join lateral (select sum(r.amount_minor) amount_minor from app.reuse_refund_resolution r
              where r.transaction_id=t.id and r.state in ('provider_confirmed','offline_recorded')) refunds on true
            where t.seller_user_id=@seller_user and t.status='completed' and t.completed_at is not null
            order by t.completed_at desc,t.id limit 10001
            """, db))
        {
            transactionCmd.Parameters.AddWithValue("seller_user", auth.Value.Value.UserId);
            await using var rows = await transactionCmd.ExecuteReaderAsync(ct);
            while (await rows.ReadAsync(ct)) transactions.Add(new { id=rows.GetGuid(0),
                order_total=rows.IsDBNull(1)?(decimal?)null:rows.GetDecimal(1),
                agreed_price=rows.IsDBNull(2)?(decimal?)null:rows.GetDecimal(2),
                quantity=rows.GetInt32(3), completed_at=rows.GetDateTime(4).ToUniversalTime(),
                published_at=rows.IsDBNull(5)?(DateTime?)null:rows.GetDateTime(5).ToUniversalTime(),
                has_return=rows.GetBoolean(6),listing_id=rows.GetGuid(7),
                original_asking_price=rows.IsDBNull(8)?(decimal?)null:rows.GetDecimal(8),
                delivery_charge=rows.GetDecimal(9),payment_method=rows.IsDBNull(10)?null:rows.GetString(10),
                payment_state=rows.GetString(11),category=rows.GetString(12),condition=rows.GetString(13),
                refund_minor=rows.GetInt64(14),negotiation_id=rows.IsDBNull(15)?(Guid?)null:rows.GetGuid(15) });
        }
        if (transactions.Count > 10000) return Results.Json(new { status="unavailable", error="Completed transaction source exceeds the bounded request size." }, statusCode:503);
        var engagement = new List<object>();
        var engagementAvailable = true;
        await using (var engagementCmd = new NpgsqlCommand("""
            select e.id,e.listing_id,e.event_type,e.occurred_at
            from app.reuse_engagement_event e join app.reuse_listing l on l.id=e.listing_id
            where l.seller_profile_id=@seller
              and e.occurred_at>=coalesce(@from::timestamptz,now()-interval '2 years')
              and e.occurred_at<coalesce(@to::timestamptz,now()+interval '1 day')
            order by e.occurred_at desc,e.id limit 10001
            """, db))
        {
            engagementCmd.Parameters.AddWithValue("seller", auth.Value.Value.SellerId);
            engagementCmd.Parameters.AddWithValue("from", NpgsqlTypes.NpgsqlDbType.TimestampTz).Value = from is null ? DBNull.Value : new DateTimeOffset(from.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(5)).ToUniversalTime();
            engagementCmd.Parameters.AddWithValue("to", NpgsqlTypes.NpgsqlDbType.TimestampTz).Value = to is null ? DBNull.Value : new DateTimeOffset(to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(5)).ToUniversalTime();
            try
            {
                await using var rows = await engagementCmd.ExecuteReaderAsync(ct);
                while (await rows.ReadAsync(ct)) engagement.Add(new { id=rows.GetGuid(0), listing_id=rows.GetGuid(1), event_type=rows.GetString(2), occurred_at=rows.GetDateTime(3).ToUniversalTime() });
            }
            catch (PostgresException error) when (error.SqlState == PostgresErrorCodes.UndefinedTable) { engagementAvailable = false; }
        }
        if (engagement.Count > 10000) return Results.Json(new { status="unavailable", error="Analytical engagement source exceeds the bounded request size." }, statusCode:503);
        var engagementCohorts = new List<object>();
        if (engagementAvailable)
        {
            await using var cohortCmd = new NpgsqlCommand("""
                with actors as (
                  select e.listing_id,e.actor_user_id,
                    bool_or(e.event_type='view') viewed,
                    bool_or(e.event_type='cart_add') carted,
                    bool_or(e.event_type='checkout_start') checked
                  from app.reuse_engagement_event e join app.reuse_listing l on l.id=e.listing_id
                  where l.seller_profile_id=@seller
                    and e.occurred_at>=coalesce(@from::timestamptz,now()-interval '2 years')
                    and e.occurred_at<coalesce(@to::timestamptz,now()+interval '1 day')
                  group by e.listing_id,e.actor_user_id
                )
                select listing_id,count(*) filter(where viewed),
                  count(*) filter(where viewed and carted),
                  count(*) filter(where viewed and carted and checked)
                from actors group by listing_id order by listing_id limit 10001
                """,db);
            cohortCmd.Parameters.AddWithValue("seller",auth.Value.Value.SellerId);
            cohortCmd.Parameters.AddWithValue("from",NpgsqlTypes.NpgsqlDbType.TimestampTz).Value=from is null?DBNull.Value:new DateTimeOffset(from.Value.ToDateTime(TimeOnly.MinValue),TimeSpan.FromHours(5)).ToUniversalTime();
            cohortCmd.Parameters.AddWithValue("to",NpgsqlTypes.NpgsqlDbType.TimestampTz).Value=to is null?DBNull.Value:new DateTimeOffset(to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue),TimeSpan.FromHours(5)).ToUniversalTime();
            await using var rows=await cohortCmd.ExecuteReaderAsync(ct);
            while(await rows.ReadAsync(ct)) engagementCohorts.Add(new { listing_id=rows.GetGuid(0),viewers=rows.GetInt64(1),view_to_cart=rows.GetInt64(2),view_cart_checkout=rows.GetInt64(3) });
        }
        if(engagementCohorts.Count>10000)return Results.Json(new{status="unavailable",error="Analytical engagement cohort exceeds the bounded request size."},statusCode:503);
        var lifecycle = new List<object>();
        await using (var lifecycleCmd = new NpgsqlCommand("""
            select distinct t.id,l.id,t.source_mode,t.target_mode,t.confirmed_at
            from app.reuse_listing l join app.item_transition t on t.item_id=l.item_id
            where l.seller_profile_id=@seller and t.status='confirmed' and t.confirmed_at is not null
            order by t.confirmed_at desc,t.id,l.id limit 10001
            """, db))
        {
            lifecycleCmd.Parameters.AddWithValue("seller",auth.Value.Value.SellerId);
            await using var rows=await lifecycleCmd.ExecuteReaderAsync(ct);
            while(await rows.ReadAsync(ct)) lifecycle.Add(new { id=rows.GetGuid(0),listing_id=rows.GetGuid(1),
                source_mode=rows.GetString(2),target_mode=rows.GetString(3),confirmed_at=rows.GetDateTime(4).ToUniversalTime() });
        }
        if(lifecycle.Count>10000) return Results.Json(new { status="unavailable", error="Analytical lifecycle source exceeds the bounded request size." }, statusCode:503);
        await db.DisposeAsync();
        return await TroveAnalyticsEndpoints.ForwardAsync(clients, configuration, "/v1/reuse/seller-dashboard-analysis",
            new { listings, offers, transactions, engagement, engagement_cohorts=engagementCohorts, lifecycle, engagement_available=engagementAvailable, from_date=fromText.Length > 0 ? fromText : null, to_date=toText.Length > 0 ? toText : null,
                category=category.Length > 0 ? category : null, condition=condition.Length > 0 ? condition : null,
                listing_status=listingStatus.Length > 0 ? listingStatus : null, product_id=productId.Length > 0 ? productId : null }, ct);
    }

    private static async Task<IResult> Deactivate(Guid id, VersionRequest request, ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, HttpContext http, CancellationToken ct)
        => await ChangeStatus(id, request, "active", "removed", principal, profiles, database, http, ct);

    private static async Task<IResult> Reactivate(Guid id, VersionRequest request, ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, HttpContext http, CancellationToken ct)
        => await ChangeStatus(id, request, "removed", "active", principal, profiles, database, http, ct);

    private static async Task<IResult> MarkSold(Guid id, VersionRequest request, ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, HttpContext http, CancellationToken ct)
    {
        var auth = await Authorize(principal, profiles, database, http, ct); if (auth.Error is not null) return auth.Error;
        if (!auth.Value!.Value.Personal) return Results.Forbid();
        await using var db = await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            update app.reuse_listing set status='sold',availability='unavailable',version=version+1,updated_at=now()
            where id=@id and owner_user_id=@owner and status='active' and availability='available' and version=@version
              and not exists(select 1 from app.reuse_reservation where listing_id=@id and status='active')
              and not exists(select 1 from app.reuse_transaction where listing_id=@id)
            returning id
            """, db);
        cmd.Parameters.AddWithValue("id", id); cmd.Parameters.AddWithValue("owner", auth.Value.Value.UserId);
        cmd.Parameters.AddWithValue("version", request.Version);
        if (await cmd.ExecuteScalarAsync(ct) is not Guid)
            return Results.Conflict(new { error = "Only your available community listing can be marked sold. Refresh and retry." });
        return Results.Ok(await Read(db, null, auth.Value.Value, id, false, ct));
    }

    private static async Task<IResult> RemoveDraft(Guid id, [FromBody] VersionRequest request, ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, HttpContext http, CancellationToken ct)
    {
        var auth = await Authorize(principal, profiles, database, http, ct); if (auth.Error is not null) return auth.Error;
        await using var db = await database.DataSource!.OpenObservedConnectionAsync(ct);
        if (await Read(db, null, auth.Value!.Value, id, false, ct) is null) return Results.NotFound();
        await using var cmd = new NpgsqlCommand("""
            update app.reuse_listing set status='removed',version=version+1,updated_at=now()
            where id=@id and ((not @personal and seller_profile_id=@seller) or (@personal and owner_user_id=@seller)) and status='draft' and published_at is null and version=@version
              and not exists(select 1 from app.reuse_negotiation where listing_id=@id)
              and not exists(select 1 from app.reuse_transaction where listing_id=@id)
            returning id
            """, db);
        cmd.Parameters.AddWithValue("id", id); cmd.Parameters.AddWithValue("seller", auth.Value.Value.SellerId); cmd.Parameters.AddWithValue("version", request.Version);
        cmd.Parameters.AddWithValue("personal", auth.Value.Value.Personal);
        if (await cmd.ExecuteScalarAsync(ct) is Guid) return Results.Ok(new { removed = true });
        return Results.Conflict(new { error = "Only an unused, unchanged draft may be removed." });
    }

    private static async Task<IResult> ChangeStatus(Guid id, VersionRequest request, string from, string to, ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, HttpContext http, CancellationToken ct)
    {
        var auth = await Authorize(principal, profiles, database, http, ct); if (auth.Error is not null) return auth.Error;
        await using var db = await database.DataSource!.OpenObservedConnectionAsync(ct); await using var tx = await db.BeginTransactionAsync(ct);
        var item = await Read(db, tx, auth.Value!.Value, id, true, ct);
        if (item is null) return Results.NotFound();
        if (item.Status != from || item.Availability != "available") return Results.Conflict(new { error = "This listing cannot change status while unavailable or in its current lifecycle state." });
        if (item.Version != request.Version) return Results.Conflict(new { error = "This listing changed. Refresh before trying again." });
        if (to == "active" && await PublicationError(db, tx, auth.Value.Value, id, ct) is { } error) return Bad(error);
        await using var cmd = new NpgsqlCommand("""
            update app.reuse_listing set status=@to,version=version+1,updated_at=now()
            where id=@id and ((not @personal and seller_profile_id=@seller) or (@personal and owner_user_id=@seller)) and status=@from and availability='available' and version=@version
              and (@to<>'active' or published_at is not null)
              and not exists(select 1 from app.reuse_reservation where listing_id=@id and status='active')
              and not exists(select 1 from app.reuse_transaction where listing_id=@id and status in ('pending','agreed','purchased','handover_scheduled','completed'))
            """, db, tx);
        cmd.Parameters.AddWithValue("to", to); cmd.Parameters.AddWithValue("from", from); cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("seller", auth.Value.Value.SellerId); cmd.Parameters.AddWithValue("version", request.Version);
        cmd.Parameters.AddWithValue("personal", auth.Value.Value.Personal);
        if (await cmd.ExecuteNonQueryAsync(ct) != 1) return Results.Conflict(new { error = "The listing changed before this action completed." });
        await tx.CommitAsync(ct); return Results.Ok(await Read(db, null, auth.Value.Value, id, false, ct));
    }

    private static async Task<IResult> Get(Guid id, ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, HttpContext http, CancellationToken ct)
    {
        var auth = await Authorize(principal, profiles, database, http, ct); if (auth.Error is not null) return auth.Error;
        await using var db = await database.DataSource!.OpenObservedConnectionAsync(ct);
        return await Read(db, null, auth.Value!.Value, id, false, ct) is { } item ? Results.Ok(item) : Results.NotFound();
    }

    private static async Task<IResult> Create(ListingWrite request, ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, HttpContext http, CancellationToken ct)
    {
        var auth = await Authorize(principal, profiles, database, http, ct); if (auth.Error is not null) return auth.Error;
        if (request.ClientId == Guid.Empty) return Bad("A valid listing identifier is required.");
        if (ValidateDraft(request) is { } error) return Bad(error);
        if (auth.Value!.Value.Personal && request.Quantity != 1) return Bad("A personal item has a quantity of one.");
        if (auth.Value.Value.Personal && (request.HandoverMethods.Length != 0 || request.PaymentMethods.Length != 0)) return Bad("Community listings do not configure payment or delivery.");
        if (auth.Value.Value.Personal && ValidateContact(request.Contact) is { } contactError) return Bad(contactError);
        if (auth.Value.Value.Personal && ValidateCommunityLocation(request) is { } locationError) return Bad(locationError);
        await using var db = await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx = await db.BeginTransactionAsync(ct);
        if (await Read(db, tx, auth.Value!.Value, request.ClientId, false, ct) is { } previous) { await tx.CommitAsync(ct); return Results.Ok(previous); }
        if (await ValidateReferences(db, tx, auth.Value.Value, request, ct) is { } reference) return Bad(reference);
        await using var cmd = new NpgsqlCommand("""
            insert into app.reuse_listing(id,seller_profile_id,owner_user_id,category_id,custom_category_id,title,slug,description,asking_price,condition,classification,seller_type,brand,model,purchase_date,usage_duration,reason_for_selling,warranty_status,accessories,defects,attributes,seller_notes,quantity,negotiable,handover_methods,payment_methods,locality_id,community_region,community_city,community_area,location_id)
            values(@id,@seller_profile,@owner_user,@category,@custom,@title,@slug,@description,@price,@condition,@classification,@seller_type,@brand,@model,@purchase,@usage,@reason,@warranty,@accessories,@defects,@attributes,@notes,@quantity,@negotiable,@handover,@payment,(select id from ref.locality where name=@locality limit 1),@region,@city,@area,@geography)
            """, db, tx);
        BindWrite(cmd, request, auth.Value.Value);
        try { await cmd.ExecuteNonQueryAsync(ct); }
        catch (PostgresException conflict) when (conflict.SqlState == PostgresErrorCodes.UniqueViolation)
        { return Results.Conflict(new { error = "This listing identifier was already used. Open the existing draft before retrying." }); }
        await ReplaceRepairs(db, tx, request.ClientId, request.Repairs, auth.Value.Value, ct);
        if (auth.Value.Value.Personal) await SaveCommunityContact(db, tx, request.ClientId, request.Contact, ct);
        if(request.TransitionId.HasValue){
            if(!auth.Value.Value.Personal||!await OwnedItemEndpoints.Attach(db,tx,auth.Value.Value.UserId,request.TransitionId.Value,"reuse",request.ClientId,request.Quantity,ct))
                return Results.Conflict(new{error="The pending acquisition transition cannot be linked. Reload its requirements."});
        }
        await tx.CommitAsync(ct);
        return Results.Created($"/api/seller/reuse/listings/{request.ClientId}", await Read(db, null, auth.Value.Value, request.ClientId, false, ct));
    }

    private static async Task<IResult> Update(Guid id, ListingWrite request, ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, HttpContext http, CancellationToken ct)
    {
        var auth = await Authorize(principal, profiles, database, http, ct); if (auth.Error is not null) return auth.Error;
        if (request.Version < 1) return Bad("A valid version is required.");
        if (ValidateDraft(request) is { } error) return Bad(error);
        if (auth.Value!.Value.Personal && request.Quantity != 1) return Bad("A personal item has a quantity of one.");
        if (auth.Value.Value.Personal && (request.HandoverMethods.Length != 0 || request.PaymentMethods.Length != 0)) return Bad("Community listings do not configure payment or delivery.");
        if (auth.Value.Value.Personal && ValidateContact(request.Contact) is { } contactError) return Bad(contactError);
        if (auth.Value.Value.Personal && ValidateCommunityLocation(request) is { } locationError) return Bad(locationError);
        await using var db = await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx = await db.BeginTransactionAsync(ct);
        var before = await Read(db, tx, auth.Value!.Value, id, true, ct);
        if (before is null) return Results.NotFound();
        if (before.Status is not ("draft" or "active")) return Results.Conflict(new { error = "This listing state cannot be edited." });
        if (before.Version != request.Version) return Results.Conflict(new { error = "This listing changed. Refresh before saving." });
        if (await ValidateReferences(db, tx, auth.Value.Value, request, ct,before) is { } reference) return Bad(reference);
        await using var cmd = new NpgsqlCommand("""
            update app.reuse_listing set location_id=CASE WHEN @changeGeography THEN @geography ELSE location_id END,category_id=@category,custom_category_id=@custom,title=@title,slug=@slug,description=@description,asking_price=@price,condition=@condition,classification=@classification,brand=@brand,model=@model,purchase_date=@purchase,usage_duration=@usage,reason_for_selling=@reason,warranty_status=@warranty,accessories=@accessories,defects=@defects,attributes=@attributes,seller_notes=@notes,quantity=@quantity,negotiable=@negotiable,handover_methods=@handover,payment_methods=@payment,locality_id=(select id from ref.locality where name=@locality limit 1),community_region=@region,community_city=@city,community_area=@area,version=version+1,updated_at=now()
            where id=@id and ((not @personal and seller_profile_id=@seller) or (@personal and owner_user_id=@seller)) and version=@version
            """, db, tx);
        BindWrite(cmd, request, auth.Value.Value, id);
        if (await cmd.ExecuteNonQueryAsync(ct) != 1) return Results.Conflict(new { error = "This listing changed. Refresh before saving." });
        await ReplaceRepairs(db, tx, id, request.Repairs, auth.Value.Value, ct);
        if (auth.Value.Value.Personal) await SaveCommunityContact(db, tx, id, request.Contact, ct);
        if (before.AskingPrice != request.AskingPrice && request.AskingPrice > 0)
        {
            await using var history = new NpgsqlCommand("insert into app.reuse_price_history(listing_id,asking_price,source,changed_by) values(@id,@price,'manual',@user)", db, tx);
            history.Parameters.AddWithValue("id", id); history.Parameters.AddWithValue("price", request.AskingPrice); history.Parameters.AddWithValue("user", auth.Value.Value.UserId); await history.ExecuteNonQueryAsync(ct);
        }
        if (before.Status == "active" && await PublicationError(db, tx, auth.Value.Value, id, ct) is { } invalid) return Bad(invalid);
        await tx.CommitAsync(ct);
        return Results.Ok(await Read(db, null, auth.Value.Value, id, false, ct));
    }

    private sealed record CommercialSettings(int Version, string[] PaymentMethods);

    private static async Task<IResult> SaveCommercialSettings(Guid id, CommercialSettings request,
        ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database,
        HttpContext http, CancellationToken ct)
    {
        var auth = await Authorize(principal, profiles, database, http, ct);
        if (auth.Error is not null) return auth.Error;
        var seller = auth.Value!.Value;
        if (seller.Personal) return Results.Forbid();
        if (request.Version < 1 || request.PaymentMethods is null ||
            request.PaymentMethods.Length is < 1 or > 2 ||
            request.PaymentMethods.Any(method => !CommercialPaymentOptions.Contains(method)) ||
            request.PaymentMethods.Distinct().Count() != request.PaymentMethods.Length)
            return Bad("Choose COD, Safepay, or both for seller delivery.");
        await using var db = await database.DataSource!.OpenObservedConnectionAsync(ct);
        await using (var policy = new NpgsqlCommand(
            "select exists(select 1 from app.store_shipping_policy where store_id=@store)", db))
        {
            policy.Parameters.AddWithValue("store", seller.StoreId);
            if (await policy.ExecuteScalarAsync(ct) is not true)
                return Results.Conflict(new { error = "Configure RELAY shipping and delivery settings first." });
        }
        await using var command = new NpgsqlCommand("""
            update app.reuse_listing set handover_methods=array['delivery']::text[],
              payment_methods=@methods,version=version+1,updated_at=now()
            where id=@id and seller_profile_id=@seller and version=@version
              and status in ('draft','active','reserved')
            returning id
            """, db);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("seller", seller.SellerId);
        command.Parameters.AddWithValue("version", request.Version);
        command.Parameters.AddWithValue("methods", NpgsqlDbType.Array | NpgsqlDbType.Text).Value = request.PaymentMethods;
        if (await command.ExecuteScalarAsync(ct) is not Guid)
            return Results.Conflict(new { error = "The listing changed or cannot be configured in its current state. Refresh and retry." });
        return Results.Ok(await Read(db, null, seller, id, false, ct));
    }

    private static async Task<IResult> Publish(Guid id, VersionRequest request, ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, HttpContext http, CancellationToken ct)
    {
        var auth = await Authorize(principal, profiles, database, http, ct); if (auth.Error is not null) return auth.Error;
        await using var db = await database.DataSource!.OpenObservedConnectionAsync(ct); await using var tx = await db.BeginTransactionAsync(ct);
        var item = await Read(db, tx, auth.Value!.Value, id, true, ct);
        if (item is null) return Results.NotFound();
        if (item.Status == "active") { await tx.CommitAsync(ct); return Results.Ok(item); }
        if (item.Status != "draft") return Results.Conflict(new { error = "This listing cannot be published from its current state." });
        if (item.Version != request.Version) return Results.Conflict(new { error = "This listing changed. Refresh before publishing." });
        if (await PublicationError(db, tx, auth.Value.Value, id, ct) is { } error) return Bad(error);
        await using var cmd = new NpgsqlCommand("update app.reuse_listing set status='active',published_at=coalesce(published_at,now()),version=version+1,updated_at=now() where id=@id and ((not @personal and seller_profile_id=@seller) or (@personal and owner_user_id=@seller)) and version=@version", db, tx);
        cmd.Parameters.AddWithValue("id", id); cmd.Parameters.AddWithValue("seller", auth.Value.Value.SellerId); cmd.Parameters.AddWithValue("version", request.Version);
        cmd.Parameters.AddWithValue("personal", auth.Value.Value.Personal);
        if (await cmd.ExecuteNonQueryAsync(ct) != 1) return Results.Conflict(new { error = "The listing changed before publication." });
        await using var history = new NpgsqlCommand("insert into app.reuse_price_history(listing_id,asking_price,source,changed_by) select id,asking_price,'initial',@user from app.reuse_listing where id=@id and not exists(select 1 from app.reuse_price_history where listing_id=@id)", db, tx);
        history.Parameters.AddWithValue("id", id); history.Parameters.AddWithValue("user", auth.Value.Value.UserId); await history.ExecuteNonQueryAsync(ct);
        await tx.CommitAsync(ct);
        return Results.Ok(await Read(db, null, auth.Value.Value, id, false, ct));
    }

    private static async Task<IResult> AddMedia(Guid id, MediaInput input, ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, SellerDocumentVerifier verifier, HttpContext http, CancellationToken ct)
    {
        var auth = await Authorize(principal, profiles, database, http, ct); if (auth.Error is not null) return auth.Error;
        if (string.IsNullOrWhiteSpace(input.ObjectPath) || input.ObjectPath.Length > 300 || input.OriginalFilename?.Length > 255) return Bad("A valid image path and filename are required.");
        var token = http.Request.Headers.Authorization.ToString().Replace("Bearer ", "", StringComparison.OrdinalIgnoreCase);
        var verified = await verifier.VerifyProductMediaAsync(Guid.TryParse(principal.FindFirstValue("sub"), out var sub) ? sub : Guid.Empty, input.ObjectPath, token, ct);
        if (verified is null) return Bad("The uploaded image could not be verified for this account.");
        if (verified.MimeType == "video/mp4" && !auth.Value!.Value.Personal) return Bad("Video uploads are available for community listings.");
        await using var db = await database.DataSource!.OpenObservedConnectionAsync(ct); await using var tx = await db.BeginTransactionAsync(ct);
        var item = await Read(db, tx, auth.Value!.Value, id, true, ct); if (item is null) return Results.NotFound();
        if (item.Status is not ("draft" or "active")) return Results.Conflict(new { error = "This listing cannot accept images." });
        await using var count = new NpgsqlCommand("select count(*),count(*) filter(where a.mime_type='video/mp4') from app.reuse_media m join app.uploaded_asset a on a.id=m.asset_id where m.listing_id=@id", db, tx); count.Parameters.AddWithValue("id", id);
        await using (var counts = await count.ExecuteReaderAsync(ct))
        {
            await counts.ReadAsync(ct);
            if (counts.GetInt64(0) >= MaxImages || verified.MimeType == "video/mp4" && counts.GetInt64(1) >= 2)
                return Bad("A community listing supports up to 20 media files, including two short videos.");
        }
        await using var asset = new NpgsqlCommand("""
            insert into app.uploaded_asset(owner_user_id,purpose,bucket,object_path,original_filename,mime_type,byte_size,visibility)
            values(@user,@purpose,'product-media',@path,@filename,@mime,@size,'private')
            on conflict(bucket,object_path) do update set updated_at=now()
            where app.uploaded_asset.owner_user_id=excluded.owner_user_id and app.uploaded_asset.deleted_at is null and app.uploaded_asset.purpose=excluded.purpose
            returning id
            """, db, tx);
        asset.Parameters.AddWithValue("user", auth.Value.Value.UserId); asset.Parameters.AddWithValue("path", verified.ObjectPath);
        asset.Parameters.AddWithValue("purpose", verified.MimeType == "video/mp4" ? "product_video" : "reuse_image");
        Nullable(asset, "filename", NpgsqlDbType.Text, input.OriginalFilename); asset.Parameters.AddWithValue("mime", verified.MimeType); asset.Parameters.AddWithValue("size", verified.ByteSize);
        if (await asset.ExecuteScalarAsync(ct) is not Guid assetId) return Bad("This image is unavailable to the seller.");
        await using (var reuse = new NpgsqlCommand("select exists(select 1 from app.reuse_media where asset_id=@asset and listing_id<>@id)", db, tx))
        {
            reuse.Parameters.AddWithValue("asset", assetId); reuse.Parameters.AddWithValue("id", id);
            if (await reuse.ExecuteScalarAsync(ct) is true) return Bad("An image already belongs to another RELAY listing.");
        }
        await using var media = new NpgsqlCommand("""
            insert into app.reuse_media(listing_id,asset_id,sort_order,is_primary)
            select @id,@asset,coalesce(max(sort_order),-1)+1,count(*)=0 from app.reuse_media where listing_id=@id
            on conflict(listing_id,asset_id) do update set asset_id=excluded.asset_id returning id
            """, db, tx);
        media.Parameters.AddWithValue("id", id); media.Parameters.AddWithValue("asset", assetId);
        var mediaId = (Guid)(await media.ExecuteScalarAsync(ct))!;
        await tx.CommitAsync(ct);
        return Results.Ok(new { id = mediaId, objectPath = verified.ObjectPath });
    }

    private static async Task<IResult> OrderMedia(Guid id, MediaOrder input, ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, HttpContext http, CancellationToken ct)
    {
        var auth = await Authorize(principal, profiles, database, http, ct); if (auth.Error is not null) return auth.Error;
        if (input.MediaIds is null || input.MediaIds.Length > MaxImages || input.MediaIds.Distinct().Count() != input.MediaIds.Length) return Bad("Provide each image once in display order.");
        await using var db = await database.DataSource!.OpenObservedConnectionAsync(ct); await using var tx = await db.BeginTransactionAsync(ct);
        var item = await Read(db, tx, auth.Value!.Value, id, true, ct); if (item is null) return Results.NotFound();
        if (item.Status is not ("draft" or "active")) return Results.Conflict(new { error = "This listing cannot change images." });
        if (item.Media.Select(x => x.Id).ToHashSet().SetEquals(input.MediaIds) is false) return Bad("The media set changed. Refresh before reordering.");
        if (item.Status == "active" && input.MediaIds.Length > 0 && item.Media.First(x => x.Id == input.MediaIds[0]).MimeType == "video/mp4") return Bad("Choose a photo as the cover image.");
        await using (var offset = new NpgsqlCommand("update app.reuse_media set sort_order=sort_order+1000,is_primary=false where listing_id=@id", db, tx)) { offset.Parameters.AddWithValue("id", id); await offset.ExecuteNonQueryAsync(ct); }
        for (var i = 0; i < input.MediaIds.Length; i++)
        {
            await using var cmd = new NpgsqlCommand("update app.reuse_media set sort_order=@position,is_primary=@primary where listing_id=@id and id=@media", db, tx);
            cmd.Parameters.AddWithValue("position", i); cmd.Parameters.AddWithValue("primary", i == 0); cmd.Parameters.AddWithValue("id", id); cmd.Parameters.AddWithValue("media", input.MediaIds[i]); await cmd.ExecuteNonQueryAsync(ct);
        }
        if (item.Status == "active" && input.MediaIds.Length == 0) return Bad("Published listings require an image.");
        await tx.CommitAsync(ct); return Results.Ok(await Read(db, null, auth.Value.Value, id, false, ct));
    }

    private static async Task<IResult> RemoveMedia(Guid id, Guid mediaId, ClaimsPrincipal principal, ProfileStore profiles, ConflumixDatabase database, HttpContext http, CancellationToken ct)
    {
        var auth = await Authorize(principal, profiles, database, http, ct); if (auth.Error is not null) return auth.Error;
        await using var db = await database.DataSource!.OpenObservedConnectionAsync(ct); await using var tx = await db.BeginTransactionAsync(ct);
        var item = await Read(db, tx, auth.Value!.Value, id, true, ct); if (item is null) return Results.NotFound();
        if (item.Status is not ("draft" or "active")) return Results.Conflict(new { error = "This listing cannot change images." });
        if (item.Status == "active" && item.Media.FirstOrDefault(media => media.Id == mediaId) is { MimeType: not "video/mp4" }
            && item.Media.Count(media => media.MimeType != "video/mp4") <= 1)
            return Bad("Published listings require a cover photo.");
        await using var cmd = new NpgsqlCommand("delete from app.reuse_media where listing_id=@id and id=@media returning asset_id", db, tx);
        cmd.Parameters.AddWithValue("id", id); cmd.Parameters.AddWithValue("media", mediaId);
        if (await cmd.ExecuteScalarAsync(ct) is not Guid assetId) return Results.NotFound();
        await using var mark = new NpgsqlCommand("update app.uploaded_asset set deleted_at=now(),updated_at=now() where id=@asset and owner_user_id=@user and purpose in ('reuse_image','product_video') and not exists(select 1 from app.reuse_media where asset_id=@asset) returning object_path", db, tx);
        mark.Parameters.AddWithValue("asset", assetId); mark.Parameters.AddWithValue("user", auth.Value.Value.UserId);
        var path = await mark.ExecuteScalarAsync(ct) as string;
        await using (var offset = new NpgsqlCommand("update app.reuse_media set sort_order=sort_order+1000,is_primary=false where listing_id=@id", db, tx)) { offset.Parameters.AddWithValue("id", id); await offset.ExecuteNonQueryAsync(ct); }
        await using (var normalize = new NpgsqlCommand("with ordered as (select id,row_number() over(order by sort_order,id)-1 position from app.reuse_media where listing_id=@id) update app.reuse_media m set sort_order=o.position,is_primary=o.position=0 from ordered o where m.id=o.id", db, tx)) { normalize.Parameters.AddWithValue("id", id); await normalize.ExecuteNonQueryAsync(ct); }
        await tx.CommitAsync(ct); return Results.Ok(new { objectPath = path });
    }

    private static string? ValidateDraft(ListingWrite x)
    {
        if (x.Title is null || x.Title.Trim().Length > 120 || x.Description is null || x.Description.Trim().Length > 5000) return "Title or description is too long.";
        if (x.AskingPrice is < 0 or > 999999999999.99m || x.Quantity is < 1 or > 100000) return "Price or quantity is invalid.";
        if (!Conditions.Contains(x.Condition) || !Classifications.Contains(x.Classification)) return "Choose a valid condition and item type.";
        if (x.HandoverMethods is null || x.HandoverMethods.Length > 3 || x.HandoverMethods.Any(v => !HandoverOptions.Contains(v)) || x.HandoverMethods.Distinct().Count() != x.HandoverMethods.Length) return "Choose valid handover methods.";
        if (x.PaymentMethods is null || x.PaymentMethods.Length > 3 || x.PaymentMethods.Any(v => !PaymentOptions.Contains(v)) || x.PaymentMethods.Distinct().Count() != x.PaymentMethods.Length) return "Choose valid payment methods.";
        if (x.Attributes is null || x.Attributes.Count > 100 || x.Repairs is null || x.Repairs.Length > 30 || x.Accessories is null || x.Accessories.Length > 30 || x.Defects is null || x.Defects.Length > 30) return "Too many attributes or disclosures were supplied.";
        if (x.Attributes.Any(v => !Guid.TryParse(v.Key, out _) || v.Value.ValueKind==JsonValueKind.Undefined || v.Value.GetRawText().Length>4000)) return "An attribute value is invalid.";
        if (new[] { x.Brand, x.Model, x.UsageDuration, x.ReasonForSelling, x.WarrantyStatus, x.SellerNotes }.Any(v => v?.Length > 1000) || x.Accessories.Concat(x.Defects).Any(v => v.Length > 200)) return "A disclosure field is too long.";
        if (x.Repairs.Any(v => v.Component?.Length > 120 || v.Notes?.Length > 1000 || v.PartsWarranty?.Length > 200 || v.Type is not ("diy" or "third_party" or "authorized") || !DateOnly.TryParse(v.Date, out _))) return "A repair record is invalid.";
        return null;
    }

    private static string? NormalizePhone(string? value, bool mobileOnly = false)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var compact = Regex.Replace(value.Trim(), "[\\s()\\-]", "");
        if (compact.StartsWith("0092", StringComparison.Ordinal)) compact = "+92" + compact[4..];
        else if (compact.StartsWith('0')) compact = "+92" + compact[1..];
        var pattern = mobileOnly ? @"^\+923\d{9}$" : @"^\+92(?:3\d{9}|[2-9]\d{8,9})$";
        return Regex.IsMatch(compact, pattern, RegexOptions.CultureInvariant) ? compact : null;
    }

    private static string? ValidateContact(CommunityContactInput? contact)
    {
        if (contact is null) return null;
        if (!string.IsNullOrWhiteSpace(contact.Phone) && NormalizePhone(contact.Phone) is null)
            return "Enter a valid Pakistani phone number.";
        if (!string.IsNullOrWhiteSpace(contact.Whatsapp) && NormalizePhone(contact.Whatsapp, true) is null)
            return "Enter a valid Pakistani WhatsApp mobile number.";
        if (!string.IsNullOrWhiteSpace(contact.Email) &&
            (contact.Email.Length > 254 || !MailAddress.TryCreate(contact.Email.Trim(), out var parsed) ||
             !string.Equals(parsed.Address, contact.Email.Trim(), StringComparison.OrdinalIgnoreCase)))
            return "Enter a valid email address.";
        return null;
    }

    private static string? ValidateCommunityLocation(ListingWrite request)
    {
        if (!string.IsNullOrWhiteSpace(request.CommunityRegion) && !PakistanRegions.Contains(request.CommunityRegion.Trim()))
            return "Choose a Pakistan province or region.";
        if (request.CommunityCity?.Trim().Length > 80 || request.CommunityArea?.Trim().Length > 100 ||
            request.CommunityCity is { Length: > 0 } && request.CommunityCity.Trim().Length < 2 ||
            request.CommunityArea is { Length: > 0 } && request.CommunityArea.Trim().Length < 2)
            return "Enter a valid public city and area, without a street address.";
        return null;
    }

    private static async Task SaveCommunityContact(NpgsqlConnection db, NpgsqlTransaction tx, Guid listingId,
        CommunityContactInput? contact, CancellationToken ct)
    {
        if (contact is null) return;
        await using var command = new NpgsqlCommand("""
            insert into app.reuse_community_contact(listing_id,phone,whatsapp,email,consent_at)
            values(@id,@phone,@whatsapp,@email,case when @consent then now() else null end)
            on conflict(listing_id) do update set phone=excluded.phone,whatsapp=excluded.whatsapp,
              email=excluded.email,consent_at=excluded.consent_at,updated_at=now()
            """, db, tx);
        command.Parameters.AddWithValue("id", listingId);
        Nullable(command, "phone", NpgsqlDbType.Text, NormalizePhone(contact.Phone));
        Nullable(command, "whatsapp", NpgsqlDbType.Text, NormalizePhone(contact.Whatsapp, true));
        Nullable(command, "email", NpgsqlDbType.Text, string.IsNullOrWhiteSpace(contact.Email) ? null : contact.Email.Trim());
        command.Parameters.AddWithValue("consent", contact.Consent);
        await command.ExecuteNonQueryAsync(ct);
    }

    private static async Task<string?> ValidateReferences(NpgsqlConnection db, NpgsqlTransaction tx, Context seller, ListingWrite x, CancellationToken ct,ListingResponse? previous=null)
    {
        foreach(var key in x.Attributes.Where(pair=>JsonAttributeValues.Missing(pair.Value)).Select(pair=>pair.Key).ToArray())x.Attributes.Remove(key);
        string? ValidateValue(string key,JsonElement value,string type,string? options,string? metadata){
            if(previous is not null&&previous.CategoryId==x.CategoryId&&previous.CustomCategoryId==x.CustomCategoryId&&previous.Attributes.TryGetProperty(key,out var old)&&JsonAttributeValues.Equivalent(old,value)){x.Attributes[key]=old.Clone();return null;}
            try{
                var contract=AttributeContract.TryRead(key,metadata,out var typed)?typed!:new TypedAttributes.Definition(key,type=="dimension"?"text":type,Options:options is null?null:JsonSerializer.Deserialize<string[]>(options));
                var error=TypedAttributes.Validate(contract,value);if(error is not null)return error;
                x.Attributes[key]=TypedAttributes.CanonicalValue(contract,value);return null;
            }catch(Exception error)when(error is JsonException or InvalidOperationException){return "This attribute definition is unavailable. Retry after its configuration is corrected.";}
        }
        if(await GeographicSelection.Validate(db,tx,x.LocationId,ct) is {} geographyError)return geographyError;
        if (x.CategoryId.HasValue && x.CustomCategoryId.HasValue) return "Choose one category.";
        if (seller.Personal)
        {
            if (x.CustomCategoryId.HasValue) return "Personal items use RELAY marketplace categories.";
            if (x.CategoryId.HasValue)
            {
                await using var category = new NpgsqlCommand("select exists(select 1 from ref.category where id=@category and mode='reuse' and is_active and parent_id is null)", db, tx);
                category.Parameters.AddWithValue("category", x.CategoryId.Value);
                if (await category.ExecuteScalarAsync(ct) is not true) return "Choose an active RELAY category.";
            }
            foreach (var (key, value) in x.Attributes.ToArray())
            {
                await using var field = new NpgsqlCommand("select data_type,allowed_values::text,validation::text from ref.category_attribute_definition where id=@id and category_id=@category and is_active", db, tx);
                field.Parameters.AddWithValue("id", Guid.Parse(key));
                Nullable(field, "category", NpgsqlDbType.Uuid, x.CategoryId);
                await using var row = await field.ExecuteReaderAsync(ct);
                if (!await row.ReadAsync(ct)) return "An attribute does not belong to this category.";
                var error=ValidateValue(key,value,row.GetString(0),row.IsDBNull(1)?null:row.GetString(1),row.IsDBNull(2)?null:row.GetString(2));
                if(error is not null)return error;
            }
            return null;
        }
        if (x.CategoryId.HasValue || x.CustomCategoryId.HasValue)
        {
            await using var cmd = new NpgsqlCommand("""
                select exists(select 1 from app.seller_category_configuration c join app.seller_category_selection s on s.configuration_id=c.id join ref.category r on r.id=s.category_id where c.seller_profile_id=@seller and c.store_id=@store and c.mode='reuse' and c.completed_at is not null and s.category_id=@category and r.mode='reuse' and r.is_active)
                  or exists(select 1 from app.seller_custom_category r join app.seller_category_configuration c on c.id=r.configuration_id where c.seller_profile_id=@seller and c.store_id=@store and c.mode='reuse' and c.completed_at is not null and r.id=@custom and r.is_active and r.parent_category_id is null and r.parent_custom_category_id is null)
                """, db, tx);
            cmd.Parameters.AddWithValue("seller", seller.SellerId); cmd.Parameters.AddWithValue("store", seller.StoreId);
            Nullable(cmd, "category", NpgsqlDbType.Uuid, x.CategoryId); Nullable(cmd, "custom", NpgsqlDbType.Uuid, x.CustomCategoryId);
            if (await cmd.ExecuteScalarAsync(ct) is not true) return "The category is not enabled for this RELAY store.";
        }
        foreach (var (key, value) in x.Attributes.ToArray())
        {
            await using var cmd = new NpgsqlCommand("""
                select d.data_type,d.allowed_values::text,d.validation::text from ref.category_attribute_definition d
                join app.seller_category_configuration c on c.mode='reuse' and c.seller_profile_id=@seller and c.store_id=@store
                join app.seller_attribute_selection s on s.configuration_id=c.id and s.attribute_id=d.id
                where d.id=@id and d.category_id=@category and d.is_active
                union all
                select d.data_type,d.allowed_values::text,d.validation::text from app.seller_custom_attribute_definition d
                join app.seller_category_configuration c on c.id=d.configuration_id and c.mode='reuse' and c.seller_profile_id=@seller and c.store_id=@store
                where d.id=@id and d.is_active and ((d.category_id=@category and @custom is null) or (d.custom_category_id=@custom and @category is null))
                """, db, tx);
            cmd.Parameters.AddWithValue("seller", seller.SellerId); cmd.Parameters.AddWithValue("store", seller.StoreId); cmd.Parameters.AddWithValue("id", Guid.Parse(key));
            Nullable(cmd, "category", NpgsqlDbType.Uuid, x.CategoryId); Nullable(cmd, "custom", NpgsqlDbType.Uuid, x.CustomCategoryId);
            await using var row = await cmd.ExecuteReaderAsync(ct);
            if (!await row.ReadAsync(ct)) return "An attribute is not configured for this category.";
            var error=ValidateValue(key,value,row.GetString(0),row.IsDBNull(1)?null:row.GetString(1),row.IsDBNull(2)?null:row.GetString(2));
            if(error is not null)return error;
        }
        return null;
    }

    private static async Task<string?> PublicationError(NpgsqlConnection db, NpgsqlTransaction tx, Context seller, Guid id, CancellationToken ct)
    {
        var item = await Read(db, tx, seller, id, false, ct);
        if (item is null) return "Listing not found.";
        if (item.CategoryId is null && item.CustomCategoryId is null || item.Title.Trim().Length < 3 || item.Description.Trim().Length < 20 || item.AskingPrice <= 0 || item.Media.Length == 0 || !seller.Personal && (item.HandoverMethods.Length == 0 || item.PaymentMethods.Length == 0)) return "Add the required category, title, description (20 characters), positive price and photo before publishing.";
        if (seller.Personal)
        {
            if (item.HandoverMethods.Length != 0 || item.PaymentMethods.Length != 0)
                return "Community listings cannot use platform payment or delivery methods.";
            await using var contact = new NpgsqlCommand("""
                select exists(select 1 from app.reuse_community_contact where listing_id=@id
                  and consent_at is not null and num_nonnulls(phone,whatsapp,email)>0)
                """, db, tx);
            contact.Parameters.AddWithValue("id", id);
            if (await contact.ExecuteScalarAsync(ct) is not true)
                return "Choose a valid contact method and consent to sharing it before publishing.";
        }
        else
        {
            if (!item.HandoverMethods.Contains("delivery") ||
                !(item.PaymentMethods.Contains("cod") || item.PaymentMethods.Contains("safepay")))
                return "Professional RELAY listings require seller delivery and COD or Safepay.";
            await using var policy = new NpgsqlCommand(
                "select exists(select 1 from app.store_shipping_policy where store_id=@store)", db, tx);
            policy.Parameters.AddWithValue("store", seller.StoreId);
            if (await policy.ExecuteScalarAsync(ct) is not true)
                return "Configure RELAY shipping and delivery settings before publishing.";
        }
        if (item.Media.Count(m => m.IsPrimary && m.MimeType != "video/mp4") != 1) return "Choose one photo as the cover image.";
        if (seller.Personal)
        {
            if (item.LocationId is null && (item.CommunityRegion is null || item.CommunityCity is null) && item.Locality is null)
                return "Choose a Pakistan region and city before publishing.";
            await using var category = new NpgsqlCommand("select exists(select 1 from ref.category where id=@category and mode='reuse' and is_active and parent_id is null)", db, tx);
            category.Parameters.AddWithValue("category", item.CategoryId!.Value);
            if (await category.ExecuteScalarAsync(ct) is not true) return "This RELAY category is no longer available.";
            await using var required = new NpgsqlCommand("""select count(*) from ref.category_attribute_definition where category_id=@category and is_active and is_required and (not jsonb_exists(@attributes,id::text) OR @attributes->id::text IN ('null'::jsonb,'""'::jsonb,'[]'::jsonb))""", db, tx);
            required.Parameters.AddWithValue("category", item.CategoryId.Value);
            required.Parameters.AddWithValue("attributes", NpgsqlDbType.Jsonb, item.Attributes.GetRawText());
            return Convert.ToInt32(await required.ExecuteScalarAsync(ct)) > 0 ? "Complete the required category attributes before publishing." : null;
        }
        await using (var category = new NpgsqlCommand("""
            select exists(select 1 from app.seller_category_configuration c join app.seller_category_selection s on s.configuration_id=c.id join ref.category r on r.id=s.category_id and r.mode='reuse' and r.is_active where c.seller_profile_id=@seller and c.store_id=@store and c.mode='reuse' and c.completed_at is not null and s.category_id=@category)
                or exists(select 1 from app.seller_custom_category r join app.seller_category_configuration c on c.id=r.configuration_id where c.seller_profile_id=@seller and c.store_id=@store and c.mode='reuse' and c.completed_at is not null and r.id=@custom and r.is_active)
            """,db,tx))
        {
            category.Parameters.AddWithValue("seller",seller.SellerId);category.Parameters.AddWithValue("store",seller.StoreId);
            Nullable(category,"category",NpgsqlDbType.Uuid,item.CategoryId);Nullable(category,"custom",NpgsqlDbType.Uuid,item.CustomCategoryId);
            if(await category.ExecuteScalarAsync(ct) is not true)return "This category is no longer enabled for the RELAY store.";
        }
        await using var cmd = new NpgsqlCommand("""
            select count(*) from (
              select d.id from ref.category_attribute_definition d join app.seller_category_configuration c on c.seller_profile_id=@seller and c.store_id=@store and c.mode='reuse' join app.seller_attribute_selection s on s.configuration_id=c.id and s.attribute_id=d.id where d.category_id=@category and d.is_active and d.is_required
              union all
              select d.id from app.seller_custom_attribute_definition d join app.seller_category_configuration c on c.id=d.configuration_id where c.seller_profile_id=@seller and c.store_id=@store and c.mode='reuse' and d.is_active and d.is_required and ((d.category_id=@category and @custom is null) or (d.custom_category_id=@custom and @category is null))
            ) required where (not jsonb_exists(@attributes, required.id::text) OR @attributes->required.id::text IN ('null'::jsonb,'""'::jsonb,'[]'::jsonb))
            """, db, tx);
        cmd.Parameters.AddWithValue("seller", seller.SellerId); cmd.Parameters.AddWithValue("store", seller.StoreId);
        Nullable(cmd, "category", NpgsqlDbType.Uuid, item.CategoryId); Nullable(cmd, "custom", NpgsqlDbType.Uuid, item.CustomCategoryId);
        cmd.Parameters.AddWithValue("attributes", NpgsqlDbType.Jsonb, item.Attributes.GetRawText());
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct)) > 0 ? "Complete the required category attributes before publishing." : null;
    }

    private static void BindWrite(NpgsqlCommand cmd, ListingWrite x, Context seller, Guid? id = null)
    {
        cmd.Parameters.AddWithValue("id", id ?? x.ClientId); cmd.Parameters.AddWithValue("seller", seller.SellerId);
        cmd.Parameters.AddWithValue("personal", seller.Personal);
        Nullable(cmd, "seller_profile", NpgsqlDbType.Uuid, seller.Personal ? null : seller.SellerId);
        Nullable(cmd, "owner_user", NpgsqlDbType.Uuid, seller.Personal ? seller.UserId : null);
        Nullable(cmd, "category", NpgsqlDbType.Uuid, x.CategoryId); Nullable(cmd, "custom", NpgsqlDbType.Uuid, x.CustomCategoryId);
        cmd.Parameters.AddWithValue("title", x.Title.Trim()); cmd.Parameters.AddWithValue("slug", $"{Slug(x.Title)}-{(id ?? x.ClientId).ToString("N")[..8]}");
        cmd.Parameters.AddWithValue("description", x.Description.Trim()); cmd.Parameters.AddWithValue("price", x.AskingPrice);
        cmd.Parameters.AddWithValue("condition", x.Condition); cmd.Parameters.AddWithValue("classification", x.Classification);
        cmd.Parameters.AddWithValue("seller_type", seller.SellerType == "business" ? "local_business" : "individual");
        Nullable(cmd, "brand", NpgsqlDbType.Text, x.Brand); Nullable(cmd, "model", NpgsqlDbType.Text, x.Model);
        Nullable(cmd, "purchase", NpgsqlDbType.Date, DateOnly.TryParse(x.PurchaseDate, out var date) ? date : null);
        Nullable(cmd, "usage", NpgsqlDbType.Text, x.UsageDuration); Nullable(cmd, "reason", NpgsqlDbType.Text, x.ReasonForSelling);
        Nullable(cmd, "warranty", NpgsqlDbType.Text, x.WarrantyStatus); cmd.Parameters.AddWithValue("accessories", x.Accessories);
        cmd.Parameters.AddWithValue("defects", x.Defects); cmd.Parameters.AddWithValue("attributes", NpgsqlDbType.Jsonb, JsonSerializer.Serialize(x.Attributes));
        Nullable(cmd, "notes", NpgsqlDbType.Text, x.SellerNotes); cmd.Parameters.AddWithValue("quantity", x.Quantity);
        cmd.Parameters.AddWithValue("negotiable", x.Negotiable); cmd.Parameters.AddWithValue("handover", x.HandoverMethods);
        cmd.Parameters.AddWithValue("payment", x.PaymentMethods);
        GeographicSelection.Bind(cmd,x.LocationId,x.ClearLocation);
        cmd.Parameters.AddWithValue("locality", x.Locality ?? ""); if (id.HasValue) cmd.Parameters.AddWithValue("version", x.Version);
        Nullable(cmd, "region", NpgsqlDbType.Text, seller.Personal && !string.IsNullOrWhiteSpace(x.CommunityRegion) ? x.CommunityRegion.Trim() : null);
        Nullable(cmd, "city", NpgsqlDbType.Text, seller.Personal && !string.IsNullOrWhiteSpace(x.CommunityCity) ? x.CommunityCity.Trim() : null);
        Nullable(cmd, "area", NpgsqlDbType.Text, seller.Personal && !string.IsNullOrWhiteSpace(x.CommunityArea) ? x.CommunityArea.Trim() : null);
    }

    private static async Task ReplaceRepairs(NpgsqlConnection db, NpgsqlTransaction tx, Guid id, RepairInput[] repairs, Context seller, CancellationToken ct)
    {
        var retained = repairs.Where(x => x.Id.HasValue).Select(x => x.Id!.Value).ToArray();
        await using (var delete = new NpgsqlCommand("delete from app.reuse_repair_disclosure where listing_id=@id and not (id=any(@retained))", db, tx)) { delete.Parameters.AddWithValue("id", id); delete.Parameters.AddWithValue("retained", retained); await delete.ExecuteNonQueryAsync(ct); }
        foreach (var repair in repairs)
        {
            await using var cmd = new NpgsqlCommand("""
                insert into app.reuse_repair_disclosure(listing_id,event_date,component,repair_type,classification,notes,parts_warranty,created_by)
                values(@id,@date,@component,@type,@type,@notes,@warranty,@user)
                on conflict do nothing
                """, db, tx);
            if (repair.Id.HasValue)
            {
                await using var update = new NpgsqlCommand("update app.reuse_repair_disclosure set event_date=@date,component=@component,repair_type=@type,classification=@type,notes=@notes,parts_warranty=@warranty where id=@repair and listing_id=@id", db, tx);
                update.Parameters.AddWithValue("repair", repair.Id.Value); update.Parameters.AddWithValue("id", id); update.Parameters.AddWithValue("date", DateOnly.Parse(repair.Date)); update.Parameters.AddWithValue("component", repair.Component); update.Parameters.AddWithValue("type", repair.Type);
                Nullable(update, "notes", NpgsqlDbType.Text, repair.Notes); Nullable(update, "warranty", NpgsqlDbType.Text, repair.PartsWarranty);
                if (await update.ExecuteNonQueryAsync(ct) == 1) continue;
            }
            cmd.Parameters.AddWithValue("id", id); cmd.Parameters.AddWithValue("date", DateOnly.Parse(repair.Date)); cmd.Parameters.AddWithValue("component", repair.Component);
            cmd.Parameters.AddWithValue("type", repair.Type); Nullable(cmd, "notes", NpgsqlDbType.Text, repair.Notes); Nullable(cmd, "warranty", NpgsqlDbType.Text, repair.PartsWarranty);
            cmd.Parameters.AddWithValue("user", seller.UserId); await cmd.ExecuteNonQueryAsync(ct);
        }
    }

    private static async Task<ListingResponse?> Read(NpgsqlConnection db, NpgsqlTransaction? tx, Context seller, Guid id, bool lockRow, CancellationToken ct)
    {
        ListingResponse item;
        await using (var cmd = new NpgsqlCommand($"""
            select l.id,l.category_id,l.custom_category_id,l.title,l.description,l.asking_price,l.condition,l.classification,l.status,l.availability,l.brand,l.model,l.purchase_date,l.usage_duration,l.reason_for_selling,l.warranty_status,l.accessories,l.defects,l.attributes::text,l.seller_notes,l.quantity,l.negotiable,l.handover_methods,loc.name,l.version,l.created_at,l.updated_at,l.payment_methods,l.community_region,l.community_city,l.community_area,l.location_id
            from app.reuse_listing l left join ref.locality loc on loc.id=l.locality_id
            where l.id=@id and ((not @personal and l.seller_profile_id=@seller) or (@personal and l.owner_user_id=@seller)) {(lockRow ? "for update of l" : "")}
            """, db, tx))
        {
            cmd.Parameters.AddWithValue("id", id); cmd.Parameters.AddWithValue("seller", seller.SellerId);
            cmd.Parameters.AddWithValue("personal", seller.Personal);
            await using var row = await cmd.ExecuteReaderAsync(ct); if (!await row.ReadAsync(ct)) return null;
            item = new ListingResponse(row.GetGuid(0), row.IsDBNull(1) ? null : row.GetGuid(1), row.IsDBNull(2) ? null : row.GetGuid(2), row.GetString(3), row.GetString(4), row.GetDecimal(5), row.GetString(6), row.GetString(7), row.GetString(8), row.GetString(9), row.IsDBNull(10) ? null : row.GetString(10), row.IsDBNull(11) ? null : row.GetString(11), row.IsDBNull(12) ? null : row.GetDateTime(12).ToString("yyyy-MM-dd"), row.IsDBNull(13) ? null : row.GetString(13), row.IsDBNull(14) ? null : row.GetString(14), row.IsDBNull(15) ? null : row.GetString(15), row.GetFieldValue<string[]>(16), row.GetFieldValue<string[]>(17), JsonDocument.Parse(row.GetString(18)).RootElement.Clone(), row.IsDBNull(19) ? null : row.GetString(19), row.GetInt32(20), row.GetBoolean(21), row.GetFieldValue<string[]>(22), row.IsDBNull(23) ? null : row.GetString(23), row.GetInt32(24), row.GetDateTime(25), row.GetDateTime(26), [], []) { PaymentMethods = row.GetFieldValue<string[]>(27), CommunityRegion = row.IsDBNull(28) ? null : row.GetString(28), CommunityCity = row.IsDBNull(29) ? null : row.GetString(29), CommunityArea = row.IsDBNull(30) ? null : row.GetString(30),LocationId=row.IsDBNull(31)?null:row.GetGuid(31) };
        }
        var media = new List<MediaResponse>();
        await using (var cmd = new NpgsqlCommand("select m.id,a.object_path,a.original_filename,m.sort_order,m.is_primary,a.mime_type from app.reuse_media m join app.uploaded_asset a on a.id=m.asset_id and a.deleted_at is null where m.listing_id=@id order by m.sort_order,m.id", db, tx))
        {
            cmd.Parameters.AddWithValue("id", id); await using var row = await cmd.ExecuteReaderAsync(ct);
            while (await row.ReadAsync(ct)) media.Add(new(row.GetGuid(0), row.GetString(1), row.IsDBNull(2) ? null : row.GetString(2), row.GetInt32(3), row.GetBoolean(4), row.GetString(5)));
        }
        var repairs = new List<RepairResponse>();
        await using (var cmd = new NpgsqlCommand("select id,event_date,component,classification,notes,parts_warranty from app.reuse_repair_disclosure where listing_id=@id order by event_date,id", db, tx))
        {
            cmd.Parameters.AddWithValue("id", id); await using var row = await cmd.ExecuteReaderAsync(ct);
            while (await row.ReadAsync(ct)) repairs.Add(new(row.GetGuid(0), row.GetDateTime(1).ToString("yyyy-MM-dd"), row.GetString(2), row.GetString(3), row.IsDBNull(4) ? null : row.GetString(4), row.IsDBNull(5) ? null : row.GetString(5)));
        }
        var prices = new List<PriceResponse>();
        await using (var cmd = new NpgsqlCommand("select id,changed_at,asking_price from app.reuse_price_history where listing_id=@id order by changed_at,id", db, tx))
        {
            cmd.Parameters.AddWithValue("id", id); await using var row = await cmd.ExecuteReaderAsync(ct);
            while (await row.ReadAsync(ct)) prices.Add(new(row.GetGuid(0), row.GetDateTime(1), row.GetDecimal(2)));
        }
        CommunityContactInput? contact = null;
        if (seller.Personal)
        {
            await using var contactCommand = new NpgsqlCommand("select phone,whatsapp,email,consent_at is not null from app.reuse_community_contact where listing_id=@id", db, tx);
            contactCommand.Parameters.AddWithValue("id", id);
            await using var contactRow = await contactCommand.ExecuteReaderAsync(ct);
            if (await contactRow.ReadAsync(ct)) contact = new CommunityContactInput(
                contactRow.IsDBNull(0) ? null : contactRow.GetString(0),
                contactRow.IsDBNull(1) ? null : contactRow.GetString(1),
                contactRow.IsDBNull(2) ? null : contactRow.GetString(2), contactRow.GetBoolean(3));
        }
        return item with { Media = [.. media], Repairs = [.. repairs], PriceHistory = [.. prices], SellerType = seller.SellerType, Contact = contact };
    }

    private static string Slug(string title) { var s = System.Text.RegularExpressions.Regex.Replace(title.Trim().ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-'); return s.Length == 0 ? "reuse" : s[..Math.Min(s.Length, 70)]; }
    private static void Nullable(NpgsqlCommand cmd, string name, NpgsqlDbType type, object? value) { var p = cmd.Parameters.Add(name, type); p.Value = value ?? DBNull.Value; }
    private static IResult Bad(string message) => Results.BadRequest(new { error = message });
    internal readonly record struct Context(Guid SellerId, Guid UserId, string SellerType, Guid StoreId, bool Personal);
    public sealed record ListingWrite(Guid ClientId, int Version, Guid? CategoryId, Guid? CustomCategoryId, string Title, string Description, decimal AskingPrice, string Condition, string Classification, string? Brand, string? Model, string? PurchaseDate, string? UsageDuration, string? ReasonForSelling, string? WarrantyStatus, string[] Accessories, string[] Defects, Dictionary<string, JsonElement> Attributes, string? SellerNotes, int Quantity, bool Negotiable, string[] HandoverMethods, string[] PaymentMethods, string? Locality, RepairInput[] Repairs, CommunityContactInput? Contact = null, string? CommunityRegion = null, string? CommunityCity = null, string? CommunityArea = null, Guid? TransitionId = null,Guid? LocationId = null,bool ClearLocation = false);
    public sealed record CommunityContactInput(string? Phone, string? Whatsapp, string? Email, bool Consent);
    public sealed record RepairInput(Guid? Id, string Date, string Component, string Type, string? Notes, string? PartsWarranty);
    public sealed record VersionRequest(int Version);
    public sealed record MediaInput(string ObjectPath, string? OriginalFilename);
    public sealed record MediaOrder(Guid[] MediaIds);
    public sealed record MediaResponse(Guid Id, string ObjectPath, string? OriginalFilename, int SortOrder, bool IsPrimary, string MimeType);
    public sealed record RepairResponse(Guid Id, string Date, string Component, string Type, string? Notes, string? PartsWarranty);
    public sealed record PriceResponse(Guid Id, DateTime ChangedAt, decimal AskingPrice);
    public sealed record ListingResponse(Guid Id, Guid? CategoryId, Guid? CustomCategoryId, string Title, string Description, decimal AskingPrice, string Condition, string Classification, string Status, string Availability, string? Brand, string? Model, string? PurchaseDate, string? UsageDuration, string? ReasonForSelling, string? WarrantyStatus, string[] Accessories, string[] Defects, [property:System.Text.Json.Serialization.JsonConverter(typeof(PreciseAttributeJsonConverter))] JsonElement Attributes, string? SellerNotes, int Quantity, bool Negotiable, string[] HandoverMethods, string? Locality, int Version, DateTime CreatedAt, DateTime UpdatedAt, MediaResponse[] Media, RepairResponse[] Repairs)
    {
        public Guid? LocationId {get;init;}
        public CommunityContactInput? Contact { get; init; }
        public string? CommunityRegion { get; init; }
        public string? CommunityCity { get; init; }
        public string? CommunityArea { get; init; }
        public string[] PaymentMethods { get; init; } = [];
        public string SellerType { get; init; } = "individual";
        public PriceResponse[] PriceHistory { get; init; } = [];
    }
}
