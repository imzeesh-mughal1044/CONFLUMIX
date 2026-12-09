export const DEFAULT_AUTH_REDIRECT = "/";

export function safeReturnPath(value: string | null, fallback = "/") {
  if (
    !value ||
    !value.startsWith("/") ||
    value.startsWith("//") ||
    value.includes("\\") ||
    /[\r\n]/.test(value) ||
    value.startsWith("/auth/login") ||
    value.startsWith("/auth/callback")
  ) {
    return fallback;
  }
  return value;
}
