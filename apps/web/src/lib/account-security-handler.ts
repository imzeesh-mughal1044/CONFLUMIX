import type { SupabaseClient } from "@supabase/supabase-js";
import { validatePassword } from "./validation";
import { boundedSecurityBody, hasRecentAuthentication, sameOriginMutation, SecurityActionBudget } from "./account-security-policy";

const instanceBudget = new SecurityActionBudget();

export async function handleAccountSecurity(request: Request, client: SupabaseClient, budget = instanceBudget) {
  const reply = (status: number, error?: string, extra: Record<string, unknown> = {}) => Response.json({ ...(error ? { error } : { ok: true }), ...extra }, {
    status, headers: { "Cache-Control": "private, no-store", "Referrer-Policy": "no-referrer", "X-Content-Type-Options": "nosniff" },
  });
  if (!sameOriginMutation(request)) return reply(403, "Use the account-security form on this website.");
  let body: Record<string, unknown>;
  try { body = await boundedSecurityBody(request); }
  catch (error) { return reply(error instanceof Error && error.message === "body_limit" ? 413 : 400, "The security request is invalid or too large."); }
  const action = body.action;
  if (typeof action !== "string" || !["enroll-totp", "remove-factor", "change-password", "reauthenticate"].includes(action)) return reply(400, "Unsupported security action.");
  if (action === "change-password") {
    if (typeof body.password !== "string") return reply(400, "Enter a new password.");
    const error = validatePassword(body.password);
    if (error) return reply(400, error);
    if (body.password !== body.confirmPassword) return reply(400, "Passwords must match.");
    if (body.nonce !== undefined && (typeof body.nonce !== "string" || !/^\d{6,10}$/.test(body.nonce))) return reply(400, "Enter the verification code exactly as received.");
  }
  const { data: identity, error: identityError } = await client.auth.getUser();
  if (identityError || !identity.user) return reply(401, "Sign in again before changing account security.");
  const retry = budget.take(identity.user.id);
  if (retry) {
    const response = reply(429, "Too many account-security requests. Wait before trying again.");
    response.headers.set("Retry-After", String(retry));
    return response;
  }
  const { data: verified, error: claimsError } = await client.auth.getClaims();
  if (claimsError || !verified?.claims || verified.claims.sub !== identity.user.id) return reply(401, "Your session could not be verified.");
  const { data: factorData, error: factorError } = await client.auth.mfa.listFactors();
  if (factorError || !factorData) return reply(503, "Authenticator information is temporarily unavailable. No security setting was changed.");
  const verifiedFactors = factorData.all.filter(factor => factor.status === "verified");
  const chosen = typeof body.factorId === "string" ? factorData.all.find(factor => factor.id === body.factorId) : undefined;
  if (action === "remove-factor" && !chosen) return reply(404, "That authenticator is not available to this account.");
  const requireMfa = verifiedFactors.length > 0 && (action !== "remove-factor" || chosen?.status === "verified");
  if (!hasRecentAuthentication(verified.claims as Record<string, unknown>, requireMfa))
    return reply(403, requireMfa ? "Verify your authenticator again before this security change." : "Sign in again, then return here within five minutes for this security change.", { code: requireMfa ? "step_up_required" : "recent_login_required" });
  if (action === "enroll-totp") {
    const label = typeof body.label === "string" ? body.label.trim() : "CONFLUMIX authenticator";
    if (!label || label.length > 64) return reply(400, "Use an authenticator name of 1–64 characters.");
    const { data, error } = await client.auth.mfa.enroll({ factorType: "totp", friendlyName: label });
    if (error || !data) return reply(400, "Authenticator setup could not start. Check provider availability and try again.");
    return reply(200, undefined, { enrollment: data });
  }
  if (action === "remove-factor") {
    const { error } = await client.auth.mfa.unenroll({ factorId: chosen!.id });
    if (error) return reply(400, "The authenticator could not be removed. Verify it again and retry.");
    return reply(200);
  }
  if (action === "reauthenticate") {
    const { error } = await client.auth.reauthenticate();
    return error ? reply(400, "The verification message could not be requested. Wait before trying again.") : reply(200);
  }
  const { error } = await client.auth.updateUser({ password: body.password as string, ...(body.nonce ? { nonce: body.nonce as string } : {}) });
  if (error) return reply(400, "The password was not changed. Check the provider requirements or verification code and try again.");
  return reply(200);
}
