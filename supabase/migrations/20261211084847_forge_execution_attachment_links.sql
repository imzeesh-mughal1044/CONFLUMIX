-- BE-TSM-06/07 candidate migration; requires hosted history/privilege preflight.
-- Reuse the approved private forge-task-attachments bucket and existing policies.
-- No historical task, assignment, attachment or notification is rewritten.
ALTER TABLE app.task_assignment ADD CONSTRAINT uq_assignment_id_task UNIQUE(id,task_id);
ALTER TABLE app.task_submission ADD CONSTRAINT uq_submission_assignment_task UNIQUE(id,assignment_id,task_id);
ALTER TABLE app.task_revision ADD CONSTRAINT uq_revision_id_task UNIQUE(id,task_id);
ALTER TABLE app.task_submission ADD CONSTRAINT uq_submission_id_task UNIQUE(id,task_id);
ALTER TABLE app.task_revision ADD CONSTRAINT fk_revision_submission_task FOREIGN KEY(submission_id,task_id)
    REFERENCES app.task_submission(id,task_id) ON DELETE RESTRICT;
ALTER TABLE app.task_submission ADD COLUMN revision_id uuid,
    ADD CONSTRAINT fk_submission_revision_task FOREIGN KEY(revision_id,task_id)
        REFERENCES app.task_revision(id,task_id) ON DELETE RESTRICT;
ALTER TABLE app.task_submission ADD CONSTRAINT fk_submission_assignment_task FOREIGN KEY(assignment_id,task_id)
    REFERENCES app.task_assignment(id,task_id) ON DELETE RESTRICT;
CREATE UNIQUE INDEX uq_submission_revision ON app.task_submission(revision_id) WHERE revision_id IS NOT NULL;
ALTER TABLE app.task_attachment
    ADD COLUMN assignment_id uuid,
    ADD COLUMN submission_id uuid,
    ADD CONSTRAINT fk_attachment_execution_assignment FOREIGN KEY(assignment_id,task_id)
        REFERENCES app.task_assignment(id,task_id) ON DELETE RESTRICT,
    ADD CONSTRAINT fk_attachment_execution_submission FOREIGN KEY(submission_id,assignment_id,task_id)
        REFERENCES app.task_submission(id,assignment_id,task_id) ON DELETE RESTRICT,
    ADD CONSTRAINT ck_attachment_submission_assignment CHECK(submission_id IS NULL OR assignment_id IS NOT NULL);
CREATE INDEX idx_attachment_assignment ON app.task_attachment(assignment_id,created_at,id) WHERE assignment_id IS NOT NULL;
-- Hosted preflight verified the restricted API already inherits UPDATE here.
-- Preserve existing grants; no runtime privilege expansion is required.
CREATE INDEX idx_task_activity_task_cursor ON app.task_activity(task_id,occurred_at,id);
