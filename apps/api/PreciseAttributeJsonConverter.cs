using System.Text.Json;
using System.Text.Json.Serialization;
namespace Conflumix.Api;

public sealed class PreciseAttributeJsonConverter:JsonConverter<JsonElement>
{
    public override JsonElement Read(ref Utf8JsonReader reader,Type type,JsonSerializerOptions options)
    {using var document=JsonDocument.ParseValue(ref reader);return document.RootElement.Clone();}
    public override void Write(Utf8JsonWriter writer,JsonElement value,JsonSerializerOptions options)=>JsonAttributeValues.Wire(value).WriteTo(writer);
}
