using System.Security.Claims;
using System.Text.Json;
using Npgsql;
using NpgsqlTypes;
namespace Conflumix.Api;

// HAVEN eligibility and business-state reconciliation only. Provider transport,
// signature verification, webhook receiver and worker remain the shared modules.
public static partial class HavenContributionEndpoints
{
 static async Task<IResult> ChangeMoneyPayment(Guid id,string operation,HttpRequest request,ClaimsPrincipal user,ProfileStore profiles,ConflumixDatabase db,SafepaySandboxClient provider,CancellationToken ct){
  if(operation is not("checkout" or "verify"))return Results.NotFound();if(request.ContentLength is >0||request.Query.Keys.Any(k=>k!="workspace")||request.Headers.ContainsKey("Transfer-Encoding"))return Results.BadRequest();
  var actor=await ContributionActor(user,profiles,ct);if(actor is null)return Results.Unauthorized();if(db.DataSource is null||!provider.IsConfigured)return Unavailable();await using var c=await db.DataSource.OpenConnectionAsync(ct);if(!await Ready(c,ct))return Unavailable();
  Guid contributor;long amount;
  await using(var tx=await c.BeginTransactionAsync(ct)){
   await Context(c,tx,actor.AccountId,ct);await using var q=new NpgsqlCommand("SELECT contributor_user_id,amount_minor FROM app.haven_financial_contribution WHERE id=@id AND (contributor_user_id=@actor OR recipient_user_id=@actor)",c,tx);q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("actor",actor.AccountId);await using var r=await q.ExecuteReaderAsync(ct);if(!await r.ReadAsync(ct))return Results.NotFound();contributor=r.GetGuid(0);amount=r.GetInt64(1);
  }
  if(operation=="checkout"&&actor.AccountId!=contributor)return Results.Forbid();
  try{
   if(operation=="verify"){await ReconcileMoney(c,provider,id,null,null,ct);return Results.Ok(new{id,refresh=true});}
   Guid payment=Guid.Empty,attempt=Guid.Empty;string? tracker=null;bool create=false;
   await using(var tx=await c.BeginTransactionAsync(ct)){
    await Context(c,tx,contributor,ct);
    await using(var gate=new NpgsqlCommand("SELECT f.state FROM app.haven_financial_contribution f WHERE f.id=@id AND f.contributor_user_id=@actor AND app.haven_public_organization_eligible(f.organization_id) AND EXISTS(SELECT 1 FROM app.donation_need n WHERE n.id=f.need_id AND n.published_at IS NOT NULL AND n.status IN ('published','approved','matched','allocated') AND n.quantity_required>n.quantity_fulfilled) AND (f.mechanism='direct_money' OR f.basis_minor=app.haven_contribution_basis(f.mechanism,f.source_id,@actor)) FOR UPDATE",c,tx)){gate.Parameters.AddWithValue("id",id);gate.Parameters.AddWithValue("actor",contributor);if(await gate.ExecuteScalarAsync(ct) is not string state||state is "cancelled" or "sandbox_confirmed" or "reconciliation_required")return Changed();}
    string? current=null;await using(var q=new NpgsqlCommand("SELECT id,state FROM app.payment WHERE mode='haven' AND subject_type='haven_contribution' AND subject_id=@id FOR UPDATE",c,tx)){q.Parameters.AddWithValue("id",id);await using var r=await q.ExecuteReaderAsync(ct);if(await r.ReadAsync(ct)){payment=r.GetGuid(0);current=r.GetString(1);}}
    if(current is "sandbox_confirmed" or "reconciliation_required")return Changed();
    if(current=="pending_sandbox"){
     await using var q=new NpgsqlCommand("SELECT id,tracker_token,state FROM app.payment_attempt WHERE payment_id=@id ORDER BY started_at DESC,id DESC LIMIT 1",c,tx);q.Parameters.AddWithValue("id",payment);await using var r=await q.ExecuteReaderAsync(ct);if(!await r.ReadAsync(ct)||r.IsDBNull(1)||r.GetString(2)!="pending")return Changed();attempt=r.GetGuid(0);tracker=r.GetString(1);
    }else{
     if(current is not(null or "sandbox_failed" or "sandbox_cancelled" or "sandbox_expired"))return Changed();
     if(current is null){payment=Guid.NewGuid();await using var q=new NpgsqlCommand("INSERT INTO app.payment(id,mode,subject_type,subject_id,haven_contribution_id,payer_user_id,method,state,amount_minor,currency) VALUES(@payment,'haven','haven_contribution',@id,@id,@actor,'safepay_sandbox','pending_sandbox',@amount,'PKR')",c,tx);q.Parameters.AddWithValue("payment",payment);q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("actor",contributor);q.Parameters.AddWithValue("amount",amount);await q.ExecuteNonQueryAsync(ct);}
     else{await using var q=new NpgsqlCommand("UPDATE app.payment SET state='pending_sandbox',updated_at=now() WHERE id=@id",c,tx);q.Parameters.AddWithValue("id",payment);await q.ExecuteNonQueryAsync(ct);}
     attempt=Guid.NewGuid();create=true;await using var insert=new NpgsqlCommand("INSERT INTO app.payment_attempt(id,payment_id,haven_contribution_id,provider,environment,state,amount_minor,currency) VALUES(@attempt,@payment,@id,'safepay','sandbox','initializing',@amount,'PKR')",c,tx);insert.Parameters.AddWithValue("attempt",attempt);insert.Parameters.AddWithValue("payment",payment);insert.Parameters.AddWithValue("id",id);insert.Parameters.AddWithValue("amount",amount);await insert.ExecuteNonQueryAsync(ct);
    }
    await tx.CommitAsync(ct);
   }
   if(create){
    try{tracker=await provider.StartAsync(id,amount,"haven",ct);await using var q=new NpgsqlCommand("UPDATE app.payment_attempt SET tracker_token=@tracker,state='pending' WHERE id=@id AND state='initializing'",c);q.Parameters.AddWithValue("tracker",tracker);q.Parameters.AddWithValue("id",attempt);if(await q.ExecuteNonQueryAsync(ct)!=1)throw new InvalidOperationException("Attempt changed.");}
    catch(Exception e)when(e is HttpRequestException or JsonException or InvalidOperationException or OperationCanceledException){
     using var recovery=new CancellationTokenSource(TimeSpan.FromSeconds(10));await using var tx=await c.BeginTransactionAsync(recovery.Token);await Context(c,tx,contributor,recovery.Token);await using var q=new NpgsqlCommand("UPDATE app.payment_attempt SET state='reconciliation_required',failure_code='setup_uncertain' WHERE id=@attempt; UPDATE app.payment SET state='reconciliation_required',updated_at=now() WHERE id=@payment",c,tx);q.Parameters.AddWithValue("attempt",attempt);q.Parameters.AddWithValue("payment",payment);await q.ExecuteNonQueryAsync(recovery.Token);await tx.CommitAsync(recovery.Token);return Unavailable();
    }
   }else{await ReconcileMoney(c,provider,id,null,tracker,ct);await using var q=new NpgsqlCommand("SELECT state FROM app.payment_attempt WHERE id=@id",c);q.Parameters.AddWithValue("id",attempt);if(await q.ExecuteScalarAsync(ct) is not "pending")return Changed();}
   return Results.Ok(new{id,attemptId=attempt,checkoutUrl=await provider.ResumeAsync(id,tracker!,"haven",ct)});
  }catch(Exception e)when(e is HttpRequestException or JsonException or InvalidOperationException or TaskCanceledException){return Unavailable();}
 }
 internal static async Task<bool> TryProcessMoneyWebhook(NpgsqlConnection c,SafepaySandboxClient provider,string tracker,Guid eventId,CancellationToken ct){
  if(!await Ready(c,ct))return false;
  await using var q=new NpgsqlCommand("SELECT x.haven_contribution_id FROM app.payment_attempt x JOIN app.payment p ON p.id=x.payment_id AND p.mode='haven' AND p.subject_type='haven_contribution' AND p.subject_id=x.haven_contribution_id WHERE x.tracker_token=@tracker",c);q.Parameters.AddWithValue("tracker",tracker);if(await q.ExecuteScalarAsync(ct) is not Guid id)return false;await ReconcileMoney(c,provider,id,eventId,tracker,ct);return true;
 }
 internal static async Task ReconcileMoney(NpgsqlConnection c,SafepaySandboxClient provider,Guid id,Guid? eventId,string? eventTracker,CancellationToken ct){
  Guid contributor,payment,attempt;string tracker;long amount;
  await using(var q=new NpgsqlCommand("SELECT x.id,p.id,x.tracker_token,x.amount_minor,p.payer_user_id FROM app.payment_attempt x JOIN app.payment p ON p.id=x.payment_id AND p.mode='haven' AND p.subject_type='haven_contribution' AND p.subject_id=x.haven_contribution_id WHERE x.haven_contribution_id=@id AND x.tracker_token IS NOT NULL AND (@tracker::text IS NULL OR x.tracker_token=@tracker) ORDER BY x.started_at DESC,x.id DESC LIMIT 1",c)){q.Parameters.AddWithValue("id",id);q.Parameters.Add("tracker",NpgsqlDbType.Text).Value=(object?)eventTracker??DBNull.Value;await using var r=await q.ExecuteReaderAsync(ct);if(!await r.ReadAsync(ct))return;attempt=r.GetGuid(0);payment=r.GetGuid(1);tracker=r.GetString(2);amount=r.GetInt64(3);contributor=r.GetGuid(4);}
  var verified=await provider.FetchAsync(tracker,ct);await using var tx=await c.BeginTransactionAsync(ct);await Context(c,tx,contributor,ct);
  Guid recipient;long expected;await using(var q=new NpgsqlCommand("SELECT recipient_user_id,amount_minor FROM app.haven_financial_contribution WHERE id=@id FOR UPDATE",c,tx)){q.Parameters.AddWithValue("id",id);await using var r=await q.ExecuteReaderAsync(ct);if(!await r.ReadAsync(ct))return;recipient=r.GetGuid(0);expected=r.GetInt64(1);}
  string current;bool latest;await using(var q=new NpgsqlCommand("SELECT p.state,(SELECT id FROM app.payment_attempt WHERE payment_id=p.id ORDER BY started_at DESC,id DESC LIMIT 1)=@attempt FROM app.payment p WHERE p.id=@payment FOR UPDATE",c,tx)){q.Parameters.AddWithValue("attempt",attempt);q.Parameters.AddWithValue("payment",payment);await using var r=await q.ExecuteReaderAsync(ct);if(!await r.ReadAsync(ct))return;current=r.GetString(0);latest=r.GetBoolean(1);}
  var mismatch=verified.Tracker!=tracker||verified.AmountMinor!=amount||amount!=expected||verified.Currency!="PKR"||!latest&&verified.State=="TRACKER_ENDED";
  (string? attemptState,string? paymentState)=mismatch?("reconciliation_required","reconciliation_required"):latest?verified.State switch{"TRACKER_ENDED"=>("confirmed","sandbox_confirmed"),"TRACKER_CANCELLED"=>("cancelled","sandbox_cancelled"),"TRACKER_EXPIRED"=>("expired","sandbox_expired"),"TRACKER_REVERSED" or "TRACKER_VOIDED"=>("failed","sandbox_failed"),_=>(null,null)}:(null,null);
  if(current!="sandbox_confirmed"&&paymentState is not null){
   await using var q=new NpgsqlCommand("UPDATE app.payment_attempt SET state=@state,verified_at=now(),failure_code=@failure WHERE id=@attempt AND @latest; UPDATE app.payment SET state=@paymentState,updated_at=now() WHERE id=@payment",c,tx);q.Parameters.AddWithValue("state",attemptState!);q.Parameters.AddWithValue("paymentState",paymentState);q.Parameters.AddWithValue("attempt",attempt);q.Parameters.AddWithValue("payment",payment);q.Parameters.AddWithValue("latest",latest);q.Parameters.Add("failure",NpgsqlDbType.Text).Value=mismatch?"provider_mismatch":DBNull.Value;await q.ExecuteNonQueryAsync(ct);
   if(current!=paymentState)foreach(var target in new[]{contributor,recipient})await NotificationEndpoints.Add(c,tx,target,"haven",paymentState=="sandbox_confirmed"?"haven_financial_confirmed":"haven_financial_failed",paymentState=="sandbox_confirmed"?"HAVEN Sandbox contribution verified":"HAVEN payment needs attention","Provider state is recorded separately from real-money disbursement and physical receipt.","haven_contribution",id,"/account/donations/contributions",$"haven:payment:{payment}:{paymentState}",ct);
  }
  if(eventId.HasValue){await using var q=new NpgsqlCommand("UPDATE app.payment_provider_event SET attempt_id=@attempt,processing_state=@state,processed_at=now() WHERE id=@event AND processing_state='received'",c,tx);q.Parameters.AddWithValue("attempt",attempt);q.Parameters.AddWithValue("event",eventId.Value);q.Parameters.AddWithValue("state",mismatch?"reconciliation_required":"processed");await q.ExecuteNonQueryAsync(ct);}
  await tx.CommitAsync(ct);
 }
}
