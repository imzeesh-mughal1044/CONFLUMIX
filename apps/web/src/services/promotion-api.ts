import { getAuthClient } from "@/lib/auth";

const base = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "") ?? "";

export type PromotionRecord = {
  id: string; storeId: string; name: string; discountType: "percentage" | "fixed";
  discountValue: number; productIds: string[]; categoryIds: string[];
  startDate: string; endDate: string; enabled: boolean; version: number;
  createdAt: string; updatedAt: string; status: "active" | "scheduled" | "expired" | "disabled";
};
export type PromotionWrite = Pick<PromotionRecord, "id" | "version" | "name" | "discountType" | "discountValue" | "productIds" | "categoryIds" | "startDate" | "endDate" | "enabled"> & { previewToken?: string };
export type PromotionProduct = { id: string; title: string; sku: string | null; price: number | null; quantity: number | null; status: string; version: number; categoryId: string | null; category: string; sectionId: string | null; sectionName: string; imageUrl: string | null; eligible: boolean; reason: string | null };
export type PromotionPreview = { previewToken: string; items: { productId: string; title: string; sku: string | null; category: string; originalPrice: number; discountedPrice: number; savings: number; effectivePercent: number; version: number }[]; conflicts: { id: string; name: string; productIds: string[]; startDate: string; endDate: string }[]; canConfirm: boolean; readOnly: true };
export type PromotionAnalytics = {
  status: "ok" | "no_data";
  summary: { total: number; active: number; scheduled: number; expired: number; disabled: number;
    distinctPromotedProducts: number; discountObservations: number; meanPercent: number | null;
    medianPercent: number | null; minimumPercent: number | null; maximumPercent: number | null;
    firstQuartilePercent: number | null; thirdQuartilePercent: number | null };
  priceComparison: { promotionId: string; productId: string; product: string; category: string;
    originalPrice: number; discountedPrice: number; savings: number; effectivePercent: number }[];
  discountDistribution: { label: string; count: number }[];
  activity: { date: string; created: number; scheduledOrActive: number; future: boolean }[];
  calendar: { date: string; created: number; scheduledOrActive: number; future: boolean }[];
  categoryDistribution: { category: string; productCount: number }[];
  performance: { status: "unavailable"; reason: string };
  definitions: Record<string, string>;
};

export class PromotionApiError extends Error { constructor(message: string, readonly status: number) { super(message); this.name = "PromotionApiError"; } }

async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  if (!base) throw new PromotionApiError("The promotion service is not configured.", 0);
  const { data } = await getAuthClient().auth.getSession();
  if (!data.session?.access_token) throw new PromotionApiError("Sign in to manage TROVE promotions.", 401);
  let response: Response;
  try {
    response = await fetch(`${base}/api/seller/trove/promotions${path}`, {
      ...init, cache: "no-store", headers: { Accept: "application/json", Authorization: `Bearer ${data.session.access_token}`,
        ...(init.body ? { "Content-Type": "application/json" } : {}), ...init.headers },
    });
  } catch { throw new PromotionApiError("The promotion service could not be reached.", 0); }
  if (!response.ok) {
    let message = response.status === 403 ? "This account cannot manage the TROVE store." : "The promotion request failed.";
    try { const body = await response.json() as { error?: string; title?: string }; message = body.error ?? body.title ?? message; } catch {}
    throw new PromotionApiError(message, response.status);
  }
  return response.json() as Promise<T>;
}

export const listPromotions = (search = "", page = 1) => request<{ items: PromotionRecord[]; page: number; hasMore: boolean }>(`?search=${encodeURIComponent(search)}&page=${page}`);
export const listPromotionProducts = (search = "", page = 1) => request<{ items: PromotionProduct[]; page: number; hasMore: boolean }>(`/eligible-products?search=${encodeURIComponent(search)}&page=${page}`);
export const previewPromotion = (value: PromotionWrite) => request<PromotionPreview>("/preview", { method: "POST", body: JSON.stringify(value) });
export const createPromotion = (value: PromotionWrite) => request<PromotionRecord | { promotion: PromotionRecord; alreadyCreated: true }>("", { method: "POST", body: JSON.stringify(value) });
export const updatePromotion = (value: PromotionWrite) => request<PromotionRecord>(`/${encodeURIComponent(value.id)}`, { method: "PUT", body: JSON.stringify(value) });
export const cancelPromotion = (id: string, version: number) => request<{ promotion: PromotionRecord; alreadyCancelled: boolean }>(`/${encodeURIComponent(id)}/cancel`, { method: "POST", body: JSON.stringify({ version }) });
export const getPromotionHistory = (id: string) => request<{ id: string; action: string; createdAt: string }[]>(`/${encodeURIComponent(id)}/history`);
export const getPromotionAnalytics = () => request<PromotionAnalytics>("/analytics");
