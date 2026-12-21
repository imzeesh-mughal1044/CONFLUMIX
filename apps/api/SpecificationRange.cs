using System.Globalization;
using Microsoft.AspNetCore.Http;
using Npgsql;
using NpgsqlTypes;

namespace Conflumix.Api;

/// <summary>One explicit scalar specification filter, evaluated before domain pagination.</summary>
public static class SpecificationRange
{
    public sealed record Filter(Guid Id, decimal? Minimum, decimal? Maximum, string? Unit);
    public static readonly string[] Keys=["specificationId","specificationMin","specificationMax","specificationUnit"];
    public static bool TryParse(IQueryCollection query,out Filter? filter)
    {
        filter=null;if(!Keys.Any(query.ContainsKey))return true;
        if(Keys.Any(key=>query.TryGetValue(key,out var values)&&values.Count!=1)||!Guid.TryParse(query[Keys[0]],out var id)||id==Guid.Empty)return false;
        bool Number(string key,out decimal? result){result=null;if(!query.ContainsKey(key))return true;var text=query[key].ToString();if(text.Length>64||!decimal.TryParse(text,NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var value))return false;result=value;return true;}
        if(!Number(Keys[1],out var min)||!Number(Keys[2],out var max)||min is null&&max is null||min>max)return false;
        var unit=query.ContainsKey(Keys[3])?query[Keys[3]].ToString():null;
        if(unit is not null&&!TypedAttributes.Units.ContainsKey(unit))return false;
        filter=new(id,min,max,unit);return true;
    }
    public static bool Bind(IQueryCollection query,NpgsqlCommand command)
    {
        if(!TryParse(query,out var filter))return false;
        var factor=filter?.Unit is {} unit?TypedAttributes.Units[unit].Factor:1m;
        decimal? Bound(decimal? value)=>value is {} v?checked(v*factor):null;
        decimal? min,max;try{min=Bound(filter?.Minimum);max=Bound(filter?.Maximum);}catch(OverflowException){return false;}
        command.Parameters.Add("spec_id",NpgsqlDbType.Uuid).Value=(object?)filter?.Id??DBNull.Value;
        command.Parameters.Add("spec_min",NpgsqlDbType.Numeric).Value=(object?)min??DBNull.Value;
        command.Parameters.Add("spec_max",NpgsqlDbType.Numeric).Value=(object?)max??DBNull.Value;
        command.Parameters.Add("spec_dimension",NpgsqlDbType.Text).Value=filter?.Unit is {} u?TypedAttributes.Units[u].Dimension:DBNull.Value;
        command.Parameters.AddWithValue("spec_units",NpgsqlDbType.Array|NpgsqlDbType.Text,TypedAttributes.Units.Keys.ToArray());
        command.Parameters.AddWithValue("spec_dimensions",NpgsqlDbType.Array|NpgsqlDbType.Text,TypedAttributes.Units.Values.Select(value=>value.Dimension).ToArray());
        command.Parameters.AddWithValue("spec_factors",NpgsqlDbType.Array|NpgsqlDbType.Numeric,TypedAttributes.Units.Values.Select(value=>value.Factor).ToArray());
        return true;
    }
    // Value/metadata expressions and aliases are authored constants, never user input.
    internal static string Numeric(string value,string rules)=>$"""
        CASE
          WHEN {rules}->>'version'='1' AND {rules}->>'type' IN ('integer','decimal','number') AND @spec_dimension IS NULL
            THEN {SafeNumber($"({value} #>> '{{}}')")}
          WHEN {rules}->>'version'='1' AND {rules}->>'type'='measurement' AND @spec_dimension IS NOT NULL
            AND jsonb_typeof({value})='object' AND ({rules}->'units') ? ({value}->>'unit')
            THEN (SELECT {SafeNumber($"({value}->>'value')")}*u.factor
              FROM unnest(@spec_units::text[],@spec_dimensions::text[],@spec_factors::numeric[]) u(code,dimension,factor)
              WHERE u.code={value}->>'unit' AND u.dimension=@spec_dimension)
          ELSE NULL
        END
        """;
    private static string SafeNumber(string text)=>$"CASE WHEN length({text}) BETWEEN 1 AND 64 AND {text} ~ '^[+-]?([0-9]+([.][0-9]*)?|[.][0-9]+)$' THEN {text}::numeric ELSE NULL END";
    private static string Predicate(string source,string value,string rules)=>$"""
        AND (@spec_id IS NULL OR EXISTS (SELECT 1 FROM ({source}) specification
          CROSS JOIN LATERAL (SELECT {Numeric(value,rules)} AS number) normalized
          WHERE normalized.number IS NOT NULL AND (@spec_min IS NULL OR normalized.number>=@spec_min)
            AND (@spec_max IS NULL OR normalized.number<=@spec_max)))
        """;
    public static string Trove(string listingAlias)=>Predicate($"""
        SELECT a.value,coalesce(d.validation,custom.validation)->'typed' AS rules
        FROM app.product_attribute_value a
        LEFT JOIN ref.category_attribute_definition d ON d.id=a.standard_attribute_id AND d.is_active
        LEFT JOIN app.seller_custom_attribute_definition custom ON custom.id=a.custom_attribute_id AND custom.is_active
        WHERE a.listing_id={listingAlias}.id AND coalesce(a.standard_attribute_id,a.custom_attribute_id)=@spec_id
        ""","specification.value","specification.rules");
    public static string Reuse(string listingAlias)=>Predicate($"""
        SELECT {listingAlias}.attributes->d.id::text AS value,d.validation->'typed' AS rules
        FROM ref.category_attribute_definition d JOIN ref.category category ON category.id=d.category_id AND category.mode='reuse'
        WHERE d.id=@spec_id AND d.is_active
        ""","specification.value","specification.rules");
    public static string Insert(string sql,string anchor,string predicate)
    {if(!sql.Contains(anchor,StringComparison.Ordinal))throw new InvalidOperationException("Specification filter anchor changed.");return sql.Replace(anchor,anchor+"\n"+predicate,StringComparison.Ordinal);}
}
