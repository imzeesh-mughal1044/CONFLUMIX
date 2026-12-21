using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace Conflumix.Api;

public sealed record HavenSpecification(Guid AttributeId,string Operator="any",string[]? Values=null,bool Mandatory=true);
public sealed record HavenMarketplaceRequirement(Guid? ParentCategoryId=null,Guid? CategoryId=null,decimal? EstimatedUnitPrice=null,decimal? MaximumUnitPrice=null,string[]? Conditions=null,HavenSpecification[]? Specifications=null);
public sealed record HavenAttribute(Guid Id,string Key,string Label,string DataType,string? Unit,string[]? Options=null,string? Validation=null);
public sealed record HavenEvidence(HavenAttribute Definition,string Value);
public sealed record HavenMatchCandidate(Guid Id,Guid? ItemId,string Mode,Guid Owner,string Title,string Description,Guid CategoryId,Guid? LocalityId,decimal Quantity,decimal Price,string Condition,HavenEvidence[] Attributes,decimal FullText=0,bool VariantAmbiguity=false,string? LocalityName=null,string? Disclosure=null,Guid? LocationId=null,decimal? GeographicCompatibility=null);
public sealed record HavenSpecificationResult(Guid AttributeId,string Label,string State,string Evidence,string Rule,bool Mandatory);
public sealed record HavenMatchResult(string Eligibility,decimal Score,decimal? AttributeScore,decimal TitleScore,decimal DescriptionScore,decimal QuantityScore,decimal? LocationScore,HavenSpecificationResult[] Specifications,string[] Reasons);

// Pure, deterministic business rules. No stock/claim/payment mutation occurs here.
public static class HavenMatchingRules {
 static string ChoiceKey(string value)=>Regex.Replace(value.Normalize(System.Text.NormalizationForm.FormKC).Trim(),@"\s+"," ").ToUpperInvariant();
 static readonly HashSet<string> Stop=new("a an and are as at be by for from in is it of on or our please required need needs needed the these this to with we organization donate donation school students community classroom help support centre center families children resources resource".Split(' '));
 static readonly Dictionary<string,string> Synonyms=new(){["notebook"]="laptop",["notebooks"]="laptop",["laptops"]="laptop",["desks"]="desk",["benches"]="bench",["books"]="book",["chairs"]="chair",["tables"]="table",["smartphones"]="smartphone",["tablets"]="tablet",["printers"]="printer",["phones"]="phone",["refrigerators"]="refrigerator",["fridge"]="refrigerator",["memory"]="ram"};
 public static string Normalize(string text)=>Regex.Replace(text.ToLowerInvariant(),@"[^\p{L}\p{N}.]+"," ").Trim();
 public static HashSet<string> Tokens(string text)=>Normalize(text).Split(' ',StringSplitOptions.RemoveEmptyEntries).Where(x=>x.Length>1&&!Stop.Contains(x)&&!decimal.TryParse(x,out _)).Select(x=>Synonyms.GetValueOrDefault(x,x)).ToHashSet();
 public static decimal Relevance(string query,string evidence){var q=Tokens(query);if(q.Count==0)return 0;var e=Tokens(evidence);return (decimal)q.Count(e.Contains)/q.Count;}
 // Known dimensions only; no implicit conversion of unlike or absent units.
 static readonly Dictionary<string,(string Dimension,decimal Factor)> Units=new(StringComparer.OrdinalIgnoreCase){["b"]=("bytes",1),["kb"]=("bytes",1024),["mb"]=("bytes",1048576),["gb"]=("bytes",1073741824),["tb"]=("bytes",1099511627776),["g"]=("mass",1),["kg"]=("mass",1000),["ml"]=("volume",1),["l"]=("volume",1000),["litre"]=("volume",1000),["litres"]=("volume",1000),["liter"]=("volume",1000),["liters"]=("volume",1000),["hz"]=("frequency",1),["khz"]=("frequency",1000),["mhz"]=("frequency",1000000),["ghz"]=("frequency",1000000000),["mah"]=("charge",1),["ah"]=("charge",1000),["w"]=("power",1),["kw"]=("power",1000),["mm"]=("length",1),["cm"]=("length",10),["m"]=("length",1000),["inch"]=("length",25.4m),["inches"]=("length",25.4m)};
 public static (decimal Value,string Dimension)? Number(string value,string? unit=null){
  if(value.TrimStart().StartsWith('{')){
   try{using var json=JsonDocument.Parse(value);var measured=TypedAttributes.ReadMeasurement(json.RootElement);
    // Explicit structured units use the new convention. Untagged historical GB/TB
    // cannot be silently reinterpreted as SI or compared to it as confirmed evidence.
    return measured is null?null:(measured.Normalized,"typed:"+measured.Dimension);
   }catch(JsonException){return null;}
  }
  var m=Regex.Match(value.Trim(),@"^(\d+(?:\.\d+)?)\s*([a-zA-Z]*)$");if(!m.Success||!decimal.TryParse(m.Groups[1].Value,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var v))return null;var u=m.Groups[2].Value;if(u=="")u=unit??"";if(u=="")return(v,"scalar");return Units.TryGetValue(u,out var f)?(v*f.Factor,f.Dimension):null;}
 public static string Compare(string actual,HavenSpecification rule,HavenAttribute d){
  var values=rule.Values??[];if(rule.Operator=="any")return "not_restricted";if(values.Length==0)return "unconfirmed";
  // Structured dimensions/ranges are compared component by component using explicit units.
  // A length cannot stand in for an area, nor can missing depth be invented.
  if(actual.TrimStart().StartsWith('{')){
   try{using var parsed=JsonDocument.Parse(actual);var a=parsed.RootElement;
    if(a.ValueKind==JsonValueKind.Object&&!a.TryGetProperty("value",out _)&&a.TryGetProperty("unit",out var au)){
     if(rule.Operator is not("exact" or "accepted"))return "unconfirmed";
     var fields=a.EnumerateObject().Where(p=>p.Name!="unit").Select(p=>p.Name).Order().ToArray();
     if(!fields.SequenceEqual(new[]{"height","width"})&&!fields.SequenceEqual(new[]{"height","length","width"})&&!fields.SequenceEqual(new[]{"max","min"}))return "unconfirmed";
     var states=values.Select(raw=>{
      try{using var desired=JsonDocument.Parse(raw);var b=desired.RootElement;
       if(b.ValueKind!=JsonValueKind.Object||!b.TryGetProperty("unit",out var bu)||!b.EnumerateObject().Where(p=>p.Name!="unit").Select(p=>p.Name).Order().SequenceEqual(fields))return "unconfirmed";
       foreach(var field in fields){
        if(!decimal.TryParse(a.GetProperty(field).ToString(),NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var x)||!decimal.TryParse(b.GetProperty(field).ToString(),NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var y)||!TypedAttributes.TryConvert(x,au.GetString()!,bu.GetString()!,out var converted))return "unconfirmed";
        if(converted!=y)return "fail";
       }return "pass";
      }catch(Exception error)when(error is JsonException or InvalidOperationException){return "unconfirmed";}
     }).ToArray();return states.Contains("pass")?"pass":states.Contains("unconfirmed")?"unconfirmed":"fail";
    }
   }catch(JsonException){return "unconfirmed";}
  }
  if(actual.TrimStart().StartsWith('[')&&values.Any(v=>v.TrimStart().StartsWith('['))){
   try{using var source=JsonDocument.Parse(actual);if(source.RootElement.EnumerateArray().Any(v=>v.ValueKind!=JsonValueKind.String))return "unconfirmed";
    var actualSet=source.RootElement.EnumerateArray().Select(v=>ChoiceKey(v.GetString()!)).ToHashSet();if(actualSet.Count==0)return "unconfirmed";
    var states=values.Select(raw=>{using var expected=JsonDocument.Parse(raw);if(expected.RootElement.ValueKind!=JsonValueKind.Array||expected.RootElement.EnumerateArray().Any(v=>v.ValueKind!=JsonValueKind.String))return "unconfirmed";
     var desired=expected.RootElement.EnumerateArray().Select(v=>ChoiceKey(v.GetString()!)).ToHashSet();
     return (rule.Operator=="exact"?actualSet.SetEquals(desired):rule.Operator=="accepted"&&actualSet.IsSubsetOf(desired))?"pass":"fail";
    }).ToArray();return states.Contains("pass")?"pass":states.Contains("unconfirmed")?"unconfirmed":"fail";
   }catch(Exception error)when(error is JsonException or InvalidOperationException){return "unconfirmed";}
  }
  if(actual.TrimStart().StartsWith('[')){try{using var doc=JsonDocument.Parse(actual);if(doc.RootElement.ValueKind!=JsonValueKind.Array||doc.RootElement.EnumerateArray().Any(x=>x.ValueKind is JsonValueKind.Object or JsonValueKind.Array or JsonValueKind.Null))return "unconfirmed";var entries=doc.RootElement.EnumerateArray().Select(x=>x.ToString()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();if(entries.Length==1)return Compare(entries[0],rule,d);if(entries.Length==0||rule.Operator!="accepted")return "unconfirmed";var states=entries.Select(x=>Compare(x,rule,d)).ToArray();return states.All(x=>x=="pass")?"pass":states.All(x=>x=="fail")?"fail":"unconfirmed";}catch(JsonException){return "unconfirmed";}}

  if(actual.TrimStart().StartsWith('{')||values.Any(v=>v.TrimStart().StartsWith('{'))){
   var a=Number(actual,d.Unit);if(a is null)return "unconfirmed";
   var states=values.Select(v=>{var b=Number(v,d.Unit);if(b is null||a.Value.Dimension!=b.Value.Dimension)return "unconfirmed";
    return (rule.Operator=="min"?a.Value.Value>=b.Value.Value:rule.Operator=="max"?a.Value.Value<=b.Value.Value:a.Value.Value==b.Value.Value)?"pass":"fail";}).ToArray();
   return states.Contains("pass")?"pass":states.Contains("unconfirmed")?"unconfirmed":"fail";
  }
  try{if(AttributeContract.TryRead(d.Key,d.Validation,out var typed)&&typed!.DataType is "text" or "single_choice" or "url" or "boolean" or "date" or "datetime"){
   if(rule.Operator is not("exact" or "accepted"))return "unconfirmed";
   return values.Any(value=>typed.DataType=="url"?actual.Trim()==value.Trim():ChoiceKey(actual)==ChoiceKey(value))?"pass":"fail";
  }}catch(Exception error)when(error is JsonException or InvalidOperationException){return "unconfirmed";}
  if(rule.Operator is "min" or "max"){var a=Number(actual,d.Unit);var b=Number(values[0],d.Unit);if(a is null||b is null||a.Value.Dimension!=b.Value.Dimension)return "unconfirmed";return (rule.Operator=="min"?a.Value.Value>=b.Value.Value:a.Value.Value<=b.Value.Value)?"pass":"fail";}
  return values.Any(v=>{var a=Number(actual,d.Unit);var b=Number(v,d.Unit);return a.HasValue&&b.HasValue&&a.Value.Dimension==b.Value.Dimension?a.Value.Value==b.Value.Value:Normalize(actual)==Normalize(v);})?"pass":"fail";
 }
 static string? Extract(HavenAttribute d,string text){
  // Only explicitly labelled quantities. Never interpret a model number, price or disk size as RAM.
  string? label=d.Key switch{"ram" or "memory"=>@"(?:ram|memory)","storage-capacity"=>@"(?:storage|ssd|hdd)",_=>null};
  if(label is null)return null;
  var matches=Regex.Matches(text.ToLowerInvariant(),$@"(?:{label}\s*[:=-]?\s*(\d+(?:\.\d+)?\s*(?:tb|gb|mb))|(\d+(?:\.\d+)?\s*(?:tb|gb|mb))\s*{label})").Select(m=>m.Groups[1].Success?m.Groups[1].Value:m.Groups[2].Value).ToArray();
  var numbers=matches.Select(x=>Number(x)).Where(x=>x.HasValue).Distinct().ToArray();return numbers.Length==1?matches[0]:numbers.Length>1?"Ambiguous conflicting labelled values":null;
 }
 public static HavenMatchResult Evaluate(string title,string description,decimal remaining,Guid? locality,HavenMarketplaceRequirement requirement,HavenAttribute[] definitions,HavenMatchCandidate c,bool useGeography=false){
  var results=new List<HavenSpecificationResult>();
  foreach(var rule in requirement.Specifications??[]){if(rule.Operator=="any")continue;var d=definitions.FirstOrDefault(a=>a.Id==rule.AttributeId);if(d is null){results.Add(new(rule.AttributeId,"Unavailable definition","unconfirmed","","",rule.Mandatory));continue;}
   var entries=c.Attributes.Where(a=>a.Definition.Id==d.Id).ToArray();var text=c.Title+" "+c.Description;var extracted=Extract(d,text);var values=entries.Select(a=>a.Value).Distinct().ToArray();
   var state=values.Length==1?Compare(values[0],rule,d):values.Length>1?"unconfirmed":extracted is null?"unconfirmed":Compare(extracted,rule,d);
   if(values.Length==1&&extracted is not null&&Compare(extracted,new(d.Id,"exact",[values[0]]),d)!="pass")state="unconfirmed";
   if(c.VariantAmbiguity&&rule.Mandatory)state="unconfirmed";
   results.Add(new(d.Id,d.Label,state,values.Length==1?values[0]:extracted??"Missing or ambiguous",rule.Operator+" "+string.Join(", ",rule.Values??[]),rule.Mandatory));
  }
  var t=Relevance(title,c.Title);var desc=.8m*Relevance(title+" "+description,c.Description+" "+string.Join(' ',c.Attributes.Select(x=>x.Value)))+.2m*(c.FullText/(.1m+c.FullText));
  // Broad category membership alone is insufficient: require an actual product term from the need title.
  var identity=Tokens(title);var listingTokens=Tokens(c.Title);var descriptionTokens=Tokens(c.Description);var common=identity.Intersect(listingTokens).Any()||identity.Intersect(descriptionTokens).Any();
  var productTerms=new HashSet<string>("laptop desk bench refrigerator book clothing chair table smartphone tablet printer scanner projector washing machine bed wardrobe sofa television".Split(' '));var named=identity.Intersect(productTerms).ToArray();var titledProducts=listingTokens.Intersect(productTerms).ToArray();if(named.Length>0){if(titledProducts.Length>0&&!named.Any(listingTokens.Contains))common=false;else if(!named.Any(x=>listingTokens.Contains(x)||descriptionTokens.Contains(x)))common=false;}
  var accessories=new HashSet<string>("bag case charger cover cable battery adapter sleeve module keyboard motherboard stand mount cooler".Split(' '));if(identity.Overlaps(new[]{"laptop","smartphone","tablet"})&&listingTokens.Overlaps(accessories)&&!identity.Overlaps(accessories))common=false;
  var eligibility=!common||requirement.MaximumUnitPrice.HasValue&&c.Price>requirement.MaximumUnitPrice||results.Any(x=>x.Mandatory&&x.State=="fail")?"ineligible":results.Any(x=>x.Mandatory&&x.State=="unconfirmed")?"unconfirmed":"eligible";
  decimal? a=results.Count==0?null:(decimal)results.Count(x=>x.State=="pass")/results.Count;decimal q=remaining>0?Math.Min(1,c.Quantity/remaining):0;decimal? l=useGeography?c.GeographicCompatibility:locality.HasValue&&c.LocalityId.HasValue?(locality==c.LocalityId?1:0):null;
  var denominator=.25m+.15m+.10m+(a.HasValue?.40m:0)+(l.HasValue?.10m:0);var score=(.40m*(a??0)+.25m*t+.15m*desc+.10m*q+.10m*(l??0))/denominator;
  return new(eligibility,decimal.Round(score,6),a,t,desc,q,l,results.ToArray(),[common?"Product terms overlap":"No shared product term",$"Partial stock: {c.Quantity.ToString(CultureInfo.InvariantCulture)}", "Potential opportunity only; no donation or reservation",requirement.EstimatedUnitPrice.HasValue?"Estimate is not a price cap":"No price estimate used"]);
 }
}
