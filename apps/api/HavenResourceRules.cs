using System.Text.Json;
using System.Globalization;
using Npgsql;
namespace Conflumix.Api;
public sealed record HavenResourceInput(string Title="",Guid? CategoryId=null,Guid? LocalityId=null,string Description="",string Condition="good_functional",decimal Quantity=1,string Unit="items",string Availability="available",string HandoverMethod="",string AvailabilityWindow="",string HandoverInstructions="",string HandlingConstraints="",Dictionary<string,string>? Attributes=null);
public sealed record HavenResourceWrite(HavenResourceInput? Resource,int Version=0,bool Publish=false,Guid ClientRequestId=default,Guid? TransitionId=null);
public sealed record HavenResourceBatchRow(Guid Id,int Version,HavenResourceInput Resource,bool Publish=false,bool Withdraw=false);
public sealed record HavenResourceBatch(HavenResourceBatchRow[] Rows,bool Confirm=false);
public sealed record HavenResourceImportRow(Guid ClientRequestId,HavenResourceInput Resource);
public sealed record HavenResourceImport(HavenResourceImportRow[] Rows,bool Confirm=false);
public static class HavenResourceRules {
 public static readonly string[] Units=["items","books","sets","pairs","boxes","packs","kg","g","litres","ml","metres"];
 public static readonly string[] Conditions=["brand_new_surplus","like_new","good_functional","minor_repair_needed"];
 public static HavenResourceInput Clean(HavenResourceInput p)=>p with{Title=p.Title?.Trim()??"",Description=p.Description?.Trim()??"",Unit=p.Unit?.Trim().ToLowerInvariant()??"",HandoverMethod=p.HandoverMethod?.Trim()??"",AvailabilityWindow=p.AvailabilityWindow?.Trim()??"",HandoverInstructions=p.HandoverInstructions?.Trim()??"",HandlingConstraints=p.HandlingConstraints?.Trim()??"",Attributes=(p.Attributes??[]).Where(x=>!string.IsNullOrWhiteSpace(x.Value)).ToDictionary(x=>x.Key,x=>x.Value?.Trim()??"")};
 public static Dictionary<string,string[]> Validate(HavenResourceInput p,bool publish){
  var e=new Dictionary<string,string[]>();
  foreach(var(k,v,min,max)in new[]{("title",p.Title,publish?5:2,180),("description",p.Description,publish?20:0,6000),("handoverMethod",p.HandoverMethod,publish?3:0,100),("availabilityWindow",p.AvailabilityWindow,0,500),("handoverInstructions",p.HandoverInstructions,0,1000),("handlingConstraints",p.HandlingConstraints,0,1000)})if(v.Length<min||v.Length>max)e[k]=[$"Use {min}–{max} characters."];
  if(p.CategoryId is null||p.CategoryId==Guid.Empty)e["categoryId"]=["Choose a category."];
  if(publish&&(p.LocalityId is null||p.LocalityId==Guid.Empty))e["localityId"]=["Choose a locality before publication."];
  if(p.Quantity<=0||p.Quantity>999999999.999m||decimal.Round(p.Quantity,3)!=p.Quantity)e["quantity"]=["Use a positive quantity below 1 billion with at most three decimal places."];
  if(!Units.Contains(p.Unit))e["unit"]=["Choose a supported measurement unit."];
  if(!Conditions.Contains(p.Condition))e["condition"]=["Choose a supported condition."];
  if(p.Availability is not("available" or "limited" or "unavailable"))e["availability"]=["Choose an availability state."];
  if(publish&&p.Availability=="unavailable")e["availability"]=["Published resources must have available supply. Withdraw to remove publication."];
  if(p.Attributes!.Count>50||p.Attributes.Any(x=>!Guid.TryParse(x.Key,out _)||x.Value.Length>1000)||JsonSerializer.Serialize(p.Attributes).Length>15000)e["attributes"]=["Use at most 50 bounded category attributes."];
  return e;
 }
 public static async Task<Dictionary<string,string[]>> References(NpgsqlConnection c,NpgsqlTransaction tx,HavenResourceInput p,CancellationToken ct,bool publish=false){
  var e=new Dictionary<string,string[]>();await using(var q=new NpgsqlCommand("SELECT EXISTS(SELECT 1 FROM ref.category WHERE id=@id AND is_active AND mode IN ('haven','trove','reuse'))",c,tx)){q.Parameters.AddWithValue("id",p.CategoryId!.Value);if(!(bool)(await q.ExecuteScalarAsync(ct))!)e["categoryId"]=["Choose an active physical resource category."];}
  if(p.LocalityId.HasValue){await using var q=new NpgsqlCommand("SELECT EXISTS(SELECT 1 FROM ref.locality WHERE id=@id AND is_active)",c,tx);q.Parameters.AddWithValue("id",p.LocalityId.Value);if(!(bool)(await q.ExecuteScalarAsync(ct))!)e["localityId"]=["Choose an active locality."];}
  var definitions=await HavenRequirementValidation.Definitions(c,tx,p.CategoryId.Value,ct);
  if(publish){await using var required=new NpgsqlCommand("WITH RECURSIVE cats AS(SELECT id,parent_id FROM ref.category WHERE id=@id UNION SELECT c.id,c.parent_id FROM ref.category c JOIN cats a ON a.parent_id=c.id) SELECT a.id,a.label FROM ref.category_attribute_definition a JOIN cats c ON c.id=a.category_id WHERE a.is_active AND a.is_required",c,tx);required.Parameters.AddWithValue("id",p.CategoryId.Value);await using var r=await required.ExecuteReaderAsync(ct);while(await r.ReadAsync(ct))if(!p.Attributes!.TryGetValue(r.GetGuid(0).ToString(),out var val)||string.IsNullOrWhiteSpace(val))e["attributes."+r.GetGuid(0)]=["Complete "+r.GetString(1)+" before publication."];}

  foreach(var (key,value) in p.Attributes!){var d=definitions.FirstOrDefault(x=>x.Id.ToString()==key);if(d is null){e["attributes"]=["Attributes must belong to the selected category or its ancestors."];continue;}
   if(d.DataType=="date"&&(!DateOnly.TryParseExact(value,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var date)||d.Key=="haven_expiry"&&publish&&date<DateOnly.FromDateTime(DateTime.UtcNow)))e["attributes"]=["Use a valid YYYY-MM-DD date; food must not be expired."];
   if(d.Options?.Length>0&&!d.Options.Contains(value)||d.DataType=="boolean"&&value is not("true" or "false")||d.DataType is "number" or "integer" or "decimal"&&(!decimal.TryParse(value,NumberStyles.Number,CultureInfo.InvariantCulture,out var number)||d.DataType=="integer"&&number!=decimal.Truncate(number)))e["attributes"]=["Use configured attribute options and types."];
  }return e;
 }
}
