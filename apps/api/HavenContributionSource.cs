using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

public sealed record HavenPhysicalInput(string Direction,Guid NeedId,string SourceMode,Guid SourceId,
 decimal Quantity,string IntendedUse,string? Message=null,string? Instructions=null,Guid? VariantId=null,
 Guid? OpportunityId=null,string? Fingerprint=null,Guid? ClientRequestId=null,string? ConsentDigest=null,bool OwnershipConfirmed=false,bool ConditionConfirmed=false);

public static partial class HavenContributionEndpoints
{
 internal static readonly JsonSerializerOptions Json=JsonSerializerOptions.Web;
 internal sealed record Need(JsonElement Data,Guid Id,Guid Organization,Guid Recipient,string OrganizationName,
  Guid Category,string CategoryName,string Unit,decimal Remaining,decimal Unallocated,int Version);
 internal sealed record Supply(HavenMatchCandidate Candidate,string Mode,string Unit,string Condition,int Version,Guid? Variant);
 internal sealed record PhysicalQuote(Need Need,Supply Supply,object Summary,string Digest);
 internal static IResult Unavailable()=>Results.Problem(statusCode:503,title:"HAVEN contributions are unavailable",detail:"The approved contribution schema or a required service is not available. No commitment was created.");
 internal static async Task<bool> Ready(NpgsqlConnection db,CancellationToken ct){await using var q=new NpgsqlCommand("SELECT to_regclass('app.haven_financial_contribution') IS NOT NULL AND to_regprocedure('app.haven_reserved_need_quantity(uuid)') IS NOT NULL AND EXISTS(SELECT 1 FROM information_schema.columns WHERE table_schema='app' AND table_name='donation_claim' AND column_name='consent_digest')",db);return await q.ExecuteScalarAsync(ct) is true;}
 internal static async Task Context(NpgsqlConnection db,NpgsqlTransaction tx,Guid actor,CancellationToken ct){await HavenOrganizationEndpoints.Actor(db,tx,actor,ct);await using var q=new NpgsqlCommand("SELECT set_config('app.haven_public','on',true)",db,tx);await q.ExecuteScalarAsync(ct);}
 internal static string Digest(object summary)=>Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(summary,Json))));
 internal static bool RequirementSection(JsonElement need,string mode,out JsonElement section){
  section=default;
  return need.TryGetProperty("marketplace_requirements",out var requirements)
   &&requirements.ValueKind==JsonValueKind.Object&&requirements.TryGetProperty(mode,out section)
   &&section.ValueKind==JsonValueKind.Object;
 }
 internal static void Id(NpgsqlCommand q,string key,Guid? value)=>q.Parameters.Add(key,NpgsqlDbType.Uuid).Value=(object?)value??DBNull.Value;
 internal static async Task<Need?> ReadNeed(NpgsqlConnection db,NpgsqlTransaction tx,Guid id,CancellationToken ct){
  await using var q=new NpgsqlCommand("""
   SELECT to_jsonb(n)::text,o.created_by,o.name,cat.name,app.haven_reserved_need_quantity(n.id)
   FROM app.donation_need n JOIN app.organization o ON o.id=n.organization_id JOIN ref.category cat ON cat.id=n.category_id
   WHERE n.id=@id AND n.status IN ('published','approved','matched','allocated') AND n.published_at IS NOT NULL
   AND n.quantity_required>n.quantity_fulfilled AND app.haven_public_organization_eligible(o.id)
   """,db,tx);q.Parameters.AddWithValue("id",id);await using var r=await q.ExecuteReaderAsync(ct);if(!await r.ReadAsync(ct))return null;
  var d=JsonSerializer.Deserialize<JsonElement>(r.GetString(0));var remaining=d.GetProperty("quantity_required").GetDecimal()-d.GetProperty("quantity_fulfilled").GetDecimal();
  return new(d,id,d.GetProperty("organization_id").GetGuid(),r.GetGuid(1),r.GetString(2),d.GetProperty("category_id").GetGuid(),r.GetString(3),d.GetProperty("unit").GetString()!,remaining,Math.Max(0,remaining-r.GetDecimal(4)),d.GetProperty("version").GetInt32());
 }
 internal static async Task<Supply?> ReadSupply(NpgsqlConnection db,NpgsqlTransaction tx,HavenPhysicalInput input,Need need,CancellationToken ct){
  var n=need.Data;var categories=await HavenMatchingSource.Descendants(db,tx,ct);
  if(input.SourceMode is "trove" or "reuse"){
   if(!n.GetProperty("accepted_modes").EnumerateArray().Any(x=>x.GetString()==input.SourceMode)||!RequirementSection(n,input.SourceMode,out var section))return null;
   var requirement=section.Deserialize<HavenMarketplaceRequirement>(Json)!;var category=requirement.CategoryId??requirement.ParentCategoryId;if(category is null)return null;
   var candidate=(await HavenMatchingSource.Candidates(db,tx,n.GetProperty("title").GetString()!,input.SourceMode,categories.GetValueOrDefault(category.Value,[]).ToArray(),ct)).FirstOrDefault(x=>x.Id==input.SourceId);
   if(candidate is null||input.SourceMode=="reuse"&&requirement.Conditions?.Contains(candidate.Condition)!=true||need.Unit is not("items" or "item" or "units" or "unit" or "pieces" or "piece"))return null;
   var defs=await HavenRequirementValidation.Definitions(db,tx,candidate.CategoryId,ct);int version;
   if(input.SourceMode=="trove"){
    await using var q=new NpgsqlCommand("SELECT p.version,(SELECT count(*) FROM app.listing_variant WHERE listing_id=p.id AND is_active) FROM app.product_listing p WHERE p.id=@id",db,tx);q.Parameters.AddWithValue("id",candidate.Id);
    long variants;await using(var r=await q.ExecuteReaderAsync(ct)){if(!await r.ReadAsync(ct))return null;version=r.GetInt32(0);variants=r.GetInt64(1);}
    if(variants>0&&input.VariantId is null||variants==0&&input.VariantId is not null)return null;
    if(input.VariantId is Guid variant){
     await using var v=new NpgsqlCommand("SELECT stock_quantity,price,attributes::text FROM app.listing_variant WHERE id=@variant AND listing_id=@listing AND is_active",db,tx);v.Parameters.AddWithValue("variant",variant);v.Parameters.AddWithValue("listing",candidate.Id);
     await using(var r=await v.ExecuteReaderAsync(ct)){if(!await r.ReadAsync(ct))return null;var attrs=JsonSerializer.Deserialize<Dictionary<string,JsonElement>>(r.GetString(2))!;
      candidate=candidate with{Quantity=r.GetInt32(0),Price=r.GetDecimal(1),Attributes=attrs.Select(a=>{var def=defs.FirstOrDefault(d=>d.Id.ToString()==a.Key||d.Key==a.Key);return def is null?null:new HavenEvidence(def,a.Value.ToString());}).Where(x=>x is not null).Cast<HavenEvidence>().ToArray(),VariantAmbiguity=false};}
     // Include persisted listing definitions alongside the explicitly chosen option.
     await using var values=new NpgsqlCommand("SELECT coalesce(standard_attribute_id,custom_attribute_id),value::text FROM app.product_attribute_value WHERE listing_id=@id",db,tx);values.Parameters.AddWithValue("id",candidate.Id);var evidence=candidate.Attributes.ToList();await using var vr=await values.ExecuteReaderAsync(ct);while(await vr.ReadAsync(ct)){var def=defs.FirstOrDefault(x=>x.Id==vr.GetGuid(0));if(def is not null){using var value=JsonDocument.Parse(vr.GetString(1));evidence.Add(new(def,value.RootElement.ToString()));}}candidate=candidate with{Attributes=evidence.ToArray()};
    }
   }else{if(input.VariantId is not null)return null;await using var q=new NpgsqlCommand("SELECT version FROM app.reuse_listing WHERE id=@id",db,tx);q.Parameters.AddWithValue("id",candidate.Id);version=(int)(await q.ExecuteScalarAsync(ct))!;}
   var result=HavenMatchingRules.Evaluate(n.GetProperty("title").GetString()!,n.GetProperty("description").GetString()!,need.Remaining,n.GetProperty("locality_id").ValueKind==JsonValueKind.String?n.GetProperty("locality_id").GetGuid():null,requirement,defs,candidate);
   return result.Eligibility=="eligible"?new(candidate,input.SourceMode,need.Unit,candidate.Condition,version,input.VariantId):null;
  }
  if(input.SourceMode!="haven"||input.VariantId is not null)return null;
  await using var source=new NpgsqlCommand("""
   SELECT to_jsonb(r)::text,cat.mode FROM app.donation_resource r JOIN ref.category cat ON cat.id=r.category_id AND cat.is_active
   JOIN app.app_user u ON u.id=r.donor_user_id AND u.status='active'
   WHERE r.id=@id AND r.status='active' AND r.published_at IS NOT NULL AND r.availability IN ('available','limited') AND r.available_quantity>0
    AND (r.donor_organization_id IS NULL OR app.haven_public_organization_eligible(r.donor_organization_id))
   """,db,tx);source.Parameters.AddWithValue("id",input.SourceId);JsonElement d;string mode;
  await using(var r=await source.ExecuteReaderAsync(ct)){if(!await r.ReadAsync(ct))return null;d=JsonSerializer.Deserialize<JsonElement>(r.GetString(0));mode=r.GetString(1);}
  if(d.GetProperty("unit").GetString()!=need.Unit||!n.GetProperty("acceptable_conditions").EnumerateArray().Any(x=>x.GetString()==d.GetProperty("condition").GetString()))return null;
  var categoryId=d.GetProperty("category_id").GetGuid();HavenMarketplaceRequirement nativeRequirement;HavenAttribute[] definitions;
  if(mode is "trove" or "reuse"){
   if(!n.GetProperty("accepted_modes").EnumerateArray().Any(x=>x.GetString()==mode)||!RequirementSection(n,mode,out var section))return null;
   nativeRequirement=section.Deserialize<HavenMarketplaceRequirement>(Json)!;var category=nativeRequirement.CategoryId??nativeRequirement.ParentCategoryId;
   if(category is null||!categories.GetValueOrDefault(category.Value,[]).Contains(categoryId))return null;
   var condition=d.GetProperty("condition").GetString();if(mode=="trove"&&condition!="brand_new_surplus")return null;
   var relay=condition switch{"brand_new_surplus"=>"new","like_new"=>"like_new","good_functional"=>"good",_=>"needs_repair"};if(mode=="reuse"&&nativeRequirement.Conditions?.Contains(relay)!=true)return null;
   definitions=await HavenRequirementValidation.Definitions(db,tx,categoryId,ct);
  }else{
   if(categoryId!=need.Category)return null;
   nativeRequirement=new(Specifications:n.GetProperty("attributes").EnumerateObject().Select(x=>new HavenSpecification(Guid.Parse(x.Name),"exact",[x.Value.ToString()])).ToArray());definitions=await HavenRequirementValidation.Definitions(db,tx,categoryId,ct);
   // Missing commercial mandatory evidence is never inferred from a reporting category.
   if(n.GetProperty("marketplace_requirements").ValueKind==JsonValueKind.Object&&n.GetProperty("marketplace_requirements").EnumerateObject().Any(s=>s.Value.TryGetProperty("specifications",out var specs)&&specs.EnumerateArray().Any(x=>x.GetProperty("mandatory").GetBoolean()&&x.GetProperty("operator").GetString()!="any")))return null;
  }
  var attributes=d.GetProperty("attributes").EnumerateObject().Select(x=>{var def=definitions.FirstOrDefault(a=>a.Id.ToString()==x.Name);return def is null?null:new HavenEvidence(def,x.Value.ToString());}).Where(x=>x is not null).Cast<HavenEvidence>().ToArray();
  var native=new HavenMatchCandidate(input.SourceId,null,"haven",d.GetProperty("donor_user_id").GetGuid(),d.GetProperty("title").GetString()!,d.GetProperty("description").GetString()!,categoryId,d.GetProperty("locality_id").ValueKind==JsonValueKind.String?d.GetProperty("locality_id").GetGuid():null,d.GetProperty("available_quantity").GetDecimal(),0,d.GetProperty("condition").GetString()!,attributes);
  var evaluation=HavenMatchingRules.Evaluate(n.GetProperty("title").GetString()!,n.GetProperty("description").GetString()!,need.Remaining,n.GetProperty("locality_id").ValueKind==JsonValueKind.String?n.GetProperty("locality_id").GetGuid():null,nativeRequirement,definitions,native);
  return evaluation.Eligibility=="eligible"?new(native,"haven",need.Unit,native.Condition,d.GetProperty("version").GetInt32(),null):null;
 }
 internal static async Task<PhysicalQuote?> QuotePhysical(NpgsqlConnection db,NpgsqlTransaction tx,HavenPhysicalInput input,Guid actor,CancellationToken ct){
  if(input.Direction is not("resource_claim" or "donor_offer")||!HavenContributionPolicy.ValidQuantity(input.Quantity)||string.IsNullOrWhiteSpace(input.IntendedUse)||input.IntendedUse.Length>2000||(input.Message?.Length??0)>2000||(input.Instructions?.Length??0)>1000)return null;
  var need=await ReadNeed(db,tx,input.NeedId,ct);if(need is null)return null;var supply=await ReadSupply(db,tx,input,need,ct);if(supply is null||supply.Candidate.Owner==need.Recipient||input.Quantity>supply.Candidate.Quantity||input.Quantity>need.Unallocated||input.SourceMode!="haven"&&input.Quantity!=decimal.Truncate(input.Quantity))return null;
  if(input.Direction=="resource_claim"&&(input.SourceMode!="haven"||need.Recipient!=actor)||input.Direction=="donor_offer"&&supply.Candidate.Owner!=actor)return null;
  if(input.OpportunityId is Guid opportunity){
   await using var q=new NpgsqlCommand("SELECT EXISTS(SELECT 1 FROM app.haven_listing_opportunity WHERE id=@id AND need_id=@need AND seller_user_id=@actor AND active AND eligibility='eligible' AND decision<>'declined' AND fingerprint=@fingerprint AND evaluated_at>now()-interval '2 minutes' AND coalesce(product_listing_id,reuse_listing_id)=@source)",db,tx);
   q.Parameters.AddWithValue("id",opportunity);q.Parameters.AddWithValue("need",need.Id);q.Parameters.AddWithValue("actor",actor);q.Parameters.AddWithValue("fingerprint",input.Fingerprint??"");q.Parameters.AddWithValue("source",input.SourceId);if(await q.ExecuteScalarAsync(ct) is not true)return null;
  }
  JsonElement? relayDetails=null;if(input.SourceMode=="reuse"){if(!input.OwnershipConfirmed||!input.ConditionConfirmed)return null;await using var details=new NpgsqlCommand("SELECT jsonb_build_object('condition',condition,'description',seller_notes,'defects',defects,'handoverMethods',handover_methods,'sellingMode',CASE WHEN owner_user_id IS NULL THEN 'professional' ELSE 'community' END)::text FROM app.reuse_listing WHERE id=@id",db,tx);details.Parameters.AddWithValue("id",input.SourceId);relayDetails=JsonSerializer.Deserialize<JsonElement>((string)(await details.ExecuteScalarAsync(ct))!);}
  var summary=new{input.OwnershipConfirmed,input.ConditionConfirmed,condition=supply.Condition,relayDetails,mechanism="physical_donation",input.Direction,input.OpportunityId,input.Fingerprint,contributorId=supply.Candidate.Owner,recipientOrganizationId=need.Organization,recipientOrganization=need.OrganizationName,needId=need.Id,needTitle=need.Data.GetProperty("title").GetString(),needVersion=need.Version,input.SourceMode,sourceId=input.SourceId,input.VariantId,sourceVersion=supply.Version,title=supply.Candidate.Title,input.Quantity,unit=need.Unit,sourceAvailable=supply.Candidate.Quantity,unallocatedRequirement=need.Unallocated,intendedUse=input.IntendedUse.Trim(),message=input.Message?.Trim(),instructions=input.Instructions?.Trim(),terms="Submitting creates a request, not an allocation. Only the authorized reviewer may approve. Allocation reserves quantity; no receipt, payment or handover is recorded."};
  return new(need,supply,summary,Digest(summary));
 }
}
