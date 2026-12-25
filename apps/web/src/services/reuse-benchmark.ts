import type { ReuseListing } from "@/types/reuse";
import { getAuthClient } from "@/lib/auth";

export type ReuseBenchmarkAvailable = {
  status: "available";
  currency: "PKR";
  lowerBound: number;
  upperBound: number;
  comparableCount: number;
  minimumCount: number;
  dimensions: string[];
  coverageStart?: string;
  coverageEnd?: string;
  methodology: "p25-p75";
  limitations: string[];
  comparableListings: { id: string; title: string; askingPrice: number; condition: string;
    locality: string; imageUrl: string | null; sellerPathway?: "professional" | "personal" }[];
  statistics: { min: number; max: number; mean: number; median: number;
    standardDeviation: number; excludedOutliers: number; unusualPriceCount: number; percentiles: Record<string, number>; adequacy: "limited" | "adequate";
    position: "below" | "within" | "above";
    askingDifferenceFromMedian: number; askingPercentageDifferenceFromMedian: number | null;
    histogram: { from: number; to: number; count: number }[] };
  conditionGroups: { label: string; count: number; median: number }[];
  locationGroups: { label: string; count: number; median: number }[];
  specificationHeatmap: { attribute: string; cells: { specification: string; condition: string;
    count: number; median: number }[] } | null;
  historicalTrend: { month: string; count: number; q1: number; median: number; q3: number }[];
  pairedComparison: { kind: "direct" | "negotiated"; count: number;
    medianOriginalAsking: number; medianCompletedPrice: number;
    medianDifference: number; medianPercentageDifference: number }[];
  pairedCorrelation: number | null;
};

export type ReuseBenchmarkResult =
  | ReuseBenchmarkAvailable
  | {
      status: "insufficient";
      reason: string;
      comparableCount?: number;
      minimumCount: number;
      unresolvedThreshold: boolean;
      comparableListings: ReuseBenchmarkAvailable["comparableListings"];
    };

export async function getReusePriceBenchmark(
  listing: ReuseListing,
  source: "asking" | "completed" = "asking",
  scope: "exact" | "model" | "brand" = "exact",
  condition: "same" | "all" = "same",
  location: "same" | "all" = "all",
  days: 90 | 365 | 0 = 365,
  privateDraft = false,
): Promise<ReuseBenchmarkResult> {
  const base = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "");
  if (!base) throw new Error("RELAY benchmark is not configured.");
  const params = new URLSearchParams({ source, scope, condition, location, days: String(days) });
  const token = privateDraft ? (await getAuthClient().auth.getSession()).data.session?.access_token : null;
  if (privateDraft && !token) throw new Error("Sign in to compare your draft.");
  const path = privateDraft ? listing.sellerPathway === "personal" ? "/api/account/reuse/listings" : "/api/seller/reuse/listings" : "/api/reuse/listings";
  const response = await fetch(`${base}${path}/${encodeURIComponent(listing.id)}/benchmark?${params}`,
    { cache: "no-store", headers: token ? { Authorization: `Bearer ${token}` } : undefined });
  if (!response.ok) throw new Error("RELAY benchmark is temporarily unavailable.");
  const result = await response.json() as { analysis: {
    status: "available" | "insufficient"; q1?: number; q3?: number; count: number;
    reason?: string; minimumCount: number; min?: number; max?: number; mean?: number;
    median?: number; standardDeviation?: number; excludedOutliers?: number; unusualPriceCount?: number; percentiles?: Record<string, number>;
    coverageStart?: string | null; coverageEnd?: string | null;
    adequacy?: "limited" | "adequate"; askingDifferenceFromMedian?: number;
    position?: "below" | "within" | "above";
    askingPercentageDifferenceFromMedian?: number | null;
    histogram?: { from: number; to: number; count: number }[];
    conditionGroups?: { label: string; count: number; median: number }[];
    locationGroups?: { label: string; count: number; median: number }[];
    specificationHeatmap?: ReuseBenchmarkAvailable["specificationHeatmap"];
    historicalTrend?: ReuseBenchmarkAvailable["historicalTrend"];
    pairedComparison?: ReuseBenchmarkAvailable["pairedComparison"];
    pairedCorrelation?: number | null };
    comparableDefinition: string;
    comparableListings: ReuseBenchmarkAvailable["comparableListings"] };
  if (result.analysis.status === "insufficient") return {
    status: "insufficient", reason: result.analysis.reason ?? "Insufficient comparable prices.",
    comparableCount: result.analysis.count, minimumCount: result.analysis.minimumCount,
    unresolvedThreshold: false,
    comparableListings: result.comparableListings ?? [],
  };
  return { status: "available", currency: "PKR", lowerBound: result.analysis.q1!,
    upperBound: result.analysis.q3!, comparableCount: result.analysis.count,
    minimumCount: result.analysis.minimumCount,
    coverageStart: result.analysis.coverageStart ?? undefined,
    coverageEnd: result.analysis.coverageEnd ?? undefined,
    dimensions: [result.comparableDefinition], methodology: "p25-p75", limitations: [
      source === "asking" ? "This range uses asking prices, not completed sales." : "This range uses completed merchandise prices only.",
    ], comparableListings: result.comparableListings ?? [], statistics: { min: result.analysis.min!, max: result.analysis.max!, mean: result.analysis.mean!,
      median: result.analysis.median!, standardDeviation: result.analysis.standardDeviation!,
      excludedOutliers: result.analysis.excludedOutliers ?? 0,
      unusualPriceCount: result.analysis.unusualPriceCount ?? 0,
      percentiles: result.analysis.percentiles ?? {},
      adequacy: result.analysis.adequacy ?? "limited",
      position: result.analysis.position ?? "within",
      askingDifferenceFromMedian: result.analysis.askingDifferenceFromMedian!,
      askingPercentageDifferenceFromMedian: result.analysis.askingPercentageDifferenceFromMedian ?? null,
      histogram: result.analysis.histogram ?? [] },
    conditionGroups: result.analysis.conditionGroups ?? [],
    locationGroups: result.analysis.locationGroups ?? [],
    specificationHeatmap: result.analysis.specificationHeatmap ?? null,
    historicalTrend: result.analysis.historicalTrend ?? [],
    pairedComparison: result.analysis.pairedComparison ?? [],
    pairedCorrelation: result.analysis.pairedCorrelation ?? null };
}
