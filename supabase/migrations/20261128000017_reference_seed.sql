-- CONFLUMIX migration 20261128000017: reference_seed
-- Source: docs/database/schema.sql and docs/database/MIGRATION_PLAN.md
-- Scope: managed Supabase PostgreSQL; no application secrets in this file.
-- Full TROVE taxonomy source: apps/web/src/data/product-taxonomy.ts
-- (23 parents, 117 subcategories; the draft comment saying 23 is stale).
-- Full RELAY taxonomy source: apps/web/src/data/reuse.ts
-- (35 flat categories).
-- TROVE parentAttributeTemplates are attached to parent categories; subcategoryAttributeTemplates
-- are attached to their exact subcategory; categoryAdditionalAttributes are attached to
-- subcategories that have no explicit template, matching the frontend attribute resolver.
-- TROVE labels are seeded as non-required text definitions because the frontend does not
-- declare their data types; RELAY types/required flags come from reuse-attributes.ts.
-- Source-derived taxonomy rows intentionally use ON CONFLICT DO UPDATE on (mode, slug)
-- so re-running the generator restores source names, hierarchy, order and definitions;
-- base vocabulary seeds use DO NOTHING. No fabricated business transactions are seeded.

INSERT INTO ref.role (key, name, description) VALUES
    ('platform_admin', 'Platform Administrator', 'Privileged platform governance and moderation.'),
    ('moderator', 'Moderator', 'Listing and content moderation.'),
    ('support', 'Support', 'Read-mostly support access, no governance decisions.')
ON CONFLICT (key) DO NOTHING;

INSERT INTO ref.return_reason (code, label, sort_order) VALUES
    ('wrong_size', 'Wrong Size', 10),
    ('compatibility_problem', 'Compatibility Issue', 20),
    ('description_mismatch', 'Description Mismatch', 30),
    ('wrong_product', 'Wrong Product', 40),
    ('damaged_product', 'Damaged Product', 50),
    ('quality_issue', 'Quality Issue', 60),
    ('missing_feature', 'Missing Feature', 70),
    ('changed_mind', 'Changed Mind', 80),
    ('other', 'Other', 90)
ON CONFLICT (code) DO NOTHING;

INSERT INTO ref.notification_type (code, label) VALUES
    ('offer_received', 'Offer received'),
    ('offer_countered', 'Offer countered'),
    ('offer_accepted', 'Offer accepted'),
    ('reservation_expiring', 'Reservation expiring'),
    ('reservation_expired', 'Reservation expired'),
    ('claim_submitted', 'Claim submitted'),
    ('claim_approved', 'Claim approved'),
    ('claim_rejected', 'Claim rejected'),
    ('proposal_received', 'Proposal received'),
    ('proposal_selected', 'Proposal selected'),
    ('submission_received', 'Submission received'),
    ('revision_requested', 'Revision requested'),
    ('task_completed', 'Task completed'),
    ('bulk_operation_finished', 'Bulk operation finished'),
    ('return_status_changed', 'Return status changed'),
    ('moderation_decision', 'Moderation decision'),
    ('transition_completed', 'Cross-mode transition completed'),
    ('admin_alert', 'Administrative alert')
ON CONFLICT (code) DO NOTHING;

INSERT INTO ref.locality (name, slug, city) VALUES
    ('DHA Phase 6', 'dha-phase-6', 'Lahore'),
    ('Gulberg', 'gulberg', 'Lahore'),
    ('Johar Town', 'johar-town', 'Lahore'),
    ('Model Town', 'model-town', 'Lahore'),
    ('Wapda Town', 'wapda-town', 'Lahore')
ON CONFLICT (slug) DO NOTHING;

INSERT INTO ref.category (mode, name, slug, sort_order) VALUES
    ('forge', 'Design', 'design', 10),
    ('forge', 'Writing', 'writing', 20),
    ('forge', 'Programming', 'programming', 30),
    ('forge', 'Data Analysis', 'data-analysis', 40),
    ('forge', 'Research', 'research', 50),
    ('forge', 'Office and Digital Support', 'office-digital-support', 60),
    ('haven', 'Education and Books', 'education-books', 10),
    ('haven', 'Clothing and Bedding', 'clothing-bedding', 20),
    ('haven', 'Food and Essential Supplies', 'food-essentials', 30),
    ('haven', 'Furniture and Home Items', 'furniture-home', 40),
    ('haven', 'Electronics and Laptops', 'electronics-laptops', 50),
    ('haven', 'Medical or Mobility Equipment', 'medical-mobility', 60),
    ('haven', 'Other Supported Resources', 'other-resources', 70)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = NULL,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

WITH p AS (
    INSERT INTO ref.category (mode, name, slug, sort_order)
    VALUES ('trove', 'Mobiles & Tablets', 'mobiles-tablets', 10)
    ON CONFLICT (mode, slug) DO UPDATE SET
        name = EXCLUDED.name,
        parent_id = NULL,
        sort_order = EXCLUDED.sort_order,
        is_active = true,
        updated_at = now()
    RETURNING id
)
INSERT INTO ref.category (mode, parent_id, name, slug, sort_order)
SELECT 'trove', p.id, v.name, v.slug, v.sort_order
FROM p CROSS JOIN (VALUES
    ('Smartphones', 'mobiles-tablets-smartphones', 10),
    ('Feature Phones', 'mobiles-tablets-feature-phones', 20),
    ('Tablets', 'mobiles-tablets-tablets', 30),
    ('Mobile Accessories', 'mobiles-tablets-mobile-accessories', 40)
) AS v(name, slug, sort_order)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = EXCLUDED.parent_id,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

WITH p AS (
    INSERT INTO ref.category (mode, name, slug, sort_order)
    VALUES ('trove', 'Computers & Laptops', 'computers-laptops', 20)
    ON CONFLICT (mode, slug) DO UPDATE SET
        name = EXCLUDED.name,
        parent_id = NULL,
        sort_order = EXCLUDED.sort_order,
        is_active = true,
        updated_at = now()
    RETURNING id
)
INSERT INTO ref.category (mode, parent_id, name, slug, sort_order)
SELECT 'trove', p.id, v.name, v.slug, v.sort_order
FROM p CROSS JOIN (VALUES
    ('Laptops', 'computers-laptops-laptops', 10),
    ('Desktop PCs', 'computers-laptops-desktop-pcs', 20),
    ('Monitors', 'computers-laptops-monitors', 30),
    ('Computer Components', 'computers-laptops-computer-components', 40),
    ('Computer Accessories', 'computers-laptops-computer-accessories', 50)
) AS v(name, slug, sort_order)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = EXCLUDED.parent_id,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

WITH p AS (
    INSERT INTO ref.category (mode, name, slug, sort_order)
    VALUES ('trove', 'Electronics & Smart Devices', 'electronics-smart-devices', 30)
    ON CONFLICT (mode, slug) DO UPDATE SET
        name = EXCLUDED.name,
        parent_id = NULL,
        sort_order = EXCLUDED.sort_order,
        is_active = true,
        updated_at = now()
    RETURNING id
)
INSERT INTO ref.category (mode, parent_id, name, slug, sort_order)
SELECT 'trove', p.id, v.name, v.slug, v.sort_order
FROM p CROSS JOIN (VALUES
    ('TVs', 'electronics-smart-devices-tvs', 10),
    ('Audio Devices', 'electronics-smart-devices-audio-devices', 20),
    ('Cameras', 'electronics-smart-devices-cameras', 30),
    ('Smart Watches', 'electronics-smart-devices-smart-watches', 40),
    ('Smart Home Devices', 'electronics-smart-devices-smart-home-devices', 50)
) AS v(name, slug, sort_order)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = EXCLUDED.parent_id,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

WITH p AS (
    INSERT INTO ref.category (mode, name, slug, sort_order)
    VALUES ('trove', 'Gaming', 'gaming', 40)
    ON CONFLICT (mode, slug) DO UPDATE SET
        name = EXCLUDED.name,
        parent_id = NULL,
        sort_order = EXCLUDED.sort_order,
        is_active = true,
        updated_at = now()
    RETURNING id
)
INSERT INTO ref.category (mode, parent_id, name, slug, sort_order)
SELECT 'trove', p.id, v.name, v.slug, v.sort_order
FROM p CROSS JOIN (VALUES
    ('Gaming Consoles', 'gaming-gaming-consoles', 10),
    ('Video Games', 'gaming-video-games', 20),
    ('Gaming PCs', 'gaming-gaming-pcs', 30),
    ('Controllers', 'gaming-controllers', 40),
    ('Gaming Accessories', 'gaming-gaming-accessories', 50)
) AS v(name, slug, sort_order)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = EXCLUDED.parent_id,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

WITH p AS (
    INSERT INTO ref.category (mode, name, slug, sort_order)
    VALUES ('trove', 'Clothing & Fashion', 'clothing-fashion', 50)
    ON CONFLICT (mode, slug) DO UPDATE SET
        name = EXCLUDED.name,
        parent_id = NULL,
        sort_order = EXCLUDED.sort_order,
        is_active = true,
        updated_at = now()
    RETURNING id
)
INSERT INTO ref.category (mode, parent_id, name, slug, sort_order)
SELECT 'trove', p.id, v.name, v.slug, v.sort_order
FROM p CROSS JOIN (VALUES
    ('Men''s Clothing', 'clothing-fashion-mens-clothing', 10),
    ('Women''s Clothing', 'clothing-fashion-womens-clothing', 20),
    ('Kids'' Clothing', 'clothing-fashion-kids-clothing', 30),
    ('Shoes', 'clothing-fashion-shoes', 40),
    ('Bags & Accessories', 'clothing-fashion-bags-accessories', 50)
) AS v(name, slug, sort_order)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = EXCLUDED.parent_id,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

WITH p AS (
    INSERT INTO ref.category (mode, name, slug, sort_order)
    VALUES ('trove', 'Jewelry & Watches', 'jewelry-watches', 60)
    ON CONFLICT (mode, slug) DO UPDATE SET
        name = EXCLUDED.name,
        parent_id = NULL,
        sort_order = EXCLUDED.sort_order,
        is_active = true,
        updated_at = now()
    RETURNING id
)
INSERT INTO ref.category (mode, parent_id, name, slug, sort_order)
SELECT 'trove', p.id, v.name, v.slug, v.sort_order
FROM p CROSS JOIN (VALUES
    ('Men''s Watches', 'jewelry-watches-mens-watches', 10),
    ('Women''s Watches', 'jewelry-watches-womens-watches', 20),
    ('Fashion Jewelry', 'jewelry-watches-fashion-jewelry', 30),
    ('Fine Jewelry', 'jewelry-watches-fine-jewelry', 40),
    ('Jewelry Accessories', 'jewelry-watches-jewelry-accessories', 50)
) AS v(name, slug, sort_order)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = EXCLUDED.parent_id,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

WITH p AS (
    INSERT INTO ref.category (mode, name, slug, sort_order)
    VALUES ('trove', 'Beauty & Personal Care', 'beauty-personal-care', 70)
    ON CONFLICT (mode, slug) DO UPDATE SET
        name = EXCLUDED.name,
        parent_id = NULL,
        sort_order = EXCLUDED.sort_order,
        is_active = true,
        updated_at = now()
    RETURNING id
)
INSERT INTO ref.category (mode, parent_id, name, slug, sort_order)
SELECT 'trove', p.id, v.name, v.slug, v.sort_order
FROM p CROSS JOIN (VALUES
    ('Skincare', 'beauty-personal-care-skincare', 10),
    ('Makeup', 'beauty-personal-care-makeup', 20),
    ('Hair Care', 'beauty-personal-care-hair-care', 30),
    ('Fragrances', 'beauty-personal-care-fragrances', 40),
    ('Grooming', 'beauty-personal-care-grooming', 50),
    ('Personal Care', 'beauty-personal-care-personal-care', 60)
) AS v(name, slug, sort_order)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = EXCLUDED.parent_id,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

WITH p AS (
    INSERT INTO ref.category (mode, name, slug, sort_order)
    VALUES ('trove', 'Home & Living', 'home-living', 80)
    ON CONFLICT (mode, slug) DO UPDATE SET
        name = EXCLUDED.name,
        parent_id = NULL,
        sort_order = EXCLUDED.sort_order,
        is_active = true,
        updated_at = now()
    RETURNING id
)
INSERT INTO ref.category (mode, parent_id, name, slug, sort_order)
SELECT 'trove', p.id, v.name, v.slug, v.sort_order
FROM p CROSS JOIN (VALUES
    ('Furniture', 'home-living-furniture', 10),
    ('Home Décor', 'home-living-home-decor', 20),
    ('Bedding', 'home-living-bedding', 30),
    ('Bathroom Products', 'home-living-bathroom-products', 40),
    ('Storage & Organization', 'home-living-storage-organization', 50)
) AS v(name, slug, sort_order)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = EXCLUDED.parent_id,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

WITH p AS (
    INSERT INTO ref.category (mode, name, slug, sort_order)
    VALUES ('trove', 'Kitchen & Dining', 'kitchen-dining', 90)
    ON CONFLICT (mode, slug) DO UPDATE SET
        name = EXCLUDED.name,
        parent_id = NULL,
        sort_order = EXCLUDED.sort_order,
        is_active = true,
        updated_at = now()
    RETURNING id
)
INSERT INTO ref.category (mode, parent_id, name, slug, sort_order)
SELECT 'trove', p.id, v.name, v.slug, v.sort_order
FROM p CROSS JOIN (VALUES
    ('Cookware', 'kitchen-dining-cookware', 10),
    ('Dinnerware', 'kitchen-dining-dinnerware', 20),
    ('Kitchen Tools', 'kitchen-dining-kitchen-tools', 30),
    ('Food Storage', 'kitchen-dining-food-storage', 40),
    ('Drinkware', 'kitchen-dining-drinkware', 50)
) AS v(name, slug, sort_order)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = EXCLUDED.parent_id,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

WITH p AS (
    INSERT INTO ref.category (mode, name, slug, sort_order)
    VALUES ('trove', 'Home Appliances', 'home-appliances', 100)
    ON CONFLICT (mode, slug) DO UPDATE SET
        name = EXCLUDED.name,
        parent_id = NULL,
        sort_order = EXCLUDED.sort_order,
        is_active = true,
        updated_at = now()
    RETURNING id
)
INSERT INTO ref.category (mode, parent_id, name, slug, sort_order)
SELECT 'trove', p.id, v.name, v.slug, v.sort_order
FROM p CROSS JOIN (VALUES
    ('Refrigerators', 'home-appliances-refrigerators', 10),
    ('Washing Machines', 'home-appliances-washing-machines', 20),
    ('Air Conditioners', 'home-appliances-air-conditioners', 30),
    ('Vacuum Cleaners', 'home-appliances-vacuum-cleaners', 40),
    ('Small Appliances', 'home-appliances-small-appliances', 50)
) AS v(name, slug, sort_order)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = EXCLUDED.parent_id,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

WITH p AS (
    INSERT INTO ref.category (mode, name, slug, sort_order)
    VALUES ('trove', 'Sports & Fitness', 'sports-fitness', 110)
    ON CONFLICT (mode, slug) DO UPDATE SET
        name = EXCLUDED.name,
        parent_id = NULL,
        sort_order = EXCLUDED.sort_order,
        is_active = true,
        updated_at = now()
    RETURNING id
)
INSERT INTO ref.category (mode, parent_id, name, slug, sort_order)
SELECT 'trove', p.id, v.name, v.slug, v.sort_order
FROM p CROSS JOIN (VALUES
    ('Fitness Equipment', 'sports-fitness-fitness-equipment', 10),
    ('Exercise Accessories', 'sports-fitness-exercise-accessories', 20),
    ('Team Sports', 'sports-fitness-team-sports', 30),
    ('Racket Sports', 'sports-fitness-racket-sports', 40),
    ('Sports Accessories', 'sports-fitness-sports-accessories', 50)
) AS v(name, slug, sort_order)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = EXCLUDED.parent_id,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

WITH p AS (
    INSERT INTO ref.category (mode, name, slug, sort_order)
    VALUES ('trove', 'Outdoor & Travel', 'outdoor-travel', 120)
    ON CONFLICT (mode, slug) DO UPDATE SET
        name = EXCLUDED.name,
        parent_id = NULL,
        sort_order = EXCLUDED.sort_order,
        is_active = true,
        updated_at = now()
    RETURNING id
)
INSERT INTO ref.category (mode, parent_id, name, slug, sort_order)
SELECT 'trove', p.id, v.name, v.slug, v.sort_order
FROM p CROSS JOIN (VALUES
    ('Camping Equipment', 'outdoor-travel-camping-equipment', 10),
    ('Hiking Equipment', 'outdoor-travel-hiking-equipment', 20),
    ('Outdoor Gear', 'outdoor-travel-outdoor-gear', 30),
    ('Luggage', 'outdoor-travel-luggage', 40),
    ('Travel Accessories', 'outdoor-travel-travel-accessories', 50)
) AS v(name, slug, sort_order)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = EXCLUDED.parent_id,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

WITH p AS (
    INSERT INTO ref.category (mode, name, slug, sort_order)
    VALUES ('trove', 'Automotive & Motorbike', 'automotive-motorbike', 130)
    ON CONFLICT (mode, slug) DO UPDATE SET
        name = EXCLUDED.name,
        parent_id = NULL,
        sort_order = EXCLUDED.sort_order,
        is_active = true,
        updated_at = now()
    RETURNING id
)
INSERT INTO ref.category (mode, parent_id, name, slug, sort_order)
SELECT 'trove', p.id, v.name, v.slug, v.sort_order
FROM p CROSS JOIN (VALUES
    ('Car Parts', 'automotive-motorbike-car-parts', 10),
    ('Motorcycle Parts', 'automotive-motorbike-motorcycle-parts', 20),
    ('Car Accessories', 'automotive-motorbike-car-accessories', 30),
    ('Motorcycle Accessories', 'automotive-motorbike-motorcycle-accessories', 40),
    ('Car Care', 'automotive-motorbike-car-care', 50),
    ('Automotive Electronics', 'automotive-motorbike-automotive-electronics', 60)
) AS v(name, slug, sort_order)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = EXCLUDED.parent_id,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

WITH p AS (
    INSERT INTO ref.category (mode, name, slug, sort_order)
    VALUES ('trove', 'Baby & Kids', 'baby-kids', 140)
    ON CONFLICT (mode, slug) DO UPDATE SET
        name = EXCLUDED.name,
        parent_id = NULL,
        sort_order = EXCLUDED.sort_order,
        is_active = true,
        updated_at = now()
    RETURNING id
)
INSERT INTO ref.category (mode, parent_id, name, slug, sort_order)
SELECT 'trove', p.id, v.name, v.slug, v.sort_order
FROM p CROSS JOIN (VALUES
    ('Baby Gear', 'baby-kids-baby-gear', 10),
    ('Feeding Products', 'baby-kids-feeding-products', 20),
    ('Nursery Products', 'baby-kids-nursery-products', 30),
    ('Kids Clothing', 'baby-kids-kids-clothing', 40),
    ('Baby Care', 'baby-kids-baby-care', 50)
) AS v(name, slug, sort_order)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = EXCLUDED.parent_id,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

WITH p AS (
    INSERT INTO ref.category (mode, name, slug, sort_order)
    VALUES ('trove', 'Toys & Games', 'toys-games', 150)
    ON CONFLICT (mode, slug) DO UPDATE SET
        name = EXCLUDED.name,
        parent_id = NULL,
        sort_order = EXCLUDED.sort_order,
        is_active = true,
        updated_at = now()
    RETURNING id
)
INSERT INTO ref.category (mode, parent_id, name, slug, sort_order)
SELECT 'trove', p.id, v.name, v.slug, v.sort_order
FROM p CROSS JOIN (VALUES
    ('Educational Toys', 'toys-games-educational-toys', 10),
    ('Dolls', 'toys-games-dolls', 20),
    ('Action Figures', 'toys-games-action-figures', 30),
    ('Building Toys', 'toys-games-building-toys', 40),
    ('Board Games', 'toys-games-board-games', 50),
    ('Outdoor Toys', 'toys-games-outdoor-toys', 60)
) AS v(name, slug, sort_order)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = EXCLUDED.parent_id,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

WITH p AS (
    INSERT INTO ref.category (mode, name, slug, sort_order)
    VALUES ('trove', 'Books & Media', 'books-media', 160)
    ON CONFLICT (mode, slug) DO UPDATE SET
        name = EXCLUDED.name,
        parent_id = NULL,
        sort_order = EXCLUDED.sort_order,
        is_active = true,
        updated_at = now()
    RETURNING id
)
INSERT INTO ref.category (mode, parent_id, name, slug, sort_order)
SELECT 'trove', p.id, v.name, v.slug, v.sort_order
FROM p CROSS JOIN (VALUES
    ('Books', 'books-media-books', 10),
    ('Educational Books', 'books-media-educational-books', 20),
    ('Magazines', 'books-media-magazines', 30),
    ('Comics', 'books-media-comics', 40),
    ('Physical Media', 'books-media-physical-media', 50)
) AS v(name, slug, sort_order)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = EXCLUDED.parent_id,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

WITH p AS (
    INSERT INTO ref.category (mode, name, slug, sort_order)
    VALUES ('trove', 'Stationery & Office Supplies', 'stationery-office-supplies', 170)
    ON CONFLICT (mode, slug) DO UPDATE SET
        name = EXCLUDED.name,
        parent_id = NULL,
        sort_order = EXCLUDED.sort_order,
        is_active = true,
        updated_at = now()
    RETURNING id
)
INSERT INTO ref.category (mode, parent_id, name, slug, sort_order)
SELECT 'trove', p.id, v.name, v.slug, v.sort_order
FROM p CROSS JOIN (VALUES
    ('Notebooks', 'stationery-office-supplies-notebooks', 10),
    ('Writing Supplies', 'stationery-office-supplies-writing-supplies', 20),
    ('School Supplies', 'stationery-office-supplies-school-supplies', 30),
    ('Office Supplies', 'stationery-office-supplies-office-supplies', 40),
    ('Office Equipment', 'stationery-office-supplies-office-equipment', 50)
) AS v(name, slug, sort_order)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = EXCLUDED.parent_id,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

WITH p AS (
    INSERT INTO ref.category (mode, name, slug, sort_order)
    VALUES ('trove', 'Arts, Crafts & Sewing', 'arts-crafts-sewing', 180)
    ON CONFLICT (mode, slug) DO UPDATE SET
        name = EXCLUDED.name,
        parent_id = NULL,
        sort_order = EXCLUDED.sort_order,
        is_active = true,
        updated_at = now()
    RETURNING id
)
INSERT INTO ref.category (mode, parent_id, name, slug, sort_order)
SELECT 'trove', p.id, v.name, v.slug, v.sort_order
FROM p CROSS JOIN (VALUES
    ('Art Supplies', 'arts-crafts-sewing-art-supplies', 10),
    ('Craft Materials', 'arts-crafts-sewing-craft-materials', 20),
    ('Sewing Supplies', 'arts-crafts-sewing-sewing-supplies', 30),
    ('Fabric', 'arts-crafts-sewing-fabric', 40),
    ('DIY Supplies', 'arts-crafts-sewing-diy-supplies', 50)
) AS v(name, slug, sort_order)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = EXCLUDED.parent_id,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

WITH p AS (
    INSERT INTO ref.category (mode, name, slug, sort_order)
    VALUES ('trove', 'Tools & Home Improvement', 'tools-home-improvement', 190)
    ON CONFLICT (mode, slug) DO UPDATE SET
        name = EXCLUDED.name,
        parent_id = NULL,
        sort_order = EXCLUDED.sort_order,
        is_active = true,
        updated_at = now()
    RETURNING id
)
INSERT INTO ref.category (mode, parent_id, name, slug, sort_order)
SELECT 'trove', p.id, v.name, v.slug, v.sort_order
FROM p CROSS JOIN (VALUES
    ('Hand Tools', 'tools-home-improvement-hand-tools', 10),
    ('Power Tools', 'tools-home-improvement-power-tools', 20),
    ('Electrical Supplies', 'tools-home-improvement-electrical-supplies', 30),
    ('Plumbing Supplies', 'tools-home-improvement-plumbing-supplies', 40),
    ('Hardware', 'tools-home-improvement-hardware', 50)
) AS v(name, slug, sort_order)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = EXCLUDED.parent_id,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

WITH p AS (
    INSERT INTO ref.category (mode, name, slug, sort_order)
    VALUES ('trove', 'Garden & Outdoor Living', 'garden-outdoor-living', 200)
    ON CONFLICT (mode, slug) DO UPDATE SET
        name = EXCLUDED.name,
        parent_id = NULL,
        sort_order = EXCLUDED.sort_order,
        is_active = true,
        updated_at = now()
    RETURNING id
)
INSERT INTO ref.category (mode, parent_id, name, slug, sort_order)
SELECT 'trove', p.id, v.name, v.slug, v.sort_order
FROM p CROSS JOIN (VALUES
    ('Gardening Tools', 'garden-outdoor-living-gardening-tools', 10),
    ('Plants & Seeds', 'garden-outdoor-living-plants-seeds', 20),
    ('Garden Accessories', 'garden-outdoor-living-garden-accessories', 30),
    ('Outdoor Furniture', 'garden-outdoor-living-outdoor-furniture', 40),
    ('Outdoor Décor', 'garden-outdoor-living-outdoor-decor', 50)
) AS v(name, slug, sort_order)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = EXCLUDED.parent_id,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

WITH p AS (
    INSERT INTO ref.category (mode, name, slug, sort_order)
    VALUES ('trove', 'Pet Supplies', 'pet-supplies', 210)
    ON CONFLICT (mode, slug) DO UPDATE SET
        name = EXCLUDED.name,
        parent_id = NULL,
        sort_order = EXCLUDED.sort_order,
        is_active = true,
        updated_at = now()
    RETURNING id
)
INSERT INTO ref.category (mode, parent_id, name, slug, sort_order)
SELECT 'trove', p.id, v.name, v.slug, v.sort_order
FROM p CROSS JOIN (VALUES
    ('Dog Supplies', 'pet-supplies-dog-supplies', 10),
    ('Cat Supplies', 'pet-supplies-cat-supplies', 20),
    ('Bird Supplies', 'pet-supplies-bird-supplies', 30),
    ('Fish & Aquarium Supplies', 'pet-supplies-fish-aquarium-supplies', 40),
    ('Other Pet Supplies', 'pet-supplies-other-pet-supplies', 50)
) AS v(name, slug, sort_order)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = EXCLUDED.parent_id,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

WITH p AS (
    INSERT INTO ref.category (mode, name, slug, sort_order)
    VALUES ('trove', 'Musical Instruments & Audio Gear', 'musical-instruments-audio-gear', 220)
    ON CONFLICT (mode, slug) DO UPDATE SET
        name = EXCLUDED.name,
        parent_id = NULL,
        sort_order = EXCLUDED.sort_order,
        is_active = true,
        updated_at = now()
    RETURNING id
)
INSERT INTO ref.category (mode, parent_id, name, slug, sort_order)
SELECT 'trove', p.id, v.name, v.slug, v.sort_order
FROM p CROSS JOIN (VALUES
    ('Guitars', 'musical-instruments-audio-gear-guitars', 10),
    ('Keyboards & Pianos', 'musical-instruments-audio-gear-keyboards-pianos', 20),
    ('Drums & Percussion', 'musical-instruments-audio-gear-drums-percussion', 30),
    ('Studio Equipment', 'musical-instruments-audio-gear-studio-equipment', 40),
    ('Musical Accessories', 'musical-instruments-audio-gear-musical-accessories', 50)
) AS v(name, slug, sort_order)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = EXCLUDED.parent_id,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

WITH p AS (
    INSERT INTO ref.category (mode, name, slug, sort_order)
    VALUES ('trove', 'Business & Industrial', 'business-industrial', 230)
    ON CONFLICT (mode, slug) DO UPDATE SET
        name = EXCLUDED.name,
        parent_id = NULL,
        sort_order = EXCLUDED.sort_order,
        is_active = true,
        updated_at = now()
    RETURNING id
)
INSERT INTO ref.category (mode, parent_id, name, slug, sort_order)
SELECT 'trove', p.id, v.name, v.slug, v.sort_order
FROM p CROSS JOIN (VALUES
    ('Industrial Tools', 'business-industrial-industrial-tools', 10),
    ('Safety Equipment', 'business-industrial-safety-equipment', 20),
    ('Packaging Supplies', 'business-industrial-packaging-supplies', 30),
    ('Commercial Equipment', 'business-industrial-commercial-equipment', 40),
    ('Business Supplies', 'business-industrial-business-supplies', 50)
) AS v(name, slug, sort_order)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = EXCLUDED.parent_id,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

INSERT INTO ref.category (mode, name, slug, sort_order) VALUES
    ('reuse', 'Mobile Phones', 'mobile-phones', 10),
    ('reuse', 'Tablets', 'tablets', 20),
    ('reuse', 'Laptops', 'laptops', 30),
    ('reuse', 'Desktop Computers', 'desktop-computers', 40),
    ('reuse', 'Computer Accessories', 'computer-accessories', 50),
    ('reuse', 'Televisions', 'televisions', 60),
    ('reuse', 'Cameras and Photography Equipment', 'cameras-and-photography-equipment', 70),
    ('reuse', 'Audio Equipment and Headphones', 'audio-equipment-and-headphones', 80),
    ('reuse', 'Home Appliances', 'home-appliances', 90),
    ('reuse', 'Kitchen Appliances', 'kitchen-appliances', 100),
    ('reuse', 'Furniture', 'furniture', 110),
    ('reuse', 'Home Decor and Lighting', 'home-decor-and-lighting', 120),
    ('reuse', 'Clothing', 'clothing', 130),
    ('reuse', 'Shoes and Footwear', 'shoes-and-footwear', 140),
    ('reuse', 'Bags and Accessories', 'bags-and-accessories', 150),
    ('reuse', 'Watches and Jewelry', 'watches-and-jewelry', 160),
    ('reuse', 'Baby Products', 'baby-products', 170),
    ('reuse', 'Kids'' Toys and Games', 'kids-toys-and-games', 180),
    ('reuse', 'Books and Study Materials', 'books-and-study-materials', 190),
    ('reuse', 'Sports and Fitness Equipment', 'sports-and-fitness-equipment', 200),
    ('reuse', 'Musical Instruments', 'musical-instruments', 210),
    ('reuse', 'Gaming Consoles and Accessories', 'gaming-consoles-and-accessories', 220),
    ('reuse', 'Bicycles', 'bicycles', 230),
    ('reuse', 'Cars', 'cars', 240),
    ('reuse', 'Motorcycles and Scooters', 'motorcycles-and-scooters', 250),
    ('reuse', 'Car Accessories and Spare Parts', 'car-accessories-and-spare-parts', 260),
    ('reuse', 'Property and Home Fixtures', 'property-and-home-fixtures', 270),
    ('reuse', 'Tools and Hardware', 'tools-and-hardware', 280),
    ('reuse', 'Industrial and Business Equipment', 'industrial-and-business-equipment', 290),
    ('reuse', 'Collectibles and Antiques', 'collectibles-and-antiques', 300),
    ('reuse', 'Garden and Outdoor Equipment', 'garden-and-outdoor-equipment', 310),
    ('reuse', 'Health and Personal Care Devices', 'health-and-personal-care-devices', 320),
    ('reuse', 'Office Equipment and Supplies', 'office-equipment-and-supplies', 330),
    ('reuse', 'Pet Supplies', 'pet-supplies', 340),
    ('reuse', 'Other Products', 'other-products', 350)
ON CONFLICT (mode, slug) DO UPDATE SET
    name = EXCLUDED.name,
    parent_id = NULL,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE parent attributes: Mobiles & Tablets
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'mobiles-tablets'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('brand', 'Brand', 'text', false, 0),
    ('model', 'Model', 'text', false, 10),
    ('screen-size', 'Screen Size', 'text', false, 20),
    ('storage-capacity', 'Storage Capacity', 'text', false, 30),
    ('color', 'Color', 'text', false, 40),
    ('battery-capacity', 'Battery Capacity', 'text', false, 50),
    ('connectivity', 'Connectivity', 'text', false, 60),
    ('warranty', 'Warranty', 'text', false, 70)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE parent attributes: Computers & Laptops
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'computers-laptops'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('brand', 'Brand', 'text', false, 0),
    ('model', 'Model', 'text', false, 10),
    ('color', 'Color', 'text', false, 20),
    ('connectivity', 'Connectivity', 'text', false, 30),
    ('warranty', 'Warranty', 'text', false, 40)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE parent attributes: Electronics & Smart Devices
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'electronics-smart-devices'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('brand', 'Brand', 'text', false, 0),
    ('model', 'Model', 'text', false, 10),
    ('color', 'Color', 'text', false, 20),
    ('connectivity', 'Connectivity', 'text', false, 30),
    ('power-source', 'Power Source', 'text', false, 40),
    ('warranty', 'Warranty', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE parent attributes: Gaming
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'gaming'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('brand', 'Brand', 'text', false, 0),
    ('model', 'Model', 'text', false, 10),
    ('platform', 'Platform', 'text', false, 20),
    ('compatibility', 'Compatibility', 'text', false, 30),
    ('color', 'Color', 'text', false, 40),
    ('warranty', 'Warranty', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE parent attributes: Clothing & Fashion
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'clothing-fashion'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('brand', 'Brand', 'text', false, 0),
    ('color', 'Color', 'text', false, 10),
    ('material', 'Material', 'text', false, 20),
    ('size', 'Size', 'text', false, 30),
    ('target-audience', 'Target Audience', 'text', false, 40),
    ('style', 'Style', 'text', false, 50),
    ('pattern', 'Pattern', 'text', false, 60)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE parent attributes: Jewelry & Watches
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'jewelry-watches'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('brand', 'Brand', 'text', false, 0),
    ('material', 'Material', 'text', false, 10),
    ('color', 'Color', 'text', false, 20),
    ('style', 'Style', 'text', false, 30),
    ('target-audience', 'Target Audience', 'text', false, 40),
    ('warranty', 'Warranty', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE parent attributes: Beauty & Personal Care
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'beauty-personal-care'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('brand', 'Brand', 'text', false, 0),
    ('product-type', 'Product Type', 'text', false, 10),
    ('size-volume', 'Size / Volume', 'text', false, 20),
    ('target-audience', 'Target Audience', 'text', false, 30),
    ('ingredients', 'Ingredients', 'text', false, 40),
    ('expiry-date', 'Expiry Date', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE parent attributes: Home & Living
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'home-living'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('brand', 'Brand', 'text', false, 0),
    ('material', 'Material', 'text', false, 10),
    ('color', 'Color', 'text', false, 20),
    ('dimensions', 'Dimensions', 'text', false, 30),
    ('style', 'Style', 'text', false, 40),
    ('room-type', 'Room Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE parent attributes: Kitchen & Dining
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'kitchen-dining'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('brand', 'Brand', 'text', false, 0),
    ('material', 'Material', 'text', false, 10),
    ('color', 'Color', 'text', false, 20),
    ('dimensions', 'Dimensions', 'text', false, 30),
    ('capacity', 'Capacity', 'text', false, 40)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE parent attributes: Home Appliances
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'home-appliances'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('brand', 'Brand', 'text', false, 0),
    ('model', 'Model', 'text', false, 10),
    ('power-wattage', 'Power / Wattage', 'text', false, 20),
    ('voltage', 'Voltage', 'text', false, 30),
    ('energy-rating', 'Energy Rating', 'text', false, 40),
    ('color', 'Color', 'text', false, 50),
    ('warranty', 'Warranty', 'text', false, 60)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE parent attributes: Sports & Fitness
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'sports-fitness'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('brand', 'Brand', 'text', false, 0),
    ('sport-type', 'Sport Type', 'text', false, 10),
    ('material', 'Material', 'text', false, 20),
    ('size', 'Size', 'text', false, 30),
    ('target-user', 'Target User', 'text', false, 40),
    ('weight', 'Weight', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE parent attributes: Outdoor & Travel
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'outdoor-travel'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('brand', 'Brand', 'text', false, 0),
    ('material', 'Material', 'text', false, 10),
    ('color', 'Color', 'text', false, 20),
    ('size', 'Size', 'text', false, 30),
    ('weight', 'Weight', 'text', false, 40),
    ('water-resistance', 'Water Resistance', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE parent attributes: Automotive & Motorbike
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'automotive-motorbike'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('brand', 'Brand', 'text', false, 0),
    ('product-type', 'Product Type', 'text', false, 10),
    ('compatible-vehicle-make-model-year', 'Compatible Vehicle Make / Model / Year', 'text', false, 20),
    ('warranty', 'Warranty', 'text', false, 30)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE parent attributes: Baby & Kids
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'baby-kids'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('brand', 'Brand', 'text', false, 0),
    ('age-group', 'Age Group', 'text', false, 10),
    ('material', 'Material', 'text', false, 20),
    ('color', 'Color', 'text', false, 30),
    ('size', 'Size', 'text', false, 40),
    ('target-age', 'Target Age', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE parent attributes: Toys & Games
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'toys-games'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('brand', 'Brand', 'text', false, 0),
    ('age-range', 'Age Range', 'text', false, 10),
    ('material', 'Material', 'text', false, 20),
    ('product-type', 'Product Type', 'text', false, 30),
    ('number-of-players', 'Number of Players', 'text', false, 40)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE parent attributes: Books & Media
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'books-media'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('title', 'Title', 'text', false, 0),
    ('author-creator', 'Author / Creator', 'text', false, 10),
    ('language', 'Language', 'text', false, 20),
    ('publisher', 'Publisher', 'text', false, 30),
    ('publication-date', 'Publication Date', 'text', false, 40),
    ('format', 'Format', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE parent attributes: Stationery & Office Supplies
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'stationery-office-supplies'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('brand', 'Brand', 'text', false, 0),
    ('product-type', 'Product Type', 'text', false, 10),
    ('color', 'Color', 'text', false, 20),
    ('material', 'Material', 'text', false, 30),
    ('quantity', 'Quantity', 'text', false, 40)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE parent attributes: Arts, Crafts & Sewing
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'arts-crafts-sewing'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('brand', 'Brand', 'text', false, 0),
    ('material', 'Material', 'text', false, 10),
    ('color', 'Color', 'text', false, 20),
    ('product-type', 'Product Type', 'text', false, 30),
    ('quantity', 'Quantity', 'text', false, 40)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE parent attributes: Tools & Home Improvement
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'tools-home-improvement'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('brand', 'Brand', 'text', false, 0),
    ('tool-product-type', 'Tool / Product Type', 'text', false, 10),
    ('material', 'Material', 'text', false, 20),
    ('dimensions', 'Dimensions', 'text', false, 30),
    ('warranty', 'Warranty', 'text', false, 40)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE parent attributes: Garden & Outdoor Living
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'garden-outdoor-living'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('brand', 'Brand', 'text', false, 0),
    ('product-type', 'Product Type', 'text', false, 10),
    ('material', 'Material', 'text', false, 20),
    ('dimensions', 'Dimensions', 'text', false, 30),
    ('outdoor-suitability', 'Outdoor Suitability', 'text', false, 40)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE parent attributes: Pet Supplies
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'pet-supplies'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('brand', 'Brand', 'text', false, 0),
    ('product-type', 'Product Type', 'text', false, 10),
    ('pet-type', 'Pet Type', 'text', false, 20),
    ('size', 'Size', 'text', false, 30),
    ('material', 'Material', 'text', false, 40),
    ('quantity-weight', 'Quantity / Weight', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE parent attributes: Musical Instruments & Audio Gear
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'musical-instruments-audio-gear'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('brand', 'Brand', 'text', false, 0),
    ('product-type', 'Product Type', 'text', false, 10),
    ('material', 'Material', 'text', false, 20),
    ('color', 'Color', 'text', false, 30),
    ('skill-level', 'Skill Level', 'text', false, 40),
    ('warranty', 'Warranty', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE parent attributes: Business & Industrial
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'business-industrial'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('brand', 'Brand', 'text', false, 0),
    ('product-type', 'Product Type', 'text', false, 10),
    ('material', 'Material', 'text', false, 20),
    ('dimensions', 'Dimensions', 'text', false, 30),
    ('quantity', 'Quantity', 'text', false, 40),
    ('warranty', 'Warranty', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Mobiles & Tablets / Smartphones
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'mobiles-tablets-smartphones'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('ram', 'RAM', 'text', false, 0),
    ('processor', 'Processor', 'text', false, 10),
    ('operating-system', 'Operating System', 'text', false, 20),
    ('camera-specifications', 'Camera Specifications', 'text', false, 30),
    ('sim-type', 'SIM Type', 'text', false, 40),
    ('network-support', 'Network Support', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Mobiles & Tablets / Feature Phones
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'mobiles-tablets-feature-phones'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('sim-type', 'SIM Type', 'text', false, 0),
    ('network-support', 'Network Support', 'text', false, 10),
    ('physical-keyboard-type', 'Physical Keyboard Type', 'text', false, 20),
    ('memory-card-support', 'Memory Card Support', 'text', false, 30)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Mobiles & Tablets / Tablets
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'mobiles-tablets-tablets'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('ram', 'RAM', 'text', false, 0),
    ('processor', 'Processor', 'text', false, 10),
    ('operating-system', 'Operating System', 'text', false, 20),
    ('wi-fi-cellular', 'Wi-Fi / Cellular', 'text', false, 30),
    ('stylus-support', 'Stylus Support', 'text', false, 40)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Mobiles & Tablets / Mobile Accessories
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'mobiles-tablets-mobile-accessories'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('accessory-type', 'Accessory Type', 'text', false, 0),
    ('compatible-brand', 'Compatible Brand', 'text', false, 10),
    ('compatible-model', 'Compatible Model', 'text', false, 20),
    ('material', 'Material', 'text', false, 30),
    ('wired-wireless', 'Wired / Wireless', 'text', false, 40)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Computers & Laptops / Laptops
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'computers-laptops-laptops'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('processor', 'Processor', 'text', false, 0),
    ('ram', 'RAM', 'text', false, 10),
    ('storage-capacity', 'Storage Capacity', 'text', false, 20),
    ('storage-type', 'Storage Type', 'text', false, 30),
    ('gpu', 'GPU', 'text', false, 40),
    ('screen-size', 'Screen Size', 'text', false, 50),
    ('display-resolution', 'Display Resolution', 'text', false, 60),
    ('operating-system', 'Operating System', 'text', false, 70),
    ('battery-capacity', 'Battery Capacity', 'text', false, 80)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Computers & Laptops / Desktop PCs
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'computers-laptops-desktop-pcs'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('processor', 'Processor', 'text', false, 0),
    ('ram', 'RAM', 'text', false, 10),
    ('storage-capacity', 'Storage Capacity', 'text', false, 20),
    ('storage-type', 'Storage Type', 'text', false, 30),
    ('gpu', 'GPU', 'text', false, 40),
    ('operating-system', 'Operating System', 'text', false, 50),
    ('power-supply', 'Power Supply', 'text', false, 60)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Computers & Laptops / Monitors
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'computers-laptops-monitors'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('screen-size', 'Screen Size', 'text', false, 0),
    ('resolution', 'Resolution', 'text', false, 10),
    ('refresh-rate', 'Refresh Rate', 'text', false, 20),
    ('panel-type', 'Panel Type', 'text', false, 30),
    ('response-time', 'Response Time', 'text', false, 40),
    ('ports', 'Ports', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Computers & Laptops / Computer Components
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'computers-laptops-computer-components'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('component-type', 'Component Type', 'text', false, 0),
    ('compatibility', 'Compatibility', 'text', false, 10),
    ('technical-specifications', 'Technical Specifications', 'text', false, 20),
    ('power-requirements', 'Power Requirements', 'text', false, 30)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Computers & Laptops / Computer Accessories
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'computers-laptops-computer-accessories'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('accessory-type', 'Accessory Type', 'text', false, 0),
    ('compatibility', 'Compatibility', 'text', false, 10),
    ('wired-wireless', 'Wired / Wireless', 'text', false, 20),
    ('interface-type', 'Interface Type', 'text', false, 30)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Electronics & Smart Devices / TVs
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'electronics-smart-devices-tvs'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('screen-size', 'Screen Size', 'text', false, 0),
    ('display-type', 'Display Type', 'text', false, 10),
    ('resolution', 'Resolution', 'text', false, 20),
    ('refresh-rate', 'Refresh Rate', 'text', false, 30),
    ('smart-tv-platform', 'Smart TV Platform', 'text', false, 40),
    ('hdmi-usb-ports', 'HDMI / USB Ports', 'text', false, 50),
    ('audio-device-type', 'Audio Device Type', 'text', false, 60),
    ('wired-wireless', 'Wired / Wireless', 'text', false, 70),
    ('battery-life', 'Battery Life', 'text', false, 80),
    ('bluetooth-version', 'Bluetooth Version', 'text', false, 90),
    ('microphone-available', 'Microphone Available', 'text', false, 100),
    ('camera-type', 'Camera Type', 'text', false, 110),
    ('sensor-resolution', 'Sensor Resolution', 'text', false, 120),
    ('lens-type', 'Lens Type', 'text', false, 130),
    ('video-resolution', 'Video Resolution', 'text', false, 140),
    ('storage-support', 'Storage Support', 'text', false, 150),
    ('operating-system-compatibility', 'Operating System Compatibility', 'text', false, 160),
    ('health-sensors', 'Health Sensors', 'text', false, 170),
    ('water-resistance', 'Water Resistance', 'text', false, 180),
    ('device-type', 'Device Type', 'text', false, 190),
    ('smart-platform-compatibility', 'Smart Platform Compatibility', 'text', false, 200),
    ('control-method', 'Control Method', 'text', false, 210),
    ('power-requirements', 'Power Requirements', 'text', false, 220)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Electronics & Smart Devices / Audio Devices
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'electronics-smart-devices-audio-devices'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('audio-device-type', 'Audio Device Type', 'text', false, 0),
    ('wired-wireless', 'Wired / Wireless', 'text', false, 10),
    ('battery-life', 'Battery Life', 'text', false, 20),
    ('bluetooth-version', 'Bluetooth Version', 'text', false, 30),
    ('microphone-available', 'Microphone Available', 'text', false, 40)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Electronics & Smart Devices / Cameras
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'electronics-smart-devices-cameras'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('camera-type', 'Camera Type', 'text', false, 0),
    ('sensor-resolution', 'Sensor Resolution', 'text', false, 10),
    ('lens-type', 'Lens Type', 'text', false, 20),
    ('video-resolution', 'Video Resolution', 'text', false, 30),
    ('storage-support', 'Storage Support', 'text', false, 40)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Electronics & Smart Devices / Smart Watches
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'electronics-smart-devices-smart-watches'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('display-size', 'Display Size', 'text', false, 0),
    ('operating-system-compatibility', 'Operating System Compatibility', 'text', false, 10),
    ('battery-life', 'Battery Life', 'text', false, 20),
    ('health-sensors', 'Health Sensors', 'text', false, 30),
    ('water-resistance', 'Water Resistance', 'text', false, 40)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Electronics & Smart Devices / Smart Home Devices
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'electronics-smart-devices-smart-home-devices'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('device-type', 'Device Type', 'text', false, 0),
    ('smart-platform-compatibility', 'Smart Platform Compatibility', 'text', false, 10),
    ('control-method', 'Control Method', 'text', false, 20),
    ('power-requirements', 'Power Requirements', 'text', false, 30)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Gaming / Gaming Consoles
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'gaming-gaming-consoles'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('console-type', 'Console Type', 'text', false, 0),
    ('storage-capacity', 'Storage Capacity', 'text', false, 10),
    ('resolution-support', 'Resolution Support', 'text', false, 20),
    ('included-controllers', 'Included Controllers', 'text', false, 30)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Gaming / Video Games
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'gaming-video-games'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('game-title', 'Game Title', 'text', false, 0),
    ('genre', 'Genre', 'text', false, 10),
    ('platform', 'Platform', 'text', false, 20),
    ('age-rating', 'Age Rating', 'text', false, 30),
    ('game-format', 'Game Format', 'text', false, 40)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Gaming / Gaming PCs
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'gaming-gaming-pcs'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('processor', 'Processor', 'text', false, 0),
    ('ram', 'RAM', 'text', false, 10),
    ('storage', 'Storage', 'text', false, 20),
    ('gpu', 'GPU', 'text', false, 30),
    ('operating-system', 'Operating System', 'text', false, 40)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Gaming / Controllers
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'gaming-controllers'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('controller-type', 'Controller Type', 'text', false, 0),
    ('wired-wireless', 'Wired / Wireless', 'text', false, 10),
    ('supported-platforms', 'Supported Platforms', 'text', false, 20)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Gaming / Gaming Accessories
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'gaming-gaming-accessories'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('accessory-type', 'Accessory Type', 'text', false, 0),
    ('compatible-platform', 'Compatible Platform', 'text', false, 10),
    ('connectivity-type', 'Connectivity Type', 'text', false, 20)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Clothing & Fashion / Men's Clothing
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'clothing-fashion-mens-clothing'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('clothing-type', 'Clothing Type', 'text', false, 0),
    ('fit', 'Fit', 'text', false, 10),
    ('sleeve-type', 'Sleeve Type', 'text', false, 20),
    ('neck-collar-type', 'Neck / Collar Type', 'text', false, 30)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Clothing & Fashion / Women's Clothing
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'clothing-fashion-womens-clothing'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('clothing-type', 'Clothing Type', 'text', false, 0),
    ('fit', 'Fit', 'text', false, 10),
    ('sleeve-type', 'Sleeve Type', 'text', false, 20),
    ('length', 'Length', 'text', false, 30)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Clothing & Fashion / Kids' Clothing
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'clothing-fashion-kids-clothing'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('clothing-type', 'Clothing Type', 'text', false, 0),
    ('age-group', 'Age Group', 'text', false, 10),
    ('fit', 'Fit', 'text', false, 20)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Clothing & Fashion / Shoes
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'clothing-fashion-shoes'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('shoe-type', 'Shoe Type', 'text', false, 0),
    ('shoe-size', 'Shoe Size', 'text', false, 10),
    ('sole-material', 'Sole Material', 'text', false, 20),
    ('closure-type', 'Closure Type', 'text', false, 30)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Clothing & Fashion / Bags & Accessories
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'clothing-fashion-bags-accessories'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('product-type', 'Product Type', 'text', false, 0),
    ('dimensions', 'Dimensions', 'text', false, 10),
    ('material', 'Material', 'text', false, 20),
    ('closure-type', 'Closure Type', 'text', false, 30)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Jewelry & Watches / Men's Watches
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'jewelry-watches-mens-watches'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('product-type', 'Product Type', 'text', false, 0),
    ('dial-type', 'Dial Type', 'text', false, 10),
    ('strap-material', 'Strap Material', 'text', false, 20),
    ('movement-type', 'Movement Type', 'text', false, 30),
    ('gemstone-type', 'Gemstone Type', 'text', false, 40),
    ('metal-type', 'Metal Type', 'text', false, 50),
    ('size', 'Size', 'text', false, 60),
    ('water-resistance', 'Water Resistance', 'text', false, 70)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Jewelry & Watches / Women's Watches
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'jewelry-watches-womens-watches'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('product-type', 'Product Type', 'text', false, 0),
    ('dial-type', 'Dial Type', 'text', false, 10),
    ('strap-material', 'Strap Material', 'text', false, 20),
    ('movement-type', 'Movement Type', 'text', false, 30),
    ('gemstone-type', 'Gemstone Type', 'text', false, 40),
    ('metal-type', 'Metal Type', 'text', false, 50),
    ('size', 'Size', 'text', false, 60),
    ('water-resistance', 'Water Resistance', 'text', false, 70)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Jewelry & Watches / Fashion Jewelry
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'jewelry-watches-fashion-jewelry'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('product-type', 'Product Type', 'text', false, 0),
    ('dial-type', 'Dial Type', 'text', false, 10),
    ('strap-material', 'Strap Material', 'text', false, 20),
    ('movement-type', 'Movement Type', 'text', false, 30),
    ('gemstone-type', 'Gemstone Type', 'text', false, 40),
    ('metal-type', 'Metal Type', 'text', false, 50),
    ('size', 'Size', 'text', false, 60),
    ('water-resistance', 'Water Resistance', 'text', false, 70)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Jewelry & Watches / Fine Jewelry
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'jewelry-watches-fine-jewelry'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('product-type', 'Product Type', 'text', false, 0),
    ('dial-type', 'Dial Type', 'text', false, 10),
    ('strap-material', 'Strap Material', 'text', false, 20),
    ('movement-type', 'Movement Type', 'text', false, 30),
    ('gemstone-type', 'Gemstone Type', 'text', false, 40),
    ('metal-type', 'Metal Type', 'text', false, 50),
    ('size', 'Size', 'text', false, 60),
    ('water-resistance', 'Water Resistance', 'text', false, 70)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Jewelry & Watches / Jewelry Accessories
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'jewelry-watches-jewelry-accessories'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('product-type', 'Product Type', 'text', false, 0),
    ('dial-type', 'Dial Type', 'text', false, 10),
    ('strap-material', 'Strap Material', 'text', false, 20),
    ('movement-type', 'Movement Type', 'text', false, 30),
    ('gemstone-type', 'Gemstone Type', 'text', false, 40),
    ('metal-type', 'Metal Type', 'text', false, 50),
    ('size', 'Size', 'text', false, 60),
    ('water-resistance', 'Water Resistance', 'text', false, 70)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Beauty & Personal Care / Skincare
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'beauty-personal-care-skincare'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('skin-type', 'Skin Type', 'text', false, 0),
    ('hair-type', 'Hair Type', 'text', false, 10),
    ('shade', 'Shade', 'text', false, 20),
    ('fragrance-type', 'Fragrance Type', 'text', false, 30),
    ('application-type', 'Application Type', 'text', false, 40),
    ('formulation', 'Formulation', 'text', false, 50),
    ('spf-rating', 'SPF Rating', 'text', false, 60)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Beauty & Personal Care / Makeup
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'beauty-personal-care-makeup'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('skin-type', 'Skin Type', 'text', false, 0),
    ('hair-type', 'Hair Type', 'text', false, 10),
    ('shade', 'Shade', 'text', false, 20),
    ('fragrance-type', 'Fragrance Type', 'text', false, 30),
    ('application-type', 'Application Type', 'text', false, 40),
    ('formulation', 'Formulation', 'text', false, 50),
    ('spf-rating', 'SPF Rating', 'text', false, 60)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Beauty & Personal Care / Hair Care
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'beauty-personal-care-hair-care'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('skin-type', 'Skin Type', 'text', false, 0),
    ('hair-type', 'Hair Type', 'text', false, 10),
    ('shade', 'Shade', 'text', false, 20),
    ('fragrance-type', 'Fragrance Type', 'text', false, 30),
    ('application-type', 'Application Type', 'text', false, 40),
    ('formulation', 'Formulation', 'text', false, 50),
    ('spf-rating', 'SPF Rating', 'text', false, 60)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Beauty & Personal Care / Fragrances
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'beauty-personal-care-fragrances'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('skin-type', 'Skin Type', 'text', false, 0),
    ('hair-type', 'Hair Type', 'text', false, 10),
    ('shade', 'Shade', 'text', false, 20),
    ('fragrance-type', 'Fragrance Type', 'text', false, 30),
    ('application-type', 'Application Type', 'text', false, 40),
    ('formulation', 'Formulation', 'text', false, 50),
    ('spf-rating', 'SPF Rating', 'text', false, 60)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Beauty & Personal Care / Grooming
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'beauty-personal-care-grooming'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('skin-type', 'Skin Type', 'text', false, 0),
    ('hair-type', 'Hair Type', 'text', false, 10),
    ('shade', 'Shade', 'text', false, 20),
    ('fragrance-type', 'Fragrance Type', 'text', false, 30),
    ('application-type', 'Application Type', 'text', false, 40),
    ('formulation', 'Formulation', 'text', false, 50),
    ('spf-rating', 'SPF Rating', 'text', false, 60)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Beauty & Personal Care / Personal Care
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'beauty-personal-care-personal-care'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('skin-type', 'Skin Type', 'text', false, 0),
    ('hair-type', 'Hair Type', 'text', false, 10),
    ('shade', 'Shade', 'text', false, 20),
    ('fragrance-type', 'Fragrance Type', 'text', false, 30),
    ('application-type', 'Application Type', 'text', false, 40),
    ('formulation', 'Formulation', 'text', false, 50),
    ('spf-rating', 'SPF Rating', 'text', false, 60)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Home & Living / Furniture
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'home-living-furniture'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('furniture-type', 'Furniture Type', 'text', false, 0),
    ('assembly-required', 'Assembly Required', 'text', false, 10),
    ('maximum-load', 'Maximum Load', 'text', false, 20),
    ('decor-type', 'Décor Type', 'text', false, 30),
    ('bedding-size', 'Bedding Size', 'text', false, 40),
    ('storage-capacity', 'Storage Capacity', 'text', false, 50),
    ('mounting-type', 'Mounting Type', 'text', false, 60)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Home & Living / Home Décor
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'home-living-home-decor'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('furniture-type', 'Furniture Type', 'text', false, 0),
    ('assembly-required', 'Assembly Required', 'text', false, 10),
    ('maximum-load', 'Maximum Load', 'text', false, 20),
    ('decor-type', 'Décor Type', 'text', false, 30),
    ('bedding-size', 'Bedding Size', 'text', false, 40),
    ('storage-capacity', 'Storage Capacity', 'text', false, 50),
    ('mounting-type', 'Mounting Type', 'text', false, 60)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Home & Living / Bedding
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'home-living-bedding'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('furniture-type', 'Furniture Type', 'text', false, 0),
    ('assembly-required', 'Assembly Required', 'text', false, 10),
    ('maximum-load', 'Maximum Load', 'text', false, 20),
    ('decor-type', 'Décor Type', 'text', false, 30),
    ('bedding-size', 'Bedding Size', 'text', false, 40),
    ('storage-capacity', 'Storage Capacity', 'text', false, 50),
    ('mounting-type', 'Mounting Type', 'text', false, 60)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Home & Living / Bathroom Products
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'home-living-bathroom-products'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('furniture-type', 'Furniture Type', 'text', false, 0),
    ('assembly-required', 'Assembly Required', 'text', false, 10),
    ('maximum-load', 'Maximum Load', 'text', false, 20),
    ('decor-type', 'Décor Type', 'text', false, 30),
    ('bedding-size', 'Bedding Size', 'text', false, 40),
    ('storage-capacity', 'Storage Capacity', 'text', false, 50),
    ('mounting-type', 'Mounting Type', 'text', false, 60)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Home & Living / Storage & Organization
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'home-living-storage-organization'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('furniture-type', 'Furniture Type', 'text', false, 0),
    ('assembly-required', 'Assembly Required', 'text', false, 10),
    ('maximum-load', 'Maximum Load', 'text', false, 20),
    ('decor-type', 'Décor Type', 'text', false, 30),
    ('bedding-size', 'Bedding Size', 'text', false, 40),
    ('storage-capacity', 'Storage Capacity', 'text', false, 50),
    ('mounting-type', 'Mounting Type', 'text', false, 60)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Kitchen & Dining / Cookware
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'kitchen-dining-cookware'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('cookware-type', 'Cookware Type', 'text', false, 0),
    ('heat-source-compatibility', 'Heat Source Compatibility', 'text', false, 10),
    ('number-of-pieces', 'Number of Pieces', 'text', false, 20),
    ('microwave-safe', 'Microwave Safe', 'text', false, 30),
    ('dishwasher-safe', 'Dishwasher Safe', 'text', false, 40),
    ('storage-type', 'Storage Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Kitchen & Dining / Dinnerware
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'kitchen-dining-dinnerware'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('cookware-type', 'Cookware Type', 'text', false, 0),
    ('heat-source-compatibility', 'Heat Source Compatibility', 'text', false, 10),
    ('number-of-pieces', 'Number of Pieces', 'text', false, 20),
    ('microwave-safe', 'Microwave Safe', 'text', false, 30),
    ('dishwasher-safe', 'Dishwasher Safe', 'text', false, 40),
    ('storage-type', 'Storage Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Kitchen & Dining / Kitchen Tools
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'kitchen-dining-kitchen-tools'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('cookware-type', 'Cookware Type', 'text', false, 0),
    ('heat-source-compatibility', 'Heat Source Compatibility', 'text', false, 10),
    ('number-of-pieces', 'Number of Pieces', 'text', false, 20),
    ('microwave-safe', 'Microwave Safe', 'text', false, 30),
    ('dishwasher-safe', 'Dishwasher Safe', 'text', false, 40),
    ('storage-type', 'Storage Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Kitchen & Dining / Food Storage
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'kitchen-dining-food-storage'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('cookware-type', 'Cookware Type', 'text', false, 0),
    ('heat-source-compatibility', 'Heat Source Compatibility', 'text', false, 10),
    ('number-of-pieces', 'Number of Pieces', 'text', false, 20),
    ('microwave-safe', 'Microwave Safe', 'text', false, 30),
    ('dishwasher-safe', 'Dishwasher Safe', 'text', false, 40),
    ('storage-type', 'Storage Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Kitchen & Dining / Drinkware
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'kitchen-dining-drinkware'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('cookware-type', 'Cookware Type', 'text', false, 0),
    ('heat-source-compatibility', 'Heat Source Compatibility', 'text', false, 10),
    ('number-of-pieces', 'Number of Pieces', 'text', false, 20),
    ('microwave-safe', 'Microwave Safe', 'text', false, 30),
    ('dishwasher-safe', 'Dishwasher Safe', 'text', false, 40),
    ('storage-type', 'Storage Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Home Appliances / Refrigerators
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'home-appliances-refrigerators'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('capacity', 'Capacity', 'text', false, 0),
    ('appliance-type', 'Appliance Type', 'text', false, 10),
    ('cooling-capacity', 'Cooling Capacity', 'text', false, 20),
    ('washing-capacity', 'Washing Capacity', 'text', false, 30),
    ('installation-type', 'Installation Type', 'text', false, 40),
    ('number-of-functions-modes', 'Number of Functions / Modes', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Home Appliances / Washing Machines
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'home-appliances-washing-machines'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('capacity', 'Capacity', 'text', false, 0),
    ('appliance-type', 'Appliance Type', 'text', false, 10),
    ('cooling-capacity', 'Cooling Capacity', 'text', false, 20),
    ('washing-capacity', 'Washing Capacity', 'text', false, 30),
    ('installation-type', 'Installation Type', 'text', false, 40),
    ('number-of-functions-modes', 'Number of Functions / Modes', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Home Appliances / Air Conditioners
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'home-appliances-air-conditioners'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('capacity', 'Capacity', 'text', false, 0),
    ('appliance-type', 'Appliance Type', 'text', false, 10),
    ('cooling-capacity', 'Cooling Capacity', 'text', false, 20),
    ('washing-capacity', 'Washing Capacity', 'text', false, 30),
    ('installation-type', 'Installation Type', 'text', false, 40),
    ('number-of-functions-modes', 'Number of Functions / Modes', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Home Appliances / Vacuum Cleaners
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'home-appliances-vacuum-cleaners'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('capacity', 'Capacity', 'text', false, 0),
    ('appliance-type', 'Appliance Type', 'text', false, 10),
    ('cooling-capacity', 'Cooling Capacity', 'text', false, 20),
    ('washing-capacity', 'Washing Capacity', 'text', false, 30),
    ('installation-type', 'Installation Type', 'text', false, 40),
    ('number-of-functions-modes', 'Number of Functions / Modes', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Home Appliances / Small Appliances
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'home-appliances-small-appliances'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('capacity', 'Capacity', 'text', false, 0),
    ('appliance-type', 'Appliance Type', 'text', false, 10),
    ('cooling-capacity', 'Cooling Capacity', 'text', false, 20),
    ('washing-capacity', 'Washing Capacity', 'text', false, 30),
    ('installation-type', 'Installation Type', 'text', false, 40),
    ('number-of-functions-modes', 'Number of Functions / Modes', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Sports & Fitness / Fitness Equipment
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'sports-fitness-fitness-equipment'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('equipment-type', 'Equipment Type', 'text', false, 0),
    ('maximum-user-weight', 'Maximum User Weight', 'text', false, 10),
    ('skill-level', 'Skill Level', 'text', false, 20),
    ('racket-size', 'Racket Size', 'text', false, 30),
    ('resistance-level', 'Resistance Level', 'text', false, 40),
    ('indoor-outdoor-use', 'Indoor / Outdoor Use', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Sports & Fitness / Exercise Accessories
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'sports-fitness-exercise-accessories'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('equipment-type', 'Equipment Type', 'text', false, 0),
    ('maximum-user-weight', 'Maximum User Weight', 'text', false, 10),
    ('skill-level', 'Skill Level', 'text', false, 20),
    ('racket-size', 'Racket Size', 'text', false, 30),
    ('resistance-level', 'Resistance Level', 'text', false, 40),
    ('indoor-outdoor-use', 'Indoor / Outdoor Use', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Sports & Fitness / Team Sports
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'sports-fitness-team-sports'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('equipment-type', 'Equipment Type', 'text', false, 0),
    ('maximum-user-weight', 'Maximum User Weight', 'text', false, 10),
    ('skill-level', 'Skill Level', 'text', false, 20),
    ('racket-size', 'Racket Size', 'text', false, 30),
    ('resistance-level', 'Resistance Level', 'text', false, 40),
    ('indoor-outdoor-use', 'Indoor / Outdoor Use', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Sports & Fitness / Racket Sports
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'sports-fitness-racket-sports'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('equipment-type', 'Equipment Type', 'text', false, 0),
    ('maximum-user-weight', 'Maximum User Weight', 'text', false, 10),
    ('skill-level', 'Skill Level', 'text', false, 20),
    ('racket-size', 'Racket Size', 'text', false, 30),
    ('resistance-level', 'Resistance Level', 'text', false, 40),
    ('indoor-outdoor-use', 'Indoor / Outdoor Use', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Sports & Fitness / Sports Accessories
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'sports-fitness-sports-accessories'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('equipment-type', 'Equipment Type', 'text', false, 0),
    ('maximum-user-weight', 'Maximum User Weight', 'text', false, 10),
    ('skill-level', 'Skill Level', 'text', false, 20),
    ('racket-size', 'Racket Size', 'text', false, 30),
    ('resistance-level', 'Resistance Level', 'text', false, 40),
    ('indoor-outdoor-use', 'Indoor / Outdoor Use', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Outdoor & Travel / Camping Equipment
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'outdoor-travel-camping-equipment'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('capacity', 'Capacity', 'text', false, 0),
    ('number-of-persons', 'Number of Persons', 'text', false, 10),
    ('luggage-size', 'Luggage Size', 'text', false, 20),
    ('number-of-compartments', 'Number of Compartments', 'text', false, 30),
    ('weather-resistance', 'Weather Resistance', 'text', false, 40),
    ('maximum-load', 'Maximum Load', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Outdoor & Travel / Hiking Equipment
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'outdoor-travel-hiking-equipment'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('capacity', 'Capacity', 'text', false, 0),
    ('number-of-persons', 'Number of Persons', 'text', false, 10),
    ('luggage-size', 'Luggage Size', 'text', false, 20),
    ('number-of-compartments', 'Number of Compartments', 'text', false, 30),
    ('weather-resistance', 'Weather Resistance', 'text', false, 40),
    ('maximum-load', 'Maximum Load', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Outdoor & Travel / Outdoor Gear
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'outdoor-travel-outdoor-gear'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('capacity', 'Capacity', 'text', false, 0),
    ('number-of-persons', 'Number of Persons', 'text', false, 10),
    ('luggage-size', 'Luggage Size', 'text', false, 20),
    ('number-of-compartments', 'Number of Compartments', 'text', false, 30),
    ('weather-resistance', 'Weather Resistance', 'text', false, 40),
    ('maximum-load', 'Maximum Load', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Outdoor & Travel / Luggage
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'outdoor-travel-luggage'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('capacity', 'Capacity', 'text', false, 0),
    ('number-of-persons', 'Number of Persons', 'text', false, 10),
    ('luggage-size', 'Luggage Size', 'text', false, 20),
    ('number-of-compartments', 'Number of Compartments', 'text', false, 30),
    ('weather-resistance', 'Weather Resistance', 'text', false, 40),
    ('maximum-load', 'Maximum Load', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Outdoor & Travel / Travel Accessories
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'outdoor-travel-travel-accessories'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('capacity', 'Capacity', 'text', false, 0),
    ('number-of-persons', 'Number of Persons', 'text', false, 10),
    ('luggage-size', 'Luggage Size', 'text', false, 20),
    ('number-of-compartments', 'Number of Compartments', 'text', false, 30),
    ('weather-resistance', 'Weather Resistance', 'text', false, 40),
    ('maximum-load', 'Maximum Load', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Automotive & Motorbike / Car Parts
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'automotive-motorbike-car-parts'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('part-number', 'Part Number', 'text', false, 0),
    ('part-type', 'Part Type', 'text', false, 10),
    ('material', 'Material', 'text', false, 20),
    ('installation-type', 'Installation Type', 'text', false, 30),
    ('voltage', 'Voltage', 'text', false, 40),
    ('electronic-connectivity', 'Electronic Connectivity', 'text', false, 50),
    ('care-product-type', 'Care Product Type', 'text', false, 60)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Automotive & Motorbike / Motorcycle Parts
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'automotive-motorbike-motorcycle-parts'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('part-number', 'Part Number', 'text', false, 0),
    ('part-type', 'Part Type', 'text', false, 10),
    ('material', 'Material', 'text', false, 20),
    ('installation-type', 'Installation Type', 'text', false, 30),
    ('voltage', 'Voltage', 'text', false, 40),
    ('electronic-connectivity', 'Electronic Connectivity', 'text', false, 50),
    ('care-product-type', 'Care Product Type', 'text', false, 60)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Automotive & Motorbike / Car Accessories
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'automotive-motorbike-car-accessories'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('part-number', 'Part Number', 'text', false, 0),
    ('part-type', 'Part Type', 'text', false, 10),
    ('material', 'Material', 'text', false, 20),
    ('installation-type', 'Installation Type', 'text', false, 30),
    ('voltage', 'Voltage', 'text', false, 40),
    ('electronic-connectivity', 'Electronic Connectivity', 'text', false, 50),
    ('care-product-type', 'Care Product Type', 'text', false, 60)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Automotive & Motorbike / Motorcycle Accessories
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'automotive-motorbike-motorcycle-accessories'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('part-number', 'Part Number', 'text', false, 0),
    ('part-type', 'Part Type', 'text', false, 10),
    ('material', 'Material', 'text', false, 20),
    ('installation-type', 'Installation Type', 'text', false, 30),
    ('voltage', 'Voltage', 'text', false, 40),
    ('electronic-connectivity', 'Electronic Connectivity', 'text', false, 50),
    ('care-product-type', 'Care Product Type', 'text', false, 60)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Automotive & Motorbike / Car Care
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'automotive-motorbike-car-care'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('part-number', 'Part Number', 'text', false, 0),
    ('part-type', 'Part Type', 'text', false, 10),
    ('material', 'Material', 'text', false, 20),
    ('installation-type', 'Installation Type', 'text', false, 30),
    ('voltage', 'Voltage', 'text', false, 40),
    ('electronic-connectivity', 'Electronic Connectivity', 'text', false, 50),
    ('care-product-type', 'Care Product Type', 'text', false, 60)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Automotive & Motorbike / Automotive Electronics
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'automotive-motorbike-automotive-electronics'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('part-number', 'Part Number', 'text', false, 0),
    ('part-type', 'Part Type', 'text', false, 10),
    ('material', 'Material', 'text', false, 20),
    ('installation-type', 'Installation Type', 'text', false, 30),
    ('voltage', 'Voltage', 'text', false, 40),
    ('electronic-connectivity', 'Electronic Connectivity', 'text', false, 50),
    ('care-product-type', 'Care Product Type', 'text', false, 60)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Baby & Kids / Baby Gear
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'baby-kids-baby-gear'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('product-type', 'Product Type', 'text', false, 0),
    ('maximum-weight', 'Maximum Weight', 'text', false, 10),
    ('capacity', 'Capacity', 'text', false, 20),
    ('safety-features', 'Safety Features', 'text', false, 30),
    ('clothing-size', 'Clothing Size', 'text', false, 40),
    ('care-product-type', 'Care Product Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Baby & Kids / Feeding Products
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'baby-kids-feeding-products'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('product-type', 'Product Type', 'text', false, 0),
    ('maximum-weight', 'Maximum Weight', 'text', false, 10),
    ('capacity', 'Capacity', 'text', false, 20),
    ('safety-features', 'Safety Features', 'text', false, 30),
    ('clothing-size', 'Clothing Size', 'text', false, 40),
    ('care-product-type', 'Care Product Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Baby & Kids / Nursery Products
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'baby-kids-nursery-products'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('product-type', 'Product Type', 'text', false, 0),
    ('maximum-weight', 'Maximum Weight', 'text', false, 10),
    ('capacity', 'Capacity', 'text', false, 20),
    ('safety-features', 'Safety Features', 'text', false, 30),
    ('clothing-size', 'Clothing Size', 'text', false, 40),
    ('care-product-type', 'Care Product Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Baby & Kids / Kids Clothing
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'baby-kids-kids-clothing'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('product-type', 'Product Type', 'text', false, 0),
    ('maximum-weight', 'Maximum Weight', 'text', false, 10),
    ('capacity', 'Capacity', 'text', false, 20),
    ('safety-features', 'Safety Features', 'text', false, 30),
    ('clothing-size', 'Clothing Size', 'text', false, 40),
    ('care-product-type', 'Care Product Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Baby & Kids / Baby Care
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'baby-kids-baby-care'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('product-type', 'Product Type', 'text', false, 0),
    ('maximum-weight', 'Maximum Weight', 'text', false, 10),
    ('capacity', 'Capacity', 'text', false, 20),
    ('safety-features', 'Safety Features', 'text', false, 30),
    ('clothing-size', 'Clothing Size', 'text', false, 40),
    ('care-product-type', 'Care Product Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Toys & Games / Educational Toys
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'toys-games-educational-toys'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('educational-skill', 'Educational Skill', 'text', false, 0),
    ('number-of-pieces', 'Number of Pieces', 'text', false, 10),
    ('character-theme', 'Character / Theme', 'text', false, 20),
    ('battery-required', 'Battery Required', 'text', false, 30),
    ('game-duration', 'Game Duration', 'text', false, 40),
    ('indoor-outdoor-use', 'Indoor / Outdoor Use', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Toys & Games / Dolls
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'toys-games-dolls'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('educational-skill', 'Educational Skill', 'text', false, 0),
    ('number-of-pieces', 'Number of Pieces', 'text', false, 10),
    ('character-theme', 'Character / Theme', 'text', false, 20),
    ('battery-required', 'Battery Required', 'text', false, 30),
    ('game-duration', 'Game Duration', 'text', false, 40),
    ('indoor-outdoor-use', 'Indoor / Outdoor Use', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Toys & Games / Action Figures
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'toys-games-action-figures'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('educational-skill', 'Educational Skill', 'text', false, 0),
    ('number-of-pieces', 'Number of Pieces', 'text', false, 10),
    ('character-theme', 'Character / Theme', 'text', false, 20),
    ('battery-required', 'Battery Required', 'text', false, 30),
    ('game-duration', 'Game Duration', 'text', false, 40),
    ('indoor-outdoor-use', 'Indoor / Outdoor Use', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Toys & Games / Building Toys
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'toys-games-building-toys'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('educational-skill', 'Educational Skill', 'text', false, 0),
    ('number-of-pieces', 'Number of Pieces', 'text', false, 10),
    ('character-theme', 'Character / Theme', 'text', false, 20),
    ('battery-required', 'Battery Required', 'text', false, 30),
    ('game-duration', 'Game Duration', 'text', false, 40),
    ('indoor-outdoor-use', 'Indoor / Outdoor Use', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Toys & Games / Board Games
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'toys-games-board-games'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('educational-skill', 'Educational Skill', 'text', false, 0),
    ('number-of-pieces', 'Number of Pieces', 'text', false, 10),
    ('character-theme', 'Character / Theme', 'text', false, 20),
    ('battery-required', 'Battery Required', 'text', false, 30),
    ('game-duration', 'Game Duration', 'text', false, 40),
    ('indoor-outdoor-use', 'Indoor / Outdoor Use', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Toys & Games / Outdoor Toys
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'toys-games-outdoor-toys'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('educational-skill', 'Educational Skill', 'text', false, 0),
    ('number-of-pieces', 'Number of Pieces', 'text', false, 10),
    ('character-theme', 'Character / Theme', 'text', false, 20),
    ('battery-required', 'Battery Required', 'text', false, 30),
    ('game-duration', 'Game Duration', 'text', false, 40),
    ('indoor-outdoor-use', 'Indoor / Outdoor Use', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Books & Media / Books
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'books-media-books'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('genre', 'Genre', 'text', false, 0),
    ('number-of-pages', 'Number of Pages', 'text', false, 10),
    ('isbn', 'ISBN', 'text', false, 20),
    ('academic-level', 'Academic Level', 'text', false, 30),
    ('edition', 'Edition', 'text', false, 40),
    ('media-type', 'Media Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Books & Media / Educational Books
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'books-media-educational-books'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('genre', 'Genre', 'text', false, 0),
    ('number-of-pages', 'Number of Pages', 'text', false, 10),
    ('isbn', 'ISBN', 'text', false, 20),
    ('academic-level', 'Academic Level', 'text', false, 30),
    ('edition', 'Edition', 'text', false, 40),
    ('media-type', 'Media Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Books & Media / Magazines
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'books-media-magazines'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('genre', 'Genre', 'text', false, 0),
    ('number-of-pages', 'Number of Pages', 'text', false, 10),
    ('isbn', 'ISBN', 'text', false, 20),
    ('academic-level', 'Academic Level', 'text', false, 30),
    ('edition', 'Edition', 'text', false, 40),
    ('media-type', 'Media Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Books & Media / Comics
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'books-media-comics'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('genre', 'Genre', 'text', false, 0),
    ('number-of-pages', 'Number of Pages', 'text', false, 10),
    ('isbn', 'ISBN', 'text', false, 20),
    ('academic-level', 'Academic Level', 'text', false, 30),
    ('edition', 'Edition', 'text', false, 40),
    ('media-type', 'Media Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Books & Media / Physical Media
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'books-media-physical-media'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('genre', 'Genre', 'text', false, 0),
    ('number-of-pages', 'Number of Pages', 'text', false, 10),
    ('isbn', 'ISBN', 'text', false, 20),
    ('academic-level', 'Academic Level', 'text', false, 30),
    ('edition', 'Edition', 'text', false, 40),
    ('media-type', 'Media Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Stationery & Office Supplies / Notebooks
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'stationery-office-supplies-notebooks'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('paper-size', 'Paper Size', 'text', false, 0),
    ('number-of-pages', 'Number of Pages', 'text', false, 10),
    ('pen-pencil-type', 'Pen / Pencil Type', 'text', false, 20),
    ('ink-color', 'Ink Color', 'text', false, 30),
    ('equipment-type', 'Equipment Type', 'text', false, 40),
    ('power-requirements', 'Power Requirements', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Stationery & Office Supplies / Writing Supplies
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'stationery-office-supplies-writing-supplies'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('paper-size', 'Paper Size', 'text', false, 0),
    ('number-of-pages', 'Number of Pages', 'text', false, 10),
    ('pen-pencil-type', 'Pen / Pencil Type', 'text', false, 20),
    ('ink-color', 'Ink Color', 'text', false, 30),
    ('equipment-type', 'Equipment Type', 'text', false, 40),
    ('power-requirements', 'Power Requirements', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Stationery & Office Supplies / School Supplies
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'stationery-office-supplies-school-supplies'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('paper-size', 'Paper Size', 'text', false, 0),
    ('number-of-pages', 'Number of Pages', 'text', false, 10),
    ('pen-pencil-type', 'Pen / Pencil Type', 'text', false, 20),
    ('ink-color', 'Ink Color', 'text', false, 30),
    ('equipment-type', 'Equipment Type', 'text', false, 40),
    ('power-requirements', 'Power Requirements', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Stationery & Office Supplies / Office Supplies
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'stationery-office-supplies-office-supplies'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('paper-size', 'Paper Size', 'text', false, 0),
    ('number-of-pages', 'Number of Pages', 'text', false, 10),
    ('pen-pencil-type', 'Pen / Pencil Type', 'text', false, 20),
    ('ink-color', 'Ink Color', 'text', false, 30),
    ('equipment-type', 'Equipment Type', 'text', false, 40),
    ('power-requirements', 'Power Requirements', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Stationery & Office Supplies / Office Equipment
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'stationery-office-supplies-office-equipment'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('paper-size', 'Paper Size', 'text', false, 0),
    ('number-of-pages', 'Number of Pages', 'text', false, 10),
    ('pen-pencil-type', 'Pen / Pencil Type', 'text', false, 20),
    ('ink-color', 'Ink Color', 'text', false, 30),
    ('equipment-type', 'Equipment Type', 'text', false, 40),
    ('power-requirements', 'Power Requirements', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Arts, Crafts & Sewing / Art Supplies
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'arts-crafts-sewing-art-supplies'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('art-medium', 'Art Medium', 'text', false, 0),
    ('fabric-type', 'Fabric Type', 'text', false, 10),
    ('fabric-length-width', 'Fabric Length / Width', 'text', false, 20),
    ('tool-type', 'Tool Type', 'text', false, 30),
    ('skill-level', 'Skill Level', 'text', false, 40)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Arts, Crafts & Sewing / Craft Materials
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'arts-crafts-sewing-craft-materials'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('art-medium', 'Art Medium', 'text', false, 0),
    ('fabric-type', 'Fabric Type', 'text', false, 10),
    ('fabric-length-width', 'Fabric Length / Width', 'text', false, 20),
    ('tool-type', 'Tool Type', 'text', false, 30),
    ('skill-level', 'Skill Level', 'text', false, 40)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Arts, Crafts & Sewing / Sewing Supplies
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'arts-crafts-sewing-sewing-supplies'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('art-medium', 'Art Medium', 'text', false, 0),
    ('fabric-type', 'Fabric Type', 'text', false, 10),
    ('fabric-length-width', 'Fabric Length / Width', 'text', false, 20),
    ('tool-type', 'Tool Type', 'text', false, 30),
    ('skill-level', 'Skill Level', 'text', false, 40)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Arts, Crafts & Sewing / Fabric
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'arts-crafts-sewing-fabric'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('art-medium', 'Art Medium', 'text', false, 0),
    ('fabric-type', 'Fabric Type', 'text', false, 10),
    ('fabric-length-width', 'Fabric Length / Width', 'text', false, 20),
    ('tool-type', 'Tool Type', 'text', false, 30),
    ('skill-level', 'Skill Level', 'text', false, 40)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Arts, Crafts & Sewing / DIY Supplies
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'arts-crafts-sewing-diy-supplies'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('art-medium', 'Art Medium', 'text', false, 0),
    ('fabric-type', 'Fabric Type', 'text', false, 10),
    ('fabric-length-width', 'Fabric Length / Width', 'text', false, 20),
    ('tool-type', 'Tool Type', 'text', false, 30),
    ('skill-level', 'Skill Level', 'text', false, 40)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Tools & Home Improvement / Hand Tools
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'tools-home-improvement-hand-tools'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('power-source', 'Power Source', 'text', false, 0),
    ('voltage', 'Voltage', 'text', false, 10),
    ('wattage', 'Wattage', 'text', false, 20),
    ('tool-size', 'Tool Size', 'text', false, 30),
    ('compatible-accessories', 'Compatible Accessories', 'text', false, 40),
    ('installation-type', 'Installation Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Tools & Home Improvement / Power Tools
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'tools-home-improvement-power-tools'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('power-source', 'Power Source', 'text', false, 0),
    ('voltage', 'Voltage', 'text', false, 10),
    ('wattage', 'Wattage', 'text', false, 20),
    ('tool-size', 'Tool Size', 'text', false, 30),
    ('compatible-accessories', 'Compatible Accessories', 'text', false, 40),
    ('installation-type', 'Installation Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Tools & Home Improvement / Electrical Supplies
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'tools-home-improvement-electrical-supplies'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('power-source', 'Power Source', 'text', false, 0),
    ('voltage', 'Voltage', 'text', false, 10),
    ('wattage', 'Wattage', 'text', false, 20),
    ('tool-size', 'Tool Size', 'text', false, 30),
    ('compatible-accessories', 'Compatible Accessories', 'text', false, 40),
    ('installation-type', 'Installation Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Tools & Home Improvement / Plumbing Supplies
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'tools-home-improvement-plumbing-supplies'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('power-source', 'Power Source', 'text', false, 0),
    ('voltage', 'Voltage', 'text', false, 10),
    ('wattage', 'Wattage', 'text', false, 20),
    ('tool-size', 'Tool Size', 'text', false, 30),
    ('compatible-accessories', 'Compatible Accessories', 'text', false, 40),
    ('installation-type', 'Installation Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Tools & Home Improvement / Hardware
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'tools-home-improvement-hardware'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('power-source', 'Power Source', 'text', false, 0),
    ('voltage', 'Voltage', 'text', false, 10),
    ('wattage', 'Wattage', 'text', false, 20),
    ('tool-size', 'Tool Size', 'text', false, 30),
    ('compatible-accessories', 'Compatible Accessories', 'text', false, 40),
    ('installation-type', 'Installation Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Garden & Outdoor Living / Gardening Tools
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'garden-outdoor-living-gardening-tools'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('plant-type', 'Plant Type', 'text', false, 0),
    ('planting-season', 'Planting Season', 'text', false, 10),
    ('tool-type', 'Tool Type', 'text', false, 20),
    ('furniture-type', 'Furniture Type', 'text', false, 30),
    ('weather-resistance', 'Weather Resistance', 'text', false, 40),
    ('assembly-required', 'Assembly Required', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Garden & Outdoor Living / Plants & Seeds
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'garden-outdoor-living-plants-seeds'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('plant-type', 'Plant Type', 'text', false, 0),
    ('planting-season', 'Planting Season', 'text', false, 10),
    ('tool-type', 'Tool Type', 'text', false, 20),
    ('furniture-type', 'Furniture Type', 'text', false, 30),
    ('weather-resistance', 'Weather Resistance', 'text', false, 40),
    ('assembly-required', 'Assembly Required', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Garden & Outdoor Living / Garden Accessories
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'garden-outdoor-living-garden-accessories'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('plant-type', 'Plant Type', 'text', false, 0),
    ('planting-season', 'Planting Season', 'text', false, 10),
    ('tool-type', 'Tool Type', 'text', false, 20),
    ('furniture-type', 'Furniture Type', 'text', false, 30),
    ('weather-resistance', 'Weather Resistance', 'text', false, 40),
    ('assembly-required', 'Assembly Required', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Garden & Outdoor Living / Outdoor Furniture
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'garden-outdoor-living-outdoor-furniture'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('plant-type', 'Plant Type', 'text', false, 0),
    ('planting-season', 'Planting Season', 'text', false, 10),
    ('tool-type', 'Tool Type', 'text', false, 20),
    ('furniture-type', 'Furniture Type', 'text', false, 30),
    ('weather-resistance', 'Weather Resistance', 'text', false, 40),
    ('assembly-required', 'Assembly Required', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Garden & Outdoor Living / Outdoor Décor
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'garden-outdoor-living-outdoor-decor'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('plant-type', 'Plant Type', 'text', false, 0),
    ('planting-season', 'Planting Season', 'text', false, 10),
    ('tool-type', 'Tool Type', 'text', false, 20),
    ('furniture-type', 'Furniture Type', 'text', false, 30),
    ('weather-resistance', 'Weather Resistance', 'text', false, 40),
    ('assembly-required', 'Assembly Required', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Pet Supplies / Dog Supplies
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'pet-supplies-dog-supplies'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('suitable-pet-size', 'Suitable Pet Size', 'text', false, 0),
    ('food-type', 'Food Type', 'text', false, 10),
    ('flavor', 'Flavor', 'text', false, 20),
    ('age-group', 'Age Group', 'text', false, 30),
    ('aquarium-capacity', 'Aquarium Capacity', 'text', false, 40),
    ('accessory-type', 'Accessory Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Pet Supplies / Cat Supplies
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'pet-supplies-cat-supplies'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('suitable-pet-size', 'Suitable Pet Size', 'text', false, 0),
    ('food-type', 'Food Type', 'text', false, 10),
    ('flavor', 'Flavor', 'text', false, 20),
    ('age-group', 'Age Group', 'text', false, 30),
    ('aquarium-capacity', 'Aquarium Capacity', 'text', false, 40),
    ('accessory-type', 'Accessory Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Pet Supplies / Bird Supplies
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'pet-supplies-bird-supplies'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('suitable-pet-size', 'Suitable Pet Size', 'text', false, 0),
    ('food-type', 'Food Type', 'text', false, 10),
    ('flavor', 'Flavor', 'text', false, 20),
    ('age-group', 'Age Group', 'text', false, 30),
    ('aquarium-capacity', 'Aquarium Capacity', 'text', false, 40),
    ('accessory-type', 'Accessory Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Pet Supplies / Fish & Aquarium Supplies
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'pet-supplies-fish-aquarium-supplies'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('suitable-pet-size', 'Suitable Pet Size', 'text', false, 0),
    ('food-type', 'Food Type', 'text', false, 10),
    ('flavor', 'Flavor', 'text', false, 20),
    ('age-group', 'Age Group', 'text', false, 30),
    ('aquarium-capacity', 'Aquarium Capacity', 'text', false, 40),
    ('accessory-type', 'Accessory Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Pet Supplies / Other Pet Supplies
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'pet-supplies-other-pet-supplies'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('suitable-pet-size', 'Suitable Pet Size', 'text', false, 0),
    ('food-type', 'Food Type', 'text', false, 10),
    ('flavor', 'Flavor', 'text', false, 20),
    ('age-group', 'Age Group', 'text', false, 30),
    ('aquarium-capacity', 'Aquarium Capacity', 'text', false, 40),
    ('accessory-type', 'Accessory Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Musical Instruments & Audio Gear / Guitars
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'musical-instruments-audio-gear-guitars'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('instrument-type', 'Instrument Type', 'text', false, 0),
    ('number-of-keys', 'Number of Keys', 'text', false, 10),
    ('number-of-strings', 'Number of Strings', 'text', false, 20),
    ('acoustic-electric', 'Acoustic / Electric', 'text', false, 30),
    ('connectivity', 'Connectivity', 'text', false, 40),
    ('studio-equipment-type', 'Studio Equipment Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Musical Instruments & Audio Gear / Keyboards & Pianos
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'musical-instruments-audio-gear-keyboards-pianos'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('instrument-type', 'Instrument Type', 'text', false, 0),
    ('number-of-keys', 'Number of Keys', 'text', false, 10),
    ('number-of-strings', 'Number of Strings', 'text', false, 20),
    ('acoustic-electric', 'Acoustic / Electric', 'text', false, 30),
    ('connectivity', 'Connectivity', 'text', false, 40),
    ('studio-equipment-type', 'Studio Equipment Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Musical Instruments & Audio Gear / Drums & Percussion
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'musical-instruments-audio-gear-drums-percussion'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('instrument-type', 'Instrument Type', 'text', false, 0),
    ('number-of-keys', 'Number of Keys', 'text', false, 10),
    ('number-of-strings', 'Number of Strings', 'text', false, 20),
    ('acoustic-electric', 'Acoustic / Electric', 'text', false, 30),
    ('connectivity', 'Connectivity', 'text', false, 40),
    ('studio-equipment-type', 'Studio Equipment Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Musical Instruments & Audio Gear / Studio Equipment
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'musical-instruments-audio-gear-studio-equipment'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('instrument-type', 'Instrument Type', 'text', false, 0),
    ('number-of-keys', 'Number of Keys', 'text', false, 10),
    ('number-of-strings', 'Number of Strings', 'text', false, 20),
    ('acoustic-electric', 'Acoustic / Electric', 'text', false, 30),
    ('connectivity', 'Connectivity', 'text', false, 40),
    ('studio-equipment-type', 'Studio Equipment Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Musical Instruments & Audio Gear / Musical Accessories
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'musical-instruments-audio-gear-musical-accessories'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('instrument-type', 'Instrument Type', 'text', false, 0),
    ('number-of-keys', 'Number of Keys', 'text', false, 10),
    ('number-of-strings', 'Number of Strings', 'text', false, 20),
    ('acoustic-electric', 'Acoustic / Electric', 'text', false, 30),
    ('connectivity', 'Connectivity', 'text', false, 40),
    ('studio-equipment-type', 'Studio Equipment Type', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Business & Industrial / Industrial Tools
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'business-industrial-industrial-tools'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('industrial-use', 'Industrial Use', 'text', false, 0),
    ('power-requirements', 'Power Requirements', 'text', false, 10),
    ('safety-standard', 'Safety Standard', 'text', false, 20),
    ('packaging-type', 'Packaging Type', 'text', false, 30),
    ('load-capacity', 'Load / Capacity', 'text', false, 40),
    ('equipment-specifications', 'Equipment Specifications', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Business & Industrial / Safety Equipment
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'business-industrial-safety-equipment'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('industrial-use', 'Industrial Use', 'text', false, 0),
    ('power-requirements', 'Power Requirements', 'text', false, 10),
    ('safety-standard', 'Safety Standard', 'text', false, 20),
    ('packaging-type', 'Packaging Type', 'text', false, 30),
    ('load-capacity', 'Load / Capacity', 'text', false, 40),
    ('equipment-specifications', 'Equipment Specifications', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Business & Industrial / Packaging Supplies
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'business-industrial-packaging-supplies'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('industrial-use', 'Industrial Use', 'text', false, 0),
    ('power-requirements', 'Power Requirements', 'text', false, 10),
    ('safety-standard', 'Safety Standard', 'text', false, 20),
    ('packaging-type', 'Packaging Type', 'text', false, 30),
    ('load-capacity', 'Load / Capacity', 'text', false, 40),
    ('equipment-specifications', 'Equipment Specifications', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Business & Industrial / Commercial Equipment
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'business-industrial-commercial-equipment'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('industrial-use', 'Industrial Use', 'text', false, 0),
    ('power-requirements', 'Power Requirements', 'text', false, 10),
    ('safety-standard', 'Safety Standard', 'text', false, 20),
    ('packaging-type', 'Packaging Type', 'text', false, 30),
    ('load-capacity', 'Load / Capacity', 'text', false, 40),
    ('equipment-specifications', 'Equipment Specifications', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- TROVE subcategory attributes: Business & Industrial / Business Supplies
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'trove' AND slug = 'business-industrial-business-supplies'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('industrial-use', 'Industrial Use', 'text', false, 0),
    ('power-requirements', 'Power Requirements', 'text', false, 10),
    ('safety-standard', 'Safety Standard', 'text', false, 20),
    ('packaging-type', 'Packaging Type', 'text', false, 30),
    ('load-capacity', 'Load / Capacity', 'text', false, 40),
    ('equipment-specifications', 'Equipment Specifications', 'text', false, 50)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- RELAY typed attributes: Laptops
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'reuse' AND slug = 'laptops'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('memory', 'Memory', 'text', true, 0),
    ('storage', 'Storage', 'text', true, 10),
    ('screen', 'Screen size', 'text', false, 20)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- RELAY typed attributes: Furniture
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'reuse' AND slug = 'furniture'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('material', 'Material', 'text', true, 0),
    ('dimensions', 'Dimensions', 'text', false, 10)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

-- RELAY typed attributes: Audio Equipment and Headphones
WITH c AS (
    SELECT id FROM ref.category WHERE mode = 'reuse' AND slug = 'audio-equipment-and-headphones'
), a(key, label, data_type, is_required, sort_order) AS (VALUES
    ('connectivity', 'Connectivity', 'text', true, 0),
    ('colour', 'Colour', 'text', false, 10)
)
INSERT INTO ref.category_attribute_definition
    (category_id, key, label, data_type, is_required, sort_order)
SELECT c.id, a.key, a.label, a.data_type, a.is_required, a.sort_order
FROM c CROSS JOIN a
ON CONFLICT (category_id, key) DO UPDATE SET
    label = EXCLUDED.label,
    data_type = EXCLUDED.data_type,
    is_required = EXCLUDED.is_required,
    sort_order = EXCLUDED.sort_order,
    is_active = true,
    updated_at = now();

INSERT INTO ref.skill (name, slug, group_name) VALUES
    ('Graphic Design', 'graphic-design', 'Design'),
    ('Copywriting', 'copywriting', 'Writing'),
    ('Web Development', 'web-development', 'Programming'),
    ('Data Cleaning', 'data-cleaning', 'Data Analysis'),
    ('Research', 'research', 'Research'),
    ('Data Entry', 'data-entry', 'Office and Digital Support')
ON CONFLICT (slug) DO NOTHING;
