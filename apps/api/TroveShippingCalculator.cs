using Npgsql;

namespace Conflumix.Api;

public static class TroveShippingCalculator
{
    public sealed record Terms(string Method,string Coverage,decimal Charge,int Version,
        int ProcessingMin,int ProcessingMax,int TransitMin,int TransitMax,
        bool DestinationSupported,string? Warning);

    public static async Task<Terms?> ForStore(NpgsqlConnection connection,NpgsqlTransaction? transaction,
        Guid storeId,string? city,CancellationToken ct)
    {
        await using var command=new NpgsqlCommand("""
            SELECT p.method,p.coverage,p.delivery_charge,p.processing_min_days,p.processing_max_days,
              p.transit_min_days,p.transit_max_days,p.version,
              (p.coverage='pakistan' OR
                (p.coverage='city' AND origin.city IS NOT NULL AND
                  lower(trim(origin.city))=lower(trim(@city))) OR
                (p.coverage='selected_cities' AND EXISTS (
                  SELECT 1 FROM ref.locality selected
                  WHERE selected.id=ANY(p.selected_city_ids) AND selected.is_active
                    AND lower(trim(selected.city))=lower(trim(@city)))))
            FROM app.store_shipping_policy p
            JOIN app.store s ON s.id=p.store_id
            LEFT JOIN ref.locality origin ON origin.id=s.locality_id
            WHERE p.store_id=@store
            LIMIT 1
            """,connection,transaction);
        command.Parameters.AddWithValue("store",storeId);
        command.Parameters.AddWithValue("city",city??"");
        await using var reader=await command.ExecuteReaderAsync(ct);
        if(!await reader.ReadAsync(ct))return null;
        var covered=!reader.IsDBNull(8)&&reader.GetBoolean(8);
        return new Terms(reader.GetString(0),reader.GetString(1),reader.GetDecimal(2),reader.GetInt32(7),
            reader.GetInt32(3),reader.GetInt32(4),reader.GetInt32(5),reader.GetInt32(6),
            covered,covered?null:"This store does not currently deliver to the selected city.");
    }
    public static (DateOnly From,DateOnly To) Estimate(DateTime basis,Terms terms)
    {
        var local=TimeZoneInfo.ConvertTimeFromUtc(
            basis.Kind==DateTimeKind.Utc?basis:DateTime.SpecifyKind(basis,DateTimeKind.Utc),
            TimeZoneInfo.FindSystemTimeZoneById("Asia/Karachi"));
        var day=DateOnly.FromDateTime(local);
        return(day.AddDays(terms.ProcessingMin+terms.TransitMin),
            day.AddDays(terms.ProcessingMax+terms.TransitMax));
    }
}
