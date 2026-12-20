using Npgsql;
using NpgsqlTypes;
namespace Conflumix.Api;

public static class GeographicScope
{
    public static string InsertPredicate(string sql,string marker,string alias)
    {
        if(sql.IndexOf(marker,StringComparison.Ordinal)<0||sql.IndexOf(marker,StringComparison.Ordinal)!=sql.LastIndexOf(marker,StringComparison.Ordinal))
            throw new InvalidOperationException("Geographic query integration requires review.");
        return sql.Replace(marker,marker+" AND "+Predicate(alias),StringComparison.Ordinal);
    }
    // Alias arguments are constants authored at each call site, never request values.
    public static string Predicate(string alias,bool remote=false)=>
        "(@geo IS NULL OR COALESCE("+alias+".location_id,(SELECT m.location_id FROM ref.geo_legacy_mapping m WHERE m.locality_id="+alias+".locality_id)) IN (SELECT id FROM ref.geo_descendants(@geo))"+
        (remote?" OR "+alias+".arrangement='remote'":"")+")";
    public static bool Bind(IQueryCollection query,NpgsqlCommand cmd)
    {
        Guid? value=null;
        if(query.TryGetValue("locationId",out var text)){
            if(text.Count!=1||!Guid.TryParse(text.ToString(),out var id))return false;
            value=id;
        }
        cmd.Parameters.AddWithValue("geo",NpgsqlDbType.Uuid,(object?)value??DBNull.Value);return true;
    }
    public static async Task<bool> Valid(NpgsqlCommand cmd,CancellationToken ct)
    {
        if(!cmd.Parameters.Contains("geo")||cmd.Parameters["geo"].Value is DBNull)return true;
        await using var check=new NpgsqlCommand("SELECT EXISTS(SELECT 1 FROM ref.geo_location WHERE id=@id AND status='active')",cmd.Connection,cmd.Transaction);
        check.Parameters.AddWithValue("id",(Guid)cmd.Parameters["geo"].Value!);
        return await check.ExecuteScalarAsync(ct) is true;
    }
}
