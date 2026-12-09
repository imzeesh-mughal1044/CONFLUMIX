-- Default schema grants can add UPDATE/DELETE to new app tables; audit events stay append-only.
revoke update, delete on app.promotion_event from conflumix_app;
