using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using Npgsql;

namespace Conflumix.Api;

public static class OwnedItemEndpoints
{
    // Purchase-line/transaction identifiers distinguish separate acquisitions of the same listing.
    internal const string Acquisitions = """
        SELECT i.id AS id,'trove'::text AS mode,i.listing_id AS listing_id,
          i.title_snapshot AS title,i.quantity AS quantity,o.completed_at AS acquired_at,o.reference,
          '/account/orders/'||o.id AS transaction_href
        FROM app.sales_order_item i JOIN app.sales_order o ON o.id=i.order_id
        WHERE o.buyer_user_id=@actor AND o.status='completed' AND o.completed_at IS NOT NULL
          AND i.listing_id IS NOT NULL AND o.inventory_restored_at IS NULL
          AND EXISTS(SELECT 1 FROM app.shipment s WHERE s.order_id=o.id AND s.status='delivered')
          AND (o.payment_method='cod' AND o.payment_state='offline_recorded'
            OR o.payment_method='safepay_sandbox' AND o.payment_state='sandbox_confirmed')
          AND NOT EXISTS(SELECT 1 FROM app.return_request r WHERE r.order_item_id=i.id AND r.status NOT IN ('rejected','cancelled'))
          AND NOT EXISTS(SELECT 1 FROM app.trove_refund_resolution r WHERE r.order_id=o.id)
        UNION ALL
        SELECT t.id,'reuse',t.listing_id,l.title,t.quantity,t.completed_at,t.reference,
          '/account/reuse/orders/'||t.id
        FROM app.reuse_transaction t JOIN app.reuse_listing l ON l.id=t.listing_id
        WHERE t.buyer_user_id=@actor AND t.status='completed' AND t.completed_at IS NOT NULL
          AND t.payment_state IN ('offline_recorded','sandbox_confirmed') AND t.inventory_restored_at IS NULL
          AND NOT EXISTS(SELECT 1 FROM app.return_request r WHERE r.reuse_transaction_id=t.id AND r.status NOT IN ('rejected','cancelled'))
          AND NOT EXISTS(SELECT 1 FROM app.reuse_refund_resolution r WHERE r.transaction_id=t.id)
        """;

    public static void MapOwnedItemEndpoints(this IEndpointRouteBuilder app)
    {
        var group=app.MapGroup("/api/account").RequireAuthorization().RequireRateLimiting("seller");
        group.MapGet("/owned-items",List);
        group.MapGet("/items/{id:guid}/lifecycle",Detail);
        group.MapPost("/items/{id:guid}/transitions",Begin);
        group.MapGet("/item-transitions/{id:guid}",Transition);
        group.MapPost("/item-transitions/{id:guid}/cancel",Cancel);
    }

    public sealed record TransitionInput(string Destination,int Quantity,Guid ClientRequestId);
    internal static async Task Actor(NpgsqlConnection c,NpgsqlTransaction tx,Guid actor,CancellationToken ct)
    {await using var q=new NpgsqlCommand("SELECT set_config('app.lifecycle_actor',@actor,true),set_config('app.haven_actor',@actor,true)",c,tx);q.Parameters.AddWithValue("actor",actor.ToString());await q.ExecuteNonQueryAsync(ct);}
    internal static async Task<bool> Ready(NpgsqlConnection c,NpgsqlTransaction tx,CancellationToken ct)
    {await using var q=new NpgsqlCommand("SELECT to_regclass('app.acquisition_transition') IS NOT NULL",c,tx);return (bool)(await q.ExecuteScalarAsync(ct))!;}
    private static IResult Unavailable()=>Results.Problem(statusCode:503,title:"Lifecycle persistence is awaiting approved migration/integration");

    private static async Task<IResult> Begin(Guid id,TransitionInput input,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,IConfiguration config,CancellationToken ct)
    {
        var actor=await profiles.EnsureAsync(user,ct);if(actor is not{Status:"active"})return Results.Unauthorized();
        if(!config.GetValue<bool>("SharedLifecycle:EnableTransitions"))return Unavailable();
        if(input.Destination is not("reuse" or "haven")||input.Quantity is <1 or >100000||input.ClientRequestId==Guid.Empty)return Results.BadRequest();
        if(db.DataSource is null)return Unavailable();
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(ct);await Actor(c,tx,actor.AccountId,ct);
        if(!await Ready(c,tx,ct))return Unavailable();
        try
        {
            // Replay is checked before source eligibility: an identical committed request stays idempotent.
            await using(var replay=new NpgsqlCommand("SELECT id,source_id,target_mode,quantity,state,destination_id FROM app.acquisition_transition WHERE owner_user_id=@actor AND request_id=@request",c,tx))
            {
                replay.Parameters.AddWithValue("actor",actor.AccountId);replay.Parameters.AddWithValue("request",input.ClientRequestId);
                await using var r=await replay.ExecuteReaderAsync(ct);
                if(await r.ReadAsync(ct))return r.GetGuid(1)==id&&r.GetString(2)==input.Destination&&r.GetInt32(3)==input.Quantity
                    ?Results.Ok(new{id=r.GetGuid(0),state=r.GetString(4),destinationId=r.IsDBNull(5)?(Guid?)null:r.GetGuid(5),replayed=true})
                    :Results.Conflict(new{error="The request identifier was already used for different transition details."});
            }
            JsonElement source;
            await using(var q=new NpgsqlCommand("WITH acquired AS ("+Acquisitions+") SELECT row_to_json(a)::text FROM acquired a WHERE id=@id",c,tx))
            {
                q.Parameters.AddWithValue("actor",actor.AccountId);q.Parameters.AddWithValue("id",id);
                await using var r=await q.ExecuteReaderAsync(ct);if(!await r.ReadAsync(ct))return Results.NotFound();source=JsonSerializer.Deserialize<JsonElement>(r.GetString(0));if(await r.ReadAsync(ct))return Results.Conflict();
            }
            if(source.GetProperty("mode").GetString()=="reuse"&&input.Destination!="haven")return Results.BadRequest();
            await using var insert=new NpgsqlCommand("""
                INSERT INTO app.acquisition_transition(owner_user_id,source_mode,source_id,target_mode,quantity,request_id,source_snapshot)
                VALUES(@actor,@mode,@source,@target,@quantity,@request,@snapshot::jsonb) RETURNING id
                """,c,tx);
            insert.Parameters.AddWithValue("actor",actor.AccountId);insert.Parameters.AddWithValue("mode",source.GetProperty("mode").GetString()!);
            insert.Parameters.AddWithValue("source",id);insert.Parameters.AddWithValue("target",input.Destination);insert.Parameters.AddWithValue("quantity",input.Quantity);
            insert.Parameters.AddWithValue("request",input.ClientRequestId);insert.Parameters.AddWithValue("snapshot",source.GetRawText());
            var transition=(Guid)(await insert.ExecuteScalarAsync(ct))!;await tx.CommitAsync(ct);
            return Results.Ok(new{id=transition,state="pending",workflowHref=Workflow(input.Destination,transition)});
        }
        catch(PostgresException e)when(e.SqlState is "23514" or "23505" or "40001" or "40P01")
        {return Results.Conflict(new{error="The acquisition, quantity or request changed. Reload before retrying with the same request identifier."});}
    }
    private static string Workflow(string target,Guid id)=>target=="reuse"?$"/account/reuse/listings/new?transition={id}":$"/donations/new?transition={id}";
    private static async Task<IResult> Transition(Guid id,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var actor=await profiles.EnsureAsync(user,ct);if(actor is not{Status:"active"})return Results.Unauthorized();if(db.DataSource is null)return Unavailable();
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(ct);await Actor(c,tx,actor.AccountId,ct);if(!await Ready(c,tx,ct))return Unavailable();
        await using var q=new NpgsqlCommand("SELECT jsonb_build_object('id',id,'sourceId',source_id,'sourceMode',source_mode,'targetMode',target_mode,'quantity',quantity,'state',state,'destinationId',destination_id,'source',source_snapshot)::text FROM app.acquisition_transition WHERE id=@id AND owner_user_id=@actor",c,tx);
        q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("actor",actor.AccountId);
        return await q.ExecuteScalarAsync(ct)is string json?Results.Ok(JsonSerializer.Deserialize<JsonElement>(json)):Results.NotFound();
    }
    private static async Task<IResult> Cancel(Guid id,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct)
    {
        var actor=await profiles.EnsureAsync(user,ct);if(actor is not{Status:"active"})return Results.Unauthorized();if(db.DataSource is null)return Unavailable();
        await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(ct);await Actor(c,tx,actor.AccountId,ct);if(!await Ready(c,tx,ct))return Unavailable();
        await using var q=new NpgsqlCommand("UPDATE app.acquisition_transition SET state='cancelled' WHERE id=@id AND owner_user_id=@actor AND state='pending'",c,tx);q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("actor",actor.AccountId);
        if(await q.ExecuteNonQueryAsync(ct)!=1)return Results.Conflict(new{error="Only an unlinked pending transition can be cancelled. Existing destination workflows retain their own cancellation rules."});await tx.CommitAsync(ct);return Results.Ok(new{state="cancelled"});
    }

    // Called inside the destination's existing creation transaction; rollback preserves both sides on failure.
    internal static async Task<bool> Attach(NpgsqlConnection c,NpgsqlTransaction tx,Guid actor,Guid transition,string target,Guid destination,decimal quantity,CancellationToken ct)
    {
        await Actor(c,tx,actor,ct);if(!await Ready(c,tx,ct))return false;
        await using var q=new NpgsqlCommand("UPDATE app.acquisition_transition SET state='linked',destination_id=@destination WHERE id=@id AND owner_user_id=@actor AND target_mode=@target AND quantity=@quantity AND state='pending'",c,tx);
        q.Parameters.AddWithValue("destination",destination);q.Parameters.AddWithValue("id",transition);q.Parameters.AddWithValue("actor",actor);q.Parameters.AddWithValue("target",target);q.Parameters.AddWithValue("quantity",quantity);
        return await q.ExecuteNonQueryAsync(ct)==1;
    }

    private static async Task<IResult> List(ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext context,CancellationToken ct)
        =>await Read(null,user,profiles,db,context,ct);
    private static async Task<IResult> Detail(Guid id,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext context,CancellationToken ct)
        =>await Read(id,user,profiles,db,context,ct);

    private static async Task<IResult> Read(Guid? id,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext context,CancellationToken ct)
    {
        var actor=await profiles.EnsureAsync(user,ct);
        if(actor is not {Status:"active"})return Results.Unauthorized();
        context.Response.Headers.CacheControl="private,no-store";
        if(db.DataSource is null)return Results.Problem(statusCode:503,title:"Ownership records unavailable");
        await using var connection=await db.DataSource.OpenObservedConnectionAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(ct);await Actor(connection,tx,actor.AccountId,ct);
        var ready=await Ready(connection,tx,ct)&&context.RequestServices.GetRequiredService<IConfiguration>().GetValue<bool>("SharedLifecycle:EnableTransitions");
        var sql="WITH acquired AS ("+Acquisitions+") SELECT jsonb_build_object('id',id,'mode',mode,'listingId',listing_id,'title',title,'quantity',quantity,'acquiredAt',acquired_at,'reference',reference,'transactionHref',transaction_href)::text FROM acquired"+
            (id.HasValue?" WHERE id=@id":"")+" ORDER BY acquired_at DESC,id LIMIT 1001";
        await using var command=new NpgsqlCommand(sql,connection,tx);
        command.Parameters.AddWithValue("actor",actor.AccountId);
        if(id.HasValue)command.Parameters.AddWithValue("id",id.Value);
        var items=new List<JsonElement>();
        await using(var reader=await command.ExecuteReaderAsync(ct))while(await reader.ReadAsync(ct))items.Add(JsonSerializer.Deserialize<JsonElement>(reader.GetString(0)));
        if(items.Count>1000)return Results.Problem(statusCode:503,title:"Ownership dataset exceeds the supported window");
        if(id.HasValue&&items.Count==0)return Results.NotFound();
        var output=new List<JsonObject>();
        foreach(var item in items)
        {
            var value=JsonNode.Parse(item.GetRawText())!.AsObject();
            value["eligibleQuantity"]=null;
            if(ready)
            {
                await using var usage=new NpgsqlCommand("SELECT coalesce(sum(quantity) FILTER(WHERE state<>'cancelled'),0)::integer,coalesce(jsonb_agg(jsonb_build_object('id',id,'targetMode',target_mode,'quantity',quantity,'state',state,'destinationId',destination_id,'createdAt',created_at) ORDER BY created_at,id),'[]'::jsonb)::text FROM app.acquisition_transition WHERE owner_user_id=@actor AND source_id=@id AND source_mode=@mode",connection,tx);
                usage.Parameters.AddWithValue("actor",actor.AccountId);usage.Parameters.AddWithValue("id",item.GetProperty("id").GetGuid());usage.Parameters.AddWithValue("mode",item.GetProperty("mode").GetString()!);
                await using var r=await usage.ExecuteReaderAsync(ct);await r.ReadAsync(ct);value["eligibleQuantity"]=Math.Max(0,item.GetProperty("quantity").GetInt32()-r.GetInt32(0));value["transitions"]=JsonNode.Parse(r.GetString(1));
            }
            output.Add(value);
        }
        return Results.Ok(new{items=output,transitionState=ready?"ready":"unavailable",transitionReason=ready?"Review current destination requirements before creating a draft. Linking a draft is not fulfillment.":"Quantity provenance and destination linkage require the reviewed lifecycle persistence migration. No transition has been created.",
            definition="Completed, delivered acquisitions with recorded settlement; active/completed returns are excluded. Sandbox payments remain test payments. Listing identity alone is not an acquisition."});
    }
}
