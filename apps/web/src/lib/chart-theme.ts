/** Color presentation only; source observations/statistics are never changed. */
export function heatmapBackground(value: number | null, maximum: number): string {
  if (value === null || !Number.isFinite(value)) return "var(--surface-subtle)";
  return `var(--heat-${1 + Math.min(4, Math.floor(Math.abs(value) / Math.max(1, maximum) * 4))})`;
}
