import type { CookieOptions } from "@supabase/ssr";

export const REMEMBER_ME_COOKIE = "conflumix-remember-me";
export const REMEMBER_ME_MAX_AGE = 30 * 24 * 60 * 60;
export const REMEMBER_ME_COOKIE_OPTIONS = { path: "/", sameSite: "lax" as const, maxAge: REMEMBER_ME_MAX_AGE };

type CookieToWrite = { name: string; value: string; options: CookieOptions };

export function rememberMeEnabled(value: string | undefined | null) {
  return value === "yes";
}

export function sessionCookieOptions(cookie: CookieToWrite, remember: boolean): CookieOptions {
  if (cookie.options.maxAge === 0 || !cookie.value) return cookie.options;

  // A PKCE verifier only needs to survive the OAuth redirect, not a browser restart.
  const persistent = remember && !cookie.name.includes("-code-verifier");
  const options = { ...cookie.options };
  delete options.maxAge;
  delete options.expires;
  return persistent ? { ...options, maxAge: REMEMBER_ME_MAX_AGE } : options;
}

function readBrowserCookies() {
  return document.cookie.split(";").map((part) => part.trim()).filter(Boolean).map((part) => {
    const separator = part.indexOf("=");
    const name = separator < 0 ? part : part.slice(0, separator);
    const value = separator < 0 ? "" : part.slice(separator + 1);
    try {
      return { name: decodeURIComponent(name), value: decodeURIComponent(value) };
    } catch {
      return { name, value };
    }
  });
}

export function browserCookies() {
  return readBrowserCookies();
}

function writeBrowserCookie(name: string, value: string, options: CookieOptions) {
  const parts = [`${encodeURIComponent(name)}=${encodeURIComponent(value)}`];
  if (options.path) parts.push(`Path=${options.path}`);
  if (options.domain) parts.push(`Domain=${options.domain}`);
  if (options.maxAge !== undefined) parts.push(`Max-Age=${options.maxAge}`);
  if (options.expires) parts.push(`Expires=${options.expires.toUTCString()}`);
  if (options.sameSite) parts.push(`SameSite=${options.sameSite === true ? "Strict" : options.sameSite}`);
  if (options.secure ?? location.protocol === "https:") parts.push("Secure");
  if (options.priority) parts.push(`Priority=${options.priority}`);
  if (options.partitioned) parts.push("Partitioned");
  document.cookie = parts.join("; ");
}

export function setBrowserAuthCookies(cookies: CookieToWrite[]) {
  const remember = rememberMeEnabled(readBrowserCookies().find(({ name }) => name === REMEMBER_ME_COOKIE)?.value);
  if (remember && cookies.some((cookie) => cookie.value && !cookie.name.includes("-code-verifier"))) {
    setRememberMePreference(true);
  }
  cookies.forEach((cookie) => {
    writeBrowserCookie(cookie.name, cookie.value, sessionCookieOptions(cookie, remember));
  });
}

export function setRememberMePreference(remember: boolean) {
  writeBrowserCookie(REMEMBER_ME_COOKIE, remember ? "yes" : "no", {
    ...REMEMBER_ME_COOKIE_OPTIONS,
    secure: location.protocol === "https:",
    ...(remember ? {} : { maxAge: undefined }),
  });
}

export function getRememberMePreference() {
  return rememberMeEnabled(readBrowserCookies().find(({ name }) => name === REMEMBER_ME_COOKIE)?.value);
}

export function clearRememberMePreference() {
  writeBrowserCookie(REMEMBER_ME_COOKIE, "", { path: "/", sameSite: "lax", maxAge: 0 });
}
