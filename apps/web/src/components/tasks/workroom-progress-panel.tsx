"use client";

import type { TaskActivity } from "@/types/tasks";

const timestamp = new Intl.DateTimeFormat("en-PK", { dateStyle: "medium", timeStyle: "short" });

export function WorkroomProgressPanel({ activity, canPost, busy, value, onChange, onSave, onStart }: {
  activity: TaskActivity[];
  canPost: boolean;
  busy: boolean;
  value: string;
  onChange: (value: string) => void;
  onSave: () => void;
  onStart?: () => void;
}) {
  const recent = activity.filter(item => item.type === "progress-note").slice(-3);
  return <section id="workroom-progress" className="workroom-panel workroom-progress" aria-labelledby="workroom-progress-title">
    <p className="section-kicker">Collaboration</p>
    <h2 id="workroom-progress-title">Progress updates and collaboration</h2>
    <p>Share progress, ask a question or coordinate the next step with the other participant. Both participants can reply here. Updates are saved in chronological order in Work History.</p>
    {onStart && <button className="button button--secondary" type="button" disabled={busy} onClick={onStart}>Start work</button>}
    {canPost ? <form onSubmit={event => { event.preventDefault(); if (!busy && value.trim()) onSave(); }}>
      <label htmlFor="forge-progress-note">Update for the other participant</label>
      <textarea id="forge-progress-note" value={value} onChange={event => onChange(event.target.value)} maxLength={4000} required disabled={busy} aria-describedby="forge-progress-limit"/>
      <p id="forge-progress-limit">{value.length.toLocaleString()} / 4,000 characters</p>
      <button className="button button--primary" type="submit" disabled={busy || !value.trim()}>{busy ? "Saving…" : "Post progress update"}</button>
    </form> : <p className="workroom-callout">Progress updates are closed for this assignment. Recorded updates remain available below and in Work History.</p>}
    {recent.length > 0 ? <ol className="workroom-progress__updates" aria-label="Latest progress updates">{recent.map(item => <li key={item.id}>
      <p>{item.detail}</p><span>{item.actorName} · <time dateTime={item.occurredAt}>{timestamp.format(new Date(item.occurredAt))}</time></span>
    </li>)}</ol> : <p>No progress updates have been recorded yet.</p>}
  </section>;
}
