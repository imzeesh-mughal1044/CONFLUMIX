using System.Text.Json;
using Npgsql;
namespace Conflumix.Api;
internal static class HavenMatchingSource {
 internal static readonly JsonSerializerOptions Json=JsonSerializerOptions.Web;
 // Same publication/participation/store paths as public discovery, plus active account and stock restrictions.
 internal const string CandidatesSql="""
 WITH candidates AS (
 SELECT p.id,p.item_id,'trove'::text mode,seller.user_id owner,p.title,p.description,coalesce(p.category_id,custom.parent_category_id) category_id,p.locality_id,coalesce(p.location_id,(SELECT location_id FROM ref.geo_legacy_mapping WHERE locality_id=p.locality_id)) location_id,
   coalesce(variants.quantity,p.stock_quantity)::numeric quantity,greatest(p.price,coalesce(variants.price,p.price)) price,'new'::text condition,
   coalesce((SELECT jsonb_agg(jsonb_build_object('definition',jsonb_build_object('id',coalesce(v.standard_attribute_id,v.custom_attribute_id),'key',v.definition_key,'label',v.definition_label,'dataType',v.definition_type,'unit',v.definition_unit),'value',CASE WHEN jsonb_typeof(v.value)='string' THEN v.value #>> '{}' ELSE v.value::text END)) FROM app.product_attribute_value v WHERE v.listing_id=p.id),'[]'::jsonb) attributes,
   variants.attributes variant_attributes,NULL::text community_location
 FROM app.product_listing p
 JOIN app.seller_profile seller ON seller.id=p.seller_profile_id
 JOIN app.app_user u ON u.id=seller.user_id AND u.status='active'
 JOIN app.seller_participation part ON part.seller_profile_id=seller.id AND part.mode='trove' AND part.status='active'
 JOIN app.store store ON store.id=p.store_id AND store.seller_profile_id=seller.id AND store.mode='trove' AND store.status='active'
 LEFT JOIN app.seller_custom_category custom ON custom.id=p.custom_category_id AND custom.is_active
 LEFT JOIN LATERAL(SELECT sum(stock_quantity) quantity,max(price) price,jsonb_agg(attributes) attributes FROM app.listing_variant WHERE listing_id=p.id AND is_active HAVING count(*)>0) variants ON true
 WHERE (p.item_id IS NULL OR EXISTS(SELECT 1 FROM app.item i WHERE i.id=p.item_id AND i.current_mode='trove' AND i.current_state='active')) AND p.status='published' AND p.published_at IS NOT NULL AND p.currency='PKR' AND p.price>0 AND coalesce(variants.quantity,p.stock_quantity)>0
 UNION ALL
 SELECT l.id,l.item_id,'reuse',coalesce(l.owner_user_id,seller.user_id),l.title,l.description,coalesce(l.category_id,custom.parent_category_id),l.locality_id,coalesce(l.location_id,(SELECT location_id FROM ref.geo_legacy_mapping WHERE locality_id=l.locality_id)),l.quantity::numeric,l.asking_price,l.condition,
   coalesce((SELECT jsonb_agg(jsonb_build_object('definition',jsonb_build_object('id',coalesce(a.id,ca.id),'key',coalesce(a.key,ca.key),'label',coalesce(a.label,ca.label),'dataType',coalesce(a.data_type,ca.data_type),'unit',coalesce(a.unit,ca.unit)),'value',v.value)) FROM jsonb_each_text(l.attributes) v LEFT JOIN ref.category_attribute_definition a ON a.id::text=v.key AND a.is_active LEFT JOIN app.seller_custom_attribute_definition ca ON ca.id::text=v.key AND ca.is_active WHERE a.id IS NOT NULL OR ca.id IS NOT NULL),'[]'::jsonb),NULL::jsonb,coalesce(l.community_area,l.community_city)
 FROM app.reuse_listing l
 LEFT JOIN app.seller_profile seller ON seller.id=l.seller_profile_id
 JOIN app.app_user u ON u.id=coalesce(l.owner_user_id,seller.user_id) AND u.status='active'
 LEFT JOIN app.seller_custom_category custom ON custom.id=l.custom_category_id AND custom.is_active
 WHERE (l.item_id IS NULL OR EXISTS(SELECT 1 FROM app.item i WHERE i.id=l.item_id AND i.current_mode='reuse' AND i.current_state='active')) AND l.status='active' AND l.published_at IS NOT NULL AND l.availability='available' AND l.quantity>0 AND l.asking_price>0 AND l.currency='PKR'
 AND (l.owner_user_id IS NOT NULL OR EXISTS(SELECT 1 FROM app.seller_participation part JOIN app.store s ON s.seller_profile_id=part.seller_profile_id AND s.mode='reuse' AND s.status='active' WHERE part.seller_profile_id=seller.id AND part.mode='reuse' AND part.status='active'))
 AND NOT EXISTS(SELECT 1 FROM app.reuse_reservation r WHERE r.listing_id=l.id AND r.status='active' AND r.expires_at>now())
 )
 SELECT jsonb_build_object('id',c.id,'itemId',c.item_id,'mode',c.mode,'owner',c.owner,'title',c.title,'description',c.description,'categoryId',c.category_id,'localityId',c.locality_id,'locationId',c.location_id,'localityName',coalesce((SELECT name FROM ref.geo_location WHERE id=c.location_id),loc.name,c.community_location),'quantity',c.quantity,'price',c.price,'condition',c.condition,'disclosure',CASE WHEN c.mode='reuse' THEN (SELECT jsonb_build_object('condition',dl.condition,'description',dl.seller_notes,'defects',dl.defects)::text FROM app.reuse_listing dl WHERE dl.id=c.id) ELSE NULL END,'attributes',c.attributes,'fullText',ts_rank_cd(to_tsvector('simple',coalesce(c.title,'')||' '||coalesce(c.description,'')),plainto_tsquery('simple',@query)))::text,c.variant_attributes::text
 FROM candidates c JOIN ref.category cat ON cat.id=c.category_id AND cat.mode=c.mode AND cat.is_active LEFT JOIN ref.locality loc ON loc.id=c.locality_id
 WHERE c.mode=@mode AND c.category_id=ANY(@categories)
 ORDER BY c.mode,c.id LIMIT 10001
 """;
 internal static async Task<List<HavenMatchCandidate>> Candidates(NpgsqlConnection c,NpgsqlTransaction tx,string query,string mode,Guid[] categories,CancellationToken ct){
  var rows=new List<HavenMatchCandidate>();await using var q=new NpgsqlCommand(CandidatesSql,c,tx);q.Parameters.AddWithValue("query",query);q.Parameters.AddWithValue("mode",mode);q.Parameters.AddWithValue("categories",categories);await using var r=await q.ExecuteReaderAsync(ct);
  while(await r.ReadAsync(ct)){
   var candidate=JsonSerializer.Deserialize<HavenMatchCandidate>(r.GetString(0),Json)!;
   // Variant-specific facts cannot be silently generalized to all stock. Conflicting values become unconfirmed.
   if(!r.IsDBNull(1)){using var doc=JsonDocument.Parse(r.GetString(1));var evidence=candidate.Attributes.ToList();var unresolved=false;foreach(var variant in doc.RootElement.EnumerateArray())foreach(var a in variant.EnumerateObject()){var definition=evidence.FirstOrDefault(x=>x.Definition.Id.ToString()==a.Name||x.Definition.Key==a.Name)?.Definition;if(definition is not null)evidence.Add(new(definition,a.Value.ToString()));else unresolved=true;}candidate=candidate with{Attributes=evidence.ToArray(),VariantAmbiguity=unresolved};}
   rows.Add(candidate);
  }
  if(rows.Count>10000)throw new InvalidOperationException("Matching candidate dataset exceeds 10000; no truncated results or notifications produced.");return rows;
 }
 internal static async Task<Dictionary<Guid,HashSet<Guid>>> Descendants(NpgsqlConnection c,NpgsqlTransaction tx,CancellationToken ct){
  var parents=new Dictionary<Guid,Guid?>();await using var q=new NpgsqlCommand("SELECT id,parent_id FROM ref.category WHERE is_active AND mode IN ('trove','reuse')",c,tx);await using(var r=await q.ExecuteReaderAsync(ct))while(await r.ReadAsync(ct))parents[r.GetGuid(0)]=r.IsDBNull(1)?null:r.GetGuid(1);
  var result=new Dictionary<Guid,HashSet<Guid>>();foreach(var id in parents.Keys){var seen=new HashSet<Guid>();Guid? current=id;while(current.HasValue&&seen.Add(current.Value)){if(!result.TryGetValue(current.Value,out var set))result[current.Value]=set=[];set.Add(id);current=parents.GetValueOrDefault(current.Value);}}return result;
 }
}
