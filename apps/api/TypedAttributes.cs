using System.Globalization;
using System.Text.Json;

namespace Conflumix.Api;

public static class TypedAttributes
{
    public sealed record Unit(string Dimension,decimal Factor,string Canonical);
    // SI decimal storage capacities: GB=10^9 bytes, TB=10^12. Binary units are explicit.
    public static readonly IReadOnlyDictionary<string,Unit> Units=new Dictionary<string,Unit>(StringComparer.Ordinal){
        ["GB"]=new("storage",1000000000m,"byte"),["TB"]=new("storage",1000000000000m,"byte"),
        ["MB"]=new("storage",1000000m,"byte"),["GiB"]=new("storage",1073741824m,"byte"),["TiB"]=new("storage",1099511627776m,"byte"),
        ["mm"]=new("length",.001m,"m"),["cm"]=new("length",.01m,"m"),["m"]=new("length",1,"m"),["in"]=new("length",.0254m,"m"),["km"]=new("length",1000,"m"),
        ["ft"]=new("length",.3048m,"m"),["yd"]=new("length",.9144m,"m"),
        ["cm²"]=new("area",.0001m,"m²"),["m²"]=new("area",1,"m²"),["ft²"]=new("area",.09290304m,"m²"),
        ["g"]=new("mass",.001m,"kg"),["kg"]=new("mass",1,"kg"),["ml"]=new("volume",.001m,"L"),["L"]=new("volume",1,"L"),
        ["W"]=new("power",1,"W"),["kW"]=new("power",1000,"W"),["V"]=new("voltage",1,"V"),
        ["mAh"]=new("charge",1,"mAh"),["Wh"]=new("energy",1,"Wh"),["Hz"]=new("frequency",1,"Hz"),
        ["kHz"]=new("frequency",1000,"Hz"),["MHz"]=new("frequency",1000000,"Hz"),["GHz"]=new("frequency",1000000000,"Hz"),
        ["s"]=new("duration",1,"s"),["ms"]=new("duration",.001m,"s"),["min"]=new("duration",60,"s"),["h"]=new("duration",3600,"s"),["day"]=new("duration",86400,"s"),["week"]=new("duration",604800,"s"),
        ["month"]=new("calendar_month",1,"month"),["year"]=new("calendar_month",12,"month"),
        ["cc"]=new("volume",.001m,"L"),["FPS"]=new("frame_rate",1,"FPS"),["%"]=new("percentage",1,"%"),
        ["MP"]=new("pixel_count",1000000,"pixel"),["px"]=new("pixel_count",1,"pixel"),["item"]=new("count",1,"item"),
        ["ft³"]=new("volume",28.316846592m,"L"),["cup (250 ml)"]=new("volume",.25m,"L"),
        ["BTU/h"]=new("power",.293071070172222m,"W"),
        ["word"]=new("word_count",1,"word"),["page"]=new("page_count",1,"page"),
        ["row"]=new("row_count",1,"row"),["record"]=new("record_count",1,"record"),
        ["item/h"]=new("throughput",1,"item/h"),["h/day"]=new("daily_hours",1,"h/day"),["h/week"]=new("weekly_hours",1,"h/week")
    };
    public sealed record Definition(string Key,string DataType,bool Required=false,string[]? Options=null,
        string[]? AllowedUnits=null,decimal? Minimum=null,decimal? Maximum=null,bool Protected=false,int? Precision=null,bool AllowCustom=false,string[]? Components=null);
    public sealed record Measurement(decimal Value,string Unit,decimal Normalized,string CanonicalUnit,string Dimension);
    public static bool TryNormalize(decimal value,string unit,IReadOnlyCollection<string> allowed,out Measurement? result)
    {
        result=null;if(!allowed.Contains(unit)||!Units.TryGetValue(unit,out var metadata))return false;
        try{result=new(value,unit,checked(value*metadata.Factor),metadata.Canonical,metadata.Dimension);return true;}catch(OverflowException){return false;}
    }
    public static bool TryConvert(decimal value,string from,string to,out decimal converted)
    {
        converted=0;if(!Units.TryGetValue(from,out var a)||!Units.TryGetValue(to,out var b)||a.Dimension!=b.Dimension)return false;
        try{converted=checked(value*a.Factor)/b.Factor;return true;}catch(OverflowException){return false;}
    }
    private static bool Number(JsonElement value,out decimal number)=>decimal.TryParse(value.ToString(),NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out number);
    public static Measurement? ReadMeasurement(JsonElement value)
    {
        if(value.ValueKind!=JsonValueKind.Object||value.EnumerateObject().Count()!=2||!value.TryGetProperty("value",out var component)||!Number(component,out var number)||!value.TryGetProperty("unit",out var unit)||unit.ValueKind!=JsonValueKind.String)return null;
        return TryNormalize(number,unit.GetString()!,Units.Keys.ToArray(),out var normalized)?normalized:null;
    }
    /// <summary>Call only after Validate succeeds; decimal JSON values retain entered precision.</summary>
    public static JsonElement CanonicalValue(Definition d,JsonElement value)
    {
        if(value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined||value.ValueKind==JsonValueKind.String&&string.IsNullOrWhiteSpace(value.GetString()))return JsonSerializer.SerializeToElement<object?>(null);
        if(d.DataType is "integer" or "decimal" or "number" && Number(value,out var number))return JsonSerializer.SerializeToElement(number);
        if(d.DataType is "measurement" or "range" or "dimensions"){
            var components=new Dictionary<string,object>();
            foreach(var component in value.EnumerateObject()){
                if(component.Name=="unit")components[component.Name]=component.Value.GetString()!;
                else if(Number(component.Value,out var numeric))components[component.Name]=numeric;
                else throw new InvalidOperationException("Canonicalization requires a validated measurement.");
            }
            return JsonSerializer.SerializeToElement(components);
        }
        return value.Clone();
    }
    public static string? Validate(Definition d,JsonElement value)
    {
        if(d.Protected)return "This value is controlled by the system.";
        bool missing=value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined||value.ValueKind==JsonValueKind.String&&string.IsNullOrWhiteSpace(value.GetString());
        if(missing)return d.Required?"This attribute is required.":null;
        if(value.GetRawText().Length>20000)return "Attribute value is too long.";
        var options=d.Options??[];
        bool Listed(string s)=>d.AllowCustom||options.Length==0||options.Contains(s,StringComparer.Ordinal);
        switch(d.DataType){
            case "integer":case "number":case "decimal":
                if(!Number(value,out var number)||d.DataType=="integer"&&number!=decimal.Truncate(number))return "Use a valid numeric value.";
                return Bounds(d,number);
            case "boolean":return value.ValueKind is JsonValueKind.True or JsonValueKind.False?null:"Choose Yes or No.";
            case "date":return value.ValueKind==JsonValueKind.String&&DateOnly.TryParseExact(value.GetString(),"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out _)?null:"Use a valid calendar date.";
            case "datetime":return value.ValueKind==JsonValueKind.String&&System.Text.RegularExpressions.Regex.IsMatch(value.GetString()!,"(Z|[+-][0-9]{2}:[0-9]{2})$")&&DateTimeOffset.TryParseExact(value.GetString(),new[]{"yyyy-MM-dd'T'HH:mm:ssK","yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK"},CultureInfo.InvariantCulture,DateTimeStyles.None,out _)?null:"Use an ISO date/time with a time zone.";
            case "UUID":case "uuid":return value.ValueKind==JsonValueKind.String&&Guid.TryParse(value.GetString(),out _)?null:"Use a valid identifier.";
            case "url":return value.ValueKind==JsonValueKind.String&&Uri.TryCreate(value.GetString(),UriKind.Absolute,out var uri)&&uri.Scheme is "http" or "https"&&uri.UserInfo.Length==0?null:"Use an HTTP or HTTPS URL without credentials.";
            case "multi_choice":case "string[]":
                if(value.ValueKind!=JsonValueKind.Array||value.GetArrayLength()>100)return "Choose a bounded list of options.";
                if(d.DataType=="multi_choice"&&!d.AllowCustom&&options.Length==0&&value.GetArrayLength()>0)return "No options are configured for this attribute.";
                var selected=new HashSet<string>(StringComparer.Ordinal);
                foreach(var item in value.EnumerateArray())if(item.ValueKind!=JsonValueKind.String||string.IsNullOrWhiteSpace(item.GetString())||item.GetString()!.Length>4000||!Listed(item.GetString()!)||!selected.Add(item.GetString()!))return "Choose distinct configured values.";
                return d.Required&&selected.Count==0?"Choose at least one value.":null;
            case "measurement":case "range":case "dimensions":
                if(value.ValueKind!=JsonValueKind.Object||!value.TryGetProperty("unit",out var unit)||unit.ValueKind!=JsonValueKind.String)return "Select a measurement unit.";
                var fields=d.DataType=="range"?new[]{"min","max"}:d.DataType=="dimensions"?d.Components??new[]{"length","width","height"}:new[]{"value"};
                if(d.DataType=="dimensions"&&(fields.Length is <2 or >3||fields.Distinct().Count()!=fields.Length||fields.Any(f=>f is not("length" or "width" or "height"))))return "Invalid dimension configuration.";
                if(value.EnumerateObject().Any(x=>x.Name!="unit"&&!fields.Contains(x.Name)))return "Unexpected measurement field.";
                decimal? previous=null;
                foreach(var field in fields){
                    if(!value.TryGetProperty(field,out var component)||!Number(component,out var numberValue))return "Use separate numeric measurement components.";
                    if(!TryNormalize(numberValue,unit.GetString()!,d.AllowedUnits??[],out _))return "The selected unit is not allowed or the value exceeds supported precision.";
                    if(unit.GetString() is "item" or "word" or "row" or "record"&&numberValue!=decimal.Truncate(numberValue))return "Use a whole-number count for the selected unit.";
                    var error=Bounds(d,numberValue);if(error is not null)return error;
                    if(d.DataType=="range"&&previous>numberValue)return "Minimum must not exceed maximum.";
                    previous=numberValue;
                }
                return null;
            case "single_choice":case "select":
                if(options.Length==0&&!d.AllowCustom)return "No options are configured for this attribute.";
                return value.ValueKind==JsonValueKind.String&&value.GetString()!.Length<=4000&&Listed(value.GetString()!)?null:"Choose a configured option.";
            case "string":case "text":
                return value.ValueKind==JsonValueKind.String&&value.GetString()!.Length<=4000&&Listed(value.GetString()!)?null:"Use a configured text value.";
            default:return "This attribute type requires its existing authorized domain handler.";
        }
    }
    private static string? Bounds(Definition d,decimal number)
    {
        if(d.Minimum.HasValue&&number<d.Minimum||d.Maximum.HasValue&&number>d.Maximum)return "Value is outside the allowed range.";
        if(d.Precision is int precision&&(precision is <0 or >28||decimal.Round(number,precision)!=number))return "Use the configured decimal precision.";
        if(!d.AllowCustom&&d.Options is {Length:>0}&&!d.Options.Any(option=>decimal.TryParse(option,NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var choice)&&choice==number))return "Choose a configured numeric value.";
        return null;
    }
}
