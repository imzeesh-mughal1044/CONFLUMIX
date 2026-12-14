-- Post-migration integrity checks; fixtures never commit and no Storage object is created.
-- Run via TaskExecutionRules.Tests --constraints using the actual restricted
-- API connection. The MCP management role cannot SET ROLE to the login role.
-- All fixture operations use that login. This is NOT JWT/API acceptance.
BEGIN;
SET LOCAL ROLE conflumix_api_login;
DO $checks$
DECLARE
    existing_assignment record;
    task_id uuid := gen_random_uuid(); proposal_id uuid := gen_random_uuid();
    assignment_id uuid := gen_random_uuid(); submission_id uuid := gen_random_uuid();
    revision_id uuid := gen_random_uuid(); asset_id uuid := gen_random_uuid();
BEGIN
    SELECT a.* INTO STRICT existing_assignment FROM app.task_assignment a ORDER BY a.assigned_at,a.id LIMIT 1;
    INSERT INTO app.task(id,owner_user_id,title,slug,description,expected_outcome,budget_type,status)
    VALUES(task_id,existing_assignment.owner_user_id,'Rollback-only migration verification',
        'rollback-verification-'||task_id,'Rollback-only relational fixture','Verify relationships','fixed','in_progress');
    INSERT INTO app.task_proposal(id,task_id,solver_user_id,approach,status,submitted_at)
    VALUES(proposal_id,task_id,existing_assignment.solver_user_id,'Rollback-only proposal','accepted',now());
    INSERT INTO app.task_assignment(id,task_id,proposal_id,owner_user_id,solver_user_id)
    VALUES(assignment_id,task_id,proposal_id,existing_assignment.owner_user_id,existing_assignment.solver_user_id);
    INSERT INTO app.task_submission(id,task_id,assignment_id,version,submitted_by,message,deliverable_description)
    VALUES(submission_id,task_id,assignment_id,1,existing_assignment.solver_user_id,'Rollback-only submission','Rollback-only description');
    INSERT INTO app.task_revision(id,task_id,submission_id,requested_by,instructions)
    VALUES(revision_id,task_id,submission_id,existing_assignment.owner_user_id,'Rollback-only revision');
    INSERT INTO app.task_submission(task_id,assignment_id,version,submitted_by,message,deliverable_description,revision_id)
    VALUES(task_id,assignment_id,2,existing_assignment.solver_user_id,'Rollback-only revised submission','Rollback-only description',revision_id);

    BEGIN
        INSERT INTO app.task_submission(task_id,assignment_id,version,submitted_by,message,deliverable_description)
        VALUES(task_id,assignment_id,2,existing_assignment.solver_user_id,'Duplicate','Duplicate');
        RAISE EXCEPTION 'Duplicate task/version unexpectedly accepted';
    EXCEPTION WHEN unique_violation THEN NULL; END;
    BEGIN
        INSERT INTO app.task_submission(task_id,assignment_id,version,submitted_by,message,deliverable_description,revision_id)
        VALUES(task_id,assignment_id,3,existing_assignment.solver_user_id,'Duplicate revision','Duplicate revision',revision_id);
        RAISE EXCEPTION 'Duplicate revised submission unexpectedly accepted';
    EXCEPTION WHEN unique_violation THEN NULL; END;
    BEGIN
        INSERT INTO app.task_submission(task_id,assignment_id,version,submitted_by,message,deliverable_description)
        VALUES(existing_assignment.task_id,assignment_id,1,existing_assignment.solver_user_id,'Wrong task','Wrong task');
        RAISE EXCEPTION 'Mismatched submission task unexpectedly accepted';
    EXCEPTION WHEN foreign_key_violation THEN NULL; END;
    BEGIN
        INSERT INTO app.task_revision(task_id,submission_id,requested_by,instructions)
        VALUES(existing_assignment.task_id,submission_id,existing_assignment.owner_user_id,'Wrong task');
        RAISE EXCEPTION 'Mismatched revision task unexpectedly accepted';
    EXCEPTION WHEN foreign_key_violation THEN NULL; END;
    BEGIN
        INSERT INTO app.review(author_user_id,subject_user_id,mode,task_id,rating,comment)
        VALUES(existing_assignment.owner_user_id,existing_assignment.solver_user_id,'forge',task_id,5,repeat('x',2001));
        RAISE EXCEPTION 'Overlong shared feedback unexpectedly accepted';
    EXCEPTION WHEN check_violation THEN NULL; END;

    INSERT INTO app.uploaded_asset(id,owner_user_id,purpose,bucket,object_path,original_filename,mime_type,byte_size,visibility)
    VALUES(asset_id,existing_assignment.solver_user_id,'task_attachment','forge-task-attachments',
        (SELECT auth_user_id::text FROM app.app_user WHERE id=existing_assignment.solver_user_id)||'/'||asset_id,
        'rollback-only.pdf','application/pdf',1,'private');
    BEGIN
        INSERT INTO app.task_attachment(task_id,asset_id,assignment_id)
        VALUES(existing_assignment.task_id,asset_id,assignment_id);
        RAISE EXCEPTION 'Mismatched attachment assignment unexpectedly accepted';
    EXCEPTION WHEN foreign_key_violation THEN NULL; END;
    BEGIN
        INSERT INTO app.task_attachment(task_id,asset_id,submission_id)
        VALUES(task_id,asset_id,submission_id);
        RAISE EXCEPTION 'Submission without assignment unexpectedly accepted';
    EXCEPTION WHEN check_violation THEN NULL; END;
    BEGIN
        INSERT INTO app.task_attachment(task_id,asset_id,assignment_id,submission_id)
        VALUES(task_id,asset_id,assignment_id,gen_random_uuid());
        RAISE EXCEPTION 'Missing submission reference unexpectedly accepted';
    EXCEPTION WHEN foreign_key_violation THEN NULL; END;
    INSERT INTO app.task_attachment(task_id,asset_id,assignment_id,submission_id)
    VALUES(task_id,asset_id,assignment_id,submission_id);
END $checks$;
SELECT current_user AS fixture_role,'PASS' AS result,10 AS integrity_checks,
    'Rollback-only fixtures; not authenticated API or file-delivery acceptance' AS scope;
ROLLBACK;
