-- Additive correction: retain the meaning of already recorded partial receipts
-- after their unreceived allocation remainder has been cancelled.
CREATE FUNCTION app.haven_received_need_semantics() RETURNS trigger LANGUAGE plpgsql
 SECURITY INVOKER SET search_path=pg_catalog,app AS $$
BEGIN
 IF OLD.quantity_fulfilled>0 AND
  (NEW.category_id,NEW.unit,NEW.quantity_required,NEW.attributes,NEW.marketplace_requirements,NEW.accepted_modes,NEW.acceptable_conditions)
  IS DISTINCT FROM
  (OLD.category_id,OLD.unit,OLD.quantity_required,OLD.attributes,OLD.marketplace_requirements,OLD.accepted_modes,OLD.acceptable_conditions)
 THEN RAISE EXCEPTION 'Recorded receipts preserve need category, unit, quantity and requirements' USING ERRCODE='23514'; END IF;
 RETURN NEW;
END $$;
REVOKE ALL ON FUNCTION app.haven_received_need_semantics() FROM PUBLIC,anon,authenticated,conflumix_analytics,conflumix_app;
CREATE TRIGGER haven_received_need_semantics BEFORE UPDATE ON app.donation_need FOR EACH ROW EXECUTE FUNCTION app.haven_received_need_semantics();
