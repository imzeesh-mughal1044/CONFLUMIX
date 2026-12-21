using System.Text.Json;
namespace Conflumix.Api;

public static class JsonAttributeValues
{
    // HTTP precision strings can stand for a saved JSON number, but never for
    // different text, additional keys, or a record supplied by another actor.
    public static bool Equivalent(JsonElement saved,JsonElement incoming)
    {
        if(saved.ValueKind==JsonValueKind.Number&&incoming.ValueKind==JsonValueKind.String)
            return saved.TryGetDecimal(out var a)&&decimal.TryParse(incoming.GetString(),System.Globalization.NumberStyles.AllowLeadingSign|System.Globalization.NumberStyles.AllowDecimalPoint,System.Globalization.CultureInfo.InvariantCulture,out var b)&&a==b;
        if(saved.ValueKind==JsonValueKind.Object&&incoming.ValueKind==JsonValueKind.Object)
            return saved.EnumerateObject().Count()==incoming.EnumerateObject().Count()&&saved.EnumerateObject().All(p=>incoming.TryGetProperty(p.Name,out var other)&&Equivalent(p.Value,other));
        if(saved.ValueKind==JsonValueKind.Array&&incoming.ValueKind==JsonValueKind.Array)
            return saved.GetArrayLength()==incoming.GetArrayLength()&&saved.EnumerateArray().Zip(incoming.EnumerateArray()).All(p=>Equivalent(p.First,p.Second));
        return JsonElement.DeepEquals(saved,incoming);
    }
    public static string Text(JsonElement value)=>value.ValueKind switch{JsonValueKind.String=>value.GetString()??"",JsonValueKind.Null or JsonValueKind.Undefined=>"",_=>value.GetRawText()};
    public static string Caption(JsonElement value)
    {
        if(value.ValueKind==JsonValueKind.Array)return string.Join(", ",value.EnumerateArray().Select(Caption));
        if(value.ValueKind is JsonValueKind.True or JsonValueKind.False)return value.GetBoolean()?"Yes":"No";
        if(value.ValueKind==JsonValueKind.Object&&value.TryGetProperty("unit",out var unit)){
            var parts=value.TryGetProperty("value",out var scalar)?Text(scalar):
                value.TryGetProperty("min",out var min)&&value.TryGetProperty("max",out var max)?$"{Text(min)}–{Text(max)}":
                string.Join(" × ",new[]{"length","width","height"}.Where(key=>value.TryGetProperty(key,out _)).Select(key=>Text(value.GetProperty(key))));
            return $"{parts} {Text(unit)}".Trim();
        }
        return Text(value);
    }
    public static bool Missing(JsonElement value)=>value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined||value.ValueKind==JsonValueKind.String&&string.IsNullOrWhiteSpace(value.GetString())||value.ValueKind==JsonValueKind.Array&&value.GetArrayLength()==0;
    public static Dictionary<string,JsonElement> Clean(Dictionary<string,JsonElement>? values)=>
        (values??[]).ToDictionary(x=>x.Key,x=>x.Value.ValueKind==JsonValueKind.String?JsonSerializer.SerializeToElement(x.Value.GetString()?.Trim()??""):x.Value.Clone());
    public static Dictionary<string,JsonElement> Read(JsonElement value)=>value.ValueKind==JsonValueKind.Object?value.EnumerateObject().ToDictionary(x=>x.Name,x=>x.Value.Clone()):[];
    // Only attribute payloads use this wire representation. Financial/domain columns are untouched.
    public static JsonElement Wire(JsonElement value)=>value.ValueKind switch{
        JsonValueKind.Number=>JsonSerializer.SerializeToElement(value.GetRawText()),
        JsonValueKind.Object=>JsonSerializer.SerializeToElement(value.EnumerateObject().ToDictionary(x=>x.Name,x=>Wire(x.Value))),
        JsonValueKind.Array=>JsonSerializer.SerializeToElement(value.EnumerateArray().Select(Wire).ToArray()),
        _=>value.Clone()
    };
    public static Dictionary<string,JsonElement> WireMap(Dictionary<string,JsonElement> values)=>values.ToDictionary(x=>x.Key,x=>Wire(x.Value));
    public static JsonElement WireRecord(JsonElement row,string field="attributes")=>JsonSerializer.SerializeToElement(row.EnumerateObject().ToDictionary(x=>x.Name,x=>x.Name==field?Wire(x.Value):x.Value.Clone()));
}
