-- Applied through MCP as 20261207152307; local version reconciled to hosted history.
ALTER TABLE app.task ADD COLUMN IF NOT EXISTS category_fields jsonb NOT NULL DEFAULT '{}'::jsonb CHECK (jsonb_typeof(category_fields) = 'object'), ADD COLUMN IF NOT EXISTS compensation_conditions text NOT NULL DEFAULT '';
