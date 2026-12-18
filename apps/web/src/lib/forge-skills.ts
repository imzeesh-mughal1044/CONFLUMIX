import type { ForgeReferenceOption } from "@/services/task-api";

export const cleanForgeSkill = (value: string) => value.trim().replace(/\s+/g, " ");
export const normalizeForgeSkill = (value: string) => cleanForgeSkill(value).toLowerCase();

export function partitionForgeSkills(values: string[], options: ForgeReferenceOption[]) {
  const skillIds: string[] = [], customSkills: string[] = [];
  for (const value of values) {
    const reference = options.find((option) => normalizeForgeSkill(option.name) === normalizeForgeSkill(value));
    if (reference) skillIds.push(reference.id); else customSkills.push(cleanForgeSkill(value));
  }
  return { skillIds, customSkills };
}

/** Only stored group labels matching the category/ancestor name; no inferred mapping. */
export function forgeSkillSuggestions(categorySlug: string, categories: ForgeReferenceOption[], skills: ForgeReferenceOption[]) {
  const names = new Set<string>(), visited = new Set<string>();
  let category = categories.find((item) => item.slug === categorySlug);
  while (category && !visited.has(category.id)) {
    visited.add(category.id); names.add(normalizeForgeSkill(category.name));
    category = categories.find((item) => item.id === category?.parentId);
  }
  return skills.filter((skill) => skill.groupName && names.has(normalizeForgeSkill(skill.groupName)));
}
