-- REVIEW COPY ONLY. Lead approval is required before hosted application.
-- Extends existing HAVEN allocation/handover; no payment or commercial shipping mutation.
DO $$ BEGIN
 IF EXISTS(SELECT 1 FROM app.donation_handover) OR EXISTS(SELECT 1 FROM app.donation_need WHERE quantity_fulfilled<>0) THEN
  RAISE EXCEPTION 'Existing fulfillment evidence requires explicit backfill review; migration makes no assumptions';
 END IF;
END $$;
ALTER TABLE app.donation_handover ALTER COLUMN resource_id DROP NOT NULL;
ALTER TABLE app.donation_handover ALTER COLUMN claim_id DROP NOT NULL;
ALTER TABLE app.donation_handover ADD COLUMN sponsorship_id uuid REFERENCES app.haven_sponsorship(id),
 ADD COLUMN need_id uuid REFERENCES app.donation_need(id),
 ADD COLUMN received_quantity numeric(12,3) NOT NULL DEFAULT 0,
 ADD COLUMN scheduled_at timestamptz, ADD COLUMN proposed_by uuid REFERENCES app.app_user(id),
 ADD COLUMN contact_information text NOT NULL DEFAULT '', ADD COLUMN tracking_note text NOT NULL DEFAULT '',
 ADD COLUMN version integer NOT NULL DEFAULT 1,
 ADD CONSTRAINT haven_handover_received CHECK(received_quantity BETWEEN 0 AND quantity),
 ADD CONSTRAINT haven_handover_source CHECK(num_nonnulls(allocation_id,sponsorship_id)=1),
 ADD CONSTRAINT haven_handover_lengths CHECK(length(location_guidance)<=2000 AND length(instructions)<=2000 AND length(contact_information)<=500 AND length(tracking_note)<=500);
CREATE UNIQUE INDEX haven_handover_allocation ON app.donation_handover(allocation_id) WHERE allocation_id IS NOT NULL;
CREATE UNIQUE INDEX haven_handover_sponsorship ON app.donation_handover(sponsorship_id) WHERE sponsorship_id IS NOT NULL;
CREATE INDEX haven_handover_recipient ON app.donation_handover(receiver_user_id,created_at DESC,id);
CREATE INDEX haven_handover_donor ON app.donation_handover(donor_user_id,created_at DESC,id);
ALTER TABLE app.donation_allocation ADD COLUMN received_quantity numeric(12,3) NOT NULL DEFAULT 0 CHECK(received_quantity BETWEEN 0 AND quantity);
ALTER TABLE app.haven_sponsorship_allocation ADD COLUMN received_quantity integer NOT NULL DEFAULT 0 CHECK(received_quantity BETWEEN 0 AND quantity);
CREATE TABLE app.haven_handover_receipt(
 id uuid PRIMARY KEY DEFAULT gen_random_uuid(),handover_id uuid NOT NULL REFERENCES app.donation_handover(id),
 request_id uuid NOT NULL,actor_user_id uuid NOT NULL REFERENCES app.app_user(id),
 quantity numeric(12,3) NOT NULL CHECK(quantity>0),notes text NOT NULL CHECK(length(notes)<=2000),
 condition_notes text NOT NULL CHECK(length(condition_notes)<=2000),received_at timestamptz NOT NULL DEFAULT now(),
 UNIQUE(handover_id,request_id)
);
CREATE INDEX haven_receipt_handover ON app.haven_handover_receipt(handover_id,received_at,id);
ALTER TABLE app.donation_handover ENABLE ROW LEVEL SECURITY;
ALTER TABLE app.donation_handover_event ENABLE ROW LEVEL SECURITY;
ALTER TABLE app.haven_handover_receipt ENABLE ROW LEVEL SECURITY;
REVOKE ALL ON app.donation_handover,app.donation_handover_event,app.haven_handover_receipt FROM PUBLIC,anon,authenticated,conflumix_analytics,conflumix_app;
-- No new direct table privileges. Narrow functions authenticate actual persisted participants.
CREATE FUNCTION app.haven_fulfillment_scope(actor uuid,scope text,donor uuid,receiver uuid,mode text,listing uuid,org uuid)
RETURNS boolean LANGUAGE sql STABLE SECURITY DEFINER SET search_path=pg_catalog,app AS $$
 SELECT actor=nullif(current_setting('app.haven_actor',true),'')::uuid
 AND EXISTS(SELECT 1 FROM app.app_user WHERE id=actor AND status='active')
 AND CASE WHEN scope='organization' THEN actor=receiver AND app.haven_public_organization_eligible(org)
  AND EXISTS(SELECT 1 FROM app.organization_member m JOIN app.haven_organization_profile p ON p.organization_id=m.organization_id
   WHERE m.organization_id=org AND m.user_id=actor AND m.role='owner' AND m.status='active' AND p.completed_at IS NOT NULL)
 WHEN actor=donor THEN CASE scope WHEN 'donor' THEN mode='haven' WHEN 'trove' THEN mode='trove'
  WHEN 'reuse' THEN mode='reuse' AND EXISTS(SELECT 1 FROM app.reuse_listing WHERE id=listing AND owner_user_id IS NULL)
  WHEN 'community' THEN mode='reuse' AND EXISTS(SELECT 1 FROM app.reuse_listing WHERE id=listing AND owner_user_id=actor)
  ELSE false END ELSE false END
$$;
REVOKE ALL ON FUNCTION app.haven_fulfillment_scope(uuid,text,uuid,uuid,text,uuid,uuid) FROM PUBLIC,anon,authenticated,conflumix_analytics,conflumix_app;

-- Current allocation grain, not event joins. Unstarted eligible allocations remain visible.
CREATE FUNCTION app.haven_handover_records(scope text) RETURNS SETOF jsonb LANGUAGE sql STABLE SECURITY DEFINER SET search_path=pg_catalog,app AS $$
 WITH sources AS (
 SELECT a.id allocation_id,NULL::uuid sponsorship_id,a.need_id,c.id claim_id,c.source_mode mode,c.reuse_listing_id,
 c.source_owner_user_id donor,c.claimant_user_id receiver,c.organization_id org,a.quantity,a.allocated_at start_at,
 coalesce(c.consent_snapshot->>'title','Donated resource') title,c.consent_snapshot disclosure,c.unit,
 NULL::uuid order_id,NULL::uuid transaction_id,NULL::text commercial_state,NULL::text inspection_state
 FROM app.donation_allocation a JOIN app.donation_claim c ON c.id=a.claim_id WHERE a.status IN ('reserved','handed_over') OR EXISTS(SELECT 1 FROM app.donation_handover kept WHERE kept.allocation_id=a.id)
 UNION ALL
 SELECT NULL,s.id,s.need_id,NULL,s.mode,CASE WHEN s.mode='reuse' THEN s.listing_id END,
 coalesce(sp.user_id,rlseller.user_id),s.recipient_user_id,s.organization_id,s.quantity,s.created_at,
 coalesce(p.title,rl.title),jsonb_build_object('condition',rl.condition,'description',rl.description),n.unit,s.order_id,s.reuse_transaction_id,
 coalesce(o.status,t.status),(SELECT i.outcome FROM app.reuse_inspection i WHERE i.transaction_id=t.id AND i.status='completed' AND i.completed_at IS NOT NULL)
 FROM app.haven_sponsorship s JOIN app.haven_sponsorship_allocation sa ON sa.sponsorship_id=s.id
 JOIN app.donation_need n ON n.id=s.need_id LEFT JOIN app.product_listing p ON s.mode='trove' AND p.id=s.listing_id
 LEFT JOIN app.seller_profile sp ON sp.id=p.seller_profile_id LEFT JOIN app.reuse_listing rl ON s.mode='reuse' AND rl.id=s.listing_id
 LEFT JOIN app.seller_profile rlseller ON rlseller.id=rl.seller_profile_id
 LEFT JOIN app.sales_order o ON o.id=s.order_id LEFT JOIN app.reuse_transaction t ON t.id=s.reuse_transaction_id
 WHERE s.state='sandbox_confirmed' AND sa.state='funded' OR EXISTS(SELECT 1 FROM app.donation_handover kept WHERE kept.sponsorship_id=s.id)
 )
 SELECT jsonb_build_object('id',coalesce(h.id,x.allocation_id,x.sponsorship_id),'started',h.id IS NOT NULL,
 'allocationId',x.allocation_id,'sponsorshipId',x.sponsorship_id,'claimId',x.claim_id,'needId',x.need_id,
 'sourceMode',x.mode,'title',x.title,'needTitle',n.title,'unit',x.unit,'quantity',x.quantity,
 'receivedQuantity',coalesce(h.received_quantity,0),'outstandingQuantity',CASE WHEN h.status='cancelled' THEN 0 ELSE x.quantity-coalesce(h.received_quantity,0) END,
 'donorId',x.donor,'recipientId',x.receiver,'organizationId',org.id,'organization',org.name,'status',coalesce(h.status,'pending_scheduling'),
 'version',coalesce(h.version,0),'method',h.method,'scheduledAt',h.scheduled_at,'proposedBy',h.proposed_by,
 'location',h.location_guidance,'contact',h.contact_information,'instructions',h.instructions,'tracking',h.tracking_note,
 'issue',h.issue_summary,'createdAt',coalesce(h.created_at,x.start_at),'completedAt',h.completed_at,'disclosure',x.disclosure,
 'orderId',x.order_id,'transactionId',x.transaction_id,'commercialState',x.commercial_state,'inspectionState',x.inspection_state,
 'events',coalesce((SELECT jsonb_agg(jsonb_build_object('id',e.id,'status',e.to_status,'detail',e.detail,'at',e.occurred_at) ORDER BY e.occurred_at,e.id) FROM app.donation_handover_event e WHERE e.handover_id=h.id),'[]'::jsonb),
 'receipts',coalesce((SELECT jsonb_agg(jsonb_build_object('id',r.id,'quantity',r.quantity,'notes',r.notes,'conditionNotes',r.condition_notes,'at',r.received_at) ORDER BY r.received_at,r.id) FROM app.haven_handover_receipt r WHERE r.handover_id=h.id),'[]'::jsonb))
 FROM sources x JOIN app.donation_need n ON n.id=x.need_id JOIN app.organization org ON org.id=x.org
 LEFT JOIN app.donation_handover h ON h.allocation_id=x.allocation_id OR h.sponsorship_id=x.sponsorship_id
 WHERE app.haven_fulfillment_scope(nullif(current_setting('app.haven_actor',true),'')::uuid,scope,x.donor,x.receiver,x.mode,x.reuse_listing_id,x.org)
 ORDER BY coalesce(h.created_at,x.start_at) DESC,coalesce(h.id,x.allocation_id,x.sponsorship_id) LIMIT 1001
$$;
REVOKE ALL ON FUNCTION app.haven_handover_records(text) FROM PUBLIC,anon,authenticated,conflumix_analytics;
GRANT EXECUTE ON FUNCTION app.haven_handover_records(text) TO conflumix_app;

-- Single serialized mutation boundary. Caller cannot write receipt/allocation/need counters.
CREATE FUNCTION app.haven_handover_action(scope text,record uuid,operation text,input jsonb) RETURNS jsonb
LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,app AS $$
DECLARE actor uuid:=nullif(current_setting('app.haven_actor',true),'')::uuid;
 row jsonb;h app.donation_handover%ROWTYPE;old_state text;qty numeric;req uuid;existing app.haven_handover_receipt%ROWTYPE;
 needrow app.donation_need%ROWTYPE;allocation app.donation_allocation%ROWTYPE;target uuid;next_state text;event_id uuid:=gen_random_uuid();
BEGIN
 IF actor IS NULL OR NOT EXISTS(SELECT 1 FROM app.app_user WHERE id=actor AND status='active') THEN RAISE EXCEPTION 'Active account required' USING ERRCODE='42501'; END IF;
 IF operation NOT IN ('start','propose','confirm','ready','dispatch','receive','issue','resolve','cancel') OR octet_length(input::text)>12000 THEN RAISE EXCEPTION 'Invalid handover operation' USING ERRCODE='23514'; END IF;
 -- Serialize every operation for the same source, including first creation and idempotent receipt.
 PERFORM pg_advisory_xact_lock(hashtextextended(record::text,731));
 SELECT value INTO row FROM app.haven_handover_records(scope) value WHERE (value->>'id')::uuid=record OR operation='start' AND record IN ((value->>'allocationId')::uuid,(value->>'sponsorshipId')::uuid);
 IF row IS NULL THEN RAISE EXCEPTION 'Handover not available in this workspace' USING ERRCODE='42501'; END IF;
 IF NOT app.haven_public_organization_eligible((row->>'organizationId')::uuid) THEN RAISE EXCEPTION 'Organization access restricted' USING ERRCODE='42501'; END IF;
 IF operation='start' THEN
  IF (row->>'started')::boolean THEN RETURN jsonb_build_object('id',row->>'id','replayed',true); END IF;
  -- Lock source then need in the same order as allocation creation.
  IF row->>'allocationId' IS NOT NULL THEN
   SELECT * INTO allocation FROM app.donation_allocation WHERE id=(row->>'allocationId')::uuid FOR UPDATE;
   IF allocation.status<>'reserved' THEN RAISE EXCEPTION 'Allocation changed' USING ERRCODE='23514'; END IF;
  END IF;
  SELECT * INTO needrow FROM app.donation_need WHERE id=(row->>'needId')::uuid FOR UPDATE;
  INSERT INTO app.donation_handover(allocation_id,sponsorship_id,claim_id,resource_id,need_id,donor_user_id,receiver_user_id,organization_id,quantity,method)
   VALUES((row->>'allocationId')::uuid,(row->>'sponsorshipId')::uuid,(row->>'claimId')::uuid,allocation.resource_id,needrow.id,
   (row->>'donorId')::uuid,(row->>'recipientId')::uuid,needrow.organization_id,(row->>'quantity')::numeric,'unarranged') RETURNING * INTO h;
  old_state=NULL;next_state=CASE WHEN h.sponsorship_id IS NOT NULL THEN 'awaiting_confirmation' ELSE 'pending_scheduling' END; UPDATE app.donation_handover SET status=next_state,method=CASE WHEN sponsorship_id IS NOT NULL THEN 'commercial_delivery' ELSE method END WHERE id=h.id;
 ELSE
  SELECT * INTO h FROM app.donation_handover WHERE id=record FOR UPDATE;
  IF h.id IS NULL THEN RAISE EXCEPTION 'Start arrangement first' USING ERRCODE='23514'; END IF;
  IF operation='receive' THEN
   req=(input->>'requestId')::uuid;
   SELECT * INTO existing FROM app.haven_handover_receipt WHERE handover_id=h.id AND request_id=req;
   IF existing.id IS NOT NULL THEN
    IF existing.actor_user_id<>actor OR existing.quantity<>(input->>'quantity')::numeric OR existing.notes<>coalesce(input->>'notes','') OR existing.condition_notes<>coalesce(input->>'conditionNotes','') THEN RAISE EXCEPTION 'Receipt key reused with different details' USING ERRCODE='23514'; END IF;
    RETURN jsonb_build_object('id',h.id,'replayed',true);
   END IF;
  END IF;
  IF (input->>'version')::integer IS DISTINCT FROM h.version OR h.status IN ('completed','cancelled') THEN RAISE EXCEPTION 'Reload the current handover' USING ERRCODE='23514'; END IF;
  old_state=h.status;next_state=h.status;
  IF operation='propose' THEN
   IF input->>'method' IS NULL OR input->>'method' NOT IN ('organization_collection','contributor_dropoff','delivery') OR coalesce(length(btrim(input->>'location')),0)<3 OR coalesce(length(btrim(input->>'contact')),0)<3 OR input->>'scheduledAt' IS NULL OR (input->>'scheduledAt')::timestamptz<=now() THEN RAISE EXCEPTION 'Confirm method, future time, location and contact' USING ERRCODE='23514'; END IF;
   IF h.status NOT IN ('pending_scheduling','time_proposed','time_confirmed','ready') OR h.received_quantity>0 OR h.sponsorship_id IS NOT NULL THEN RAISE EXCEPTION 'Commercial shipping uses the existing order; dispatched/received arrangements cannot be rewritten' USING ERRCODE='23514'; END IF;
   IF row->>'sourceMode'='reuse' AND EXISTS(SELECT 1 FROM app.donation_claim c JOIN app.reuse_listing l ON l.id=c.reuse_listing_id WHERE c.id=h.claim_id AND l.owner_user_id IS NOT NULL) AND input->>'method'='delivery' THEN RAISE EXCEPTION 'Community handover is noncommercial collection or drop-off' USING ERRCODE='23514'; END IF;
   h.method=input->>'method';h.scheduled_at=(input->>'scheduledAt')::timestamptz;h.proposed_by=actor;
   h.location_guidance=input->>'location';h.contact_information=input->>'contact';h.instructions=coalesce(input->>'notes','');h.proposed_at=now();h.confirmed_at=NULL;next_state='time_proposed';
  ELSIF operation='confirm' THEN
   IF h.status<>'time_proposed' OR h.proposed_by=actor OR h.scheduled_at<=now() THEN RAISE EXCEPTION 'The other participant confirms the current future arrangement' USING ERRCODE='23514'; END IF;
   h.confirmed_at=now();next_state='time_confirmed';
  ELSIF operation IN ('ready','dispatch') THEN
   IF actor<>h.donor_user_id OR h.sponsorship_id IS NOT NULL OR (operation='ready' AND h.status<>'time_confirmed') OR (operation='dispatch' AND h.status<>'ready') THEN RAISE EXCEPTION 'Contributor action not available' USING ERRCODE='42501'; END IF;
   next_state=CASE WHEN operation='ready' THEN 'ready' ELSE 'awaiting_confirmation' END;
   h.tracking_note=coalesce(input->>'notes','');
  ELSIF operation='receive' THEN
   IF actor<>h.receiver_user_id OR scope<>'organization' OR h.status NOT IN ('ready','awaiting_confirmation') OR input->>'confirmed' IS DISTINCT FROM 'true' OR req IS NULL THEN RAISE EXCEPTION 'Explicit recipient receipt required' USING ERRCODE='42501'; END IF;
   qty=(input->>'quantity')::numeric;
   IF qty IS NULL OR qty<=0 OR qty<>round(qty,3) OR h.received_quantity+qty>h.quantity THEN RAISE EXCEPTION 'Invalid or excessive receipt quantity' USING ERRCODE='23514'; END IF;
   IF row->>'sourceMode'<>'haven' AND qty<>trunc(qty) THEN RAISE EXCEPTION 'Marketplace items require whole units' USING ERRCODE='23514'; END IF;
   IF h.sponsorship_id IS NOT NULL THEN
    -- No second commercial engine: existing seller dispatch and commercial inspection are prerequisites.
    IF row->>'commercialState' IS DISTINCT FROM 'completed' OR row->>'sourceMode'='reuse' AND row->>'inspectionState' IS DISTINCT FROM 'accepted' THEN RAISE EXCEPTION 'Complete the existing commercial delivery and required RELAY inspection first' USING ERRCODE='23514'; END IF;
   END IF;
   SELECT * INTO needrow FROM app.donation_need WHERE id=h.need_id FOR UPDATE;
   IF needrow.requester_user_id<>actor OR needrow.organization_id<>h.organization_id OR needrow.status NOT IN ('published','approved','matched','allocated','paused') OR needrow.quantity_fulfilled+qty>needrow.quantity_required THEN RAISE EXCEPTION 'Need is not eligible for this receipt' USING ERRCODE='23514'; END IF;
   INSERT INTO app.haven_handover_receipt(handover_id,request_id,actor_user_id,quantity,notes,condition_notes) VALUES(h.id,req,actor,qty,coalesce(input->>'notes',''),coalesce(input->>'conditionNotes',''));
   h.received_quantity=h.received_quantity+qty;next_state=CASE WHEN h.received_quantity=h.quantity THEN 'completed' ELSE 'awaiting_confirmation' END;
   IF next_state='completed' THEN h.completed_at=now(); END IF;
   PERFORM set_config('app.haven_receipt_write',h.id::text,true);
   IF h.allocation_id IS NOT NULL THEN UPDATE app.donation_allocation SET received_quantity=h.received_quantity,status=CASE WHEN next_state='completed' THEN 'handed_over' ELSE status END WHERE id=h.allocation_id;
   ELSE UPDATE app.haven_sponsorship_allocation SET received_quantity=h.received_quantity::integer WHERE sponsorship_id=h.sponsorship_id; END IF;
   IF next_state='completed' AND h.claim_id IS NOT NULL THEN UPDATE app.donation_claim SET status='completed',version=version+1,updated_at=now() WHERE id=h.claim_id; END IF;
   UPDATE app.donation_need SET quantity_fulfilled=quantity_fulfilled+qty,status=CASE WHEN quantity_fulfilled+qty=quantity_required THEN 'fulfilled' ELSE status END,version=version+1 WHERE id=h.need_id;
   PERFORM set_config('app.haven_receipt_write','',true);
  ELSIF operation='issue' THEN
   IF coalesce(length(btrim(input->>'notes')),0)<10 THEN RAISE EXCEPTION 'Describe the discrepancy' USING ERRCODE='23514'; END IF;
   h.issue_summary=input->>'notes';next_state='issue_reported';
  ELSIF operation='resolve' THEN
   IF actor<>h.receiver_user_id OR h.status<>'issue_reported' OR coalesce(length(btrim(input->>'notes')),0)<10 THEN RAISE EXCEPTION 'Recipient must record an agreed resolution' USING ERRCODE='42501'; END IF;
   next_state=CASE WHEN h.sponsorship_id IS NOT NULL THEN 'awaiting_confirmation' ELSE 'pending_scheduling' END;
  ELSIF operation='cancel' THEN
   IF h.sponsorship_id IS NOT NULL THEN RAISE EXCEPTION 'Commercial cancellation/refund must use the existing order procedure' USING ERRCODE='23514'; END IF;
   IF h.status IN ('awaiting_confirmation','issue_reported') AND actor<>h.receiver_user_id THEN RAISE EXCEPTION 'Recipient resolves dispatched outstanding quantities' USING ERRCODE='42501'; END IF;
   PERFORM set_config('app.haven_handover_cancel',h.id::text,true);
   UPDATE app.donation_claim SET status='cancelled',version=version+1,updated_at=now() WHERE id=h.claim_id;
   UPDATE app.donation_allocation SET status='cancelled' WHERE id=h.allocation_id AND status='reserved';
   PERFORM set_config('app.haven_handover_cancel','',true);
   next_state='cancelled';
  END IF;
  UPDATE app.donation_handover SET method=h.method,scheduled_at=h.scheduled_at,proposed_by=h.proposed_by,location_guidance=h.location_guidance,
   contact_information=h.contact_information,instructions=h.instructions,proposed_at=h.proposed_at,confirmed_at=h.confirmed_at,
   tracking_note=h.tracking_note,issue_summary=h.issue_summary,received_quantity=h.received_quantity,completed_at=h.completed_at,
   status=next_state,version=version+1,updated_at=now() WHERE id=h.id RETURNING * INTO h;
 END IF;
 INSERT INTO app.donation_handover_event(id,handover_id,from_status,to_status,actor_user_id,detail)
 VALUES(event_id,h.id,old_state,next_state,actor,operation||CASE WHEN operation='receive' THEN ': '||qty::text||' received' ELSE ': '||left(coalesce(input->>'notes',''),2000) END);
 target=CASE WHEN actor=h.donor_user_id THEN h.receiver_user_id ELSE h.donor_user_id END;
 INSERT INTO app.notification(recipient_user_id,type_code,title,body,entity_type,entity_id,deep_link,mode,dedupe_key)
 VALUES(target,'haven_handover_updated','HAVEN handover updated','Review the authorized handover history. Receipt, payment and delivery remain distinct.','donation_handover',h.id,
 CASE WHEN target=h.receiver_user_id THEN '/dashboard/donations/handovers?handoverId='||h.id ELSE CASE WHEN row->>'sourceMode'='trove' THEN '/dashboard/new-products/haven' WHEN row->>'sourceMode'='reuse' THEN CASE WHEN EXISTS(SELECT 1 FROM app.donation_claim c JOIN app.reuse_listing l ON l.id=c.reuse_listing_id WHERE c.id=h.claim_id AND l.owner_user_id IS NOT NULL) THEN '/account/reuse/listings/haven' ELSE '/dashboard/reuse/haven' END ELSE '/account/donations/contributions' END||'?tab=handovers&handoverId='||h.id END,'haven','haven:handover:'||event_id)
 ON CONFLICT(recipient_user_id,dedupe_key) WHERE dedupe_key IS NOT NULL DO NOTHING;
 RETURN jsonb_build_object('id',h.id,'status',next_state,'version',h.version);
END $$;
REVOKE ALL ON FUNCTION app.haven_handover_action(text,uuid,text,jsonb) FROM PUBLIC,anon,authenticated,conflumix_analytics;
GRANT EXECUTE ON FUNCTION app.haven_handover_action(text,uuid,text,jsonb) TO conflumix_app;
INSERT INTO ref.notification_type(code,label) VALUES('haven_handover_updated','HAVEN handover updated') ON CONFLICT DO NOTHING;

CREATE OR REPLACE FUNCTION app.haven_allocation_inventory() RETURNS trigger LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,app AS $$
DECLARE delta numeric;
BEGIN
 IF TG_OP='INSERT' THEN delta=-NEW.quantity;
 ELSIF OLD.status='reserved' AND NEW.status='cancelled' THEN delta=NEW.quantity-NEW.received_quantity;
 ELSE RETURN NEW; END IF;
 IF delta=0 THEN RETURN NEW; END IF;
 PERFORM set_config('app.haven_allocation_write',NEW.id::text,true);
 IF NEW.source_mode='haven' THEN
  UPDATE app.donation_resource SET available_quantity=available_quantity+delta,version=version+1,updated_at=now()
   WHERE id=NEW.resource_id AND available_quantity+delta>=0 AND available_quantity+delta<=total_quantity;
 ELSIF NEW.source_mode='trove' AND NEW.variant_id IS NOT NULL THEN
  UPDATE app.listing_variant SET stock_quantity=stock_quantity+delta::integer,updated_at=now() WHERE id=NEW.variant_id AND stock_quantity+delta>=0;
 ELSIF NEW.source_mode='trove' THEN
  UPDATE app.product_listing SET stock_quantity=stock_quantity+delta::integer,version=version+1,updated_at=now() WHERE id=NEW.trove_listing_id AND stock_quantity+delta>=0;
 ELSIF NEW.source_mode='reuse' AND EXISTS(SELECT 1 FROM app.reuse_listing WHERE id=NEW.reuse_listing_id AND owner_user_id IS NOT NULL) THEN
  -- Community identity is an indivisible item, not a commercial stock counter.
  UPDATE app.reuse_listing SET status=CASE WHEN delta<0 THEN 'reserved' ELSE 'active' END,version=version+1,updated_at=now()
   WHERE id=NEW.reuse_listing_id AND owner_user_id IS NOT NULL AND quantity=1 AND abs(delta)=1
   AND ((delta<0 AND status='active' AND availability='available') OR (delta>0 AND status='reserved'))
   AND NOT EXISTS(SELECT 1 FROM app.reuse_reservation WHERE listing_id=NEW.reuse_listing_id AND status='active');
 ELSE
  UPDATE app.reuse_listing SET quantity=quantity+delta::integer,
   status=CASE WHEN quantity+delta=0 THEN 'reserved' WHEN status='reserved' AND NOT EXISTS(SELECT 1 FROM app.reuse_reservation WHERE listing_id=NEW.reuse_listing_id AND status='active') THEN 'active' ELSE status END,
   version=version+1,updated_at=now() WHERE id=NEW.reuse_listing_id AND quantity+delta>=0;
 END IF;
 IF NOT FOUND THEN RAISE EXCEPTION 'Source quantity changed; no allocation saved' USING ERRCODE='23514'; END IF;
 PERFORM set_config('app.haven_allocation_write','',true);
 RETURN NEW;
END $$;

REVOKE ALL ON FUNCTION app.haven_allocation_inventory() FROM PUBLIC,anon,authenticated,conflumix_app;

CREATE OR REPLACE FUNCTION app.haven_need_allocation_guard() RETURNS trigger LANGUAGE plpgsql
 SECURITY DEFINER SET search_path=pg_catalog,app AS $$
DECLARE c app.donation_claim%ROWTYPE; n app.donation_need%ROWTYPE; actor uuid:=nullif(current_setting('app.haven_actor',true),'')::uuid;
 available numeric; held numeric; owner_id uuid;
BEGIN
 IF TG_OP='UPDATE' AND nullif(current_setting('app.haven_receipt_write',true),'') IS NOT NULL THEN
  IF NEW.received_quantity<>(SELECT coalesce(sum(r.quantity),0) FROM app.haven_handover_receipt r JOIN app.donation_handover h ON h.id=r.handover_id WHERE h.allocation_id=OLD.id)
   OR OLD.status<>'reserved' OR NEW.status NOT IN ('reserved','handed_over')
   OR NEW.status='handed_over' AND NEW.received_quantity<>NEW.quantity
   OR (to_jsonb(NEW)-ARRAY['received_quantity','status']) IS DISTINCT FROM (to_jsonb(OLD)-ARRAY['received_quantity','status'])
   THEN RAISE EXCEPTION 'Receipt ledger does not authorize allocation update' USING ERRCODE='23514'; END IF;
  RETURN NEW;
 END IF;
 SELECT * INTO c FROM app.donation_claim WHERE id=NEW.claim_id;
 IF NOT FOUND OR c.created_by_user_id IS NULL OR actor IS NULL OR NOT EXISTS(SELECT 1 FROM app.app_user WHERE id=actor AND status='active')
  THEN RAISE EXCEPTION 'Authorized current claim required' USING ERRCODE='42501'; END IF;
 IF TG_OP='UPDATE' THEN
  IF (NEW.claim_id,NEW.resource_id,NEW.need_id,NEW.quantity,NEW.source_mode,NEW.trove_listing_id,NEW.variant_id,NEW.reuse_listing_id,NEW.allocated_by,NEW.allocated_at)
   IS DISTINCT FROM (OLD.claim_id,OLD.resource_id,OLD.need_id,OLD.quantity,OLD.source_mode,OLD.trove_listing_id,OLD.variant_id,OLD.reuse_listing_id,OLD.allocated_by,OLD.allocated_at)
   OR OLD.status<>'reserved' OR NEW.status<>'cancelled' OR c.status<>'cancelled'
   OR actor NOT IN (c.source_owner_user_id,c.claimant_user_id,c.created_by_user_id)
   THEN RAISE EXCEPTION 'Invalid allocation release' USING ERRCODE='23514'; END IF;
  NEW.released_at=now(); RETURN NEW;
 END IF;
 IF c.status<>'approved' OR c.approved_quantity IS NULL OR NEW.quantity<>c.approved_quantity OR NEW.status<>'reserved'
  OR actor<>(CASE WHEN c.direction='resource_claim' THEN c.source_owner_user_id ELSE c.claimant_user_id END)
  THEN RAISE EXCEPTION 'Reviewed allocation required' USING ERRCODE='42501'; END IF;
 IF c.source_mode='haven' THEN
  SELECT available_quantity,donor_user_id INTO available,owner_id FROM app.donation_resource WHERE id=c.resource_id
   AND status='active' AND availability IN ('available','limited') AND published_at IS NOT NULL FOR UPDATE;
 ELSIF c.source_mode='trove' THEN
  SELECT p.stock_quantity,s.user_id INTO available,owner_id FROM app.product_listing p JOIN app.seller_profile s ON s.id=p.seller_profile_id
   WHERE p.id=c.trove_listing_id AND p.status='published' AND p.currency='PKR' AND p.published_at IS NOT NULL FOR UPDATE OF p;
  IF c.variant_id IS NOT NULL THEN SELECT stock_quantity INTO available FROM app.listing_variant WHERE id=c.variant_id AND listing_id=c.trove_listing_id AND is_active FOR UPDATE; END IF;
 ELSE
  SELECT l.quantity,coalesce(l.owner_user_id,s.user_id) INTO available,owner_id FROM app.reuse_listing l LEFT JOIN app.seller_profile s ON s.id=l.seller_profile_id
   WHERE l.id=c.reuse_listing_id AND l.status='active' AND l.availability='available' AND l.published_at IS NOT NULL FOR UPDATE OF l;
  IF EXISTS(SELECT 1 FROM app.reuse_reservation WHERE listing_id=c.reuse_listing_id AND status='active') THEN available=0; END IF;
 END IF;
 IF available IS NULL OR owner_id<>c.source_owner_user_id OR available<NEW.quantity
  OR c.source_mode<>'haven' AND NEW.quantity<>trunc(NEW.quantity)
  OR NOT EXISTS(SELECT 1 FROM app.app_user WHERE id=owner_id AND status='active')
  THEN RAISE EXCEPTION 'Source ownership or available quantity changed' USING ERRCODE='23514'; END IF;
 SELECT * INTO n FROM app.donation_need WHERE id=c.need_id FOR UPDATE;
 IF NOT FOUND OR n.organization_id<>c.organization_id OR n.status NOT IN ('published','approved','matched','allocated')
  OR NOT app.haven_public_organization_eligible(n.organization_id) OR n.unit<>c.unit OR n.category_id<>c.category_id
  THEN RAISE EXCEPTION 'Need is not eligible for allocation' USING ERRCODE='23514'; END IF;
 held=app.haven_reserved_need_quantity(n.id);
 IF n.quantity_fulfilled+held+NEW.quantity>n.quantity_required THEN RAISE EXCEPTION 'Need over-allocation' USING ERRCODE='23514'; END IF;
 NEW.resource_id=c.resource_id;NEW.need_id=c.need_id;NEW.source_mode=c.source_mode;
 NEW.trove_listing_id=c.trove_listing_id;NEW.variant_id=c.variant_id;NEW.reuse_listing_id=c.reuse_listing_id;
 NEW.allocated_by=actor;NEW.allocated_at=now();NEW.released_at=NULL;
 RETURN NEW;
END $$;

REVOKE ALL ON FUNCTION app.haven_need_allocation_guard() FROM PUBLIC,anon,authenticated,conflumix_app;

CREATE OR REPLACE FUNCTION app.haven_need_guard() RETURNS trigger LANGUAGE plpgsql SECURITY INVOKER SET search_path=pg_catalog,app AS $$
BEGIN
 IF TG_OP='UPDATE' AND nullif(current_setting('app.haven_receipt_write',true),'') IS NOT NULL THEN
  IF NEW.quantity_fulfilled<>(SELECT coalesce(sum(r.quantity),0) FROM app.haven_handover_receipt r JOIN app.donation_handover h ON h.id=r.handover_id WHERE h.need_id=OLD.id)
   OR NEW.quantity_fulfilled<=OLD.quantity_fulfilled OR NEW.quantity_fulfilled>OLD.quantity_required OR NEW.version<>OLD.version+1
   OR NEW.status<>(CASE WHEN NEW.quantity_fulfilled=NEW.quantity_required THEN 'fulfilled' ELSE OLD.status END)
   OR (to_jsonb(NEW)-ARRAY['quantity_fulfilled','version','status','updated_at']) IS DISTINCT FROM (to_jsonb(OLD)-ARRAY['quantity_fulfilled','version','status','updated_at'])
   THEN RAISE EXCEPTION 'Receipt ledger does not authorize need fulfillment' USING ERRCODE='23514'; END IF;
  RETURN NEW;
 END IF;
 IF TG_OP='INSERT' THEN
  IF NEW.quantity_fulfilled<>0 OR NEW.approved_by IS NOT NULL OR NEW.approved_at IS NOT NULL OR NEW.status NOT IN ('draft','published') OR NEW.client_request_id IS NULL OR NEW.organization_id IS NULL OR NEW.version<>1 THEN RAISE EXCEPTION 'Invalid initial need state' USING ERRCODE='23514'; END IF;
 ELSE
  IF NEW.version<>OLD.version+1 OR NEW.status<>OLD.status AND NOT (
    OLD.status='draft' AND NEW.status IN ('published','cancelled') OR
    OLD.status IN ('published','approved','matched','allocated') AND NEW.status IN ('paused','closed','cancelled') OR
    OLD.status='paused' AND NEW.status IN ('published','closed','cancelled')) THEN RAISE EXCEPTION 'Invalid need transition/version' USING ERRCODE='23514'; END IF;
  IF OLD.status IN ('fulfilled','closed','cancelled','rejected') THEN RAISE EXCEPTION 'Need is terminal' USING ERRCODE='23514'; END IF;
  IF EXISTS(SELECT 1 FROM app.donation_allocation a WHERE a.need_id=OLD.id AND a.status IN ('reserved','handed_over')) THEN
   IF NEW.category_id<>OLD.category_id OR NEW.unit<>OLD.unit OR NEW.quantity_required<>OLD.quantity_required OR NEW.attributes<>OLD.attributes OR NEW.accepted_modes<>OLD.accepted_modes OR NEW.acceptable_conditions<>OLD.acceptable_conditions OR NEW.status IN ('closed','cancelled') THEN RAISE EXCEPTION 'Existing contributions require a later allocation resolution workflow' USING ERRCODE='23514'; END IF;
  END IF;
 END IF;
 IF NEW.status='published' AND (length(btrim(NEW.title))<5 OR length(btrim(NEW.description))<20 OR length(btrim(NEW.intended_use))<15 OR NEW.locality_id IS NULL OR length(btrim(NEW.unit))=0 OR length(btrim(NEW.cause))<3 OR length(btrim(NEW.resource_name))<2 OR length(btrim(NEW.beneficiaries))<3 OR length(btrim(NEW.handover_requirement))<3 OR NEW.needed_by<CURRENT_DATE OR NEW.urgency='urgent' AND length(btrim(NEW.urgency_context))<15) THEN RAISE EXCEPTION 'Publication information incomplete' USING ERRCODE='23514'; END IF;
 IF NEW.status='published' THEN NEW.published_at=coalesce(NEW.published_at,now()); END IF;
 RETURN NEW;
END $$;

REVOKE ALL ON FUNCTION app.haven_need_guard() FROM PUBLIC,anon,authenticated;

CREATE OR REPLACE FUNCTION app.haven_resource_guard() RETURNS trigger LANGUAGE plpgsql
 SECURITY INVOKER SET search_path=pg_catalog,app AS $$
DECLARE allocation app.donation_allocation%ROWTYPE; delta numeric;
BEGIN
 IF TG_OP='UPDATE' AND pg_trigger_depth()>1 AND nullif(current_setting('app.haven_allocation_write',true),'') IS NOT NULL THEN
  SELECT * INTO allocation FROM app.donation_allocation WHERE id=nullif(current_setting('app.haven_allocation_write',true),'')::uuid
   AND resource_id=OLD.id AND source_mode='haven';
  IF NOT FOUND THEN RAISE EXCEPTION 'Allocation context is invalid' USING ERRCODE='23514'; END IF;
  delta=CASE WHEN allocation.status='reserved' THEN -allocation.quantity WHEN allocation.status='cancelled' AND allocation.released_at IS NOT NULL THEN allocation.quantity-allocation.received_quantity ELSE NULL END;
  IF delta IS NULL OR NEW.available_quantity<>OLD.available_quantity+delta OR NEW.available_quantity<0 OR NEW.available_quantity>OLD.total_quantity
   OR NEW.version<>OLD.version+1 OR (to_jsonb(NEW)-ARRAY['available_quantity','version','updated_at']) IS DISTINCT FROM (to_jsonb(OLD)-ARRAY['available_quantity','version','updated_at'])
   THEN RAISE EXCEPTION 'Allocation cannot change resource semantics' USING ERRCODE='23514'; END IF;
  RETURN NEW;
 END IF;
 IF TG_OP='INSERT' THEN
  IF NEW.client_request_id IS NULL OR NEW.version<>1 OR NEW.status NOT IN ('draft','active') OR NEW.available_quantity<>NEW.total_quantity OR NEW.donor_type<>'individual' OR NEW.item_id IS NOT NULL OR NEW.donor_organization_id IS NOT NULL THEN RAISE EXCEPTION 'Invalid initial resource state' USING ERRCODE='23514'; END IF;
 ELSE
  IF NEW.version<>OLD.version+1 OR OLD.status NOT IN ('draft','active') OR NEW.status NOT IN ('draft','active','archived') OR OLD.status='active' AND NEW.status='draft' THEN RAISE EXCEPTION 'Invalid resource transition/version' USING ERRCODE='23514'; END IF;
  IF OLD.total_quantity<>OLD.available_quantity OR EXISTS(SELECT 1 FROM app.donation_claim c WHERE c.resource_id=OLD.id AND c.status IN ('pending','approved','completed')) OR EXISTS(SELECT 1 FROM app.donation_allocation a WHERE a.resource_id=OLD.id AND a.status IN ('reserved','handed_over')) THEN
   RAISE EXCEPTION 'Resource has linked commitments' USING ERRCODE='23514';
  END IF;
 END IF;
 IF NEW.status='active' AND (length(btrim(NEW.title))<5 OR length(btrim(NEW.description))<20 OR NEW.locality_id IS NULL OR length(btrim(coalesce(NEW.handover_method,'')))<3 OR NEW.available_quantity<=0) THEN RAISE EXCEPTION 'Publication information incomplete' USING ERRCODE='23514'; END IF;
 IF NEW.status='active' THEN NEW.published_at=coalesce(NEW.published_at,now()); END IF;
 RETURN NEW;
END $$;

REVOKE ALL ON FUNCTION app.haven_resource_guard() FROM PUBLIC,anon,authenticated;

CREATE OR REPLACE FUNCTION app.haven_reserved_need_quantity(need uuid) RETURNS numeric LANGUAGE sql STABLE
 SECURITY DEFINER SET search_path=pg_catalog,app AS $$
 SELECT CASE WHEN EXISTS(SELECT 1 FROM app.donation_need n WHERE n.id=need AND
 (app.haven_public_organization_eligible(n.organization_id) OR n.requester_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid))
 THEN (SELECT coalesce(sum(quantity-received_quantity),0) FROM app.donation_allocation WHERE need_id=need AND status='reserved')+
 (SELECT coalesce(sum(quantity-received_quantity),0) FROM app.haven_sponsorship_allocation WHERE need_id=need AND state IN ('reserved','funded')) ELSE 0 END
$$;
REVOKE ALL ON FUNCTION app.haven_reserved_need_quantity(uuid) FROM PUBLIC,anon,authenticated,conflumix_analytics;
GRANT EXECUTE ON FUNCTION app.haven_reserved_need_quantity(uuid) TO conflumix_app;

-- Analytics exports contain no contact/address/task/compensation fields.
CREATE FUNCTION app.haven_impact_observations(scope text) RETURNS SETOF jsonb LANGUAGE sql STABLE SECURITY DEFINER SET search_path=pg_catalog,app AS $$
 WITH actor AS (SELECT nullif(current_setting('app.haven_actor',true),'')::uuid id),
 owned_needs AS (
  SELECT n.* FROM app.donation_need n,actor WHERE scope='organization' AND n.requester_user_id=actor.id
   AND app.haven_fulfillment_scope(actor.id,scope,actor.id,n.requester_user_id,'haven',NULL,n.organization_id)
 ),
 physical AS (
 SELECT c.* FROM app.donation_claim c,actor WHERE
  app.haven_fulfillment_scope(actor.id,scope,c.source_owner_user_id,c.claimant_user_id,c.source_mode,c.reuse_listing_id,c.organization_id)
 ),
 monetary AS (
 SELECT f.* FROM app.haven_financial_contribution f,actor WHERE EXISTS(SELECT 1 FROM app.app_user WHERE id=actor.id AND status='active') AND
  (scope='organization' AND f.recipient_user_id=actor.id AND EXISTS(SELECT 1 FROM owned_needs n WHERE n.id=f.need_id)
  OR f.contributor_user_id=actor.id AND CASE scope
   WHEN 'trove' THEN f.mechanism='trove_seller' OR f.mechanism='direct_money' AND f.consent_snapshot->>'workspace'='trove'
   WHEN 'reuse' THEN f.mechanism='reuse_seller' OR f.mechanism='direct_money' AND f.consent_snapshot->>'workspace'='reuse'
   WHEN 'forge_publisher' THEN f.mechanism='forge_publisher' OR f.mechanism='direct_money' AND f.consent_snapshot->>'workspace'='forge_publisher'
   WHEN 'forge_solver' THEN f.mechanism='forge_solver' OR f.mechanism='direct_money' AND f.consent_snapshot->>'workspace'='forge_solver'
   WHEN 'donor' THEN f.mechanism='direct_money' AND coalesce(f.consent_snapshot->>'workspace','donor')='donor' ELSE false END)
 ),
 sponsored AS (
 SELECT s.* FROM app.haven_sponsorship s,actor LEFT JOIN app.app_user u ON u.id=actor.id
 WHERE u.status='active' AND (scope='organization' AND s.recipient_user_id=actor.id AND EXISTS(SELECT 1 FROM owned_needs n WHERE n.id=s.need_id)
 OR scope='donor' AND s.sponsor_user_id=actor.id
 OR scope IN ('trove','reuse') AND s.mode=scope AND EXISTS(
  SELECT 1 FROM app.product_listing p JOIN app.seller_profile sp ON sp.id=p.seller_profile_id WHERE s.mode='trove' AND p.id=s.listing_id AND sp.user_id=actor.id
  UNION ALL SELECT 1 FROM app.reuse_listing l JOIN app.seller_profile sp ON sp.id=l.seller_profile_id WHERE s.mode='reuse' AND l.id=s.listing_id AND l.owner_user_id IS NULL AND sp.user_id=actor.id))
 ),
 records AS (
 SELECT jsonb_build_object('kind','need','id',n.id,'needId',n.id,'title',n.title,'category',cat.name,'categoryId',n.category_id,'unit',n.unit,'cause',n.cause,'locality',loc.name,
  'published',n.published_at IS NOT NULL,'organizationId',n.organization_id,'requested',n.quantity_required,'received',n.quantity_fulfilled,'allocated',n.quantity_fulfilled+app.haven_reserved_need_quantity(n.id),'state',n.status,'at',coalesce(n.published_at,n.created_at)) value FROM owned_needs n JOIN ref.category cat ON cat.id=n.category_id LEFT JOIN ref.locality loc ON loc.id=n.locality_id
 UNION ALL SELECT jsonb_build_object('kind','contribution','id',c.id,'needId',c.need_id,'source',c.source_mode,'mechanism','physical_donation','state',c.status,'contributor',c.source_owner_user_id,
  'at',c.created_at,'requested',c.requested_quantity,'approved',c.approved_quantity,'received',(SELECT coalesce(sum(a.received_quantity),0) FROM app.donation_allocation a WHERE a.claim_id=c.id),'resourceId',c.resource_id,'categoryId',c.category_id,'unit',c.unit,'opportunityId',c.consent_snapshot->>'opportunityId') FROM physical c
 UNION ALL SELECT jsonb_build_object('kind','financial','id',f.id,'needId',f.need_id,'source',CASE f.mechanism WHEN 'trove_seller' THEN 'trove' WHEN 'reuse_seller' THEN 'reuse' WHEN 'forge_publisher' THEN 'forge' WHEN 'forge_solver' THEN 'forge' ELSE CASE WHEN f.consent_snapshot->>'workspace' LIKE 'forge_%' THEN 'forge' ELSE coalesce(f.consent_snapshot->>'workspace','haven') END END,
  'mechanism',f.mechanism,'state',f.state,'amountMinor',f.amount_minor,'contributor',f.contributor_user_id,'role',CASE WHEN f.mechanism IN ('forge_publisher','forge_solver') THEN f.mechanism ELSE f.consent_snapshot->>'workspace' END,
  'at',f.created_at,'confirmedAt',CASE WHEN f.state='sandbox_confirmed' THEN coalesce((SELECT min(a.verified_at) FROM app.payment_attempt a WHERE a.haven_contribution_id=f.id AND a.state='confirmed'),f.updated_at) END) FROM monetary f
 UNION ALL SELECT jsonb_build_object('kind','sponsorship','id',s.id,'needId',s.need_id,'source',s.mode,'mechanism','sponsored_purchase','state',s.state,'contributor',s.sponsor_user_id,'quantity',s.quantity,
  'amountMinor',coalesce(o.total,t.total)*100,'at',s.created_at,'confirmedAt',CASE WHEN s.state='sandbox_confirmed' THEN (SELECT min(e.occurred_at) FROM app.haven_sponsorship_event e WHERE e.sponsorship_id=s.id AND e.to_state='sandbox_confirmed') END,
  'opportunityId',s.participation_opportunity_id) FROM sponsored s LEFT JOIN app.sales_order o ON o.id=s.order_id LEFT JOIN app.reuse_transaction t ON t.id=s.reuse_transaction_id
 UNION ALL SELECT jsonb_build_object('kind','handover','id',h->>'id','needId',h->>'needId','source',h->>'sourceMode','mechanism',CASE WHEN h->>'sponsorshipId' IS NULL THEN 'physical_donation' ELSE 'sponsored_purchase' END,
  'state',h->>'status','quantity',h->'quantity','received',h->'receivedQuantity','outstanding',h->'outstandingQuantity','at',h->>'createdAt','completedAt',h->>'completedAt','started',h->'started') FROM app.haven_handover_records(scope) h
 UNION ALL SELECT jsonb_build_object('kind','receipt','id',r.id,'needId',h.need_id,'source',coalesce(c.source_mode,s.mode),'mechanism',CASE WHEN h.sponsorship_id IS NULL THEN 'physical_donation' ELSE 'sponsored_purchase' END,
  'state',h.status,'quantity',r.quantity,'categoryId',n.category_id,'unit',n.unit,'at',r.received_at,'startAt',h.created_at,'contributor',h.donor_user_id)
 FROM app.haven_handover_receipt r JOIN app.donation_handover h ON h.id=r.handover_id JOIN app.donation_need n ON n.id=h.need_id LEFT JOIN app.donation_claim c ON c.id=h.claim_id LEFT JOIN app.haven_sponsorship s ON s.id=h.sponsorship_id,actor
 WHERE app.haven_fulfillment_scope(actor.id,scope,h.donor_user_id,h.receiver_user_id,coalesce(c.source_mode,s.mode),c.reuse_listing_id,h.organization_id)
 UNION ALL SELECT jsonb_build_object('kind','opportunity','id',o.id,'needId',o.need_id,'source',o.mode,'state',CASE WHEN o.decision='declined' THEN 'declined' ELSE o.eligibility END,'score',o.score,'at',o.created_at,'evaluatedAt',o.evaluated_at) FROM app.haven_listing_opportunity o,actor
 WHERE o.active AND (scope='organization' AND EXISTS(SELECT 1 FROM owned_needs n WHERE n.id=o.need_id) OR scope IN ('trove','reuse','community') AND o.seller_user_id=actor.id AND app.haven_fulfillment_scope(actor.id,scope,actor.id,actor.id,o.mode,o.reuse_listing_id,NULL))

 UNION ALL SELECT jsonb_build_object('kind','opportunity','id',m.id,'needId',m.need_id,'resourceId',m.resource_id,'source','haven',
 'state',CASE WHEN m.category_compatibility='compatible' AND m.locality_compatibility='compatible' AND m.handover_compatibility='compatible' AND m.quantity_coverage IN ('full','partial') THEN 'eligible' ELSE 'unconfirmed' END,
 'score',NULL,'at',m.created_at,'evaluatedAt',m.evaluated_at)
 FROM app.donation_match m JOIN app.donation_resource r ON r.id=m.resource_id,actor
 WHERE m.is_active AND r.status='active' AND r.availability IN ('available','limited') AND r.available_quantity>0
 AND (scope='organization' AND EXISTS(SELECT 1 FROM owned_needs n WHERE n.id=m.need_id) OR scope='donor' AND r.donor_user_id=actor.id)
 ) SELECT value || jsonb_build_object('category',cat.name,'categoryId',n.category_id,'unit',n.unit,'needTitle',n.title,'organizationId',n.organization_id,'cause',n.cause,'locality',loc.name)
 FROM records LEFT JOIN app.donation_need n ON n.id=(value->>'needId')::uuid LEFT JOIN ref.category cat ON cat.id=n.category_id LEFT JOIN ref.locality loc ON loc.id=n.locality_id
 ORDER BY value->>'kind',value->>'id' LIMIT 10001
$$;
REVOKE ALL ON FUNCTION app.haven_impact_observations(text) FROM PUBLIC,anon,authenticated,conflumix_analytics;
GRANT EXECUTE ON FUNCTION app.haven_impact_observations(text) TO conflumix_app;

-- Existing claim cancellation cannot release dispatched or partly received goods through an older UI.
CREATE FUNCTION app.haven_received_claim_guard() RETURNS trigger LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,app AS $$
BEGIN
 IF OLD.status='approved' AND NEW.status='cancelled' AND EXISTS(SELECT 1 FROM app.donation_handover h WHERE h.claim_id=OLD.id AND (h.received_quantity>0 OR h.status IN ('awaiting_confirmation','issue_reported'))
  AND h.id::text IS DISTINCT FROM nullif(current_setting('app.haven_handover_cancel',true),'')) THEN
  RAISE EXCEPTION 'Resolve outstanding quantities through the authorized handover procedure' USING ERRCODE='23514';
 END IF; RETURN NEW;
END $$;
REVOKE ALL ON FUNCTION app.haven_received_claim_guard() FROM PUBLIC,anon,authenticated,conflumix_analytics,conflumix_app;
CREATE TRIGGER haven_received_claim_guard BEFORE UPDATE ON app.donation_claim FOR EACH ROW EXECUTE FUNCTION app.haven_received_claim_guard();
CREATE FUNCTION app.haven_cancelled_handover_sync() RETURNS trigger LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,app AS $$
DECLARE h app.donation_handover%ROWTYPE;
BEGIN
 IF OLD.status='reserved' AND NEW.status='cancelled' AND nullif(current_setting('app.haven_handover_cancel',true),'') IS NULL THEN
  UPDATE app.donation_handover SET status='cancelled',version=version+1,updated_at=now() WHERE allocation_id=NEW.id AND status NOT IN ('completed','cancelled') RETURNING * INTO h;
  IF h.id IS NOT NULL THEN INSERT INTO app.donation_handover_event(handover_id,from_status,to_status,actor_user_id,detail) VALUES(h.id,OLD.status,'cancelled',nullif(current_setting('app.haven_actor',true),'')::uuid,'Existing claim cancellation released unreceived allocation'); END IF;
 END IF; RETURN NEW;
END $$;
REVOKE ALL ON FUNCTION app.haven_cancelled_handover_sync() FROM PUBLIC,anon,authenticated,conflumix_analytics,conflumix_app;
CREATE TRIGGER haven_cancelled_handover_sync AFTER UPDATE ON app.donation_allocation FOR EACH ROW EXECUTE FUNCTION app.haven_cancelled_handover_sync();

CREATE FUNCTION app.haven_public_impact() RETURNS jsonb LANGUAGE sql STABLE SECURITY DEFINER SET search_path=pg_catalog,app AS $$
 WITH eligible AS (SELECT h.* FROM app.donation_handover h JOIN app.donation_need n ON n.id=h.need_id WHERE n.published_at IS NOT NULL AND app.haven_public_organization_eligible(h.organization_id)),
 receipts AS (SELECT r.* FROM app.haven_handover_receipt r JOIN eligible h ON h.id=r.handover_id)
 SELECT jsonb_build_object('completedHandovers',(SELECT count(*) FROM eligible WHERE status='completed'),
 'needsWithRecordedReceipts',(SELECT count(DISTINCT h.need_id) FROM eligible h WHERE EXISTS(SELECT 1 FROM receipts r WHERE r.handover_id=h.id)),
 'organizationsReceivingResources',(SELECT count(DISTINCT h.organization_id) FROM eligible h WHERE EXISTS(SELECT 1 FROM receipts r WHERE r.handover_id=h.id)),
 'fullyReceivedNeeds',(SELECT count(*) FROM app.donation_need n WHERE n.published_at IS NOT NULL AND n.status='fulfilled' AND n.quantity_fulfilled=n.quantity_required AND app.haven_public_organization_eligible(n.organization_id)),
 'definition','Privacy-safe recorded physical receipt counts only. No beneficiary, monetary valuation, environmental saving or charitable payout inference.')
$$;
REVOKE ALL ON FUNCTION app.haven_public_impact() FROM PUBLIC,anon,authenticated,conflumix_analytics;
GRANT EXECUTE ON FUNCTION app.haven_public_impact() TO conflumix_app;

-- Public need-progress exposes quantities only, never receipt actors/addresses/notes.
CREATE FUNCTION app.haven_need_receipt_evidence(need uuid) RETURNS SETOF jsonb LANGUAGE sql STABLE SECURITY DEFINER SET search_path=pg_catalog,app AS $$
 SELECT jsonb_build_object('id',r.id,'quantity',r.quantity,'unit',n.unit,'categoryId',n.category_id)
 FROM app.haven_handover_receipt r JOIN app.donation_handover h ON h.id=r.handover_id JOIN app.donation_need n ON n.id=h.need_id
 WHERE n.id=need AND (n.published_at IS NOT NULL AND n.status NOT IN ('draft','cancelled','rejected') AND app.haven_public_organization_eligible(n.organization_id)
 OR n.requester_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid)
 ORDER BY r.received_at,r.id LIMIT 10001
$$;
REVOKE ALL ON FUNCTION app.haven_need_receipt_evidence(uuid) FROM PUBLIC,anon,authenticated,conflumix_analytics;
GRANT EXECUTE ON FUNCTION app.haven_need_receipt_evidence(uuid) TO conflumix_app;

CREATE OR REPLACE FUNCTION app.haven_claim_guard() RETURNS trigger LANGUAGE plpgsql SECURITY INVOKER SET search_path=pg_catalog,app AS $$
DECLARE actor uuid:=nullif(current_setting('app.haven_actor',true),'')::uuid; recipient uuid; source_owner uuid;
BEGIN
 IF TG_OP='UPDATE' AND OLD.status='approved' AND NEW.status='completed' AND nullif(current_setting('app.haven_receipt_write',true),'') IS NOT NULL THEN
  IF actor IS DISTINCT FROM OLD.claimant_user_id OR NEW.version<>OLD.version+1
   OR NOT EXISTS(SELECT 1 FROM app.app_user WHERE id=actor AND status='active')
   OR NOT EXISTS(SELECT 1 FROM app.donation_allocation a WHERE a.claim_id=OLD.id AND a.status='handed_over' AND a.received_quantity=a.quantity)
   OR (to_jsonb(NEW)-ARRAY['status','version','updated_at']) IS DISTINCT FROM (to_jsonb(OLD)-ARRAY['status','version','updated_at'])
   THEN RAISE EXCEPTION 'Completed recipient receipt required' USING ERRCODE='23514'; END IF;
  RETURN NEW;
 END IF;
 IF TG_OP='INSERT' THEN
  IF NEW.need_id IS NULL OR NEW.client_request_id IS NULL OR NEW.consent_digest IS NULL OR NEW.consent_snapshot IS NULL
   OR NEW.source_snapshot IS NULL OR NEW.source_owner_user_id IS NULL OR NEW.created_by_user_id IS DISTINCT FROM actor
   OR NEW.status<>'pending' OR NEW.approved_quantity IS NOT NULL OR NEW.review_outcome IS NOT NULL OR NEW.version<>1
   THEN RAISE EXCEPTION 'Explicit valid contribution confirmation required' USING ERRCODE='23514'; END IF;
  SELECT o.created_by INTO recipient FROM app.donation_need n JOIN app.organization o ON o.id=n.organization_id
   WHERE n.id=NEW.need_id AND n.organization_id=NEW.organization_id AND n.status IN ('published','approved','matched','allocated')
    AND n.published_at IS NOT NULL AND app.haven_public_organization_eligible(o.id) AND n.category_id=NEW.category_id AND n.unit=NEW.unit;
  IF recipient IS NULL OR recipient<>NEW.claimant_user_id OR NEW.source_owner_user_id=recipient
   OR NEW.direction='resource_claim' AND actor<>recipient OR NEW.direction='donor_offer' AND actor<>NEW.source_owner_user_id
   THEN RAISE EXCEPTION 'Contribution participants or need are ineligible' USING ERRCODE='23514'; END IF;
  IF NEW.source_mode='haven' THEN
   SELECT donor_user_id INTO source_owner FROM app.donation_resource WHERE id=NEW.resource_id AND status='active' AND published_at IS NOT NULL AND available_quantity>0;
  ELSIF NEW.source_mode='trove' THEN
   SELECT s.user_id INTO source_owner FROM app.product_listing p JOIN app.seller_profile s ON s.id=p.seller_profile_id
    WHERE p.id=NEW.trove_listing_id AND p.status='published' AND p.published_at IS NOT NULL;
   IF NEW.variant_id IS NOT NULL AND NOT EXISTS(SELECT 1 FROM app.listing_variant WHERE id=NEW.variant_id AND listing_id=NEW.trove_listing_id AND is_active)
    THEN RAISE EXCEPTION 'Variant does not belong to source' USING ERRCODE='23514'; END IF;
  ELSE
   SELECT coalesce(l.owner_user_id,s.user_id) INTO source_owner FROM app.reuse_listing l LEFT JOIN app.seller_profile s ON s.id=l.seller_profile_id
    WHERE l.id=NEW.reuse_listing_id AND l.status='active' AND l.availability='available' AND l.published_at IS NOT NULL;
  END IF;
  IF source_owner IS NULL OR source_owner IS DISTINCT FROM NEW.source_owner_user_id
   OR NOT EXISTS(SELECT 1 FROM app.app_user WHERE id=source_owner AND status='active')
   THEN RAISE EXCEPTION 'Source ownership unavailable' USING ERRCODE='23514'; END IF;
 ELSE
  -- Historical rows lack the new explicit-consent/source contract. Preserve them
  -- read-only until a separately validated compatibility workflow is available.
  IF OLD.created_by_user_id IS NULL OR OLD.source_owner_user_id IS NULL OR OLD.need_id IS NULL
   OR OLD.consent_digest IS NULL OR actor IS NULL
   THEN RAISE EXCEPTION 'Legacy claim requires validated compatibility handling' USING ERRCODE='23514'; END IF;
  IF NEW.version<>OLD.version+1 OR OLD.status NOT IN ('pending','approved')
   OR OLD.status='approved' AND NEW.status<>'cancelled'
   OR OLD.status='pending' AND NEW.status NOT IN ('approved','rejected','withdrawn','cancelled')
   THEN RAISE EXCEPTION 'Invalid claim transition/version' USING ERRCODE='23514'; END IF;
  IF NEW.status IN ('approved','rejected') AND actor<>(CASE WHEN OLD.direction='resource_claim' THEN OLD.source_owner_user_id ELSE OLD.claimant_user_id END)
   THEN RAISE EXCEPTION 'Claim review is not authorized' USING ERRCODE='42501'; END IF;
  IF NEW.status='withdrawn' AND actor<>OLD.created_by_user_id THEN RAISE EXCEPTION 'Withdrawal not authorized' USING ERRCODE='42501'; END IF;
  IF NEW.status='cancelled' AND actor NOT IN (OLD.source_owner_user_id,OLD.claimant_user_id,OLD.created_by_user_id) THEN RAISE EXCEPTION 'Cancellation not authorized' USING ERRCODE='42501'; END IF;
  IF NEW.status IN ('approved','rejected') AND (NEW.decided_by IS DISTINCT FROM actor OR NEW.decided_at IS NULL OR NEW.review_outcome IS DISTINCT FROM NEW.status)
   THEN RAISE EXCEPTION 'Review evidence required' USING ERRCODE='23514'; END IF;
  IF NEW.status='approved' AND NEW.approved_quantity IS NULL THEN RAISE EXCEPTION 'Approved quantity required' USING ERRCODE='23514'; END IF;
  IF OLD.status='approved' AND (NEW.approved_quantity,NEW.review_outcome,NEW.decided_by,NEW.decided_at) IS DISTINCT FROM (OLD.approved_quantity,OLD.review_outcome,OLD.decided_by,OLD.decided_at)
   THEN RAISE EXCEPTION 'Historical decision is immutable' USING ERRCODE='23514'; END IF;
 END IF;
 IF NOT EXISTS(SELECT 1 FROM app.app_user u WHERE u.id=actor AND u.status='active') THEN RAISE EXCEPTION 'Inactive participant' USING ERRCODE='42501'; END IF;
 RETURN NEW;
END $$;

REVOKE ALL ON FUNCTION app.haven_claim_guard() FROM PUBLIC,anon,authenticated;
