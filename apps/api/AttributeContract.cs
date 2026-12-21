using System.Text.Json;

namespace Conflumix.Api;

/// <summary>Reads versioned typed rules from the existing definition validation JSON.</summary>
public static class AttributeContract
{
    public static string? ValidateDefinition(string? metadata)
    {
        try{
            if(!TryRead("custom",metadata,out var d))return null;
            if(d!.Protected)return "Custom fields cannot become system-controlled fields.";
            if(d.Minimum>d.Maximum)return "Minimum cannot exceed maximum.";
            if(d.Options is {} options&&(options.Length>100||options.Any(v=>string.IsNullOrWhiteSpace(v)||v.Length>1000)||options.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=options.Length))return "Use distinct bounded attribute options.";
            if(d.AllowedUnits is {} units&&(units.Any(u=>!TypedAttributes.Units.ContainsKey(u))||units.Distinct().Count()!=units.Length))return "Choose supported measurement units.";
            if(d.DataType is "measurement" or "dimensions" or "range"&&!(d.AllowedUnits?.Length>0))return "Measurements require a supported unit.";
            if(d.Components is {} components&&(d.DataType!="dimensions"||components.Length is <2 or >3||components.Distinct().Count()!=components.Length||components.Any(c=>c is not("length" or "width" or "height"))))return "Choose valid dimension components.";
            if(d.DataType is "single_choice" or "multi_choice"&&!d.AllowCustom&&!(d.Options?.Length>0))return "Closed choice fields require configured options.";
            return null;
        }catch(Exception error)when(error is JsonException or InvalidOperationException){return "Use supported versioned attribute metadata.";}
    }
    private static readonly HashSet<string> Supported=["text","integer","decimal","number","boolean","date","datetime","url","single_choice","multi_choice","string[]","measurement","dimensions","range"];
    public static bool TryRead(string key,string? validation,out TypedAttributes.Definition? definition)
    {
        definition=null;if(string.IsNullOrWhiteSpace(validation))return false;
        using var doc=JsonDocument.Parse(validation);
        if(doc.RootElement.ValueKind!=JsonValueKind.Object||!doc.RootElement.TryGetProperty("typed",out var rules))return false;
        if(rules.ValueKind!=JsonValueKind.Object||!rules.TryGetProperty("version",out var version)||!version.TryGetInt32(out var v)||v!=1||!rules.TryGetProperty("type",out var type)||type.ValueKind!=JsonValueKind.String||!Supported.Contains(type.GetString()!))
            throw new InvalidOperationException("Unsupported typed attribute metadata; refuse to weaken validation.");
        string[]? Strings(string name){
            if(!rules.TryGetProperty(name,out var values))return null;
            if(values.ValueKind!=JsonValueKind.Array||values.GetArrayLength()>500||values.EnumerateArray().Any(x=>x.ValueKind!=JsonValueKind.String))throw new InvalidOperationException("Invalid typed attribute options.");
            return values.EnumerateArray().Select(x=>x.GetString()!).ToArray();
        }
        decimal? Number(string name){if(!rules.TryGetProperty(name,out var value))return null;if(!value.TryGetDecimal(out var n))throw new InvalidOperationException("Invalid typed numeric bounds.");return n;}
        bool Boolean(string name){if(!rules.TryGetProperty(name,out var value))return false;if(value.ValueKind is not(JsonValueKind.True or JsonValueKind.False))throw new InvalidOperationException("Invalid typed boolean metadata.");return value.GetBoolean();}
        int? precision=null;if(rules.TryGetProperty("precision",out var precisionValue)){if(!precisionValue.TryGetInt32(out var p)||p is <0 or >28)throw new InvalidOperationException("Invalid typed precision.");precision=p;}
        definition=new(key,type.GetString()!,Options:Strings("options"),AllowedUnits:Strings("units"),Minimum:Number("minimum"),Maximum:Number("maximum"),Protected:Boolean("protected"),Precision:precision,AllowCustom:Boolean("allowCustom"),Components:Strings("components"));
        return true;
    }
}
