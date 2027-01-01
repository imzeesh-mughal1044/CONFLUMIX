export type Errors = Record<string, string>;

export const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
// Prospective policy only: login must continue accepting existing credentials.
export const PASSWORD_MIN_LENGTH = 8;
// Supabase Auth's published checkPasswordStrength currently caps UTF-8 bytes.
// Never apply this prospective creation/reset bound to existing sign-in.
export const PASSWORD_MAX_BYTES = 72;
export const PASSWORD_REQUIREMENTS = `Use at least ${PASSWORD_MIN_LENGTH} characters.`;

export function validateEmail(value: string) {
  if (!value.trim()) return "Enter your email address.";
  if (!emailPattern.test(value.trim())) return "Enter a valid email address.";
  return "";
}

export function validatePassword(value: string) {
  if (!value) return "Enter your password.";
  if (value.length > PASSWORD_MAX_BYTES || new TextEncoder().encode(value).length > PASSWORD_MAX_BYTES)
    return `Shorten your password to ${PASSWORD_MAX_BYTES} UTF-8 bytes or fewer. Emoji and some letters use more than one byte.`;
  if (Array.from(value).length < PASSWORD_MIN_LENGTH) return PASSWORD_REQUIREMENTS;
  return "";
}
