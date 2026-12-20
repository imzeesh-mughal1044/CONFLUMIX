using System.Text.Json;
using Npgsql;
namespace Conflumix.Api;

public sealed record AttributeMapDefinition(Guid Id,string Key,string Label,string DataType,string? Unit,bool Required,string[]? Options,string? Validation);
public static class AttributeMapValidation
{
    public static async Task<AttributeMapDefinition[]> Definitions(NpgsqlConnection c,NpgsqlTransaction? tx,Guid category,CancellationToken ct)
    {
        var result=new List<AttributeMapDefinition>();
        await using var q=new NpgsqlCommand("""
            WITH RECURSIVE categories AS(SELECT id,parent_id FROM ref.category WHERE id=@category AND is_active
              UNION SELECT p.id,p.parent_id FROM ref.category p JOIN categories c ON c.parent_id=p.id WHERE p.is_active)
            SELECT a.id,a.key,a.label,a.data_type,a.unit,a.is_required,a.allowed_values::text,a.validation::text
            FROM ref.category_attribute_definition a JOIN categories c ON c.id=a.category_id WHERE a.is_active ORDER BY a.sort_order,a.id
            """,c,tx);q.Parameters.AddWithValue("category",category);
        await using var r=await q.ExecuteReaderAsync(ct);while(await r.ReadAsync(ct))result.Add(new(r.GetGuid(0),r.GetString(1),r.GetString(2),r.GetString(3),r.IsDBNull(4)?null:r.GetString(4),r.GetBoolean(5),r.IsDBNull(6)?null:JsonSerializer.Deserialize<string[]>(r.GetString(6)),r.IsDBNull(7)?null:r.GetString(7)));
        return result.ToArray();
    }
    private static string[] Keys(AttributeMapDefinition d)
    {
        var result=new List<string>{d.Id.ToString(),d.Key};
        if(!string.IsNullOrWhiteSpace(d.Validation)){
            using var json=JsonDocument.Parse(d.Validation);
            if(json.RootElement.TryGetProperty("typed",out var typed)&&typed.TryGetProperty("legacyKeys",out var keys)&&keys.ValueKind==JsonValueKind.Array)
                result.AddRange(keys.EnumerateArray().Where(x=>x.ValueKind==JsonValueKind.String).Select(x=>x.GetString()!));
        }
        return result.Distinct(StringComparer.Ordinal).ToArray();
    }
    public static Dictionary<string,string[]> Validate(Dictionary<string,JsonElement> values,AttributeMapDefinition[] definitions,bool publish,string prefix,Dictionary<string,JsonElement>? previous=null,bool allowKeys=false)
    {
        var errors=new Dictionary<string,string[]>();var lookup=new Dictionary<string,AttributeMapDefinition>(StringComparer.Ordinal);var present=new HashSet<Guid>();
        foreach(var definition in definitions){foreach(var key in allowKeys?Keys(definition):[definition.Id.ToString()])if(!lookup.TryAdd(key,definition)&&lookup[key].Id!=definition.Id)throw new InvalidOperationException("Ambiguous category attribute key.");}
        foreach(var(key,value)in values.ToArray()){
            if(!lookup.TryGetValue(key,out var definition)){
                if(previous?.TryGetValue(key,out var prior)==true&&JsonAttributeValues.Equivalent(prior,value))continue;
                errors[prefix+"."+key]=["Choose a specification from this category or its parents."];continue;
            }
            if(!present.Add(definition.Id)){errors[prefix+"."+key]=["Provide each specification once."];continue;}
            if(publish&&definition.Required&&JsonAttributeValues.Missing(value)){errors[prefix+"."+key]=["Complete "+definition.Label+"."];continue;}
            // Only the actual authorized saved snapshot grants compatibility, never a request ID.
            if(previous?.TryGetValue(key,out var unchanged)==true&&JsonAttributeValues.Equivalent(unchanged,value)){values[key]=unchanged.Clone();continue;};
            try{
                if(AttributeContract.TryRead(definition.Key,definition.Validation,out var typed)){
                    var error=TypedAttributes.Validate(typed!,value);if(error is not null)errors[prefix+"."+key]=[error];
                    else values[key]=TypedAttributes.CanonicalValue(typed!,value);
                }else{
                    var type=definition.DataType=="dimension"?"text":definition.DataType;
                    var legacy=new TypedAttributes.Definition(definition.Key,type,Options:definition.Options);
                    // Old string-valued APIs are retained until an explicit typed contract is present.
                    var input=type=="boolean"&&JsonAttributeValues.Text(value) is "true" or "false"?JsonSerializer.SerializeToElement(JsonAttributeValues.Text(value)=="true"):value;
                    var error=TypedAttributes.Validate(legacy,input);if(error is not null)errors[prefix+"."+key]=[error];
                }
            }catch(Exception error)when(error is JsonException or InvalidOperationException){errors[prefix+"."+key]=["This specification has unavailable metadata. Retry after its configuration is corrected."];}
        }
        if(publish)foreach(var definition in definitions.Where(x=>x.Required))if(!Keys(definition).Any(key=>values.TryGetValue(key,out var value)&&!JsonAttributeValues.Missing(value)))errors[prefix+"."+definition.Id]=["Complete "+definition.Label+"."];
        return errors;
    }
}
