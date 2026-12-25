import { getAuthClient } from "@/lib/auth";
import type { EngagementEntity } from "./engagement-tracking";
import type { StatisticalInsight } from "@/components/intelligence/intelligence-controls";
import type { TrendPoint } from "@/components/intelligence/intelligence-charts";

export type AnalyticalValue = { status: "available" | "not_applicable" | "insufficient_data" | "invalid_source"; value: number | null };
export type EntityIntelligence = { status: "available" | "zero_activity";
  scope: { marketplace: string; entityType: EngagementEntity; entityId: string };
  period: { start: string; endExclusive: string; timezone: "Asia/Karachi"; incomplete: boolean; collectionStartedAt: string; comparisonAvailable: boolean };
  totals: Record<"impression" | "listing_click" | "detail_view" | "contact_initiation", number>;
  associatedClicks: number; ctr: AnalyticalValue; uniqueIdentifiableViewers: number; viewerDefinition: string;
  ctrComparison?: {status:string;absolute:number|null;percentage:null;unit:"percentage_points"};
  uniqueComparison?: {status:string;absolute:number|null;percentage:number|null};
  comparison: Record<string, { status: string; absolute: number | null; percentage: number | null }>;
  sources: { groups: { label: string; count: number; percentage: number; cumulativePercentage: number }[] };
  timeSeries: { timezone: string; points: TrendPoint[]; heatmap: { day: number; hour: number; count: number }[] };
  insights: StatisticalInsight[]; quality: { excluded: number; accepted: number }; conversion: AnalyticalValue & { reason: string } };

export async function readEntityIntelligence(entityType: EngagementEntity, entityId: string,
  filters: { from: string; to: string; frequency?: string }, signal?: AbortSignal): Promise<EntityIntelligence> {
  const { data, error } = await getAuthClient().auth.getSession();
  if (error || !data.session) throw new Error("Sign in to view your listing intelligence.");
  const base = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "");
  if (!base) throw new Error("The analytical service is not configured.");
  const response = await fetch(`${base}/api/intelligence/entities/${entityType}/${encodeURIComponent(entityId)}?${new URLSearchParams(filters)}`,
    { signal, cache: "no-store", headers: { Authorization: `Bearer ${data.session.access_token}` } });
  if (!response.ok) throw new Error(response.status === 404 ? "This analytical scope is not available to your account." : "Shared intelligence is unavailable. Retry shortly.");
  return response.json() as Promise<EntityIntelligence>;
}
