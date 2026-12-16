"use client";

import { useState } from "react";
import { cleanForgeSkill, normalizeForgeSkill } from "@/lib/forge-skills";
import type { ForgeReferenceOption } from "@/services/task-api";

export function TaskSkillEntry({ value, onChange, suggestions, error }: {
  value: string[]; onChange: (skills: string[]) => void; suggestions: ForgeReferenceOption[]; error?: string;
}) {
  const [draft, setDraft] = useState("");
  const [entryError, setEntryError] = useState("");
  function add(text: string) {
    const cleaned = cleanForgeSkill(text);
    if (!cleaned) { setEntryError("Enter a skill before adding it."); return; }
    if (cleaned.length > 100) { setEntryError("Use at most 100 characters per skill."); return; }
    if (value.some((skill) => normalizeForgeSkill(skill) === normalizeForgeSkill(cleaned))) { setEntryError("This skill is already added."); return; }
    if (value.length >= 12) { setEntryError("Add at most 12 required skills."); return; }
    onChange([...value, cleaned]); setDraft(""); setEntryError("");
  }
  const message = entryError || error;
  return <div className={`task-author-field task-required-skills${message ? " has-error" : ""}`}>
    <label htmlFor="skills">Required skills</label>
    <div className="task-skill-entry">
      <input id="skills" value={draft} maxLength={100} placeholder="Enter a required skill"
        aria-invalid={Boolean(message)} aria-describedby={`skills-help${message ? " skills-error" : ""}`}
        onChange={(event) => { setDraft(event.target.value); setEntryError(""); }}
        onKeyDown={(event) => { if (event.key === "Enter" && !event.nativeEvent.isComposing) { event.preventDefault(); add(draft); } }} />
      <button type="button" onClick={() => add(draft)}>Add Skill</button>
    </div>
    <p id="skills-help">Add 1–12 relevant skills. Custom skills are welcome; suggestions are optional.</p>
    {message && <p id="skills-error" role="alert">{message}</p>}
    <div className="task-author-tags" aria-label="Added required skills">
      {value.map((skill) => <span key={normalizeForgeSkill(skill)}>{skill}<button type="button" aria-label={`Remove ${skill}`}
        onClick={() => { onChange(value.filter((item) => normalizeForgeSkill(item) !== normalizeForgeSkill(skill))); setEntryError(""); }}>×</button></span>)}
    </div>
    {suggestions.length > 0 ? <div><p>Suggested skills for this category (optional)</p><div className="task-author-tags">
      {suggestions.map((skill) => <button type="button" key={skill.id} disabled={value.some((item) => normalizeForgeSkill(item) === normalizeForgeSkill(skill.name))}
        onClick={() => add(skill.name)}>{skill.name}</button>)}
    </div></div> : <p>No verified skill suggestions for this category. Enter any relevant skill above.</p>}
  </div>;
}
