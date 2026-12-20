using System.Text;
using Npgsql;
namespace Conflumix.Api;

public sealed record TroveVariantInput(Guid Id,string Label,decimal Price,int Stock);
public static class TroveVariants
{
    public static string? Validate(TroveVariantInput[]? values)
    {
        if(values is null)return null; // Compatibility: omitted means retain, [] means deactivate.
        if(values.Length>100||values.Any(v=>v is null||v.Id==Guid.Empty||string.IsNullOrWhiteSpace(v.Label)||v.Label.Trim().Length>160||v.Price<=0||v.Price>999999999999.99m||decimal.Round(v.Price,2)!=v.Price||v.Stock is <0 or >100000))return "Use at most 100 named variants, positive two-decimal prices and whole stock quantities from 0 to 100,000.";
        if(values.Select(v=>v.Id).Distinct().Count()!=values.Length||values.Select(v=>v.Label.Trim().Normalize(NormalizationForm.FormKC).ToUpperInvariant()).Distinct().Count()!=values.Length)return "Each variant must have its own identifier and distinct option name.";
        if(values.Sum(v=>(long)v.Stock)>100000)return "Total variant stock cannot exceed the listing limit of 100,000.";
        return null;
    }
    // Called only inside the existing owner/store-authorized listing transaction.
    // Listing is locked before variants, matching checkout's parent-then-variant order.
    internal static async Task<string?> Save(NpgsqlConnection c,NpgsqlTransaction tx,Guid listing,TroveVariantInput[]? values,CancellationToken ct)
    {
        if(values is null)return null;
        var ids=values.Select(v=>v.Id).ToArray();
        await using(var q=new NpgsqlCommand("SELECT EXISTS(SELECT 1 FROM app.listing_variant WHERE id=ANY(@ids) AND listing_id<>@listing)",c,tx)){
            q.Parameters.AddWithValue("ids",ids);q.Parameters.AddWithValue("listing",listing);
            if(await q.ExecuteScalarAsync(ct) is true)return "A variant reference is invalid for this listing.";
        }
        await using(var q=new NpgsqlCommand("UPDATE app.listing_variant SET is_active=false,updated_at=now() WHERE listing_id=@listing AND NOT(id=ANY(@ids)) AND is_active",c,tx)){
            q.Parameters.AddWithValue("listing",listing);q.Parameters.AddWithValue("ids",ids);await q.ExecuteNonQueryAsync(ct);
        }
        foreach(var value in values.OrderBy(v=>v.Id)){
            await using var q=new NpgsqlCommand("""
                INSERT INTO app.listing_variant(id,listing_id,label,price,stock_quantity) VALUES(@id,@listing,@label,@price,@stock)
                ON CONFLICT(id) DO UPDATE SET label=excluded.label,price=excluded.price,stock_quantity=excluded.stock_quantity,is_active=true,updated_at=now()
                  WHERE app.listing_variant.listing_id=excluded.listing_id RETURNING id
                """,c,tx);
            q.Parameters.AddWithValue("id",value.Id);q.Parameters.AddWithValue("listing",listing);q.Parameters.AddWithValue("label",value.Label.Trim());q.Parameters.AddWithValue("price",value.Price);q.Parameters.AddWithValue("stock",value.Stock);
            if(await q.ExecuteScalarAsync(ct) is not Guid)return "A variant reference is invalid for this listing.";
        }
        return null;
    }
    internal static async Task<TroveVariantInput[]> Read(NpgsqlConnection c,NpgsqlTransaction? tx,Guid listing,CancellationToken ct)
    {
        var result=new List<TroveVariantInput>();await using var q=new NpgsqlCommand("SELECT id,label,price,stock_quantity FROM app.listing_variant WHERE listing_id=@listing AND is_active ORDER BY label,id",c,tx);q.Parameters.AddWithValue("listing",listing);
        await using var r=await q.ExecuteReaderAsync(ct);while(await r.ReadAsync(ct))result.Add(new(r.GetGuid(0),r.GetString(1),r.GetDecimal(2),r.GetInt32(3)));return result.ToArray();
    }
}
