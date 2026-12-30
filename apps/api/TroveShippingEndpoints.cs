using System.Security.Claims;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

public static class TroveShippingEndpoints
{
    public sealed record Policy(string Method,string Coverage,Guid[] SelectedCityIds,
        int ProcessingMinDays,int ProcessingMaxDays,int TransitMinDays,int TransitMaxDays,
        decimal DeliveryCharge,bool FreeDelivery,int Version);
    public sealed record StockAlert(int? Threshold);

    public static IEndpointRouteBuilder MapTroveShippingEndpoints(this IEndpointRouteBuilder app)
    {
        var group=app.MapGroup("/api/seller/trove/shipping").RequireAuthorization().RequireRateLimiting("seller");
        group.MapGet("",(ClaimsPrincipal principal,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)=>
            Get(principal,profiles,db,ct,"trove"));
        group.MapPut("",(Policy input,ClaimsPrincipal principal,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)=>
            Save(input,principal,profiles,db,ct,"trove"));
        group.MapGet("/cities",(ClaimsPrincipal principal,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)=>
            Cities(principal,profiles,db,ct,"trove"));
        app.MapPut("/api/seller/trove/products/{id:guid}/stock-alert",SetStockAlert)
            .RequireAuthorization().RequireRateLimiting("seller");
        app.MapGet("/api/seller/trove/stock-alerts",ListStockAlerts)
            .RequireAuthorization().RequireRateLimiting("seller");
        return app;
    }
    public static IEndpointRouteBuilder MapReuseShippingEndpoints(this IEndpointRouteBuilder app)
    {
        var group=app.MapGroup("/api/seller/reuse/shipping").RequireAuthorization().RequireRateLimiting("seller");
        group.MapGet("",(ClaimsPrincipal principal,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)=>
            Get(principal,profiles,db,ct,"reuse"));
        group.MapPut("",(Policy input,ClaimsPrincipal principal,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)=>
            Save(input,principal,profiles,db,ct,"reuse"));
        group.MapGet("/cities",(ClaimsPrincipal principal,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)=>
            Cities(principal,profiles,db,ct,"reuse"));
        return app;
    }
    private static async Task<(TroveProductEndpoints.SellerContext? Value,IResult? Error)> ShippingSeller(
        ClaimsPrincipal principal,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct,string mode)
    {
        if(mode=="trove")return await TroveProductEndpoints.ResolveSeller(principal,profiles,db,ct);
        if(db.DataSource is null)return(null,Results.StatusCode(503));
        var profile=await profiles.EnsureAsync(principal,ct);
        if(profile is null)return(null,Results.Unauthorized());
        if(profile.Status!="active"||!profile.SellerAccess.HasSellerWorkspace)return(null,Results.Forbid());
        await using var connection=await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var cmd=new NpgsqlCommand("""
            SELECT seller.id,store.id FROM app.seller_profile seller
            JOIN app.seller_participation p ON p.seller_profile_id=seller.id
              AND p.mode='reuse' AND p.status='active'
            JOIN app.store store ON store.seller_profile_id=seller.id
              AND store.mode='reuse' AND store.status='active'
            WHERE seller.user_id=@user LIMIT 1
            """,connection);
        cmd.Parameters.AddWithValue("user",profile.AccountId);
        await using var row=await cmd.ExecuteReaderAsync(ct);
        return await row.ReadAsync(ct)
            ?(new TroveProductEndpoints.SellerContext(profile.AccountId,row.GetGuid(0),row.GetGuid(1)),null)
            :(null,Results.Forbid());
    }
    private static async Task<IResult> ListStockAlerts(ClaimsPrincipal principal,
        ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var seller=await TroveProductEndpoints.ResolveSeller(principal,profiles,db,ct);
        if(seller.Error is not null)return seller.Error;
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            SELECT id,low_stock_threshold FROM app.product_listing
            WHERE store_id=@store AND seller_profile_id=@seller ORDER BY id LIMIT 500
            """,connection);
        command.Parameters.AddWithValue("store",seller.Value!.Value.StoreId);
        command.Parameters.AddWithValue("seller",seller.Value.Value.SellerId);
        var items=new List<object>();
        await using var reader=await command.ExecuteReaderAsync(ct);
        while(await reader.ReadAsync(ct))items.Add(new{id=reader.GetGuid(0),threshold=reader.IsDBNull(1)?(int?)null:reader.GetInt32(1)});
        return Results.Ok(new{items});
    }
    private static async Task<IResult> SetStockAlert(Guid id,StockAlert input,
        ClaimsPrincipal principal,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        if(input.Threshold is < 1 or > 100000)return Results.BadRequest(new{error="Threshold must be 1–100000 or empty."});
        var seller=await TroveProductEndpoints.ResolveSeller(principal,profiles,db,ct);
        if(seller.Error is not null)return seller.Error;
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            UPDATE app.product_listing SET low_stock_threshold=@threshold,updated_at=now()
            WHERE id=@id AND store_id=@store AND seller_profile_id=@seller RETURNING id
            """,connection);
        command.Parameters.AddWithValue("threshold",(object?)input.Threshold??DBNull.Value);
        command.Parameters.AddWithValue("id",id);
        command.Parameters.AddWithValue("store",seller.Value!.Value.StoreId);
        command.Parameters.AddWithValue("seller",seller.Value.Value.SellerId);
        return await command.ExecuteScalarAsync(ct) is null?Results.NotFound():Results.NoContent();
    }
    private static async Task<IResult> Get(ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,CancellationToken ct,string mode="trove")
    {
        var seller=await ShippingSeller(principal,profiles,db,ct,mode);
        if(seller.Error is not null)return seller.Error;
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand("""
            SELECT p.method,p.coverage,p.selected_city_ids,p.processing_min_days,p.processing_max_days,
              p.transit_min_days,p.transit_max_days,p.delivery_charge,p.free_delivery,p.version
            FROM app.store_shipping_policy p WHERE p.store_id=@store
            """,connection);
        command.Parameters.AddWithValue("store",seller.Value!.Value.StoreId);
        await using var reader=await command.ExecuteReaderAsync(ct);
        if(!await reader.ReadAsync(ct))return Results.Ok(new{configured=false});
        return Results.Ok(new{configured=true,method=reader.GetString(0),coverage=reader.GetString(1),
            selectedCityIds=reader.GetFieldValue<Guid[]>(2),processingMinDays=reader.GetInt32(3),
            processingMaxDays=reader.GetInt32(4),transitMinDays=reader.GetInt32(5),
            transitMaxDays=reader.GetInt32(6),deliveryCharge=reader.GetDecimal(7),
            freeDelivery=reader.GetBoolean(8),version=reader.GetInt32(9)});
    }
    private static async Task<IResult> Cities(ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,CancellationToken ct,string mode)
    {
        var seller=await ShippingSeller(principal,profiles,db,ct,mode);
        if(seller.Error is not null)return seller.Error;
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var command=new NpgsqlCommand("SELECT DISTINCT ON (lower(city)) id,city FROM ref.locality WHERE is_active AND country='Pakistan' AND city IS NOT NULL ORDER BY lower(city),id",connection);
        var rows=new List<object>();
        await using var reader=await command.ExecuteReaderAsync(ct);
        while(await reader.ReadAsync(ct))rows.Add(new{id=reader.GetGuid(0),name=reader.GetString(1)});
        return Results.Ok(rows);
    }
    private static async Task<IResult> Save(Policy input,ClaimsPrincipal principal,ProfileStore profiles,
        ConflumixDatabase db,CancellationToken ct,string mode="trove")
    {
        if(input.Method is not ("seller_delivery" or "courier") ||
            input.Coverage is not ("city" or "selected_cities" or "pakistan") ||
            input.ProcessingMinDays<0||input.ProcessingMaxDays<input.ProcessingMinDays||input.ProcessingMaxDays>30||
            input.TransitMinDays<0||input.TransitMaxDays<input.TransitMinDays||input.TransitMaxDays>45||
            input.DeliveryCharge<0||input.DeliveryCharge>100000||
            (input.FreeDelivery&&input.DeliveryCharge!=0)||
            input.SelectedCityIds is null ||input.SelectedCityIds.Length>50||
            input.SelectedCityIds.Distinct().Count()!=input.SelectedCityIds.Length||
            (input.Coverage=="selected_cities"&&input.SelectedCityIds.Length==0)||input.Version<0)
            return Results.BadRequest(new{error="Invalid shipping settings."});
        var seller=await ShippingSeller(principal,profiles,db,ct,mode);
        if(seller.Error is not null)return seller.Error;
        await using var connection=await db.DataSource!.OpenObservedConnectionAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(ct);
        if(input.Coverage=="city")
        {
            await using var city=new NpgsqlCommand("SELECT locality_id FROM app.store WHERE id=@store",connection,tx);
            city.Parameters.AddWithValue("store",seller.Value!.Value.StoreId);
            if(await city.ExecuteScalarAsync(ct) is not Guid)
                return Results.BadRequest(new{error="Set your store city before choosing within-city delivery."});
        }
        if(input.Coverage=="selected_cities")
        {
            await using var check=new NpgsqlCommand("SELECT count(*) FROM ref.locality WHERE id=ANY(@ids) AND is_active AND country='Pakistan' AND city IS NOT NULL",connection,tx);
            check.Parameters.Add("ids",NpgsqlDbType.Array|NpgsqlDbType.Uuid).Value=input.SelectedCityIds;
            if((long)(await check.ExecuteScalarAsync(ct)??0L)!=input.SelectedCityIds.Length)
                return Results.BadRequest(new{error="Select valid delivery cities."});
        }
        await using var command=new NpgsqlCommand("""
            INSERT INTO app.store_shipping_policy(store_id,method,coverage,selected_city_ids,
              processing_min_days,processing_max_days,transit_min_days,transit_max_days,
              delivery_charge,free_delivery)
            SELECT @store,@method,@coverage,@cities,@pmin,@pmax,@tmin,@tmax,@charge,@free
            WHERE @version=0
            ON CONFLICT(store_id) DO NOTHING
            RETURNING version
            """,connection,tx);
        Add(command,input,seller.Value!.Value.StoreId);
        var version=await command.ExecuteScalarAsync(ct);
        if(version is null&&input.Version>0)
        {
            await using var update=new NpgsqlCommand("""
                UPDATE app.store_shipping_policy SET method=@method,coverage=@coverage,
                  selected_city_ids=@cities,processing_min_days=@pmin,processing_max_days=@pmax,
                  transit_min_days=@tmin,transit_max_days=@tmax,delivery_charge=@charge,
                  free_delivery=@free,version=version+1,updated_at=now()
                WHERE store_id=@store AND version=@version RETURNING version
                """,connection,tx);
            Add(update,input,seller.Value.Value.StoreId);
            version=await update.ExecuteScalarAsync(ct);
        }
        if(version is null)return Results.Conflict(new{error="Shipping settings changed. Refresh and retry."});
        await tx.CommitAsync(ct);
        return Results.Ok(new{version=(int)version});
    }
    private static void Add(NpgsqlCommand c,Policy p,Guid store)
    {
        c.Parameters.AddWithValue("store",store);
        c.Parameters.AddWithValue("method",p.Method);
        c.Parameters.AddWithValue("coverage",p.Coverage);
        c.Parameters.Add("cities",NpgsqlDbType.Array|NpgsqlDbType.Uuid).Value=p.SelectedCityIds;
        c.Parameters.AddWithValue("pmin",p.ProcessingMinDays);
        c.Parameters.AddWithValue("pmax",p.ProcessingMaxDays);
        c.Parameters.AddWithValue("tmin",p.TransitMinDays);
        c.Parameters.AddWithValue("tmax",p.TransitMaxDays);
        c.Parameters.AddWithValue("charge",p.DeliveryCharge);
        c.Parameters.AddWithValue("free",p.FreeDelivery);
        c.Parameters.AddWithValue("version",p.Version);
    }
}
