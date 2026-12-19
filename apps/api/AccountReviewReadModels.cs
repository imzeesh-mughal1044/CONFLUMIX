namespace Conflumix.Api;

/// <summary>Presentation metadata over the existing account-scoped review eligibility projections.</summary>
public static class AccountReviewReadModels
{
    public static readonly string Reviews=$$"""
        SELECT b.id,b.mode,b.rating,b.comment,b.status,b.occurred_at,b.direction,
          CASE b.mode WHEN 'forge' THEN nullif(t.title,'') WHEN 'trove' THEN nullif(i.title_snapshot,'')
            WHEN 'reuse' THEN coalesce(nullif(rt.title_snapshot,''),nullif(rl.title,'')) END AS title,
          names.author_name AS author,
          CASE WHEN b.mode='trove' AND o.id IS NOT NULL THEN CASE WHEN o.buyer_user_id=@actor
            THEN '/account/orders/'||o.id ELSE '/dashboard/new-products/orders/'||o.id END ELSE b.href END AS href,b.required,
          roles.author_role,roles.recipient_role,names.author_name,names.recipient_name
        FROM ({{AccountReadModels.Reviews}}) b
        JOIN app.review r ON r.id::text=b.id
        LEFT JOIN app.task_assignment a ON r.mode='forge' AND a.task_id=r.task_id
          AND ((a.owner_user_id=r.author_user_id AND a.solver_user_id=r.subject_user_id)
            OR (a.solver_user_id=r.author_user_id AND a.owner_user_id=r.subject_user_id))
        LEFT JOIN app.task t ON t.id=a.task_id AND t.owner_user_id=a.owner_user_id
        LEFT JOIN app.sales_order_item i ON r.mode='trove' AND i.id=r.order_item_id AND i.order_id=r.sales_order_id
        LEFT JOIN app.sales_order o ON r.mode='trove' AND o.id=r.sales_order_id
        LEFT JOIN app.seller_profile seller ON seller.id=o.seller_profile_id
        LEFT JOIN app.reuse_transaction rt ON r.mode='reuse' AND rt.id=r.reuse_transaction_id
        LEFT JOIN app.reuse_listing rl ON rl.id=rt.listing_id
        LEFT JOIN app.store store ON store.id=rt.store_id AND store.mode='reuse'
        LEFT JOIN app.user_profile author_profile ON author_profile.user_id=r.author_user_id
        LEFT JOIN app.user_setting author_settings ON author_settings.user_id=r.author_user_id
        LEFT JOIN app.user_profile recipient_profile ON recipient_profile.user_id=r.subject_user_id
        LEFT JOIN app.user_setting recipient_settings ON recipient_settings.user_id=r.subject_user_id
        CROSS JOIN LATERAL (SELECT
          CASE WHEN r.mode='forge' AND a.owner_user_id=r.author_user_id THEN 'publisher'
            WHEN r.mode='forge' AND a.solver_user_id=r.author_user_id THEN 'solver'
            WHEN r.mode='trove' AND o.buyer_user_id=r.author_user_id THEN 'buyer'
            WHEN r.mode='trove' AND seller.user_id=r.author_user_id THEN 'seller'
            WHEN r.mode='reuse' AND rl.seller_profile_id IS NOT NULL AND rt.buyer_user_id=r.author_user_id THEN 'buyer'
            WHEN r.mode='reuse' AND rl.seller_profile_id IS NOT NULL AND rt.seller_user_id=r.author_user_id THEN 'seller' END AS author_role,
          CASE WHEN r.mode='forge' AND a.owner_user_id=r.subject_user_id THEN 'publisher'
            WHEN r.mode='forge' AND a.solver_user_id=r.subject_user_id THEN 'solver'
            WHEN r.mode='trove' AND o.buyer_user_id=r.subject_user_id THEN 'buyer'
            WHEN r.mode='trove' AND seller.user_id=r.subject_user_id THEN 'seller'
            WHEN r.mode='reuse' AND rl.seller_profile_id IS NOT NULL AND rt.buyer_user_id=r.subject_user_id THEN 'buyer'
            WHEN r.mode='reuse' AND rl.seller_profile_id IS NOT NULL AND rt.seller_user_id=r.subject_user_id THEN 'seller' END AS recipient_role
        ) roles
        CROSS JOIN LATERAL (SELECT
          CASE WHEN r.mode='forge' OR r.author_user_id=@actor OR coalesce(author_settings.public_profile_enabled,false)
            THEN nullif(btrim(author_profile.display_name),'') END AS author_name,
          CASE WHEN r.mode='forge' THEN nullif(btrim(recipient_profile.display_name),'')
            WHEN r.mode='trove' AND roles.recipient_role='seller' THEN coalesce(nullif(btrim(o.store_name_snapshot),''),
              CASE WHEN r.subject_user_id=@actor OR coalesce(recipient_settings.public_profile_enabled,false)
                THEN nullif(btrim(recipient_profile.display_name),'') END)
            WHEN r.mode='reuse' AND roles.recipient_role='seller' THEN coalesce(nullif(btrim(store.name),''),
              CASE WHEN r.subject_user_id=@actor OR coalesce(recipient_settings.public_profile_enabled,false)
                THEN nullif(btrim(recipient_profile.display_name),'') END)
            WHEN r.subject_user_id=@actor OR coalesce(recipient_settings.public_profile_enabled,false)
              THEN nullif(btrim(recipient_profile.display_name),'') END AS recipient_name
        ) names
        """;

    public static readonly string Pending=$$"""
        SELECT b.id,b.mode,b.rating,b.comment,b.status,b.occurred_at,b.direction,
          CASE WHEN b.mode='reuse' THEN coalesce(nullif(rt.title_snapshot,''),b.title) ELSE b.title END AS title,
          nullif(btrim(own_profile.display_name),'') AS author,b.href,b.required,
          CASE WHEN b.mode='forge' AND a.owner_user_id=@actor THEN 'publisher'
            WHEN b.mode='forge' AND a.solver_user_id=@actor THEN 'solver'
            WHEN b.mode='trove' AND o.buyer_user_id=@actor THEN 'buyer'
            WHEN b.mode='reuse' AND rt.buyer_user_id=@actor THEN 'buyer' END AS author_role,
          CASE WHEN b.mode='forge' AND a.owner_user_id=@actor THEN 'solver'
            WHEN b.mode='forge' AND a.solver_user_id=@actor THEN 'publisher'
            WHEN b.mode IN ('trove','reuse') THEN 'seller' END AS recipient_role,
          nullif(btrim(own_profile.display_name),'') AS author_name,
          CASE WHEN b.mode='forge' THEN nullif(btrim(recipient_profile.display_name),'')
            WHEN b.mode='trove' THEN coalesce(nullif(btrim(o.store_name_snapshot),''),
              CASE WHEN coalesce(recipient_settings.public_profile_enabled,false) THEN nullif(btrim(recipient_profile.display_name),'') END)
            WHEN b.mode='reuse' THEN coalesce(nullif(btrim(store.name),''),
              CASE WHEN coalesce(recipient_settings.public_profile_enabled,false) THEN nullif(btrim(recipient_profile.display_name),'') END)
          END AS recipient_name
        FROM ({{AccountReadModels.PendingReviews}}) b
        LEFT JOIN app.task_assignment a ON b.mode='forge' AND b.id='forge:'||a.id
        LEFT JOIN app.sales_order_item i ON b.mode='trove' AND b.id='trove:'||i.id
        LEFT JOIN app.sales_order o ON o.id=i.order_id
        LEFT JOIN app.seller_profile seller ON seller.id=o.seller_profile_id
        LEFT JOIN app.reuse_transaction rt ON b.mode='reuse' AND b.id='reuse:'||rt.id
        LEFT JOIN app.store store ON store.id=rt.store_id AND store.mode='reuse'
        LEFT JOIN app.user_profile own_profile ON own_profile.user_id=@actor
        LEFT JOIN app.user_profile recipient_profile ON recipient_profile.user_id=CASE b.mode
          WHEN 'forge' THEN CASE WHEN a.owner_user_id=@actor THEN a.solver_user_id ELSE a.owner_user_id END
          WHEN 'trove' THEN seller.user_id WHEN 'reuse' THEN rt.seller_user_id END
        LEFT JOIN app.user_setting recipient_settings ON recipient_settings.user_id=recipient_profile.user_id
        """;
}
