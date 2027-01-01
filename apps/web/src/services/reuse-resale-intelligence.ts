import { getAuthClient } from "@/lib/auth";
import { fetchAnalytics } from "@/lib/analytics-fetch";
import type { EntityIntelligence, AnalyticalValue } from "./marketplace-intelligence";
import type { FunnelData, TrendPoint } from "@/components/intelligence/intelligence-charts";
import type { StatisticalInsight } from "@/components/intelligence/intelligence-controls";
export type ResaleModel = "professional" | "community";
export type ResaleStatistics = { status: string; count: number; mean: number | null; median: number | null; minimum: number | null; maximum: number | null; quartiles: number[]; standardDeviation: number | null; percentiles: Record<string, number> };
export type ResaleDistribution = { statistics: ResaleStatistics; histogram: { label: string; count: number }[] };
type Groups = { status: string; groups: { label: string; count: number; percentage?: number }[] };
export type ResaleListing = { id: string; title: string; category: string; condition: string; status: string; price: number; currency: string; mediaId: string | null;
  currentSaves: number; retainedSaves: number; listingAge: number | null; engagement: Pick<EntityIntelligence, "totals" | "associatedClicks" | "ctr" | "uniqueIdentifiableViewers">; contactViewRatio: AnalyticalValue; saveViewRatio: AnalyticalValue;
  completedOrders: number | null; merchandise: number | null; availableQuantity: number | null; coverageDays: number | null };
export type ResaleIntelligence = {
  status: string; model: ResaleModel; audience: EntityIntelligence;
  trends: Record<string, { points: TrendPoint[]; heatmap: { day: number; hour: number; count: number | null }[] }>;
  sources: Record<string, Groups>; listings: ResaleListing[];
  options: { id: string; title: string; category: string; condition: string; status: string; regionId: string | null; region: string | null }[];
  currentSaves: number; retainedSaves: number; contactViewRatio: AnalyticalValue; ownerReportedSold: number | null; activity: FunnelData;
  commercial: null | { completedSettledOrders: number; eligibleOrders: number; excludedRefundOrders: number; merchandise: number; units: number;
    directOrders: number; negotiatedOrders: number; pareto: { label: string; count: number; cumulativePercentage: number }[]; definition: string };
  negotiation: null | { threadsStarted: number; proposals: number; counteroffers: number; outcomes: Groups; resolvedThreads: number; pendingThreads: number;
    resolvedAcceptance: AnalyticalValue; acceptedAgreements: number; acceptedPrices: ResaleDistribution; submittedPrices: ResaleDistribution;
    discounts: ResaleDistribution; discountPoints: { original: number; accepted: number; discount: number }[]; pairedCorrelation?: { status: string; count: number; value: number | null };
    firstResponseDays: ResaleDistribution; resolutionDays: ResaleDistribution; acceptedToReservationDays: ResaleDistribution; reservationToCompletedDays: ResaleDistribution };
  duration: { status: string; distribution: ResaleDistribution; groups: { category: string; condition: string; statistics: ResaleStatistics }[]; definition: string };
  activeAge: ResaleDistribution; geography: { status: string; regions: { label: string; count: number }[] };
  categories: Groups; conditions: { status: string; groups: { label: string; count: number; statistics: ResaleStatistics }[]; definition: string };
  matrix: { id: string; label: string; x: number; y: number; size: number; segment: string; category: string; medianViews: number; medianRatio: number }[];
  insights: StatisticalInsight[]; definitions: Record<string, string>;
};
export async function readResaleIntelligence(model: ResaleModel, filters: Record<string, string>, signal: AbortSignal): Promise<ResaleIntelligence> {
  const base = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "");
  const { data, error } = await getAuthClient().auth.getSession();
  if (error || !data.session) throw new Error("Sign in to view your RELAY listing intelligence.");
  if (!base) throw new Error("The analytical gateway is not configured.");
  const response = await fetchAnalytics(`${base}/api/${model === "community" ? "account" : "seller"}/reuse/listings/intelligence?${new URLSearchParams(filters)}`,
    { signal, cache: "no-store", headers: { Authorization: `Bearer ${data.session.access_token}` } });
  if (!response.ok) throw new Error(response.status === 429 ? "Too many reports requested. Wait one minute before retrying." : response.status === 404 ? "This listing is not available in your selected RELAY workspace." : response.status === 400 ? "Choose valid filters and a period of at most 366 days." : response.status === 401 || response.status === 403 ? "Sign in with an authorized listing owner account." : "RELAY intelligence is unavailable. Retry shortly.");
  return response.json() as Promise<ResaleIntelligence>;
}
