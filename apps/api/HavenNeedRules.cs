using System.Text.Json;
namespace Conflumix.Api;
public sealed record HavenNeedInput(string? Title=null,Guid? CategoryId=null,Guid? LocalityId=null,decimal Quantity=1,string? Unit=null,string? Description=null,string? IntendedUse=null,string? Cause=null,string? ResourceName=null,string? Beneficiaries=null,string? DeliveryArea=null,string Urgency="standard",DateOnly? NeededBy=null,string? UrgencyContext=null,string? HandoverRequirement=null,string? HandlingConstraints=null,string[]? AcceptedModes=null,string[]? AcceptableConditions=null,Dictionary<string,JsonElement>? Attributes=null,Dictionary<string,HavenMarketplaceRequirement>? MarketplaceRequirements=null,Guid? LocationId=null,bool ClearLocation=false);
public sealed record HavenNeedWrite(HavenNeedInput? Need,int Version=0,bool Publish=false,Guid ClientRequestId=default);
public sealed record HavenNeedTransition(int Version);
public static class HavenNeedRules {
 public static string Text(string? value)=>value?.Trim()??"";
 public static HavenNeedInput Clean(HavenNeedInput p)=>p with {Title=Text(p.Title),Unit=Text(p.Unit).ToLowerInvariant(),Description=Text(p.Description),IntendedUse=Text(p.IntendedUse),Cause=Text(p.Cause),ResourceName=Text(p.ResourceName),Beneficiaries=Text(p.Beneficiaries),DeliveryArea=Text(p.DeliveryArea),UrgencyContext=Text(p.UrgencyContext),HandoverRequirement=Text(p.HandoverRequirement),HandlingConstraints=Text(p.HandlingConstraints),AcceptedModes=(p.AcceptedModes??["trove","reuse"]).Distinct().Order().ToArray(),AcceptableConditions=(p.AcceptableConditions??["brand_new_surplus","like_new","good_functional"]).Distinct().Order().ToArray(),Attributes=JsonAttributeValues.Clean(p.Attributes)};
 public static Dictionary<string,string[]> Validate(HavenNeedInput p,bool publish,DateOnly today){
 var e=new Dictionary<string,string[]>();void Error(string k,string m)=>e[k]=[m];
 foreach(var (key,value,max,min) in new[]{("title",p.Title,180,publish?5:2),("description",p.Description,6000,publish?20:0),("intendedUse",p.IntendedUse,3000,publish?15:0),("cause",p.Cause,500,publish?3:0),("resourceName",p.ResourceName,180,publish?2:0),("beneficiaries",p.Beneficiaries,1000,publish?3:0),("deliveryArea",p.DeliveryArea,500,0),("unit",p.Unit,40,1),("urgencyContext",p.UrgencyContext,2000,publish&&p.Urgency=="urgent"?15:0),("handoverRequirement",p.HandoverRequirement,1000,publish?3:0),("handlingConstraints",p.HandlingConstraints,1000,0)})if(Text(value).Length<min||Text(value).Length>max)Error(key,$"Use {min}–{max} characters.");
 if(p.CategoryId is null||p.CategoryId==Guid.Empty)Error("categoryId","Choose an existing resource category.");
 if(publish&&(p.LocalityId is null||p.LocalityId==Guid.Empty)&&p.LocationId is null)Error("localityId","Choose a locality.");
 if(p.Quantity<=0||p.Quantity>999999999.999m||decimal.Round(p.Quantity,3)!=p.Quantity)Error("quantity","Use a positive quantity below 1 billion with at most three decimal places.");
 if(p.Urgency is not ("standard" or "urgent"))Error("urgency","Choose standard or urgent.");
 if(p.NeededBy<today)Error("neededBy","Required-by date cannot be in the past.");
 if(p.AcceptedModes is null||p.AcceptedModes.Length is <1 or >2||p.AcceptedModes.Any(x=>x is not ("trove" or "reuse")))Error("acceptedModes","Accept TROVE, RELAY or both.");
 if(p.AcceptableConditions is null||p.AcceptableConditions.Length is <1 or >4||p.AcceptableConditions.Any(x=>x is not ("brand_new_surplus" or "like_new" or "good_functional" or "minor_repair_needed")))Error("acceptableConditions","Choose supported resource conditions.");
 if(p.AcceptedModes?.Contains("trove")==true&&p.AcceptableConditions?.Contains("brand_new_surplus")!=true)Error("acceptableConditions","TROVE supplies new products; allow Brand new / surplus or remove TROVE.");
 if((p.Attributes?.Count??0)>50||(p.Attributes??[]).Any(x=>!Guid.TryParse(x.Key,out _)||x.Value.ValueKind==JsonValueKind.Undefined||x.Value.GetRawText().Length>4000)||JsonSerializer.Serialize(p.Attributes).Length>15000)Error("attributes","Use up to 50 existing attributes with bounded values.");
 if(p.MarketplaceRequirements is not null&&(p.MarketplaceRequirements.Count>2||JsonSerializer.Serialize(p.MarketplaceRequirements).Length>30000))Error("marketplaceRequirements","Marketplace requirements exceed the supported size.");
 return e;
 }
 public static string? Next(string status,string operation)=>operation switch {"publish" when status is "draft" or "paused"=>"published","pause" when status is "published" or "approved" or "matched" or "allocated"=>"paused","close" when status is "published" or "approved" or "matched" or "allocated" or "paused"=>"closed","cancel" when status is "draft" or "published" or "approved" or "matched" or "allocated" or "paused"=>"cancelled",_=>null};
}
