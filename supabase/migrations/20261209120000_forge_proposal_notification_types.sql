-- BE-TSM-04/05: notification events already required by the persistent FORGE proposal lifecycle.
INSERT INTO ref.notification_type (code, label) VALUES
    ('proposal_withdrawn', 'Proposal withdrawn'),
    ('proposal_rejected', 'Proposal not selected')
ON CONFLICT (code) DO NOTHING;
