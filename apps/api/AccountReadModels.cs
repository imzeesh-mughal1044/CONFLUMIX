namespace Conflumix.Api;

/// <summary>Private projections of existing domain records, never a second event/payment engine.</summary>
public static class AccountReadModels
{
    public const string Transactions="""
        SELECT 'trove:'||o.id AS id,'trove'::text AS mode,o.id AS record_id,o.reference,
          coalesce(o.store_name_snapshot,'TROVE order') AS title,o.placed_at AS occurred_at,
          CASE WHEN o.buyer_user_id=@actor THEN 'outgoing' ELSE 'incoming' END AS direction,
          CASE WHEN o.buyer_user_id=@actor THEN 'purchase' ELSE 'sale' END AS kind,
          o.total AS amount,o.currency::text,o.payment_method,coalesce(p.state,o.payment_state) AS payment_status,
          o.status AS business_status,coalesce(p.amount_minor,0)::numeric/100 AS payment_amount,
          CASE WHEN o.buyer_user_id=@actor THEN '/account/orders/'||o.id ELSE '/dashboard/new-products/orders/'||o.id END AS href,
          coalesce((SELECT sum(r.amount_minor)::numeric/100 FROM app.trove_refund_resolution r
            WHERE r.order_id=o.id AND r.state IN ('offline_recorded','provider_confirmed')),0) AS refunded,
          p.method='safepay_sandbox' AS sandbox,false AS compensation_only,p.updated_at AS payment_at
        FROM app.sales_order o JOIN app.seller_profile sp ON sp.id=o.seller_profile_id
        LEFT JOIN app.payment p ON p.mode='trove' AND p.subject_type='trove_order' AND p.subject_id=o.id
        WHERE o.buyer_user_id=@actor OR sp.user_id=@actor
        UNION ALL
        SELECT 'reuse:'||o.id,'reuse',o.id,o.reference,l.title,o.created_at,
          CASE WHEN o.buyer_user_id=@actor THEN 'outgoing' ELSE 'incoming' END,
          CASE WHEN o.buyer_user_id=@actor THEN 'purchase' ELSE 'sale' END,
          coalesce(o.total,o.agreed_price),o.currency::text,o.payment_method,coalesce(p.state,o.payment_state),
          o.status,coalesce(p.amount_minor,0)::numeric/100,
          CASE WHEN o.buyer_user_id=@actor THEN '/account/reuse/orders/'||o.id ELSE '/dashboard/reuse/orders/'||o.id END,
          coalesce((SELECT sum(r.amount_minor)::numeric/100 FROM app.reuse_refund_resolution r
            WHERE r.transaction_id=o.id AND r.state IN ('offline_recorded','provider_confirmed')),0),
          p.method='safepay_sandbox',false,p.updated_at
        FROM app.reuse_transaction o JOIN app.reuse_listing l ON l.id=o.listing_id
        LEFT JOIN app.payment p ON p.mode='reuse' AND p.subject_type='reuse_transaction' AND p.subject_id=o.id
        WHERE l.seller_profile_id IS NOT NULL AND (o.buyer_user_id=@actor OR o.seller_user_id=@actor)
        UNION ALL
        SELECT 'forge:'||a.id,'forge',a.id,t.title,t.title,a.assigned_at,
          CASE WHEN a.owner_user_id=@actor THEN 'outgoing' ELSE 'incoming' END,'task_payment',
          coalesce(a.agreed_compensation,0),a.currency::text,p.method,coalesce(p.state,'not_requested'),
          a.status,coalesce(p.amount_minor,0)::numeric/100,'/dashboard/tasks/work/'||t.id,0::numeric,
          coalesce(p.method='safepay_sandbox',false),p.id IS NULL,p.updated_at
        FROM app.task_assignment a JOIN app.task t ON t.id=a.task_id AND t.owner_user_id=a.owner_user_id
        LEFT JOIN app.payment p ON p.mode='forge' AND p.subject_type='task_assignment' AND p.subject_id=a.id
        WHERE a.owner_user_id=@actor OR a.solver_user_id=@actor
        """;

    public static readonly string Activity=$$"""
        SELECT 'account:'||u.id AS id,'account'::text AS mode,'account_created'::text AS kind,
          'Account created'::text AS title,u.created_at AS occurred_at,'recorded'::text AS status,
          '/account/profile'::text AS href,'CONFLUMIX account'::text AS detail
        FROM app.app_user u WHERE u.id=@actor
        UNION ALL
        SELECT 'trove-listing:'||l.id,'trove','listing_created',l.title,l.created_at,l.status,
          '/new-products/sell/'||l.id||'/edit','TROVE listing created; status shown is current'
        FROM app.product_listing l JOIN app.seller_profile s ON s.id=l.seller_profile_id WHERE s.user_id=@actor
        UNION ALL
        SELECT 'trove-order:'||o.id,'trove','order_placed',o.reference,o.placed_at,o.status,
          CASE WHEN o.buyer_user_id=@actor THEN '/account/orders/'||o.id ELSE '/dashboard/new-products/orders/'||o.id END,
          CASE WHEN o.buyer_user_id=@actor THEN 'Purchase order placed' ELSE 'Commercial order received' END
        FROM app.sales_order o JOIN app.seller_profile s ON s.id=o.seller_profile_id WHERE o.buyer_user_id=@actor OR s.user_id=@actor
        UNION ALL
        SELECT 'trove-history:'||h.id,'trove','order_status',o.reference,h.occurred_at,h.to_status,
          CASE WHEN o.buyer_user_id=@actor THEN '/account/orders/'||o.id ELSE '/dashboard/new-products/orders/'||o.id END,
          'Order status recorded: '||h.to_status
        FROM app.sales_order_status_history h JOIN app.sales_order o ON o.id=h.order_id JOIN app.seller_profile s ON s.id=o.seller_profile_id
        WHERE h.from_status IS NOT NULL AND (o.buyer_user_id=@actor OR s.user_id=@actor)
        UNION ALL
        SELECT 'reuse-listing:'||l.id,'reuse','listing_created',l.title,l.created_at,l.status,
          CASE WHEN l.seller_profile_id IS NULL THEN '/account/reuse/listings' ELSE '/dashboard/reuse/listings' END,
          CASE WHEN l.seller_profile_id IS NULL THEN 'Community listing; Sold is owner-reported, not a verified financial transaction' ELSE 'Professional RELAY listing created' END
        FROM app.reuse_listing l LEFT JOIN app.seller_profile s ON s.id=l.seller_profile_id
        WHERE l.owner_user_id=@actor OR s.user_id=@actor
        UNION ALL
        SELECT 'reuse-negotiation:'||e.id,'reuse','offer_'||e.action,l.title,e.created_at,e.action,
          '/reuse/offers/'||n.id,'Negotiation event: '||e.action
        FROM app.reuse_negotiation_event e JOIN app.reuse_negotiation n ON n.id=e.negotiation_id
        JOIN app.reuse_listing l ON l.id=n.listing_id WHERE n.buyer_user_id=@actor OR n.seller_user_id=@actor
        UNION ALL
        SELECT 'reuse-order:'||o.id,'reuse','order_placed',l.title,o.created_at,o.status,
          CASE WHEN o.buyer_user_id=@actor THEN '/account/reuse/orders/'||o.id ELSE '/dashboard/reuse/orders/'||o.id END,
          'Professional RELAY transaction created'
        FROM app.reuse_transaction o JOIN app.reuse_listing l ON l.id=o.listing_id
        WHERE l.seller_profile_id IS NOT NULL AND (o.buyer_user_id=@actor OR o.seller_user_id=@actor)
        UNION ALL
        SELECT 'reuse-history:'||e.id,'reuse','order_status',l.title,e.occurred_at,e.to_status,
          CASE WHEN o.buyer_user_id=@actor THEN '/account/reuse/orders/'||o.id ELSE '/dashboard/reuse/orders/'||o.id END,
          'RELAY order status recorded: '||e.to_status
        FROM app.reuse_transaction_event e JOIN app.reuse_transaction o ON o.id=e.transaction_id
        JOIN app.reuse_listing l ON l.id=o.listing_id
        WHERE e.from_status IS NOT NULL AND (o.buyer_user_id=@actor OR o.seller_user_id=@actor)
        UNION ALL
        SELECT 'forge-activity:'||a.id,'forge',a.event_type,t.title,a.occurred_at,a.event_type,
          '/tasks/'||t.id,coalesce(a.detail,'Recorded FORGE activity')
        FROM app.task_activity a JOIN app.task t ON t.id=a.task_id
        WHERE (t.owner_user_id=@actor OR a.actor_user_id=@actor OR
          (a.event_type IN ('work_submitted','work_resubmitted','revision_requested','task_completed','task_cancelled')
            AND EXISTS(SELECT 1 FROM app.task_assignment work WHERE work.task_id=t.id AND work.solver_user_id=@actor)))
          AND a.event_type NOT IN ('feedback_submitted','review_submitted')
        UNION ALL
        SELECT 'haven-org:'||o.id,'haven','organization_registered',o.name,o.created_at,'registered',
          '/dashboard/donations/profile','Organization information registered; registration is not verification'
        FROM app.organization o JOIN app.organization_member m ON m.organization_id=o.id
        WHERE m.user_id=@actor AND m.status='active'
        UNION ALL
        SELECT 'haven-need:'||e.id,'haven','need_'||e.event_type,n.title,e.created_at,e.to_status,
          '/dashboard/donations/needs/'||n.id,'Need lifecycle event: '||e.event_type
        FROM app.haven_need_event e JOIN app.donation_need n ON n.id=e.need_id
        WHERE n.requester_user_id=@actor
        UNION ALL
        SELECT 'haven-opportunity:'||o.id,'haven','matching_opportunity',n.title,o.created_at,o.decision,
          '/dashboard/donations/matching',
          'Matching opportunity recorded; current decision is a snapshot, and interest is not a contribution, purchase or reservation'
        FROM app.haven_listing_opportunity o JOIN app.donation_need n ON n.id=o.need_id
        WHERE o.seller_user_id=@actor OR n.requester_user_id=@actor
        UNION ALL
        SELECT 'haven-resource:'||r.id,'haven','resource_recorded',r.title,r.created_at,r.status,
          '/donations/resources/'||r.id,'Physical resource recorded; not a monetary contribution or delivery'
        FROM app.donation_resource r WHERE r.donor_user_id=@actor
        UNION ALL
        SELECT 'haven-claim:'||cl.id,'haven','claim_recorded',r.title,cl.created_at,cl.status,
          '/dashboard/donations/claims','Resource claim recorded; current status is not proof of handover'
        FROM app.donation_claim cl JOIN app.donation_resource r ON r.id=cl.resource_id
        WHERE cl.claimant_user_id=@actor OR r.donor_user_id=@actor
        UNION ALL
        SELECT 'haven-handover:'||(e.value->>'id'),'haven','handover_status',h.record->>'title',
          (e.value->>'at')::timestamptz,e.value->>'status',
          '/dashboard/donations/handover/'||(h.record->>'id'),'Recorded physical handover status: '||(e.value->>'status')
        FROM (
          SELECT DISTINCT data.record FROM (VALUES('donor'),('organization'),('trove'),('reuse'),('community')) scope(name)
          CROSS JOIN LATERAL app.haven_handover_records(scope.name) data(record)
        ) h CROSS JOIN LATERAL jsonb_array_elements(coalesce(h.record->'events','[]'::jsonb)) e(value)
        WHERE h.record->>'donorId'=@actor::text OR h.record->>'recipientId'=@actor::text
        UNION ALL
        SELECT 'reuse-reservation:'||e.id,'reuse','reservation_'||e.action,l.title,e.occurred_at,e.action,
          '/reuse/reservations/'||r.id,'Reservation event: '||e.action||'; reservation is not purchase or payment'
        FROM app.reuse_reservation_event e JOIN app.reuse_reservation r ON r.id=e.reservation_id
        JOIN app.reuse_listing l ON l.id=r.listing_id WHERE r.holder_user_id=@actor OR r.seller_user_id=@actor
        UNION ALL
        SELECT 'transition:'||t.id,t.source_mode,'item_transition','Item lifecycle transition',t.created_at,t.status,
          '/account/items/'||t.item_id||'/lifecycle','Recorded lifecycle transition; not fulfillment'
        FROM app.item_transition t WHERE t.actor_user_id=@actor
        UNION ALL
        SELECT 'review:'||r.id,r.mode,'review_submitted',
          CASE WHEN r.author_user_id=@actor THEN 'Feedback submitted' ELSE 'Feedback received' END,
          r.created_at,r.status,
          '/account/reviews?tab='||CASE WHEN r.author_user_id=@actor THEN 'submitted' ELSE 'received' END,
          CASE WHEN r.mode IN ('trove','reuse') THEN 'Product or purchase feedback; not a universal personal rating' ELSE 'Participant feedback' END
        FROM app.review r WHERE r.author_user_id=@actor OR (r.subject_user_id=@actor AND r.status='published')
        UNION ALL
        SELECT 'payment-record:'||t.id,t.mode,'payment_record','Payment record updated',t.payment_at,t.payment_status,
          t.href,'Current persisted payment state: '||t.payment_status||'; Sandbox is not real money and an agreement is not a payout'
        FROM ({{Transactions}}) t WHERE t.payment_at IS NOT NULL
        UNION ALL
        SELECT 'trove-refund:'||r.id,'trove','refund_record',o.reference,coalesce(r.recorded_at,r.created_at),r.state,
          CASE WHEN o.buyer_user_id=@actor THEN '/account/orders/'||o.id ELSE '/dashboard/new-products/orders/'||o.id END,
          'Refund record; pending is not refunded, and Sandbox is not real money'
        FROM app.trove_refund_resolution r JOIN app.sales_order o ON o.id=r.order_id JOIN app.seller_profile s ON s.id=o.seller_profile_id
        WHERE o.buyer_user_id=@actor OR s.user_id=@actor
        UNION ALL
        SELECT 'reuse-refund:'||r.id,'reuse','refund_record',o.reference,coalesce(r.recorded_at,r.created_at),r.state,
          CASE WHEN o.buyer_user_id=@actor THEN '/account/reuse/orders/'||o.id ELSE '/dashboard/reuse/orders/'||o.id END,
          'Refund record; pending is not refunded, and Sandbox is not real money'
        FROM app.reuse_refund_resolution r JOIN app.reuse_transaction o ON o.id=r.transaction_id
        WHERE o.buyer_user_id=@actor OR o.seller_user_id=@actor
        """;

    public const string Reviews="""
        SELECT r.id::text AS id,r.mode,r.rating,r.comment,r.status,r.created_at AS occurred_at,
          CASE WHEN r.author_user_id=@actor THEN 'submitted' ELSE 'received' END AS direction,
          CASE WHEN r.mode IN ('trove','reuse') THEN 'Product / purchase review' ELSE 'Participant feedback' END AS title,
          CASE WHEN r.author_user_id=@actor OR coalesce(s.public_profile_enabled,false)
            THEN coalesce(p.display_name,'Participant') ELSE 'Participant' END AS author,
          CASE WHEN r.task_id IS NOT NULL THEN '/dashboard/tasks/work/'||r.task_id
            WHEN r.sales_order_id IS NOT NULL THEN '/account/reviews/trove'
            WHEN r.reuse_transaction_id IS NOT NULL THEN CASE WHEN r.author_user_id=@actor
              THEN '/account/reuse/orders/'||r.reuse_transaction_id||'/review' ELSE '/dashboard/reuse/orders/'||r.reuse_transaction_id END
            ELSE '/account/reviews' END AS href,
          false AS required
        FROM app.review r LEFT JOIN app.user_profile p ON p.user_id=r.author_user_id
        LEFT JOIN app.user_setting s ON s.user_id=r.author_user_id
        WHERE (r.author_user_id=@actor OR (r.subject_user_id=@actor AND r.status='published'))
          AND (r.mode<>'forge' OR EXISTS(SELECT 1 FROM app.task_assignment a JOIN app.task t ON t.id=a.task_id
            WHERE a.task_id=r.task_id AND a.status='completed' AND t.status='completed'
              AND ((a.owner_user_id=r.author_user_id AND a.solver_user_id=r.subject_user_id)
                OR (a.solver_user_id=r.author_user_id AND a.owner_user_id=r.subject_user_id))))
        """;
    public const string PendingReviews="""
        SELECT 'trove:'||i.id AS id,'trove'::text AS mode,NULL::smallint AS rating,NULL::text AS comment,
          'eligible'::text AS status,o.completed_at AS occurred_at,'pending'::text AS direction,
          i.title_snapshot AS title,'Your feedback'::text AS author,'/account/reviews/trove'::text AS href,false AS required
        FROM app.sales_order_item i JOIN app.sales_order o ON o.id=i.order_id
        WHERE o.buyer_user_id=@actor AND o.status='completed' AND i.listing_id IS NOT NULL
          AND EXISTS(SELECT 1 FROM app.shipment s WHERE s.order_id=o.id AND s.status='delivered')
          AND (o.payment_method='cod' AND o.payment_state IN ('not_collected','offline_recorded')
            OR o.payment_method='safepay_sandbox' AND o.payment_state='sandbox_confirmed')
          AND NOT EXISTS(SELECT 1 FROM app.review r WHERE r.mode='trove' AND r.order_item_id=i.id)
        UNION ALL
        SELECT 'reuse:'||t.id,'reuse',NULL::smallint,NULL::text,'eligible',t.completed_at,'pending',l.title,
          'Your feedback','/account/reuse/orders/'||t.id||'/review',false
        FROM app.reuse_transaction t JOIN app.reuse_listing l ON l.id=t.listing_id
        WHERE t.buyer_user_id=@actor AND t.status='completed' AND l.seller_profile_id IS NOT NULL
          AND NOT EXISTS(SELECT 1 FROM app.review r WHERE r.mode='reuse' AND r.reuse_transaction_id=t.id)
        UNION ALL
        SELECT 'forge:'||a.id,'forge',NULL::smallint,NULL::text,'eligible',a.ended_at,'pending',t.title,
          'Your feedback','/dashboard/tasks/work/'||t.id,a.owner_user_id=@actor
        FROM app.task_assignment a JOIN app.task t ON t.id=a.task_id AND t.owner_user_id=a.owner_user_id
        JOIN app.task_proposal p ON p.id=a.proposal_id AND p.task_id=t.id AND p.solver_user_id=a.solver_user_id
        WHERE a.status='completed' AND t.status='completed' AND p.status IN ('accepted','completed')
          AND (a.owner_user_id=@actor OR a.solver_user_id=@actor)
          AND NOT EXISTS(SELECT 1 FROM app.review r WHERE r.task_id=t.id AND r.mode='forge' AND r.author_user_id=@actor)
        """;
}
