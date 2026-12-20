using Microsoft.AspNetCore.Http;
namespace Conflumix.Api;

// Closed workspace vocabulary. Predicates supplement participant RLS; callers never supply SQL.
internal static class HavenWorkspaceScope {
 internal static bool Valid(string? scope)=>scope is null or "donor" or "organization" or "trove" or "reuse" or "community" or "forge_publisher" or "forge_solver";
 internal static string Mode(string scope)=>scope=="community"?"reuse":scope;
 internal static string Home(string? scope)=>scope switch {
  "trove"=>"/dashboard/new-products/haven", "reuse"=>"/dashboard/reuse/haven",
  "community"=>"/account/reuse/listings/haven", "forge_publisher"=>"/dashboard/tasks/publisher/haven",
  "forge_solver"=>"/dashboard/tasks/solver/haven", "organization"=>"/dashboard/donations/contributions",
  _=>"/account/donations/contributions"
 };
 internal static string Organization(string alias)=>$"{alias}.organization_id IN (SELECT p.organization_id FROM app.haven_organization_profile p JOIN app.organization o ON o.id=p.organization_id JOIN app.organization_member m ON m.organization_id=o.id WHERE m.user_id=@actor AND m.role='owner' AND m.status='active' AND p.completed_at IS NOT NULL AND app.haven_public_organization_eligible(o.id))";
 internal static string FinancialHome(string mechanism,string? workspace,bool contributor)=>!contributor?Home("organization"):Home(mechanism switch{"trove_seller"=>"trove","reuse_seller"=>"reuse","forge_publisher" or "forge_solver"=>mechanism,"direct_money" when workspace is "trove" or "reuse" or "forge_publisher" or "forge_solver"=>workspace,_=>"donor"});
 internal static string Listing(string scope,string mode,string id)=>scope switch {
  "trove"=>$"{mode}='trove'",
  "reuse"=>$"{mode}='reuse' AND EXISTS(SELECT 1 FROM app.reuse_listing wl WHERE wl.id={id} AND wl.owner_user_id IS NULL)",
  "community"=>$"{mode}='reuse' AND EXISTS(SELECT 1 FROM app.reuse_listing wl WHERE wl.id={id} AND wl.owner_user_id=@actor)",
  "donor"=>$"{mode}='haven'", _=>"false"
 };
 internal static string Claims(string? scope)=>scope switch {
  null=>"(c.source_owner_user_id=@actor OR c.claimant_user_id=@actor OR c.created_by_user_id=@actor)",
  "organization"=>$"c.claimant_user_id=@actor AND {Organization("c")}",
  _=>$"c.source_owner_user_id=@actor AND ({Listing(scope,"c.source_mode","c.reuse_listing_id")})"
 };
 internal static string Money(string? scope)=>scope switch {
  null=>"(f.contributor_user_id=@actor OR f.recipient_user_id=@actor)",
  "organization"=>$"f.recipient_user_id=@actor AND {Organization("f")}",
  _=>$"f.contributor_user_id=@actor AND (f.mechanism='{(scope=="trove"?"trove_seller":scope=="reuse"?"reuse_seller":scope is "forge_publisher" or "forge_solver"?scope:"__none__")}' OR f.mechanism='direct_money' AND coalesce(f.consent_snapshot->>'workspace','donor')='{scope}')"
 };
 internal static string Sponsors(string? scope)=>scope switch {
  null=>"(s.sponsor_user_id=@actor OR s.recipient_user_id=@actor)",
  "organization"=>$"s.recipient_user_id=@actor AND {Organization("s")}",
  "trove"=>"false",
  "reuse"=>"false",
  "donor"=>"s.sponsor_user_id=@actor", _=>"false"
 };
 internal static bool ApplyFilters(Npgsql.NpgsqlCommand query,HttpContext http,string state,string source,string mechanism){
  var predicates=new List<string>();
  foreach(var (key,column) in new[]{("status",state),("mechanism",mechanism)}){
   var value=http.Request.Query[key].ToString();if(value.Length==0)continue;
   if(value.Length>40||value.Any(c=>c!='_'&&!char.IsAsciiLetter(c)))return false;
   predicates.Add($"{column}=@filter_{key}");query.Parameters.AddWithValue("filter_"+key,value);
  }
  var sourceValue=http.Request.Query["sourceId"].ToString();if(sourceValue.Length>0){if(!Guid.TryParse(sourceValue,out var id))return false;predicates.Add($"{source}=@filter_source");query.Parameters.AddWithValue("filter_source",id);}
  if(predicates.Count>0){var order=query.CommandText.LastIndexOf(" ORDER BY",StringComparison.Ordinal);query.CommandText=query.CommandText.Insert(order," AND "+string.Join(" AND ",predicates));}return true;
 }
}
