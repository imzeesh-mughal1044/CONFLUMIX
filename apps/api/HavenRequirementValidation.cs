using System.Text.Json;
using Npgsql;
namespace Conflumix.Api;
public static class HavenRequirementValidation {
 public static async Task<Dictionary<string,string[]>> Validate(NpgsqlConnection c,NpgsqlTransaction tx,HavenNeedInput p,bool publish,CancellationToken ct,Dictionary<string,HavenMarketplaceRequirement>? previous=null){
  var errors=new Dictionary<string,string[]>();if(p.MarketplaceRequirements is null)return errors; // Legacy needs retain their exact saved contract, never guess a cross-mode mapping.
  foreach(var (mode,r) in p.MarketplaceRequirements){
   void Error(string message)=>errors["marketplaceRequirements."+mode]=[message];
   if(mode is not("trove" or "reuse")){Error("Unknown marketplace.");continue;}
   if(r.EstimatedUnitPrice is <0 or >999999999.99m||r.MaximumUnitPrice is <=0 or >999999999.99m||r.EstimatedUnitPrice.HasValue&&decimal.Round(r.EstimatedUnitPrice.Value,2)!=r.EstimatedUnitPrice||r.MaximumUnitPrice.HasValue&&decimal.Round(r.MaximumUnitPrice.Value,2)!=r.MaximumUnitPrice){Error("Use nonnegative PKR estimates and positive maximum prices, at most two decimal places.");}
   if(!p.AcceptedModes!.Contains(mode))continue;
   if(r.ParentCategoryId is null){if(publish)Error("Choose a marketplace parent category.");continue;}
   await using(var q=new NpgsqlCommand("SELECT EXISTS(SELECT 1 FROM ref.category WHERE id=@id AND mode=@mode AND parent_id IS NULL AND is_active)",c,tx)){q.Parameters.AddWithValue("id",r.ParentCategoryId.Value);q.Parameters.AddWithValue("mode",mode);if(!(bool)(await q.ExecuteScalarAsync(ct))!){Error("Choose an active parent in this marketplace.");continue;}}
   if(r.CategoryId.HasValue&&r.CategoryId!=r.ParentCategoryId){await using var q=new NpgsqlCommand("WITH RECURSIVE cats AS (SELECT id FROM ref.category WHERE id=@parent AND mode=@mode AND is_active UNION SELECT c.id FROM ref.category c JOIN cats p ON c.parent_id=p.id WHERE c.mode=@mode AND c.is_active) SELECT EXISTS(SELECT 1 FROM cats WHERE id=@id)",c,tx);q.Parameters.AddWithValue("id",r.CategoryId.Value);q.Parameters.AddWithValue("parent",r.ParentCategoryId.Value);q.Parameters.AddWithValue("mode",mode);if(!(bool)(await q.ExecuteScalarAsync(ct))!){Error("Subcategory must belong to its marketplace parent.");continue;}}
   if(mode=="reuse"&&((r.Conditions?.Length??0)==0&&publish||r.Conditions?.Any(x=>x is not("new" or "like_new" or "good" or "fair" or "needs_repair" or "refurbished"))==true))Error("Choose supported RELAY conditions.");
   var definitions=await Definitions(c,tx,r.CategoryId??r.ParentCategoryId.Value,ct);var rules=r.Specifications??[];
   if(rules.Length>50||rules.Select(x=>x.AttributeId).Distinct().Count()!=rules.Length){Error("Use up to fifty distinct optional attribute rules.");continue;}
   foreach(var s in rules){var d=definitions.FirstOrDefault(x=>x.Id==s.AttributeId);if(d is null){Error("Attribute must belong to this marketplace category.");continue;}if(s.Operator is not("any" or "min" or "max" or "exact" or "accepted")||(s.Values?.Length??0)>30||s.Values?.Any(x=>string.IsNullOrWhiteSpace(x)||x.Length>1000)==true){Error("Use a supported comparison with bounded values.");continue;}if(s.Operator=="any")continue;if(s.Values is null||s.Values.Length==0||s.Operator!="accepted"&&s.Values.Length!=1){Error("Provide the comparison value.");continue;}try{
    var unchanged=previous?.TryGetValue(mode,out var prior)==true&&prior.ParentCategoryId==r.ParentCategoryId&&prior.CategoryId==r.CategoryId&&prior.Specifications?.Any(old=>old.AttributeId==s.AttributeId&&JsonElement.DeepEquals(JsonSerializer.SerializeToElement(old),JsonSerializer.SerializeToElement(s)))==true;
    if(!unchanged&&AttributeContract.TryRead(d.Key,d.Validation,out var typed)){
     foreach(var supplied in s.Values){
      JsonElement parsed;
      if(typed!.DataType is "measurement" or "dimensions" or "range" or "boolean" or "multi_choice" or "string[]")parsed=JsonSerializer.Deserialize<JsonElement>(supplied);
      else parsed=JsonSerializer.SerializeToElement(supplied);
      if(TypedAttributes.Validate(typed,parsed) is {} invalid)Error(d.Label+": "+invalid);
     }
     if(s.Operator is "min" or "max"&&typed!.DataType is not("integer" or "decimal" or "number" or "measurement"))Error("This specification does not support numerical bounds.");
    }
   }catch(Exception ex)when(ex is JsonException or InvalidOperationException){Error("Provide a valid typed specification value.");}
   if(s.Operator is "min" or "max"&&HavenMatchingRules.Number(s.Values[0],d.Unit) is null)Error("Minimum/maximum requires an unambiguous numerical value and supported unit.");if(d.Options?.Length>0&&s.Values.Any(v=>!d.Options.Contains(v)))Error("Choose configured attribute values.");}
  }
  if(publish&&p.AcceptedModes!.Any(mode=>!p.MarketplaceRequirements.ContainsKey(mode)))errors["marketplaceRequirements"]=["Set independent requirements for each selected marketplace."];
  return errors;
 }
 public static async Task<HavenAttribute[]> Definitions(NpgsqlConnection c,NpgsqlTransaction tx,Guid category,CancellationToken ct){
  var list=new List<HavenAttribute>();await using var q=new NpgsqlCommand("""
   WITH RECURSIVE cats AS (SELECT id,parent_id FROM ref.category WHERE id=@category AND is_active UNION SELECT p.id,p.parent_id FROM ref.category p JOIN cats c ON c.parent_id=p.id WHERE p.is_active)
   SELECT a.id,a.key,a.label,a.data_type,a.unit,a.allowed_values::text,a.validation::text FROM ref.category_attribute_definition a JOIN cats c ON c.id=a.category_id WHERE a.is_active
   UNION ALL SELECT a.id,a.key,a.label,a.data_type,a.unit,a.allowed_values::text,a.validation::text FROM app.seller_custom_attribute_definition a JOIN cats c ON c.id=a.category_id WHERE a.is_active
    AND (EXISTS(SELECT 1 FROM app.product_attribute_value v JOIN app.product_listing l ON l.id=v.listing_id JOIN app.seller_profile seller ON seller.id=l.seller_profile_id JOIN app.app_user u ON u.id=seller.user_id AND u.status='active' JOIN app.store s ON s.id=l.store_id AND s.status='active' JOIN app.seller_participation p ON p.seller_profile_id=seller.id AND p.mode='trove' AND p.status='active' WHERE v.custom_attribute_id=a.id AND l.status='published' AND l.published_at IS NOT NULL)
      OR EXISTS(SELECT 1 FROM app.reuse_listing l LEFT JOIN app.seller_profile seller ON seller.id=l.seller_profile_id JOIN app.app_user u ON u.id=coalesce(l.owner_user_id,seller.user_id) AND u.status='active' WHERE l.status='active' AND l.published_at IS NOT NULL AND l.availability='available' AND l.attributes ? a.id::text AND (l.owner_user_id IS NOT NULL OR EXISTS(SELECT 1 FROM app.seller_participation p JOIN app.store s ON s.seller_profile_id=p.seller_profile_id AND s.mode='reuse' AND s.status='active' WHERE p.seller_profile_id=seller.id AND p.mode='reuse' AND p.status='active'))))
   """,c,tx);q.Parameters.AddWithValue("category",category);await using var r=await q.ExecuteReaderAsync(ct);while(await r.ReadAsync(ct))list.Add(new(r.GetGuid(0),r.GetString(1),r.GetString(2),r.GetString(3),r.IsDBNull(4)?null:r.GetString(4),r.IsDBNull(5)?null:JsonSerializer.Deserialize<string[]>(r.GetString(5)),r.IsDBNull(6)?null:r.GetString(6)));return list.ToArray();
 }
}
