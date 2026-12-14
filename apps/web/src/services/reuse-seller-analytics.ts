import { getAuthClient } from "@/lib/auth";

export type ReuseDashboardAnalytics = {
  status: "available" | "no_data";
  snapshot: { total: number; published: number; drafts: number; reserved: number; sold: number; deactivated: number; available: number; averageAskingPrice: string | null; medianAskingPrice: string | null; askingPriceSample: number };
  charts: { weeklyListingActivity: { week: string; count: number }[]; statusDistribution: { label: string; count: number }[]; categoryDistribution: { label: string; count: number }[]; conditionDistribution: { label: string; count: number }[] };
  definitions: { snapshot: string; askingPrice: string; activity: string; categoryAndCondition: string };
  dataQuality: { excludedRows: number; askingPriceSample: number };
  offerAnalysis?: { submittedNegotiations: number; everAccepted: number; acceptanceRatePercent: number | null; proposalCount: number; medianProposedAmount: string | null; statusDistribution: { label: string; count: number }[]; definition: string };
  completedTransactions?: { count: number; orderValueSample: number; medianOrderValue: string | null; returnRequestCount: number; medianDaysFromPublication: number | null; timeToSaleSample: number; definition: string };
};

export async function getReuseDashboardAnalytics(filters: { from?: string; to?: string } = {}): Promise<ReuseDashboardAnalytics> {
  const base = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "");
  if (!base) throw new Error("The analytics gateway is not configured.");
  const { data } = await getAuthClient().auth.getSession();
  if (!data.session?.access_token) throw new Error("Sign in to view RELAY analytics.");
  const query = new URLSearchParams();
  if (filters.from) query.set("from", filters.from);
  if (filters.to) query.set("to", filters.to);
  let response: Response;
  try { response = await fetch(`${base}/api/seller/reuse/listings/analytics${query.size ? `?${query}` : ""}`, { headers: { Accept: "application/json", Authorization: `Bearer ${data.session.access_token}` }, cache: "no-store" }); }
  catch { throw new Error("RELAY analytics could not be reached."); }
  if (!response.ok) {
    if (response.status === 401 || response.status === 403) throw new Error("This account is not authorized for RELAY seller analytics.");
    if (response.status === 400) throw new Error("Choose a valid date range of at most two years.");
    throw new Error("RELAY analytics are temporarily unavailable.");
  }
  return await response.json() as ReuseDashboardAnalytics;
}
