export type ThemePreference = "light" | "dark" | "system";
export const GUEST_THEME_COOKIE = "conflumix-guest-appearance";
export function guestTheme(cookie: string): ThemePreference {
  const value = cookie.split(";").map(part => part.trim()).find(part => part.startsWith(`${GUEST_THEME_COOKIE}=`))?.split("=")[1];
  return themePreference(value);
}
export function themePreference(value: unknown): ThemePreference {
  return value === "dark" || value === "system" ? value : "light";
}
export function resolveTheme(preference: ThemePreference, systemDark: boolean): "light" | "dark" {
  return preference === "system" ? (systemDark ? "dark" : "light") : preference;
}
/** Only an allowlisted enum is interpolated into the pre-paint script. */
export function themeBootstrap(value: ThemePreference): string {
  const preference = JSON.stringify(themePreference(value));
  return `document.documentElement.dataset.theme=${preference}==='system'?(matchMedia('(prefers-color-scheme: dark)').matches?'dark':'light'):${preference};`;
}
