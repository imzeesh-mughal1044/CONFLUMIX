/** Local advisory only; no password transmission, storage or entropy claim. */
export function passwordFeedback(value: string): string {
  if (!value) return "";
  const length = Array.from(value).length;
  const common = /^(?:password\d*|12345678\d*|qwerty\d*|letmein\d*|welcome\d*|admin\d*|conflumix\d*)$/i.test(value) || /^(.)\1+$/u.test(value);
  if (common) return "Easy-to-guess pattern. Choose unrelated words or a password-manager suggestion.";
  if (length < 12) return "Consider a longer, unique passphrase. Meeting the minimum alone does not make a password strong.";
  if (length < 20) return "Longer password. Keep it unique; unrelated words can make it easier to remember.";
  return "Long passphrase. Uniqueness still matters; this guidance does not check breached-password databases.";
}
