-- Applied through MCP as 20261207161200; local version reconciled to hosted history.
CREATE TABLE app.task_attachment (
id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
task_id uuid NOT NULL REFERENCES app.task(id) ON DELETE CASCADE,
asset_id uuid NOT NULL UNIQUE REFERENCES app.uploaded_asset(id) ON DELETE RESTRICT,
created_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX idx_task_attachment_task ON app.task_attachment(task_id);
GRANT SELECT, INSERT, DELETE ON app.task_attachment TO conflumix_app;
INSERT INTO storage.buckets(id,name,public,file_size_limit,allowed_mime_types)
VALUES ('forge-task-attachments','forge-task-attachments',false,5242880,ARRAY['image/jpeg','image/png','image/webp','application/pdf'])
ON CONFLICT (id) DO NOTHING;
CREATE POLICY forge_attachment_owner_insert ON storage.objects FOR INSERT TO authenticated WITH CHECK (bucket_id='forge-task-attachments' AND (storage.foldername(name))[1]=auth.uid()::text);
CREATE POLICY forge_attachment_owner_select ON storage.objects FOR SELECT TO authenticated USING (bucket_id='forge-task-attachments' AND (storage.foldername(name))[1]=auth.uid()::text);
CREATE POLICY forge_attachment_owner_delete ON storage.objects FOR DELETE TO authenticated USING (bucket_id='forge-task-attachments' AND (storage.foldername(name))[1]=auth.uid()::text);
