export type AccountFactor = { id: string; friendly_name?: string; factor_type: string; status: string };
export type AuthenticatorEnrollment = { id: string; totp: { qr_code: string; secret: string; uri: string } };

export async function accountSecurityAction(action: string, fields: Record<string, unknown> = {}) {
  const response = await fetch("/auth/security", {
    method: "POST", credentials: "same-origin", cache: "no-store",
    headers: { "Content-Type": "application/json" }, body: JSON.stringify({ action, ...fields }),
  });
  const result = await response.json().catch(() => ({}));
  if (!response.ok) throw new Error(typeof result.error === "string" ? result.error : "The account-security request could not be completed.");
  return result;
}
