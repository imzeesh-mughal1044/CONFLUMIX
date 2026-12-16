import type { ForgeReferenceOption } from "@/services/task-api";

function words(value: string) {
  return value.toLocaleLowerCase().replace(/[^\p{L}\p{N}+#.]+/gu, " ").trim().split(/\s+/).filter(Boolean);
}

export function forgeCategoryGroup(option: ForgeReferenceOption, options: ForgeReferenceOption[]) {
  return option.groupName ?? options.find((parent) => parent.id === option.parentId)?.name ?? "";
}

/** Match every query word against the persisted name and its existing parent/group. */
export function matchesForgeReference(option: ForgeReferenceOption, query: string, options: ForgeReferenceOption[]) {
  const text = words(`${option.name} ${forgeCategoryGroup(option, options)}`).join(" ");
  return words(query).every((word) => text.includes(word));
}

export function forgeCategoryGroups(options: ForgeReferenceOption[]) {
  const parents = new Set(options.map((option) => option.parentId).filter(Boolean));
  return options.filter((option) => !option.parentId && parents.has(option.id));
}

export function forgeCategoryChildren(options: ForgeReferenceOption[], groupId: string) {
  return groupId ? options.filter((option) => option.parentId === groupId) : [];
}

export function forgeCategoryParentId(options: ForgeReferenceOption[], slug: string) {
  const parentId = options.find((option) => option.slug === slug)?.parentId;
  return forgeCategoryGroups(options).some((group) => group.id === parentId) ? parentId! : "";
}
