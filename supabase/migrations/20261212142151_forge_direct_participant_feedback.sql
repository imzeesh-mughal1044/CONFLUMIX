-- Lead-approved FORGE-only direct publication. Other modes retain required ratings/moderation.
ALTER TABLE app.review ALTER COLUMN rating DROP NOT NULL;
ALTER TABLE app.review ADD CONSTRAINT ck_review_nonforge_rating_required CHECK(mode='forge' OR rating IS NOT NULL);
ALTER TABLE app.review ADD CONSTRAINT ck_forge_feedback_nonempty CHECK(mode<>'forge' OR rating IS NOT NULL OR nullif(btrim(comment),'') IS NOT NULL);

-- Guarded transition: only eligible completed participant pairs; preserve IDs/content/history.
WITH eligible AS (
 SELECT r.id,r.task_id FROM app.review r
 JOIN app.task t ON t.id=r.task_id
 JOIN app.task_assignment a ON a.task_id=t.id AND a.owner_user_id=t.owner_user_id
 JOIN app.task_proposal p ON p.id=a.proposal_id AND p.task_id=t.id AND p.solver_user_id=a.solver_user_id
 WHERE r.mode='forge' AND r.status='pending' AND t.status='completed' AND a.status='completed'
 AND p.status IN ('accepted','completed') AND r.rating BETWEEN 1 AND 5 AND coalesce(length(r.comment),0)<=2000
 AND ((r.author_user_id=a.owner_user_id AND r.subject_user_id=a.solver_user_id) OR (r.author_user_id=a.solver_user_id AND r.subject_user_id=a.owner_user_id))
), published AS (
 UPDATE app.review r SET status='published',updated_at=now() FROM eligible e WHERE r.id=e.id RETURNING r.id,r.task_id
)
INSERT INTO app.task_activity(task_id,event_type,actor_user_id,detail)
SELECT task_id,'feedback_published',NULL,'Lead-approved FORGE publication migration 20261212121000; preserved review '||id::text FROM published;
