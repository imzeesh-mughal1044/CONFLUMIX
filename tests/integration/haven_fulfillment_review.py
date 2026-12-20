"""Generate a rollback-only review bundle; run through approved Supabase MCP.

No database connection, credentials or writes are performed by this generator.
The full output begins BEGIN and ends ROLLBACK. Never remove that boundary.
"""
from pathlib import Path


def marketplace_suite(filename, scope, allocation, quantity, stock_sql):
    text = Path(filename).read_text(encoding="utf-8")
    marker = " UPDATE app.donation_claim SET status='cancelled',version=3 WHERE id=claim;"
    extra = f"""
 DECLARE handover uuid;input jsonb; BEGIN
  PERFORM set_config('app.haven_actor',recipient::text,true);
  handover=(app.haven_handover_action('organization',{allocation},'start','{{}}')->>'id')::uuid;
  PERFORM app.haven_handover_action('organization',handover,'propose',jsonb_build_object('version',1,'method','organization_collection','scheduledAt',now()+interval '2 days','location','Synthetic collection site','contact','Synthetic contact'));
  PERFORM set_config('app.haven_actor',donor::text,true);
  PERFORM app.haven_handover_action({scope},handover,'confirm','{{"version":2}}');
  PERFORM app.haven_handover_action({scope},handover,'ready','{{"version":3}}');
  PERFORM set_config('app.haven_actor',recipient::text,true);
  input=jsonb_build_object('version',4,'quantity',{quantity},'requestId',gen_random_uuid(),'confirmed',true);
  PERFORM app.haven_handover_action('organization',handover,'receive',input);
  IF (SELECT quantity_fulfilled FROM app.donation_need WHERE id=need)<>{quantity} OR NOT({stock_sql}) THEN RAISE EXCEPTION 'Marketplace receipt changed already allocated stock'; END IF;
  IF NOT EXISTS(SELECT 1 FROM app.donation_handover WHERE id=handover AND status='completed') THEN RAISE EXCEPTION 'Marketplace receipt did not complete handover';END IF;
  RAISE SQLSTATE 'ZP001' USING MESSAGE='Receipt assertions passed; rollback nested fixtures for original cancellation regression';
 EXCEPTION WHEN SQLSTATE 'ZP001' THEN NULL; END;
"""
    assert marker in text
    return text.replace(marker, extra + marker, 1)


if __name__ == "__main__":
    trove = marketplace_suite("tests/integration/haven_trove_participation_rollback.sql", "'trove'", "allocation", "3", "(SELECT stock_quantity FROM app.product_listing WHERE id=product)=2")
    marker = " PERFORM set_config('app.haven_actor',donor::text,true);\n INSERT INTO app.haven_financial_contribution"
    sponsor_test = """
 DECLARE handover uuid; BEGIN
  PERFORM set_config('app.haven_actor',recipient::text,true);
  handover=(app.haven_handover_action('organization',sponsorship,'start','{}')->>'id')::uuid;
  BEGIN PERFORM app.haven_handover_action('organization',handover,'receive',jsonb_build_object('version',1,'quantity',2,'requestId',gen_random_uuid(),'confirmed',true));RAISE EXCEPTION 'Payment without commercial completion became receipt';EXCEPTION WHEN check_violation THEN NULL;END;
  UPDATE app.sales_order SET status='completed',completed_at=now(),version=version+1 WHERE id=sponsored_order;
  PERFORM app.haven_handover_action('organization',handover,'receive',jsonb_build_object('version',1,'quantity',2,'requestId',gen_random_uuid(),'confirmed',true));
  IF (SELECT quantity_fulfilled FROM app.donation_need WHERE id=need)<>2 OR (SELECT stock_quantity FROM app.product_listing WHERE id=product)<>3 OR app.haven_reserved_need_quantity(need)<>0 THEN RAISE EXCEPTION 'Sponsored receipt duplicated stock or hold';END IF;
  RAISE SQLSTATE 'ZP001';
 EXCEPTION WHEN SQLSTATE 'ZP001' THEN NULL; END;
"""
    assert marker in trove
    trove = trove.replace(marker, sponsor_test + marker, 1)
    relay_sponsor = Path("tests/integration/haven_relay_participation_rollback.sql").read_text(encoding="utf-8")
    marker = " PERFORM set_config('app.haven_actor',donor::text,true);\n UPDATE app.reuse_listing SET defects="
    sponsor_test = """
 DECLARE handover uuid; BEGIN
  PERFORM set_config('app.haven_actor',recipient::text,true);
  handover=(app.haven_handover_action('organization',sponsorship,'start','{}')->>'id')::uuid;
  UPDATE app.reuse_transaction SET status='completed',completed_at=now(),version=version+1 WHERE id=commercial_order;
  BEGIN PERFORM app.haven_handover_action('organization',handover,'receive',jsonb_build_object('version',1,'quantity',1,'requestId',gen_random_uuid(),'confirmed',true));RAISE EXCEPTION 'RELAY commercial inspection bypassed';EXCEPTION WHEN check_violation THEN NULL;END;
  INSERT INTO app.reuse_inspection(transaction_id,category_id,status,outcome,completed_at) VALUES(commercial_order,l.category_id,'completed','accepted',now());
  PERFORM app.haven_handover_action('organization',handover,'receive',jsonb_build_object('version',1,'quantity',1,'requestId',gen_random_uuid(),'confirmed',true));
  IF (SELECT quantity_fulfilled FROM app.donation_need WHERE id=need)<>1 OR (SELECT quantity FROM app.reuse_listing WHERE id=listing)<>4 THEN RAISE EXCEPTION 'Sponsored RELAY stock deducted twice'; END IF;
  RAISE SQLSTATE 'ZP001';
 EXCEPTION WHEN SQLSTATE 'ZP001' THEN NULL; END;
"""
    assert marker in relay_sponsor
    relay_sponsor = relay_sponsor.replace(marker, sponsor_test + marker, 1)
    parts = ["BEGIN;", Path("docs/database/migrations/BE_DON_09_10_HANDOVER_RECEIPTS.sql").read_text(encoding="utf-8"),
             Path("tests/integration/haven_fulfillment_rollback.sql").read_text(encoding="utf-8"),
             trove,
             marketplace_suite("tests/integration/haven_relay_physical_rollback.sql", "CASE WHEN community THEN 'community' ELSE 'reuse' END", "held", "1", "(SELECT quantity FROM app.reuse_listing WHERE id=listing)=CASE WHEN community THEN 1 ELSE 4 END"),
             relay_sponsor,
             "SELECT 'PASS: native, TROVE, professional/community RELAY receipts and existing cancellation/financial/sponsorship rollback regressions' result;", "ROLLBACK;"]
    out = Path(".tmp/haven-final/review-rollback.sql")
    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_text("\n".join(parts), encoding="utf-8")
    print(f"Prepared rollback-only bundle: {out}")
