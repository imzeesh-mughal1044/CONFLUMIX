import { getAuthClient } from "@/lib/auth";

const base = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "") ?? "";
export type ReuseOfferThread = {
  id: string; listingId: string; buyerId: string; sellerId: string; status: string;
  version: number; askingPrice: number; acceptedOfferId: string | null;
  currentAmount: number | null; lastActorId: string | null;
  reservationStatus: string | null; reservationExpiresAt: string | null;
  reservationId: string | null; reservationCreatedAt: string | null;
  professionalCheckout: boolean;
  history: { id: string; version: number; actorId: string | null; action: string; amount: number | null; at: string; message: string | null }[];
};
export type ReuseOfferSummary = {
  id: string; listingId: string; listingTitle: string; status: string; version: number;
  askingPrice: number; buyerId: string; sellerId: string; currentAmount: number;
  lastActorId: string; updatedAt: string;
};
export type ReuseOfferList = { items: ReuseOfferSummary[]; total: number; openCount: number; acceptedCount: number; page: number; pageSize: number };
export class ReuseOfferApiError extends Error { constructor(message: string, readonly status: number) { super(message); } }

async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  if (!base) throw new ReuseOfferApiError("The RELAY offer service is not configured.", 0);
  const { data } = await getAuthClient().auth.getSession();
  if (!data.session?.access_token) throw new ReuseOfferApiError("Sign in to continue.", 401);
  let response: Response;
  try {
    response = await fetch(`${base}/api/reuse/offers${path}`, { ...init, cache: "no-store", headers: {
      Accept: "application/json", Authorization: `Bearer ${data.session.access_token}`,
      ...(init.body ? { "Content-Type": "application/json" } : {}), ...init.headers,
    } });
  } catch { throw new ReuseOfferApiError("The RELAY offer service could not be reached.", 0); }
  if (!response.ok) {
    let message = response.status === 404 ? "This private negotiation is unavailable." : "The negotiation could not be updated.";
    try { const body = await response.json() as { error?: string; title?: string }; message = body.error ?? body.title ?? message; } catch {}
    throw new ReuseOfferApiError(message, response.status);
  }
  return await response.json() as T;
}

export const getReuseOfferThread = (id: string) => request<ReuseOfferThread>(`/${encodeURIComponent(id)}`);
export const listReuseOfferThreads = (role: "buying" | "selling", page = 1, professionalOnly = false) =>
  request<ReuseOfferList>(`?role=${role}&page=${page}${professionalOnly ? "&professionalOnly=true" : ""}`);
export const createReuseOffer = (listingId: string, amount: number, message: string, clientId: string) =>
  request<{ id: string; version: number }>(`/listings/${encodeURIComponent(listingId)}`, { method: "POST", body: JSON.stringify({ clientId, amount, message }) });
export const actOnReuseOffer = (id: string, action: "counter" | "accept" | "reject" | "withdraw", expectedVersion: number, amount?: number, message?: string) =>
  request<{ id: string; version: number; status: string }>(`/${encodeURIComponent(id)}/${action}`, { method: "POST", body: JSON.stringify({ expectedVersion, clientId: action === "counter" ? crypto.randomUUID() : null, amount: amount ?? null, message: message ?? null }) });
