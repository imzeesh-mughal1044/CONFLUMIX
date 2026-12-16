-- The existing app-schema default grants include writes; narrow the new union view to reads.
REVOKE INSERT, UPDATE, DELETE ON app.task_required_skill FROM conflumix_app;
