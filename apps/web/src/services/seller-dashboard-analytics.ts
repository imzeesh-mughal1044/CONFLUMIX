import { getAuthClient } from "@/lib/auth";
import { fetchAnalytics } from "@/lib/analytics-fetch";
import { withRequestDeadline } from "@/lib/request-deadline";
import type { SellerDashboardAnalytics } from "@/types/seller-dashboard-analytics";

const apiBaseUrl = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "") ?? "";

export async function getSellerDashboardAnalytics(filters: {
  from?: string;
  to?: string;
  category?: string;
} = {}, signal?: AbortSignal): Promise<SellerDashboardAnalytics> {
  return withRequestDeadline(async requestSignal => {
  if (!apiBaseUrl) throw new Error("The analytics gateway is not configured.");
  const { data, error } = await getAuthClient().auth.getSession();
  if (error || !data.session?.access_token) throw new Error("Sign in to view seller analytics.");
  const query = new URLSearchParams();
  if (filters.from) query.set("from", filters.from);
  if (filters.to) query.set("to", filters.to);
  if (filters.category) query.set("category", filters.category);
  let response: Response;
  try {
    response = await fetchAnalytics(`${apiBaseUrl}/api/seller/trove/dashboard/analytics${query.size ? `?${query}` : ""}`, {
      headers: { Accept: "application/json", Authorization: `Bearer ${data.session.access_token}` },
      cache: "no-store",
      signal: requestSignal,
    });
  } catch {
    throw new Error("Seller analytics could not be reached.");
  }
  if (!response.ok) {
    if (response.status === 429) throw new Error("Too many reports requested. Wait one minute before retrying.");
    if (response.status === 401 || response.status === 403) throw new Error("Your account is not authorized for this seller dashboard.");
    throw new Error("Seller analytics are temporarily unavailable.");
  }
  return await response.json() as SellerDashboardAnalytics;
  }, signal, 30000, "TROVE analytics took too long to load. Please retry.");
}
