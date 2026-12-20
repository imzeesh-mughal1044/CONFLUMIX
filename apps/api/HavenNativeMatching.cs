using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using Npgsql;
namespace Conflumix.Api;
internal static class HavenNativeMatching {
 internal static async Task<List<Guid>> Evaluate(NpgsqlConnection c,NpgsqlTransaction tx,JsonElement n,CancellationToken ct){
  var keep=new List<Guid>();var resources=new List<(HavenMatchCandidate Candidate,string Unit,string CategoryMode)>();
  await using(var q=new NpgsqlCommand("""
   SELECT r.id,r.item_id,r.donor_user_id,r.title,r.description,r.category_id,r.locality_id,r.available_quantity,r.condition,r.unit,r.attributes::text,cat.mode,coalesce(r.location_id,(SELECT location_id FROM ref.geo_legacy_mapping WHERE locality_id=r.locality_id))
   FROM app.donation_resource r JOIN app.app_user u ON u.id=r.donor_user_id AND u.status='active' JOIN ref.category cat ON cat.id=r.category_id AND cat.is_active
   WHERE r.status='active' AND r.availability IN ('available','limited') AND r.available_quantity>0 AND r.published_at IS NOT NULL
    AND (r.donor_organization_id IS NULL OR app.haven_public_organization_eligible(r.donor_organization_id))
    AND (r.category_id=@category OR cat.mode IN ('trove','reuse')) AND r.unit=@unit AND r.donor_user_id<>@owner ORDER BY r.id LIMIT 10001
   """,c,tx)){q.Parameters.AddWithValue("category",n.GetProperty("category_id").GetGuid());q.Parameters.AddWithValue("unit",n.GetProperty("unit").GetString()!);q.Parameters.AddWithValue("owner",n.GetProperty("requester_user_id").GetGuid());await using var r=await q.ExecuteReaderAsync(ct);while(await r.ReadAsync(ct)){resources.Add((new(r.GetGuid(0),r.IsDBNull(1)?null:r.GetGuid(1),"haven",r.GetGuid(2),r.GetString(3),r.GetString(4),r.GetGuid(5),r.IsDBNull(6)?null:r.GetGuid(6),r.GetDecimal(7),0,r.GetString(8),[],0,LocationId:r.IsDBNull(12)?null:r.GetGuid(12)),r.GetString(10),r.GetString(11)));}}if(resources.Count>10000)throw new InvalidOperationException("Resource match dataset exceeds limit");
  var definitions=await HavenRequirementValidation.Definitions(c,tx,n.GetProperty("category_id").GetGuid(),ct);var remaining=n.GetProperty("quantity_required").GetDecimal()-n.GetProperty("quantity_fulfilled").GetDecimal();var conditions=n.GetProperty("acceptable_conditions").EnumerateArray().Select(x=>x.GetString()).ToHashSet();var rules=n.GetProperty("attributes").EnumerateObject().Where(x=>!string.IsNullOrWhiteSpace(x.Value.ToString())).Select(x=>new HavenSpecification(Guid.Parse(x.Name),"exact",[x.Value.ToString()])).ToArray();var requirement=new HavenMarketplaceRequirement(Specifications:rules);
  var tree=await HavenMatchingSource.Descendants(c,tx,ct);
  var geographicLocation=GeographicMatching.NeedLocation(n);var geographicScores=await GeographicMatching.Scores(c,tx,geographicLocation,resources.Select(x=>x.Candidate),ct);
  foreach(var (candidate,attributes,categoryMode) in resources){if(!conditions.Contains(candidate.Condition))continue;
   var currentRequirement=requirement;var currentDefinitions=definitions;var mapped=false;
   if(categoryMode is "trove" or "reuse"){
    if(n.GetProperty("marketplace_requirements").ValueKind!=JsonValueKind.Object||!n.GetProperty("marketplace_requirements").TryGetProperty(categoryMode,out var section)||!n.GetProperty("accepted_modes").EnumerateArray().Any(x=>x.GetString()==categoryMode))continue;
    currentRequirement=section.Deserialize<HavenMarketplaceRequirement>(HavenMatchingSource.Json)!;
    var category=currentRequirement.CategoryId??currentRequirement.ParentCategoryId;if(category is null||!tree.GetValueOrDefault(category.Value,[]).Contains(candidate.CategoryId))continue;
    if(categoryMode=="trove"&&candidate.Condition!="brand_new_surplus")continue;
    var relayCondition=candidate.Condition switch{"brand_new_surplus"=>"new","like_new"=>"like_new","good_functional"=>"good",_=>"needs_repair"};
    if(categoryMode=="reuse"&&currentRequirement.Conditions?.Contains(relayCondition)!=true)continue;
    currentDefinitions=await HavenRequirementValidation.Definitions(c,tx,candidate.CategoryId,ct);mapped=true;
   }
   using var attrs=JsonDocument.Parse(attributes);var evidence=attrs.RootElement.EnumerateObject().Select(x=>{var d=currentDefinitions.FirstOrDefault(d=>d.Id.ToString()==x.Name);return d is null?null:new HavenEvidence(d,x.Value.ToString());}).Where(x=>x is not null).Cast<HavenEvidence>().ToArray();var resource=candidate with{Attributes=evidence,GeographicCompatibility=geographicScores.GetValueOrDefault(candidate.Id)};var result=HavenMatchingRules.Evaluate(n.GetProperty("title").GetString()!,n.GetProperty("description").GetString()!,remaining,n.GetProperty("locality_id").ValueKind==JsonValueKind.String?n.GetProperty("locality_id").GetGuid():null,currentRequirement,currentDefinitions,resource,geographicLocation.HasValue);if(result.Eligibility=="ineligible")continue;
   if(!mapped&&n.GetProperty("marketplace_requirements").ValueKind==JsonValueKind.Object&&n.GetProperty("marketplace_requirements").EnumerateObject().Any(section=>section.Value.TryGetProperty("specifications",out var specs)&&specs.ValueKind==JsonValueKind.Array&&specs.EnumerateArray().Any(s=>s.GetProperty("mandatory").GetBoolean()&&s.GetProperty("operator").GetString()!="any")))result=result with{Eligibility="unconfirmed",Reasons=[..result.Reasons,"Marketplace-specific mandatory specifications require donation-resource review; no cross-mode attribute mapping inferred"]};
   await using var q=new NpgsqlCommand("""
    INSERT INTO app.donation_match(need_id,resource_id,category_compatibility,quantity_coverage,locality_compatibility,handover_compatibility,potential_quantity,remaining_quantity,explanation,review_notes)
    VALUES(@need,@resource,@compatibility,@coverage,@locality,'requires_review',@quantity,@remaining,@explanation,@notes::jsonb)
    ON CONFLICT(need_id,resource_id) DO UPDATE SET is_active=true,evaluated_at=now(),category_compatibility=excluded.category_compatibility,quantity_coverage=excluded.quantity_coverage,locality_compatibility=excluded.locality_compatibility,potential_quantity=excluded.potential_quantity,remaining_quantity=excluded.remaining_quantity,explanation=excluded.explanation,review_notes=excluded.review_notes RETURNING id
    """,c,tx);q.Parameters.AddWithValue("need",n.GetProperty("id").GetGuid());q.Parameters.AddWithValue("resource",resource.Id);q.Parameters.AddWithValue("compatibility",result.Eligibility=="eligible"?"compatible":"requires_review");q.Parameters.AddWithValue("coverage",resource.Quantity>=remaining?"full":"partial");q.Parameters.AddWithValue("locality",result.LocationScore==1?"compatible":"requires_review");q.Parameters.AddWithValue("quantity",Math.Min(remaining,resource.Quantity));q.Parameters.AddWithValue("remaining",remaining);q.Parameters.AddWithValue("explanation",string.Join(". ",result.Reasons));q.Parameters.AddWithValue("notes",JsonSerializer.Serialize(result.Specifications,HavenMatchingSource.Json));var id=(Guid)(await q.ExecuteScalarAsync(ct))!;keep.Add(id);
   // Native handover constraints remain review-only: notify about an opportunity, never promise compatibility of logistics.
   if(result.Eligibility=="eligible"){var fingerprint=Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(n.GetProperty("title").GetString()+n.GetProperty("description").GetString()+n.GetProperty("attributes").GetRawText()+resource.Title+resource.Description+attributes)));await NotificationEndpoints.Add(c,tx,resource.Owner,"haven","haven_listing_match","A HAVEN need may fit your resource",n.GetProperty("title").GetString()!,"donation_match",id,"/account/donations/contributions?tab=matched","haven-resource-match:"+id+":"+fingerprint,ct);}
  }return keep;
 }
}
