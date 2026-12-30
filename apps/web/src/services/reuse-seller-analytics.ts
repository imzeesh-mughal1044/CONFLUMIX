import { getAuthClient } from "@/lib/auth";
import { fetchAnalytics } from "@/lib/analytics-fetch";
import { withRequestDeadline } from "@/lib/request-deadline";

export type ReuseDashboardAnalytics = {
  status: "available" | "no_data";
  snapshot: { total: number; published: number; drafts: number; reserved: number; sold: number; deactivated: number; available: number; averageAskingPrice: string | null; medianAskingPrice: string | null; askingPriceSample: number };
  charts: { weeklyListingActivity: { week: string; count: number }[]; statusDistribution: { label: string; count: number }[]; categoryDistribution: { label: string; count: number }[]; conditionDistribution: { label: string; count: number }[] };
  definitions: { snapshot: string; askingPrice: string; activity: string; categoryAndCondition: string };
  dataQuality: { excludedRows: number; askingPriceSample: number };
  offerAnalysis?: { submittedNegotiations: number; everAccepted: number; acceptanceRatePercent: number | null; proposalCount: number; medianProposedAmount: string | null; statusDistribution: { label: string; count: number }[]; definition: string };
  completedTransactions?: { count: number; orderValueSample: number; medianOrderValue: string | null; returnRequestCount: number; medianDaysFromPublication: number | null; timeToSaleSample: number; definition: string };
  commercial?: { completedOrders: number; grossMerchandise: string; deliveryCharges: string; recordedRefunds: string; netMerchandise: string | null; averageSale: string | null; medianSale: string | null; medianDaysToSell: number | null; previousPeriod: { from: string; to: string; completedOrders: number; grossMerchandise: string; changePercent: number | null } | null; paymentMethods: { label: string; count: number }[]; weekly: { week: string; completed: number; merchandise: string; delivery: string; refunds: string }[]; categories: { label: string; completed: number; merchandise: string }[]; purchaseTypes: { label: string; completed: number; merchandise: string; medianSale: string | null }[]; definition: string };
  inventory?: { ageBuckets: { label: string; count: number }[]; sellThroughPercent: number | null; definition: string };
  negotiationFunnel?: { stages: { label: string; count: number }[]; definition: string };
  engagement?: { savedProducts: number; productViews: number; cartAdditions: number; checkoutStarts: number; viewsAvailable: boolean; trends: { week: string; view: number; cart_add: number; checkout_start: number }[]; categories: { label: string; view: number; cart_add: number; checkout_start: number }[]; heatmap: { weekday: number; interval: number; count: number }[]; conversion: { viewers: number; viewToCart: number; viewCartCheckout: number; viewToCartPercent: number | null; cartToCheckoutPercent: number | null; definition: string }; definition: string };
  products?: { id: string; title: string; imageUrl: string | null; category: string; condition: string; status: string; askingPrice: string; savedCount: number; completedSales: number; medianCompletedSale: string | null; medianDaysToSell: number | null; daysListed: number | null; views: number; cartAdditions: number; checkoutStarts: number }[];
  pricing?: { saleObservations: { price: number; days: number; condition: string }[]; negotiatedDifference: { count: number; median: string | null; histogram: { label: string; count: number }[] }; conditionDurations: { condition: string; count: number; min: number; q1: number; median: number; q3: number; max: number }[]; definition: string };
  reuse?: { byCondition: { label: string; count: number }[]; lifecycle: { label: string; count: number }[] };
};

export type ReuseAnalyticsFilters = { from?: string; to?: string; category?: string; condition?: string; listingStatus?: string; productId?: string };
export async function getReuseDashboardAnalytics(filters: ReuseAnalyticsFilters = {}): Promise<ReuseDashboardAnalytics> {
  return withRequestDeadline(async signal => {
  const base = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "");
  if (!base) throw new Error("The analytics gateway is not configured.");
  const { data } = await getAuthClient().auth.getSession();
  if (!data.session?.access_token) throw new Error("Sign in to view RELAY analytics.");
  const query = new URLSearchParams();
  if (filters.from) query.set("from", filters.from);
  if (filters.to) query.set("to", filters.to);
  if (filters.category) query.set("category", filters.category);
  if (filters.condition) query.set("condition", filters.condition);
  if (filters.listingStatus) query.set("listingStatus", filters.listingStatus);
  if (filters.productId) query.set("productId", filters.productId);
  let response: Response;
  try { response = await fetchAnalytics(`${base}/api/seller/reuse/listings/analytics${query.size ? `?${query}` : ""}`, { signal, headers: { Accept: "application/json", Authorization: `Bearer ${data.session.access_token}` }, cache: "no-store" }); }
  catch { throw new Error("RELAY analytics could not be reached."); }
  if (!response.ok) {
    if (response.status === 429) throw new Error("Too many reports requested. Wait one minute before retrying.");
    if (response.status === 401 || response.status === 403) throw new Error("This account is not authorized for RELAY seller analytics.");
    if (response.status === 400) throw new Error("Choose a valid date range of at most two years.");
    throw new Error("RELAY analytics are temporarily unavailable.");
  }
  return await response.json() as ReuseDashboardAnalytics;
  }, undefined, 30000, "RELAY analytics took too long to load. Please retry.");
}
