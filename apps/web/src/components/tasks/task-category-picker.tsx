"use client";
import {ThemeSelect} from "@/components/system/theme-select";

import { forgeCategoryChildren, forgeCategoryGroups } from "@/lib/forge-category-search";
import type { ForgeReferenceOption } from "@/services/task-api";

export function CategoryDropdown({ id, label, options, value, onChange, disabled, placeholder, slugs = false, invalid = false }: {
  id: string; label: string; options: ForgeReferenceOption[];
  value: string; onChange: (value: string) => void;
  disabled: boolean; placeholder: string; slugs?: boolean; invalid?: boolean;
}) {
  const key = (option: ForgeReferenceOption) => slugs ? option.slug : option.id;
  return <div className={`task-author-field${invalid ? " has-error" : ""}`}>
    <label htmlFor={id}>{label}</label>
    <ThemeSelect id={id} value={value} disabled={disabled} aria-invalid={invalid}
      aria-describedby={`${id}-status${invalid ? " categoryId-error" : ""}`}
      onChange={(event) => onChange(event.target.value)}>
      <option value="">{placeholder}</option>
      {options.map((option) => <option key={option.id} value={key(option)}>{option.name}</option>)}
    </ThemeSelect>
    <p id={`${id}-status`} role="status" aria-live="polite">{!disabled && (options.length ? `${options.length} options available.` : "No options available.")}</p>
  </div>;
}

export function TaskCategoryPicker({ options, value, groupId, onGroupChange, onChange, loading, error, onRetry, validationError }: {
  options: ForgeReferenceOption[]; value: string; groupId: string; onGroupChange: (value: string) => void;
  onChange: (value: string) => void;
  loading: boolean; error: string; onRetry: () => void; validationError?: string;
}) {
  const groups = forgeCategoryGroups(options);
  const children = forgeCategoryChildren(options, groupId);
  const disabled = loading || Boolean(error) || !groups.length;
  const saved = options.find((option) => option.slug === value);
  const legacySelection = value && !groupId;
  return <div className="task-category-picker">
    <CategoryDropdown id="categoryGroupId" label="Category" options={groups} value={groupId}
      disabled={disabled} placeholder="Choose a category"
      onChange={onGroupChange} />
    <CategoryDropdown id="categoryId" label="Task category" options={children} value={groupId ? value : ""}
      onChange={onChange} slugs disabled={disabled || !groupId}
      placeholder={groupId ? "Choose a task category" : "Choose a category first"} invalid={Boolean(validationError)} />
    {loading && <p role="status">Loading task categories?</p>}
    {!loading && !error && !groups.length && <p role="status">No category groups are currently available.</p>}
    {legacySelection && !loading && <p role="status">Saved category: {saved?.name ?? value}. This selection has no task-category parent group. It is preserved until you choose a replacement.</p>}
    {groupId && value && !children.some((child) => child.slug === value) && !loading && <p role="status">Saved task category unavailable. Choose a current task category.</p>}
    {validationError && <p id="categoryId-error" role="alert">{validationError}</p>}
    {error && <p role="alert">{error} <button type="button" onClick={onRetry}>Retry categories</button></p>}
  </div>;
}
