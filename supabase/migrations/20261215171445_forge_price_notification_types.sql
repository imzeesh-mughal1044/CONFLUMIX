-- Approved FORGE event taxonomy; deploy only after explicit migration approval.
-- Add reference codes only. Preserve existing codes, labels, notification history,
-- read state, defaults and privileges. No tables, enums or constraints are changed.
INSERT INTO ref.notification_type (code, label) VALUES
    ('task_price_proposed', 'Task compensation proposed'),
    ('task_price_confirmed', 'Task compensation confirmed'),
    ('task_price_declined', 'Task compensation declined')
ON CONFLICT (code) DO NOTHING;
