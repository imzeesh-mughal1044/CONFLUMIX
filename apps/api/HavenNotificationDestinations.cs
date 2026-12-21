using Npgsql;
namespace Conflumix.Api;

// Resolve historical destinations from authoritative participant/source facts without rewriting notices.
internal static class HavenNotificationDestinations {
 internal static async Task<Dictionary<Guid,string>> Resolve(NpgsqlConnection c,Guid actor,Guid[] ids,CancellationToken ct){
  var result=new Dictionary<Guid,string>();if(ids.Length==0)return result;
  await using(var ready=new NpgsqlCommand("SELECT to_regclass('app.haven_financial_contribution') IS NOT NULL AND to_regclass('app.haven_sponsorship') IS NOT NULL AND to_regclass('app.haven_listing_opportunity') IS NOT NULL",c))if(await ready.ExecuteScalarAsync(ct) is not true)return result;
  await using var tx=await c.BeginTransactionAsync(ct);await HavenOrganizationEndpoints.Actor(c,tx,actor,ct);
  await using(var context=new NpgsqlCommand("SELECT set_config('app.haven_public','on',true)",c,tx))await context.ExecuteScalarAsync(ct);
  await using var q=new NpgsqlCommand("""
   WITH notices AS (SELECT id,entity_type,entity_id FROM app.notification WHERE recipient_user_id=@actor AND id=ANY(@ids))
   SELECT n.id,CASE WHEN o.mode='trove' THEN 'trove' WHEN l.owner_user_id IS NOT NULL THEN 'community' ELSE 'reuse' END scope,'matched' tab,n.entity_id record_id
    FROM notices n JOIN app.haven_listing_opportunity o ON n.entity_type='haven_listing_opportunity' AND o.id=n.entity_id AND o.seller_user_id=@actor LEFT JOIN app.reuse_listing l ON l.id=o.reuse_listing_id
   UNION ALL SELECT n.id,CASE WHEN c.claimant_user_id=@actor THEN 'organization' WHEN c.source_mode='trove' THEN 'trove' WHEN c.source_mode='reuse' THEN CASE WHEN l.owner_user_id IS NOT NULL THEN 'community' ELSE 'reuse' END ELSE 'donor' END,'physical',n.entity_id
    FROM notices n JOIN app.donation_claim c ON n.entity_type='donation_claim' AND c.id=n.entity_id LEFT JOIN app.reuse_listing l ON l.id=c.reuse_listing_id WHERE c.claimant_user_id=@actor OR c.source_owner_user_id=@actor OR c.created_by_user_id=@actor
   UNION ALL SELECT n.id,CASE WHEN f.recipient_user_id=@actor THEN 'organization' WHEN f.mechanism='trove_seller' THEN 'trove' WHEN f.mechanism='reuse_seller' THEN 'reuse' WHEN f.mechanism IN ('forge_publisher','forge_solver') THEN f.mechanism ELSE coalesce(f.consent_snapshot->>'workspace','donor') END,'history',n.entity_id
    FROM notices n JOIN app.haven_financial_contribution f ON n.entity_type IN ('haven_contribution','haven_financial_contribution') AND f.id=n.entity_id WHERE f.recipient_user_id=@actor OR f.contributor_user_id=@actor
   UNION ALL SELECT n.id,CASE WHEN s.recipient_user_id=@actor THEN 'organization' ELSE 'donor' END,'sponsorships',n.entity_id
    FROM notices n JOIN app.haven_sponsorship s ON n.entity_type='haven_sponsorship' AND s.id=n.entity_id WHERE s.recipient_user_id=@actor OR s.sponsor_user_id=@actor
   UNION ALL SELECT n.id,CASE WHEN d.requester_user_id=@actor THEN 'organization' ELSE 'donor' END,'matched',n.entity_id
    FROM notices n JOIN app.donation_match m ON n.entity_type='donation_match' AND m.id=n.entity_id JOIN app.donation_need d ON d.id=m.need_id JOIN app.donation_resource r ON r.id=m.resource_id WHERE d.requester_user_id=@actor OR r.donor_user_id=@actor
   """,c,tx);q.Parameters.AddWithValue("actor",actor);q.Parameters.AddWithValue("ids",ids);await using var reader=await q.ExecuteReaderAsync(ct);while(await reader.ReadAsync(ct)){
   var scope=reader.GetString(1);var tab=reader.GetString(2);var home=scope=="organization"&&tab=="physical"?"/dashboard/donations/claims":scope=="organization"&&tab=="matched"?"/dashboard/donations/matching":HavenWorkspaceScope.Home(scope);
   var target=home+(scope=="organization"?"":"?tab="+tab);if(scope is "trove" or "reuse" or "community" &&tab=="physical")target+="&claimId="+reader.GetGuid(3);if(scope is "trove" or "reuse" or "forge_publisher" or "forge_solver" &&tab=="history")target+="&contributionId="+reader.GetGuid(3)+"#contribution-"+reader.GetGuid(3);if(scope is "reuse" or "community"&&tab=="matched")target+="&opportunity="+reader.GetGuid(3)+"#opportunity-"+reader.GetGuid(3);result[reader.GetGuid(0)]=target;
  }return result;
 }
}
