using System.Security.Claims;
using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

public sealed record HavenClaimDecision(int Version,decimal? Quantity=null,string? Reason=null);

public static partial class HavenContributionEndpoints
{
 public static void MapHavenContributionEndpoints(this IEndpointRouteBuilder app){
  var routes=app.MapGroup("/api/haven/contributions").RequireAuthorization().RequireRateLimiting("seller");
  MapContributionRoutes(routes.WithHavenScope());
  MapContributionRoutes(app.MapGroup("/api/haven/trove/contributions").RequireAuthorization().RequireRateLimiting("seller").WithHavenScope(true));
  MapContributionRoutes(app.MapGroup("/api/haven/relay/contributions").RequireAuthorization().RequireRateLimiting("seller").WithHavenScope(forced:"reuse"));
  MapContributionRoutes(app.MapGroup("/api/haven/community/contributions").RequireAuthorization().RequireRateLimiting("seller").WithHavenScope(forced:"community"));
  foreach(var role in new[]{"publisher","solver"})MapContributionRoutes(app.MapGroup("/api/haven/forge/"+role+"/contributions").RequireAuthorization().RequireRateLimiting("seller").WithHavenScope(forced:"forge_"+role));
 }
 static void MapContributionRoutes(RouteGroupBuilder routes){
  routes.MapPost("/physical/preview",PreviewPhysical);
  routes.MapPost("/physical",ConfirmPhysical);
  routes.MapGet("/sources",ContributionSources);
  routes.MapGet("/claims",ListClaims);
  routes.MapGet("/claims/{id:guid}",ReadClaim);
  routes.MapGet("/claims/analytics",AnalyzeClaims);
  routes.MapGet("/financial/options",FinancialOptions);
  routes.MapGet("/financial",ListMoney);
  routes.MapGet("/financial/{id:guid}",ReadMoney);
  routes.MapPost("/financial/preview",PreviewMoney);
  routes.MapPost("/financial",ConfirmMoney);
  routes.MapPost("/financial/{id:guid}/{operation}",ChangeMoneyPayment);
  routes.MapPost("/financial/{id:guid}/cancel-intent",CancelMoneyIntent);
  routes.MapGet("/sponsorships",ListSponsorships);
  routes.MapGet("/sponsorships/{id:guid}",ReadSponsorship);
  routes.MapPost("/sponsorships/{operation}",SponsorRequest);
  routes.MapPost("/sponsorships/{id:guid}/approve",ApproveSponsorship);
  routes.MapPost("/sponsorships/{id:guid}/cancel",CancelSponsorship);
  routes.MapGet("/sponsorships/{id:guid}/quote",QuoteSponsorship);
  routes.MapPost("/claims/{id:guid}/{operation}",DecideClaim);
 }
 static IResult Changed()=>Results.Conflict(new{error="The request or available quantity changed. Reload and review the current details before confirming."});
 static async Task<AuthProfile?> ContributionActor(ClaimsPrincipal user,ProfileStore profiles,CancellationToken ct){var actor=await profiles.EnsureAsync(user,ct);return actor is {Status:"active"}?actor:null;}
 static async Task<IResult> PreviewPhysical(HavenPhysicalInput input,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext http,CancellationToken ct){
  var actor=await ContributionActor(user,profiles,ct);if(actor is null)return Results.Unauthorized();if(db.DataSource is null)return Unavailable();http.Response.Headers.CacheControl="private,no-store";
  await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await Ready(c,ct))return Unavailable();await using var tx=await c.BeginTransactionAsync(ct);await Context(c,tx,actor.AccountId,ct);
  var quote=await QuotePhysical(c,tx,input,actor.AccountId,ct);return quote is null?Changed():Results.Ok(new{summary=quote.Summary,consentDigest=quote.Digest});
 }
 static async Task<IResult> ConfirmPhysical(HavenPhysicalInput input,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct){
  var actor=await ContributionActor(user,profiles,ct);if(actor is null)return Results.Unauthorized();if(db.DataSource is null)return Unavailable();
  if(input.ClientRequestId is null||input.ClientRequestId==Guid.Empty||string.IsNullOrWhiteSpace(input.ConsentDigest))return Results.BadRequest(new{error="Review and explicitly confirm the contribution preview first."});
  await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await Ready(c,ct))return Unavailable();await using var tx=await c.BeginTransactionAsync(ct);await Context(c,tx,actor.AccountId,ct);
  // Serialize one actor's idempotency keys without locking other contributors.
  await using(var gate=new NpgsqlCommand("SELECT id FROM app.app_user WHERE id=@actor AND status='active' FOR UPDATE",c,tx)){gate.Parameters.AddWithValue("actor",actor.AccountId);if(await gate.ExecuteScalarAsync(ct) is null)return Results.Forbid();}
  await using(var previous=new NpgsqlCommand("SELECT id,consent_digest FROM app.donation_claim WHERE created_by_user_id=@actor AND client_request_id=@request",c,tx)){
   previous.Parameters.AddWithValue("actor",actor.AccountId);previous.Parameters.AddWithValue("request",input.ClientRequestId.Value);
   await using var r=await previous.ExecuteReaderAsync(ct);if(await r.ReadAsync(ct))return r.GetString(1)==input.ConsentDigest?Results.Ok(new{id=r.GetGuid(0),replayed=true}):Changed();
  }
  var quote=await QuotePhysical(c,tx,input,actor.AccountId,ct);if(quote is null||quote.Digest!=input.ConsentDigest)return Changed();var id=Guid.NewGuid();
  try{
   await using var q=new NpgsqlCommand("""
    INSERT INTO app.donation_claim(id,resource_id,claimant_user_id,organization_id,requested_quantity,intended_use,
     supporting_information,handover_notes,direction,need_id,source_mode,source_owner_user_id,trove_listing_id,variant_id,reuse_listing_id,
     created_by_user_id,category_id,unit,client_request_id,consent_digest,consent_snapshot,source_snapshot)
    VALUES(@id,@resource,@recipient,@organization,@quantity,@use,@message,@instructions,@direction,@need,@mode,@donor,@trove,@variant,@reuse,
     @actor,@category,@unit,@request,@digest,@consent,@source)
    """,c,tx);
   q.Parameters.AddWithValue("id",id);Id(q,"resource",input.SourceMode=="haven"?input.SourceId:null);Id(q,"trove",input.SourceMode=="trove"?input.SourceId:null);Id(q,"reuse",input.SourceMode=="reuse"?input.SourceId:null);Id(q,"variant",input.VariantId);
   q.Parameters.AddWithValue("recipient",quote.Need.Recipient);q.Parameters.AddWithValue("organization",quote.Need.Organization);q.Parameters.AddWithValue("quantity",input.Quantity);q.Parameters.AddWithValue("use",input.IntendedUse.Trim());q.Parameters.AddWithValue("message",input.Message?.Trim()??"");q.Parameters.AddWithValue("instructions",input.Instructions?.Trim()??"");q.Parameters.AddWithValue("direction",input.Direction);q.Parameters.AddWithValue("need",input.NeedId);q.Parameters.AddWithValue("mode",input.SourceMode);q.Parameters.AddWithValue("donor",quote.Supply.Candidate.Owner);q.Parameters.AddWithValue("actor",actor.AccountId);q.Parameters.AddWithValue("category",quote.Need.Category);q.Parameters.AddWithValue("unit",quote.Need.Unit);q.Parameters.AddWithValue("request",input.ClientRequestId.Value);q.Parameters.AddWithValue("digest",quote.Digest);q.Parameters.AddWithValue("consent",NpgsqlDbType.Jsonb,JsonSerializer.Serialize(quote.Summary,Json));q.Parameters.AddWithValue("source",NpgsqlDbType.Jsonb,JsonSerializer.Serialize(new{input.SourceMode,input.SourceId,input.VariantId,quote.Supply.Version,quote.Supply.Candidate.Title},Json));await q.ExecuteNonQueryAsync(ct);
   var reviewer=input.Direction=="resource_claim"?quote.Supply.Candidate.Owner:quote.Need.Recipient;
   await NotificationEndpoints.Add(c,tx,reviewer,"haven",input.Direction=="resource_claim"?"haven_claim_submitted":"haven_offer_submitted","New HAVEN request","Review the proposed quantity. Nothing has been reserved.","donation_claim",id,"/dashboard/donations/claims",$"haven:claim:{id}:submitted",ct);
   await tx.CommitAsync(ct);return Results.Created($"/api/haven/contributions/claims/{id}",new{id,status="pending"});
  }catch(PostgresException ex)when(ex.SqlState is "23505" or "23514" or "42501"){return Changed();}
 }
 const string ClaimProjection="""
  jsonb_build_object('id',c.id,'direction',c.direction,'needId',c.need_id,'organizationId',c.organization_id,
  'resourceId',c.resource_id,'sourceMode',c.source_mode,'sourceId',coalesce(c.resource_id,c.trove_listing_id,c.reuse_listing_id),
  'sourceOwnerId',c.source_owner_user_id,'recipientId',c.claimant_user_id,'createdBy',c.created_by_user_id,
  'requestedQuantity',c.requested_quantity,'approvedQuantity',c.approved_quantity,'unit',c.unit,'category',c.category_id,'categoryName',(SELECT name FROM ref.category WHERE id=c.category_id),
  'intendedUse',c.intended_use,'message',c.supporting_information,'instructions',c.handover_notes,
  'status',c.status,'reviewOutcome',c.review_outcome,'decisionReason',c.decision_reason,'version',c.version,
  'allocatedQuantity',coalesce((SELECT sum(CASE WHEN a.released_at IS NULL THEN a.quantity ELSE coalesce((to_jsonb(a)->>'received_quantity')::numeric,0) END) FROM app.donation_allocation a WHERE a.claim_id=c.id),0),'receivedQuantity',(SELECT sum((to_jsonb(a)->>'received_quantity')::numeric) FROM app.donation_allocation a WHERE a.claim_id=c.id),'createdAt',c.created_at,'decidedAt',c.decided_at,'summary',c.consent_snapshot)
  """;
 static async Task<IResult> ListClaims(string? workspace,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,HttpContext http,CancellationToken ct){
  if(!HavenWorkspaceScope.Valid(workspace))return Results.BadRequest(new{error="Invalid contribution workspace."});
  var actor=await ContributionActor(user,profiles,ct);if(actor is null)return Results.Unauthorized();if(db.DataSource is null)return Unavailable();http.Response.Headers.CacheControl="private,no-store";
  await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await Ready(c,ct))return Unavailable();await using var tx=await c.BeginTransactionAsync(ct);await Context(c,tx,actor.AccountId,ct);
  await using var q=new NpgsqlCommand("SELECT ("+ClaimProjection+")::text FROM app.donation_claim c WHERE "+HavenWorkspaceScope.Claims(workspace)+" ORDER BY c.created_at DESC,c.id DESC LIMIT 1001",c,tx);q.Parameters.AddWithValue("actor",actor.AccountId);var items=new List<JsonElement>();if(!HavenWorkspaceScope.ApplyFilters(q,http,"c.status","coalesce(c.resource_id,c.trove_listing_id,c.reuse_listing_id)","'physical_donation'"))return Results.BadRequest(new{error="Invalid contribution filters."});await using var r=await q.ExecuteReaderAsync(ct);while(await r.ReadAsync(ct))items.Add(JsonSerializer.Deserialize<JsonElement>(r.GetString(0)));return items.Count>1000?Results.Problem(statusCode:503,title:"Claim dataset exceeds supported limit"):Results.Ok(new{actorId=actor.AccountId,items});
 }
 static async Task<IResult> AnalyzeClaims(string? workspace,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,IConfiguration config,IHttpClientFactory clients,HttpContext http,CancellationToken ct){
  if(!HavenWorkspaceScope.Valid(workspace))return Results.BadRequest(new{error="Invalid contribution workspace."});
  var actor=await ContributionActor(user,profiles,ct);if(actor is null)return Results.Unauthorized();if(db.DataSource is null)return Unavailable();http.Response.Headers.CacheControl="private,no-store";
  var claims=new List<JsonElement>();var contributions=new List<JsonElement>();
  await using(var c=await db.DataSource.OpenObservedConnectionAsync(ct)){
   if(!await Ready(c,ct))return Unavailable();await using var tx=await c.BeginTransactionAsync(ct);await Context(c,tx,actor.AccountId,ct);
   foreach(var (sql,rows) in new[]{("SELECT ("+ClaimProjection+")::text FROM app.donation_claim c WHERE "+HavenWorkspaceScope.Claims(workspace)+" ORDER BY c.id LIMIT 10001",claims),(ScopedContributionAnalytics(workspace),contributions)}){
    await using var q=new NpgsqlCommand(sql,c,tx);q.Parameters.AddWithValue("actor",actor.AccountId);await using var r=await q.ExecuteReaderAsync(ct);while(await r.ReadAsync(ct))rows.Add(JsonSerializer.Deserialize<JsonElement>(r.GetString(0)));if(rows.Count>10000)return Results.Problem(statusCode:503,title:"Claim analytics exceeds supported dataset limit");
   }
  }
  if(workspace=="trove"){
   await using var sellerConnection=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await TroveParticipationReady(sellerConnection,ct))return Unavailable();await using var sellerTx=await sellerConnection.BeginTransactionAsync(ct);await Context(sellerConnection,sellerTx,actor.AccountId,ct);await using var sales=new NpgsqlCommand("SELECT jsonb_build_object('id','sponsored-sale:'||(value->>'id'),'mechanism','sponsored_purchase','paymentState',value->>'state','createdAt',value->>'createdAt')::text FROM app.haven_trove_seller_sponsorships(@actor) value",sellerConnection,sellerTx);sales.Parameters.AddWithValue("actor",actor.AccountId);await using var reader=await sales.ExecuteReaderAsync(ct);while(await reader.ReadAsync(ct))contributions.Add(JsonSerializer.Deserialize<JsonElement>(reader.GetString(0)));if(contributions.Count>10000)return Unavailable();
  }
  if(workspace=="reuse"){await using var sc=await db.DataSource.OpenObservedConnectionAsync(ct);if(await RelayParticipationReady(sc,ct)){await using var st=await sc.BeginTransactionAsync(ct);await Context(sc,st,actor.AccountId,ct);await using var sq=new NpgsqlCommand("SELECT jsonb_build_object('id','relay-sale:'||(value->>'id'),'mechanism','sponsored_purchase','paymentState',value->>'state','createdAt',value->>'createdAt')::text FROM app.haven_relay_seller_sponsorships(@actor) value",sc,st);sq.Parameters.AddWithValue("actor",actor.AccountId);await using var sr=await sq.ExecuteReaderAsync(ct);while(await sr.ReadAsync(ct))contributions.Add(JsonSerializer.Deserialize<JsonElement>(sr.GetString(0)));}else return Unavailable();}
  var opportunities=new List<JsonElement>();bool? matchingFresh=null;if(workspace is "reuse" or "community"){await using var mc=await db.DataSource.OpenObservedConnectionAsync(ct);await using var mt=await mc.BeginTransactionAsync(ct);await Context(mc,mt,actor.AccountId,ct);await using var mq=new NpgsqlCommand("SELECT jsonb_build_object('id',o.id,'fresh',o.evaluated_at>now()-interval '2 minutes')::text FROM app.haven_listing_opportunity o WHERE o.active AND o.eligibility='eligible' AND o.decision<>'declined' AND o.seller_user_id=@actor AND ("+HavenWorkspaceScope.Listing(workspace,"o.mode","o.reuse_listing_id")+") LIMIT 10001",mc,mt);mq.Parameters.AddWithValue("actor",actor.AccountId);await using(var mr=await mq.ExecuteReaderAsync(ct))while(await mr.ReadAsync(ct))opportunities.Add(JsonSerializer.Deserialize<JsonElement>(mr.GetString(0)));if(opportunities.Count>10000)return Unavailable();await using var fresh=new NpgsqlCommand("SELECT EXISTS(SELECT 1 FROM app.haven_matching_state WHERE completed_at>now()-interval '2 minutes')",mc,mt);matchingFresh=await fresh.ExecuteScalarAsync(ct) is true;}
  if(!Uri.TryCreate(config["Analytics:BaseUrl"],UriKind.Absolute,out var uri))return Unavailable();
  using var client=clients.CreateClient(ProductionDeployment.AnalyticsClient);client.Timeout=TimeSpan.FromSeconds(12);
  try{using var result=await client.PostAsJsonAsync(new Uri(uri,"/v1/haven/claim-analysis"),new{claims,contributions,opportunities,matchingFresh},ct);return result.IsSuccessStatusCode?Results.Ok(await result.Content.ReadFromJsonAsync<JsonElement>(ct)):Unavailable();}
  catch(Exception e)when(e is HttpRequestException or JsonException||e is TaskCanceledException&&!ct.IsCancellationRequested){return Results.Problem(statusCode:503,title:"Claim analytics unavailable",detail:"A service failure is not zero activity.");}
 }
 static async Task<IResult> DecideClaim(Guid id,string operation,HavenClaimDecision input,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,CancellationToken ct){
  var actor=await ContributionActor(user,profiles,ct);if(actor is null)return Results.Unauthorized();if(db.DataSource is null)return Unavailable();if(input.Version<1||(input.Reason?.Length??0)>2000)return Results.BadRequest();
  await using var c=await db.DataSource.OpenObservedConnectionAsync(ct);if(!await Ready(c,ct))return Unavailable();await using var tx=await c.BeginTransactionAsync(ct);await Context(c,tx,actor.AccountId,ct);
  JsonElement claim;await using(var read=new NpgsqlCommand("SELECT to_jsonb(c)::text FROM app.donation_claim c WHERE id=@id AND (source_owner_user_id=@actor OR claimant_user_id=@actor OR created_by_user_id=@actor) FOR UPDATE",c,tx)){read.Parameters.AddWithValue("id",id);read.Parameters.AddWithValue("actor",actor.AccountId);if(await read.ExecuteScalarAsync(ct) is not string data)return Results.NotFound();claim=JsonSerializer.Deserialize<JsonElement>(data);}
  if(claim.GetProperty("version").GetInt32()!=input.Version||claim.GetProperty("created_by_user_id").ValueKind!=JsonValueKind.String)return Changed();
  var next=HavenContributionPolicy.Next(claim.GetProperty("status").GetString()!,operation);if(next is null)return Changed();var donor=claim.GetProperty("source_owner_user_id").GetGuid();var recipient=claim.GetProperty("claimant_user_id").GetGuid();var creator=claim.GetProperty("created_by_user_id").GetGuid();
  if(operation is "approve" or "reject"){if(!HavenContributionPolicy.CanReview(claim.GetProperty("direction").GetString()!,actor.AccountId,donor,recipient))return Results.Forbid();}
  else if(operation=="withdraw"&&actor.AccountId!=creator)return Results.Forbid();
  if(operation=="approve"){
   var sourceMode=claim.GetProperty("source_mode").GetString()!;var source=claim.GetProperty(sourceMode switch{"trove"=>"trove_listing_id","reuse"=>"reuse_listing_id",_=>"resource_id"}).GetGuid();
   var physical=new HavenPhysicalInput(claim.GetProperty("direction").GetString()!,claim.GetProperty("need_id").GetGuid(),sourceMode,source,claim.GetProperty("requested_quantity").GetDecimal(),claim.GetProperty("intended_use").GetString()!,VariantId:claim.GetProperty("variant_id").ValueKind==JsonValueKind.String?claim.GetProperty("variant_id").GetGuid():null);
   var need=await ReadNeed(c,tx,physical.NeedId,ct);var supply=need is null?null:await ReadSupply(c,tx,physical,need,ct);
   if(need is null||supply is null||input.Quantity is null||!HavenContributionPolicy.CanApprove(input.Quantity.Value,physical.Quantity,supply.Candidate.Quantity,need.Unallocated))return Changed();
   if(sourceMode=="reuse"&&claim.TryGetProperty("consent_snapshot",out var snapshot)&&snapshot.TryGetProperty("sourceVersion",out var sourceVersion)&&sourceVersion.ValueKind==JsonValueKind.Number&&sourceVersion.GetInt32()!=supply.Version)return Changed();
  }
  try{
   await using(var update=new NpgsqlCommand("""
    UPDATE app.donation_claim SET status=@status,version=version+1,updated_at=now(),
     approved_quantity=CASE WHEN @review AND @status='approved' THEN @quantity ELSE approved_quantity END,
     review_outcome=CASE WHEN @review THEN @status ELSE review_outcome END,
     decided_by=CASE WHEN @review THEN @actor ELSE decided_by END,
     decided_at=CASE WHEN @review THEN now() ELSE decided_at END,
     decision_reason=CASE WHEN @review THEN @reason ELSE decision_reason END WHERE id=@id AND version=@version
    """,c,tx)){
    update.Parameters.AddWithValue("status",next);update.Parameters.AddWithValue("review",operation is "approve" or "reject");update.Parameters.Add("quantity",NpgsqlDbType.Numeric).Value=(object?)input.Quantity??DBNull.Value;update.Parameters.AddWithValue("actor",actor.AccountId);update.Parameters.AddWithValue("reason",input.Reason?.Trim()??"");update.Parameters.AddWithValue("id",id);update.Parameters.AddWithValue("version",input.Version);if(await update.ExecuteNonQueryAsync(ct)!=1)return Changed();
   }
   if(operation=="approve"){
    await using var allocate=new NpgsqlCommand("INSERT INTO app.donation_allocation(claim_id,need_id,quantity,allocated_by) VALUES(@id,@need,@quantity,@actor)",c,tx);allocate.Parameters.AddWithValue("id",id);allocate.Parameters.AddWithValue("need",claim.GetProperty("need_id").GetGuid());allocate.Parameters.AddWithValue("quantity",input.Quantity!.Value);allocate.Parameters.AddWithValue("actor",actor.AccountId);await allocate.ExecuteNonQueryAsync(ct);
   }else if(operation=="cancel"){
    await using var release=new NpgsqlCommand("UPDATE app.donation_allocation SET status='cancelled' WHERE claim_id=@id AND status='reserved'",c,tx);release.Parameters.AddWithValue("id",id);await release.ExecuteNonQueryAsync(ct);
   }
   var target=actor.AccountId==donor?recipient:donor;var type=operation switch{"approve"=>"haven_claim_approved","reject"=>"haven_claim_rejected",_=>"haven_allocation_cancelled"};
   await NotificationEndpoints.Add(c,tx,target,"haven",type,"HAVEN request updated",$"Request status: {next}. Allocation is separate from physical handover.","donation_claim",id,"/dashboard/donations/claims",$"haven:claim:{id}:v{input.Version+1}",ct);
   await tx.CommitAsync(ct);return Results.Ok(new{id,status=next,version=input.Version+1});
  }catch(PostgresException ex)when(ex.SqlState is "23505" or "23514" or "42501" or "40001" or "40P01"){return Changed();}
 }
}

