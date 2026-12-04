-- CONFLUMIX migration 20261128000013: forge
-- Source: docs/database/schema.sql and docs/database/MIGRATION_PLAN.md
-- Scope: managed Supabase PostgreSQL; no application secrets in this file.
-- FORGE tasks, manual proposals, one assignment, versions, revisions and activity.

CREATE TABLE IF NOT EXISTS app.task (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    owner_user_id           uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    category_id             uuid REFERENCES ref.category(id) ON DELETE RESTRICT,
    locality_id             uuid REFERENCES ref.locality(id) ON DELETE SET NULL,
    title                   text NOT NULL,
    slug                    text NOT NULL,
    description             text NOT NULL,
    expected_outcome        text NOT NULL,
    expected_deliverable    text,
    requirements            text[] NOT NULL DEFAULT '{}',
    submission_expectation  text,
    budget_type             text NOT NULL,
    budget_amount           numeric(14,2),
    currency                char(3) NOT NULL DEFAULT 'PKR',
    deadline                timestamptz,
    duration                text,
    experience_level        text,
    arrangement             text NOT NULL DEFAULT 'remote',
    status                  text NOT NULL DEFAULT 'draft',
    published_at            timestamptz,
    version                 integer NOT NULL DEFAULT 1,
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    closed_at               timestamptz,
    CONSTRAINT ck_task_budget_type CHECK (budget_type IN ('fixed','hourly')),
    CONSTRAINT ck_task_budget CHECK (budget_amount IS NULL OR budget_amount >= 0),
    CONSTRAINT ck_task_experience CHECK (experience_level IS NULL OR experience_level IN ('beginner','intermediate','expert')),
    CONSTRAINT ck_task_arrangement CHECK (arrangement IN ('remote','local','hybrid')),
    CONSTRAINT ck_task_status CHECK (status IN ('draft','published','receiving_proposals','under_review','solver_selected','in_progress','submitted','revision','completed','closed','cancelled','expired','disputed')),
    CONSTRAINT uq_task_owner_slug UNIQUE (owner_user_id, slug)
);
CREATE INDEX IF NOT EXISTS idx_task_status_published ON app.task (status, published_at DESC);
CREATE INDEX IF NOT EXISTS idx_task_category_status ON app.task (category_id, status);
CREATE INDEX IF NOT EXISTS idx_task_deadline ON app.task (deadline) WHERE status IN ('published','receiving_proposals','under_review','solver_selected','in_progress');
CREATE INDEX IF NOT EXISTS idx_task_title_trgm ON app.task USING gin (title gin_trgm_ops);
COMMENT ON TABLE app.task IS 'Short-term FORGE task/problem. Selection is manual; no automatic matching or ranking.';

CREATE TABLE IF NOT EXISTS app.task_skill (
    task_id         uuid NOT NULL REFERENCES app.task(id) ON DELETE CASCADE,
    skill_id        uuid NOT NULL REFERENCES ref.skill(id) ON DELETE RESTRICT,
    PRIMARY KEY (task_id, skill_id)
);

CREATE TABLE IF NOT EXISTS app.task_proposal (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    task_id                 uuid NOT NULL REFERENCES app.task(id) ON DELETE CASCADE,
    solver_user_id          uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    approach                text NOT NULL,
    experience              text,
    completion_date         date,
    proposed_compensation   numeric(14,2),
    currency                char(3) NOT NULL DEFAULT 'PKR',
    status                  text NOT NULL DEFAULT 'draft',
    submitted_at            timestamptz,
    withdrawn_at            timestamptz,
    version                 integer NOT NULL DEFAULT 1,
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_proposal_status CHECK (status IN ('draft','pending','accepted','rejected','withdrawn','completed')),
    CONSTRAINT ck_proposal_compensation CHECK (proposed_compensation IS NULL OR proposed_compensation >= 0)
);
CREATE UNIQUE INDEX IF NOT EXISTS uq_proposal_open_solver_task
    ON app.task_proposal (task_id, solver_user_id)
    WHERE status IN ('pending','accepted');
CREATE INDEX IF NOT EXISTS idx_proposal_task_status ON app.task_proposal (task_id, status, submitted_at);
CREATE INDEX IF NOT EXISTS idx_proposal_solver ON app.task_proposal (solver_user_id, status);
COMMENT ON TABLE app.task_proposal IS 'Solver proposal. One open (pending/accepted) proposal per solver per task; drafts may coexist.';

CREATE TABLE IF NOT EXISTS app.task_assignment (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    task_id             uuid NOT NULL REFERENCES app.task(id) ON DELETE RESTRICT,
    proposal_id         uuid NOT NULL REFERENCES app.task_proposal(id) ON DELETE RESTRICT,
    owner_user_id       uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    solver_user_id      uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    agreed_compensation numeric(14,2),
    currency            char(3) NOT NULL DEFAULT 'PKR',
    status              text NOT NULL DEFAULT 'active',
    assigned_at         timestamptz NOT NULL DEFAULT now(),
    ended_at            timestamptz,
    CONSTRAINT uq_assignment_task UNIQUE (task_id),
    CONSTRAINT uq_assignment_proposal UNIQUE (proposal_id),
    CONSTRAINT ck_assignment_status CHECK (status IN ('active','completed','cancelled','disputed')),
    CONSTRAINT ck_assignment_compensation CHECK (agreed_compensation IS NULL OR agreed_compensation >= 0)
);
COMMENT ON TABLE app.task_assignment IS 'Explicit binding of exactly one manually selected proposal to a task.';

CREATE TABLE IF NOT EXISTS app.task_submission (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    task_id                 uuid NOT NULL REFERENCES app.task(id) ON DELETE RESTRICT,
    assignment_id           uuid NOT NULL REFERENCES app.task_assignment(id) ON DELETE RESTRICT,
    version                 integer NOT NULL,
    submitted_by            uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    message                 text NOT NULL,
    deliverable_description text NOT NULL,
    completion_notes        text,
    links                   text[] NOT NULL DEFAULT '{}',
    status                  text NOT NULL DEFAULT 'submitted',
    submitted_at            timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_submission_version CHECK (version > 0),
    CONSTRAINT ck_submission_status CHECK (status IN ('submitted','revision_requested','accepted','superseded')),
    CONSTRAINT uq_submission_task_version UNIQUE (task_id, version)
);

CREATE TABLE IF NOT EXISTS app.task_revision (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    task_id         uuid NOT NULL REFERENCES app.task(id) ON DELETE RESTRICT,
    submission_id   uuid NOT NULL REFERENCES app.task_submission(id) ON DELETE RESTRICT,
    requested_by    uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    instructions    text NOT NULL,
    requested_at    timestamptz NOT NULL DEFAULT now(),
    resolved_at     timestamptz
);
CREATE INDEX IF NOT EXISTS idx_task_revision_task ON app.task_revision (task_id, requested_at);

CREATE TABLE IF NOT EXISTS app.task_activity (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    task_id         uuid NOT NULL REFERENCES app.task(id) ON DELETE CASCADE,
    event_type      text NOT NULL,
    actor_user_id   uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    detail          text,
    occurred_at     timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS idx_task_activity_task ON app.task_activity (task_id, occurred_at);

CREATE TABLE IF NOT EXISTS app.task_completion (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    task_id         uuid NOT NULL REFERENCES app.task(id) ON DELETE RESTRICT,
    assignment_id   uuid NOT NULL REFERENCES app.task_assignment(id) ON DELETE RESTRICT,
    confirmed_by    uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    outcome         text NOT NULL DEFAULT 'completed',
    completed_at    timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_task_completion_task UNIQUE (task_id),
    CONSTRAINT uq_task_completion_assignment UNIQUE (assignment_id),
    CONSTRAINT ck_task_completion_outcome CHECK (outcome IN ('completed','cancelled','disputed'))
);
