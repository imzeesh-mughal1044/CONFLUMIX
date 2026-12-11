-- The earlier prototype's Material and Connectivity fields duplicate the approved
-- Furniture and Audio category-specific labels seeded in the preceding migration.
UPDATE ref.category_attribute_definition AS definition
SET is_active = false, updated_at = now()
FROM ref.category AS category
WHERE definition.category_id = category.id AND category.mode = 'reuse'
  AND ((category.slug = 'furniture' AND definition.key = 'material')
    OR (category.slug = 'audio-equipment-and-headphones' AND definition.key = 'connectivity'));
