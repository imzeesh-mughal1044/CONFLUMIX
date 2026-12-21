using Npgsql;
using NpgsqlTypes;
namespace Conflumix.Api;

public static class GeographicSelection
{
    public static async Task<string?> Validate(NpgsqlConnection c,NpgsqlTransaction? tx,Guid? id,CancellationToken ct)
    {
        if(id is null)return null;
        await using var q=new NpgsqlCommand("SELECT EXISTS(SELECT 1 FROM ref.geo_location WHERE id=@id AND status='active')",c,tx);
        q.Parameters.AddWithValue("id",id.Value);
        return await q.ExecuteScalarAsync(ct) is true?null:"Choose an active geographic location, or clear the selection.";
    }
    public static void Bind(NpgsqlCommand command,Guid? id,bool clear)
    {
        command.Parameters.AddWithValue("geography",NpgsqlDbType.Uuid,(object?)id??DBNull.Value);
        // Older clients omit both fields. Their edits must retain the stored location.
        command.Parameters.AddWithValue("changeGeography",id.HasValue||clear);
    }
}
