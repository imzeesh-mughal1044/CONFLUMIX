using System.Text.Json;
using Npgsql;
using NpgsqlTypes;
namespace Conflumix.Api;

public sealed record ListingSpecification(Guid Id,string Label,string DataType,JsonElement Value,string? Unit=null,string[]? Options=null);
/// <summary>Optional listing-only fields, never reusable category definitions or workflow inputs.</summary>
public static class ListingSpecifications
{
    private static readonly HashSet<string> Types=["text","integer","decimal","boolean","date","datetime","url","measurement","range","dimensions","single_choice","multi_choice"];
    private static readonly HashSet<string> Reserved=["id","userid","owneruserid","paymentstate","verificationstatus","workflowstatus","stockquantity","quantity","price","currency"];
    private static string Key(string label)=>new(label.Normalize(System.Text.NormalizationForm.FormKC).Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    private static TypedAttributes.Definition Definition(ListingSpecification value)=>new(value.Label,value.DataType,Options:value.Options,AllowedUnits:value.Unit is {} unit?[unit]:null,Minimum:value.DataType is "measurement" or "range" or "dimensions"?0:null);
    public static string? Validate(ListingSpecification[]? values)
    {
        if(values is null)return null;
        if(values.Length>20||values.Any(v=>v is null||v.Id==Guid.Empty||string.IsNullOrWhiteSpace(v.Label)||v.Label.Length>80||!Types.Contains(v.DataType)||Reserved.Contains(Key(v.Label))))return "Use up to twenty named listing-only specifications; system fields cannot be overridden.";
        if(values.Select(v=>v.Id).Distinct().Count()!=values.Length||values.Select(v=>Key(v.Label)).Distinct().Count()!=values.Length)return "Listing-only specifications must have distinct names and identifiers.";
        foreach(var value in values){
            if(value.Value.ValueKind==JsonValueKind.Undefined)return "Provide a valid specification value or leave it unspecified.";
            if(value.Options is {} options&&(options.Length>100||options.Any(option=>string.IsNullOrWhiteSpace(option)||option.Length>1000)||options.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=options.Length))return "Use distinct bounded specification options.";
            if(value.DataType is "single_choice" or "multi_choice"&&!(value.Options?.Length>0))return "Configure choices for selection specifications.";
            if(value.DataType is "measurement" or "range" or "dimensions"&&(value.Unit is null||!TypedAttributes.Units.ContainsKey(value.Unit)))return "Choose a supported specification unit.";
            if(TypedAttributes.Validate(Definition(value),value.Value) is {} error)return value.Label+": "+error;
        }
        return null;
    }
    internal static async Task<string?> Save(NpgsqlConnection c,NpgsqlTransaction tx,Guid listing,ListingSpecification[]? values,CancellationToken ct)
    {
        if(values is null)return null;
        await using(var names=new NpgsqlCommand("SELECT definition_label FROM app.product_attribute_value WHERE listing_id=@id",c,tx)){
            names.Parameters.AddWithValue("id",listing);await using var r=await names.ExecuteReaderAsync(ct);while(await r.ReadAsync(ct))if(values.Any(value=>Key(value.Label)==Key(r.GetString(0))))return "A listing-only specification duplicates a configured category field.";
        }
        var canonical=values.Select(value=>value with{Label=value.Label.Trim(),Value=TypedAttributes.CanonicalValue(Definition(value),value.Value)}).ToArray();
        await using var q=new NpgsqlCommand("UPDATE app.product_listing SET attributes=jsonb_set(coalesce(attributes,'{}'::jsonb),'{listingSpecs}',@values,true) WHERE id=@id",c,tx);q.Parameters.AddWithValue("id",listing);q.Parameters.AddWithValue("values",NpgsqlDbType.Jsonb,JsonSerializer.Serialize(canonical,JsonSerializerOptions.Web));await q.ExecuteNonQueryAsync(ct);return null;
    }
    internal static async Task<ListingSpecification[]> Read(NpgsqlConnection c,NpgsqlTransaction? tx,Guid listing,CancellationToken ct)
    {
        await using var q=new NpgsqlCommand("SELECT (attributes->'listingSpecs')::text FROM app.product_listing WHERE id=@id",c,tx);q.Parameters.AddWithValue("id",listing);
        var json=await q.ExecuteScalarAsync(ct) as string;if(json is null)return [];
        return (JsonSerializer.Deserialize<ListingSpecification[]>(json,JsonSerializerOptions.Web)??[]).Select(value=>value with{Value=JsonAttributeValues.Wire(value.Value)}).ToArray();
    }
}
