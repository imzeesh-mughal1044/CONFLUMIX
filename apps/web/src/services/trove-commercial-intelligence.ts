import { getAuthClient } from "@/lib/auth";
import { fetchAnalytics } from "@/lib/analytics-fetch";
import type { EntityIntelligence } from "./marketplace-intelligence";
import type { StatisticalInsight } from "@/components/intelligence/intelligence-controls";
import type { RangeObservation, TrendPoint } from "@/components/intelligence/intelligence-charts";

export type CommercialProduct = {
  id: string; title: string; category: string; status: string; mediaId: string | null; price: number | null;
  stock: number; sellableStock: number; reserved: number; variants: {id:string;label:string;stock:number;price:number}[];
  listingAge: number | null; coverageDays: number | null; eligibleUnits: number; revenue: number;
  currentSaves: number; retainedSaves: number; currentCartLines: number; engagement: EntityIntelligence;
  saveViewRatio: number | null; segment: string; abc: string; region: string | null;
  pricing: { status: string; count: number; position: string; criteria: string; relativeDifference?: number; range: RangeObservation | null };
};
export type TroveCommercialIntelligence = {
  status: string; period: EntityIntelligence["period"]; audience: EntityIntelligence;
  trends: Record<string,{points:TrendPoint[];heatmap:{day:number;hour:number;count:number|null}[]}>;
  products: CommercialProduct[]; options: {historyStartedAt:string;products:{id:string;title:string}[];categories:string[];regions:string[]};
  sales: {completedOrders:number;eligibleOrders:number;orders:number;cancelledOrders:number;returnedUnits:number;units:number;revenue:number;averageOrderValue:number|null};
  salesComparison: Record<string,{status:string;absolute:number|null;percentage:number|null}>;
  salesTrend:{points:TrendPoint[]}; commercialTrends:Record<string,TrendPoint[]>; retainedSaves:number;currentSaves:number;currentCartLines:number;
  matrix:{thresholds:{category:string;viewsMedian:number;saveRatioMedian:number;products:number}[];metric:string;minimumViews:number;minimumPeers:number};
  ageing:{label:string;count:number}[];pareto:{id:string;label:string;count:number;cumulativePercentage:number;share:number;abc:string}[];
  categories:{label:string;count:number;activeProducts:number;impressions:number;saves:number;units:number;revenue:number;viewsPerActiveProduct:number|null;completedPurchases:number;engagementShare:number|null;revenueShare:number|null}[];
  geography:{status:string;minimum:number;suppressionApplied:boolean;regions:{locationId:string;label:string;level:string;count:number}[]};
  insights:StatisticalInsight[];limitations:Record<string,string>;
};
export async function readTroveCommercial(filters: Record<string,string>, signal?:AbortSignal):Promise<TroveCommercialIntelligence> {
  const {data,error}=await getAuthClient().auth.getSession();
  if(error||!data.session)throw new Error("Sign in with an active TROVE seller account.");
  const base=process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/,"");
  if(!base)throw new Error("Analytics gateway is not configured.");
  const response=await fetchAnalytics(`${base}/api/seller/trove/intelligence?${new URLSearchParams(filters)}`,{signal,cache:"no-store",headers:{Authorization:`Bearer ${data.session.access_token}`}});
  if(!response.ok)throw new Error(response.status===429?"Too many reports requested. Wait one minute before retrying.":response.status===404?"This product does not belong to your TROVE shop.":response.status===401||response.status===403?"Your account is not authorized for TROVE seller analytics.":response.status===400?"Choose valid filters and an ordered period of at most 366 days.":"Commercial intelligence is temporarily unavailable. Retry shortly; unavailable data is not zero activity.");
  return response.json();
}
