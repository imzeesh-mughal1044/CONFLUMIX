using Npgsql;
namespace Conflumix.Api;

/// <summary>Read-only, approximate distances between public recorded settlement points.</summary>
public static class GeographicDistance
{
    public const double EarthMeanRadiusKm=6371.0088;
    public static double? Kilometres(double latitude,double longitude,double otherLatitude,double otherLongitude)
    {
        if(!double.IsFinite(latitude)||!double.IsFinite(longitude)||!double.IsFinite(otherLatitude)||!double.IsFinite(otherLongitude)||Math.Abs(latitude)>90||Math.Abs(otherLatitude)>90||Math.Abs(longitude)>180||Math.Abs(otherLongitude)>180)return null;
        double Radians(double degrees)=>degrees*Math.PI/180;
        var dlat=Radians(otherLatitude-latitude);var dlon=Radians(otherLongitude-longitude);
        var a=Math.Pow(Math.Sin(dlat/2),2)+Math.Cos(Radians(latitude))*Math.Cos(Radians(otherLatitude))*Math.Pow(Math.Sin(dlon/2),2);
        return 2*EarthMeanRadiusKm*Math.Asin(Math.Sqrt(Math.Clamp(a,0,1)));
    }
    private static bool Settlement(string code)=>code is "PPL" or "PPLA" or "PPLA2" or "PPLA3" or "PPLA4" or "PPLA5" or "PPLC" or "PPLX" or "PPLF";
    public static async Task<UnifiedDiscoveryEndpoints.Card[]?> Orderable(NpgsqlConnection c,Guid origin,IReadOnlyCollection<UnifiedDiscoveryEndpoints.Card> cards,CancellationToken ct)
    {
        await using var tx=await c.BeginTransactionAsync(ct);
        await using(var context=new NpgsqlCommand("SELECT set_config('app.haven_public','on',true)",c,tx))await context.ExecuteScalarAsync(ct);
        double latitude,longitude;
        await using(var q=new NpgsqlCommand("SELECT latitude,longitude,feature_code FROM ref.geo_location WHERE id=@id AND status='active'",c,tx)){
            q.Parameters.AddWithValue("id",origin);await using var r=await q.ExecuteReaderAsync(ct);
            if(!await r.ReadAsync(ct)||r.IsDBNull(0)||r.IsDBNull(1)||!Settlement(r.GetString(2)))return null;
            latitude=r.GetDouble(0);longitude=r.GetDouble(1);
        }
        // IDs originate only from already-authorized public reader results, never a
        // caller-provided record lookup. Private addresses/profiles are not consulted.
        var points=new Dictionary<(string,Guid),(Guid Location,double Latitude,double Longitude)>();
        await using(var q=new NpgsqlCommand("""
            WITH visible AS (
              SELECT 'new-products' mode,p.id,coalesce(p.location_id,m.location_id) location FROM app.product_listing p LEFT JOIN ref.geo_legacy_mapping m ON m.locality_id=p.locality_id WHERE p.id=ANY(@products)
              UNION ALL SELECT 'reuse',p.id,coalesce(p.location_id,m.location_id) FROM app.reuse_listing p LEFT JOIN ref.geo_legacy_mapping m ON m.locality_id=p.locality_id WHERE p.id=ANY(@reuse)
              UNION ALL SELECT 'tasks',p.id,coalesce(p.location_id,m.location_id) FROM app.task p LEFT JOIN ref.geo_legacy_mapping m ON m.locality_id=p.locality_id WHERE p.id=ANY(@tasks) AND p.arrangement<>'remote'
              UNION ALL SELECT 'donations',p.id,coalesce(p.location_id,m.location_id) FROM app.donation_need p LEFT JOIN ref.geo_legacy_mapping m ON m.locality_id=p.locality_id WHERE p.id=ANY(@needs)
            ) SELECT v.mode,v.id,g.id,g.latitude,g.longitude,g.feature_code FROM visible v JOIN ref.geo_location g ON g.id=v.location AND g.status='active' WHERE g.latitude IS NOT NULL AND g.longitude IS NOT NULL
            """,c,tx)){
            foreach(var(mode,key)in new[]{("new-products","products"),("reuse","reuse"),("tasks","tasks"),("donations","needs")})q.Parameters.AddWithValue(key,cards.Where(card=>card.Mode==mode).Select(card=>Guid.Parse(card.Id)).ToArray());
            await using var r=await q.ExecuteReaderAsync(ct);while(await r.ReadAsync(ct))if(Settlement(r.GetString(5)))points[(r.GetString(0),r.GetGuid(1))]=(r.GetGuid(2),r.GetDouble(3),r.GetDouble(4));
        }
        await tx.CommitAsync(ct);
        return cards.Select(card=>points.TryGetValue((card.Mode,Guid.Parse(card.Id)),out var point)?card with{LocationId=point.Location,DistanceKm=Kilometres(latitude,longitude,point.Latitude,point.Longitude) is {} distance?Math.Round(distance,1):null}:card).ToArray();
    }
}
