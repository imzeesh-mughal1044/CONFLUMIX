-- Append-only history is authored by the resource trigger, not by direct runtime INSERTs.
ALTER POLICY haven_resource_event_owner ON app.haven_resource_event
WITH CHECK (
 actor_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid
 AND pg_trigger_depth()>0
 AND EXISTS(SELECT 1 FROM app.donation_resource r
            WHERE r.id=resource_id AND r.donor_user_id=actor_user_id)
);
