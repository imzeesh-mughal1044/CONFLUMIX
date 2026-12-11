import { getAuthClient } from "@/lib/auth";

export type InsightFilters = { from?: string; to?: string; category?: string; productId?: string; status?: string };
type Series = { status: string; count: number; mean?: number; median?: number; minimum?: number; maximum?: number; populationStdDev?: number };
export type TroveSellerInsights = {
  status: "available" | "no_data";
  definitions: Record<string, string>;
  counts: { products: number; productStates: Record<string, number>; orders: number; completedOrders: number; cancelledOrders: number; returnedOrders: number; activeSellers: number; availableUnits: number; currentReservedUnits: number; completedUnits: number; receivedReturnUnits: number; restockedReturnUnits: number; nonRestockedReturnUnits: number };
  rates: { availability: number | null; completion: number | null; cancellation: number | null; return: number | null };
  finance: null | { orderedMerchandise: string; completedOrderValue: string; discounts: string; shipping: string; grossCollected: string; completedRefunds: string; pendingRefunds: string; netCollected: string; settledMerchandise: string; cancelledOrderValue: string; settledOrderCount: number };
  statistics: { productPrice: Series; completedOrderValue: Series; completedOrderQuantity: Series; productPriceOutliers: {status:string;outlierCount?:number;count:number}; completedOrderOutliers: {status:string;outlierCount?:number;count:number}; correlation: {status:string;count:number;labels?:string[];values?:(number|null)[][]} };
  feedback: { count: number; average: number | null; distribution: Record<string, number> };
  series: { productCategories: {category:string;count:number}[]; categoryQuantity:{category:string;quantity:number}[]; weeklyOrders:{week:string;orderCount:number}[]; orderStatuses:{status:string;count:number}[]; returnPareto:{reason:string;count:number;share:number;cumulativeShare:number}[]; categoryReasons:{category:string;reason:string;count:number}[]; productPerformance:{id:string;title:string;category:string;price:number;stock:number;completedQuantity:number}[] };
  quality: { source: Record<string,number>; duplicatesRemoved:Record<string,number>; invalid:Record<string,number> };
};

export async function getTroveSellerInsights(filters: InsightFilters = {}): Promise<TroveSellerInsights> {
  const base = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "");
  if (!base) throw new Error("The analytics gateway is not configured.");
  const { data, error } = await getAuthClient().auth.getSession();
  if (error || !data.session?.access_token) throw new Error("Sign in as a TROVE seller to view private insights.");
  const query = new URLSearchParams();
  for (const [key, value] of Object.entries(filters)) if (value) query.set(key, value);
  let response: Response;
  try {
    response = await fetch(`${base}/api/seller/trove/insights?${query}`, {
      headers: { Accept: "application/json", Authorization: `Bearer ${data.session.access_token}` }, cache: "no-store",
    });
  } catch { throw new Error("The analytics service could not be reached."); }
  if (response.status === 401 || response.status === 403) throw new Error("Your account is not authorized for TROVE seller insights.");
  if (!response.ok) throw new Error(response.status === 503 ? "Seller insights are temporarily unavailable. Try a narrower date range." : "Seller insights could not be loaded.");
  return await response.json() as TroveSellerInsights;
}
