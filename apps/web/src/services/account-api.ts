import { getAuthClient } from "@/lib/auth";
import { invalidateAccountMetadata } from "@/lib/account-metadata-reads";

export const accountChanged = "conflumix-account-changed";
export const accountApiBase = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "") ?? "";
export class AccountApiError extends Error {
  constructor(message: string, readonly status?: number) { super(message); }
}
export async function accountResponse(path: string, init: RequestInit = {}, authenticated = true) {
  if (!accountApiBase) throw new AccountApiError("Account persistence is not configured.");
  const { data, error } = authenticated ? await getAuthClient().auth.getSession() : { data: { session: null }, error: null };
  const session = data.session;
  if (authenticated && (error || !session)) throw new AccountApiError("Sign in again to access your account.", 401);
  const response = await fetch(`${accountApiBase}${path}`, { ...init, cache: "no-store", headers: {
    ...(session ? { Authorization: `Bearer ${session.access_token}` } : {}), ...init.headers,
  } });
  if (session) {
    const current = await getAuthClient().auth.getSession();
    if (current.data.session?.user.id !== session.user.id) throw new AccountApiError("Your account changed. Reload this page.", 401);
  }
  if (!response.ok) {
    const body = await response.json().catch(() => ({}));
    throw new AccountApiError(body.detail ?? body.error ?? (Object.values(body.errors ?? {}).flat().join(" ") || body.title || "Account information could not be loaded."), response.status);
  }
  return response;
}
export async function accountRequest<T>(path: string, init?: RequestInit, authenticated = true): Promise<T> {
  return (await accountResponse(path, init, authenticated)).json() as Promise<T>;
}
export function announceAccountChange() {
  invalidateAccountMetadata();
  window.dispatchEvent(new Event(accountChanged));
  window.dispatchEvent(new Event("conflumix-account-profile"));
  window.dispatchEvent(new Event("conflumix-forge-profile-changed"));
  if (typeof BroadcastChannel !== "undefined") { const channel = new BroadcastChannel(accountChanged); channel.postMessage("invalidate"); channel.close(); }
}
export type HistoryPage<T> = { items: T[]; total: number; page: number; pageSize: number };
export type JourneyEvent = { id: string; mode: string; kind: string; title: string; detail: string; occurred_at: string; status: string; href: string };
export type FinancialRecord = { id: string; mode: string; reference: string; title: string; direction: string; kind: string; amount: number; currency: string; payment_status: string; status:string; payment_method: string | null; business_status: string; occurred_at: string; href: string; refunded: number; sandbox: boolean; compensation_only: boolean; payment_at:string|null };
export type ReviewRole = 'publisher'|'solver'|'buyer'|'seller';
export type AccountReview = { id: string; mode: string; title: string|null; author: string|null; author_name?:string|null; recipient_name?:string|null; author_role?:ReviewRole|null; recipient_role?:ReviewRole|null; rating: number | null; comment: string | null; direction: string; status: string; occurred_at: string | null; href: string; required: boolean };
export type FinancialSummary = { currency: string; transactionCount: number; purchaseValue: number; completedSalesValue: number; agreedCompensation: number; confirmedOutgoing: number; recordedIncoming: number; recordedRefunds: number; pendingOutgoing: number; sandboxConfirmed: number; offlineIncoming: number };
export type AccountSummary = { financial: FinancialSummary[]; recent: JourneyEvent[]; participation: {mode: string; count: number}[]; reviews: {received: number; submitted: number; pending: number}; roles: {publisher: boolean; solver: boolean; organization: boolean}; sellerAccess:{hasSellerWorkspace:boolean;primaryMode:string|null}; coverage: {monetaryHaven: boolean; solverPayouts: boolean; historicalEvents: string} };
export const getAccountSummary = (signal?: AbortSignal) => accountRequest<AccountSummary>("/api/account/summary", {signal});
