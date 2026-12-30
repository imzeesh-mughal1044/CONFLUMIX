"""Reproducible catalogue classification; metadata only, no database connection."""
import csv
import json
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
evidence = ROOT / 'docs/security/evidence'
audit = json.loads((evidence / 'CONFIGURATION_07_DATABASE_AUDIT.json').read_text(encoding='utf-8-sig'))
groups = {
    'A': 'category category_attribute_definition checklist_template_item geo_alias geo_legacy_mapping geo_location geo_membership geo_source locality notification_type return_reason role skill',
    'B': 'bulk_operation bulk_operation_item idempotency_key lifecycle_write_fence geo_import_run geo_stage',
    'C': 'acquisition_transition activity_record app_user cart cart_item forge_role_profile item item_transition notification notification_preference purchase_requirement review saved_item task task_activity task_assignment task_attachment task_completion task_custom_skill task_proposal task_required_skill task_revision task_skill task_submission uploaded_asset user_address user_profile user_setting donation_resource donation_media haven_resource_event',
    'D': 'haven_listing_opportunity listing_variant product_attribute_value product_listing product_media promotion promotion_event promotion_scope reuse_community_contact reuse_listing reuse_media reuse_price_history reuse_repair_disclosure seller_attribute_selection seller_category_configuration seller_category_selection seller_custom_attribute_definition seller_custom_category seller_onboarding_draft seller_participation seller_profile shop_section store store_shipping_policy',
    'E': 'donation_allocation donation_claim donation_claim_event donation_handover donation_handover_event donation_match donation_need haven_handover_receipt haven_matching_state haven_need_document haven_need_event haven_organization_profile organization organization_member',
    'F': 'forge_price_confirmation haven_contribution_rate haven_financial_contribution haven_sponsorship haven_sponsorship_allocation haven_sponsorship_event order_cancellation payment payment_attempt payment_provider_event return_request return_request_event reuse_handover reuse_handover_event reuse_inspection reuse_inspection_item reuse_negotiation reuse_negotiation_event reuse_offer reuse_refund_resolution reuse_reservation reuse_reservation_event reuse_transaction reuse_transaction_event sales_order sales_order_item sales_order_status_history shipment shipment_event trove_order_archive trove_refund_resolution',
    'G': 'haven_organization_document moderation_record seller_verification_review_event user_role user_status_history verification_document verification_request',
    'H': 'donation_impact_metric donation_impact_record marketplace_engagement_collection marketplace_engagement_event reuse_engagement_event',
}
index = {}
for category, names in groups.items():
    for name in names.split():
        assert name not in index, name
        index[name] = category
mechanisms = {
    'A': 'Restricted browser/schema grants; API-filtered public reads; existing RLS retained',
    'B': 'Restricted grants and explicit backend operation authorization; no generic actor policy',
    'C': 'Restricted grants and backend user/participant authorization; scoped RLS candidate only after consumer migration',
    'D': 'Restricted grants and backend seller/store membership plus lifecycle authorization; joined RLS requires separate pilot',
    'E': 'Restricted grants and backend organization membership AND contributor/claimant participant authorization; no organization-only blanket policy',
    'F': 'Restricted grants and backend transaction participants/provider verification/atomic lifecycle; no customer-authorized ledger writes',
    'G': 'Restricted grants and separately verified administrative authorization; ownership alone insufficient',
    'H': 'Restricted grants and backend audience/aggregation/privacy controls; owner-scoped analytics without raw visitor disclosure',
    'I': 'Provider-managed grants, RLS and supported Auth/Storage services; no generic policy replacement',
}
notes = {
    'app_user': 'Auth subject maps to immutable internal id; status checked server-side; public profile is a filtered projection.',
    'user_setting': 'Single proposed ENABLE+FORCE pilot; first-login/default provisioning and public preferences must be adapted first. NOT active.',
    'donation_resource': 'Individual donor or organization ownership; matching and public projection require additional authorized service paths.',
    'task_required_skill': 'security_invoker=true view; task/public projection and underlying grants govern reads, not a standalone table policy.',
    'donation_claim': 'Claimant/source owner/organization are distinct participants, not one interchangeable owner.',
    'donation_handover': 'Donor/receiver/organization participants and approved physical-fulfillment state remain distinct.',
    'haven_contribution_rate': 'Trusted calculation configuration; not donor-editable or a payment itself.',
    'geo_import_run': 'Import provenance, not public discovery content.',
    'geo_stage': 'Staging/import metadata stays backend-private.',
    'geo_source': 'Reference provenance only through deliberately filtered API projections.',
    'user_role': 'Never let a user assign administrative or marketplace eligibility roles through owner-only RLS.',
    'payment_provider_event': 'Verified provider ingress/idempotency only; never participant-created financial evidence.',
    'lifecycle_write_fence': 'Lifecycle writes remain disabled; no pilot exception.',
}
rows = []
for table in audit['tables']:
    schema, name = table['schema_name'], table['table_name']
    category = 'I' if schema in {'auth', 'storage'} else index[name]  # unknown business table fails closed
    browser = any(p['schema_usage'] and any(p[k] for k in ('select','insert','update','delete'))
                  for role, p in table['effective'].items() if role in {'anon','authenticated'})
    assert category == 'I' or not browser, f'Unexpected effective browser business access: {schema}.{name}'
    rows.append({'schema': schema, 'relation': name, 'kind': table['kind'], 'classification': category,
                 'owner': table['owner'], 'rls_enabled': table['rls'], 'force_rls': table['force_rls'],
                 'mechanism': mechanisms[category], 'notes': notes.get(name,
                    'Preserve provider security and service-specific object policies.' if category == 'I' else
                    'Primary classification describes data purpose, not permission to broaden grants; child rows inherit authorization through their parent domain record.')})
views = json.loads((evidence / 'CONFIGURATION_07_ANALYTICS_VIEWS.json').read_text(encoding='utf-8-sig'))
for view in views['relations']:
    assert not any(p['schema_usage'] and (p['select'] or p['column_select'] or p['insert'] or p['update'] or p['delete'])
                   for role,p in view['effective'].items() if role in {'anon','authenticated'})
    rows.append({'schema': 'analytics', 'relation': view['table_name'], 'kind': view['kind'], 'classification': 'H',
                 'owner': view['owner'], 'rls_enabled': 'not_applicable_view', 'force_rls': 'not_applicable_view',
                 'mechanism': 'Restricted server analytics role only; API audience authorization; never grant these owner-context projections to browser roles',
                 'notes': 'Materialized contents need restricted read and trusted refresh; base-table RLS is not a materialized-view security boundary.' if view['kind']=='m' else
                          'Existing owner-context view without security_invoker; may use owner privileges on underlying tables. Browser schema/read grants denied. Review before any future tenant-aware RLS rollout.'})
target = evidence / 'CONFIGURATION_07_TABLE_CLASSIFICATION.csv'
with target.open('w', encoding='utf-8', newline='') as output:
    writer = csv.DictWriter(output, fieldnames=rows[0].keys()); writer.writeheader(); writer.writerows(rows)
print(json.dumps({'relations': len(rows), 'tables': sum(r['kind'] in {'r','p'} for r in rows),
                  'classification': dict(Counter(r['classification'] for r in rows))}))
