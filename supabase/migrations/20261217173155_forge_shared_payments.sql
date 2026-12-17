-- Extend the shared private payment model; preserve existing merchandise relationships.
ALTER TABLE app.payment ADD COLUMN forge_assignment_id uuid
  REFERENCES app.task_assignment(id) ON DELETE RESTRICT;
ALTER TABLE app.payment DROP CONSTRAINT ck_payment_current_scope;
ALTER TABLE app.payment ADD CONSTRAINT ck_payment_current_scope CHECK (
 (mode='trove' AND subject_type='trove_order' AND forge_assignment_id IS NULL) OR
 (mode='reuse' AND subject_type='reuse_transaction' AND forge_assignment_id IS NULL) OR
 (mode='forge' AND subject_type='task_assignment' AND forge_assignment_id IS NOT NULL
  AND subject_id=forge_assignment_id AND method='safepay_sandbox'));
ALTER TABLE app.payment ADD CONSTRAINT uq_payment_forge_snapshot
 UNIQUE(id,forge_assignment_id,amount_minor,currency);
ALTER TABLE app.payment_attempt ADD COLUMN forge_assignment_id uuid
 REFERENCES app.task_assignment(id) ON DELETE RESTRICT;
ALTER TABLE app.payment_attempt DROP CONSTRAINT ck_payment_attempt_one_order;
ALTER TABLE app.payment_attempt ADD CONSTRAINT ck_payment_attempt_one_order
 CHECK(num_nonnulls(order_id,reuse_transaction_id,forge_assignment_id)=1);
ALTER TABLE app.payment_attempt ADD CONSTRAINT fk_attempt_forge_snapshot
 FOREIGN KEY(payment_id,forge_assignment_id,amount_minor,currency)
 REFERENCES app.payment(id,forge_assignment_id,amount_minor,currency) ON DELETE RESTRICT;
CREATE INDEX idx_payment_attempt_forge_history
 ON app.payment_attempt(forge_assignment_id,started_at DESC,id DESC)
 WHERE forge_assignment_id IS NOT NULL;
CREATE UNIQUE INDEX uq_payment_attempt_open_forge ON app.payment_attempt(forge_assignment_id)
 WHERE forge_assignment_id IS NOT NULL AND state IN ('initializing','pending','reconciliation_required');

CREATE FUNCTION app.validate_forge_payment() RETURNS trigger LANGUAGE plpgsql
 SECURITY INVOKER SET search_path='' AS $$
BEGIN
 IF TG_OP='UPDATE' AND OLD.mode='forge' AND
 (NEW.mode,NEW.subject_type,NEW.subject_id,NEW.forge_assignment_id,NEW.payer_user_id,NEW.amount_minor,NEW.currency,NEW.method)
 IS DISTINCT FROM
 (OLD.mode,OLD.subject_type,OLD.subject_id,OLD.forge_assignment_id,OLD.payer_user_id,OLD.amount_minor,OLD.currency,OLD.method)
 THEN RAISE EXCEPTION 'FORGE payment identity and compensation are immutable' USING ERRCODE='23514'; END IF;
 IF NEW.mode='forge' AND TG_OP='INSERT' AND NOT EXISTS (
 SELECT 1 FROM app.task_assignment a JOIN app.task t ON t.id=a.task_id
 JOIN app.task_proposal p ON p.id=a.proposal_id AND p.task_id=t.id AND p.solver_user_id=a.solver_user_id
 JOIN app.task_completion c ON c.assignment_id=a.id AND c.task_id=t.id
 WHERE a.id=NEW.forge_assignment_id AND a.owner_user_id=t.owner_user_id
 AND NEW.payer_user_id=a.owner_user_id AND a.owner_user_id<>a.solver_user_id
 AND a.status='completed' AND t.status='completed' AND p.status='completed'
 AND c.outcome='completed' AND c.confirmed_by=a.owner_user_id
 AND a.currency='PKR' AND NEW.currency=a.currency
 AND a.agreed_compensation*100=NEW.amount_minor
 AND EXISTS(SELECT 1 FROM app.task_submission s WHERE s.assignment_id=a.id AND s.task_id=t.id AND s.status='accepted')
 ) THEN RAISE EXCEPTION 'FORGE assignment is not payable' USING ERRCODE='23514'; END IF;
 RETURN NEW;
END $$;
REVOKE ALL ON FUNCTION app.validate_forge_payment() FROM PUBLIC,anon,authenticated,service_role;
CREATE TRIGGER validate_forge_payment BEFORE INSERT OR UPDATE ON app.payment
 FOR EACH ROW EXECUTE FUNCTION app.validate_forge_payment();
INSERT INTO ref.notification_type(code,label) VALUES
 ('forge_payment_required','FORGE payment required'),
 ('forge_payment_verified','FORGE Sandbox payment verified'),
 ('forge_payment_failed','FORGE payment session ended') ON CONFLICT(code) DO NOTHING;
-- No new table grants, role membership, Storage changes or browser access.
