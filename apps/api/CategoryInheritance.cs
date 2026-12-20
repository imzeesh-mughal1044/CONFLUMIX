namespace Conflumix.Api;

/// <summary>Owner-scoped ancestry for existing category definitions; parameter names are authored constants.</summary>
internal static class CategoryInheritance
{
    internal static string Cte(string category,string custom,string seller,string store,string mode)=>$"""
        WITH RECURSIVE owned_configuration AS (
          SELECT id FROM app.seller_category_configuration WHERE seller_profile_id={seller} AND store_id={store} AND mode={mode}
        ), custom_ancestors AS (
          SELECT id,parent_category_id,parent_custom_category_id FROM app.seller_custom_category
          WHERE id={custom} AND configuration_id IN(SELECT id FROM owned_configuration) AND is_active
          UNION SELECT p.id,p.parent_category_id,p.parent_custom_category_id FROM app.seller_custom_category p
            JOIN custom_ancestors child ON child.parent_custom_category_id=p.id
            WHERE p.configuration_id IN(SELECT id FROM owned_configuration) AND p.is_active
        ), category_ancestors AS (
          SELECT id,parent_id FROM ref.category WHERE (id={category} OR id IN(SELECT parent_category_id FROM custom_ancestors)) AND mode={mode} AND is_active
          UNION SELECT p.id,p.parent_id FROM ref.category p JOIN category_ancestors child ON child.parent_id=p.id WHERE p.mode={mode} AND p.is_active
        )
        """;
    internal static string EffectiveSql=>Cte("@category_id","@category_id","@seller_id","@store_id","@mode")+"""
        SELECT d.id,d.key,d.label,d.data_type,d.unit,d.is_required,d.allowed_values,d.validation,d.sort_order,'standard' source
        FROM ref.category_attribute_definition d WHERE d.category_id IN(SELECT id FROM category_ancestors) AND d.is_active
          AND(@mode<>'reuse' OR EXISTS(SELECT 1 FROM app.seller_attribute_selection s WHERE s.configuration_id IN(SELECT id FROM owned_configuration) AND s.attribute_id=d.id))
        UNION ALL SELECT d.id,d.key,d.label,d.data_type,d.unit,d.is_required,d.allowed_values,d.validation,d.sort_order,'seller'
        FROM app.seller_custom_attribute_definition d WHERE d.configuration_id IN(SELECT id FROM owned_configuration) AND d.is_active
          AND(d.category_id IN(SELECT id FROM category_ancestors) OR d.custom_category_id IN(SELECT id FROM custom_ancestors))
        ORDER BY sort_order,label,id
        """;
}
