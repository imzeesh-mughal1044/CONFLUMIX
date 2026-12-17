import { getAuthClient } from "@/lib/auth";

const base = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "") ?? "";

export type CartItem = {
  id: string; listingId: string; variantId: string | null; quantity: number;
  priceAtAdd: number; title: string; storeId: string; storeName: string;
  status: string; availableQuantity: number; basePrice: number | null;
  variantLabel: string | null; eligible: boolean;
};
export type QuoteItem = {
  listingId: string; variantId: string | null; title: string; quantity: number;
  stock: number; storeId: string; storeName: string; basePrice: number;
  price: number; promotion: string | null; lineTotal: number;
};
export type CheckoutQuote = {
  items: QuoteItem[]; subtotal: number; discountTotal: number; total: number;
  deliveryCharge?: number | null; deliveryMethod?: string | null;
  shippingVersion?: number | null;
  processingMinDays?: number | null; processingMaxDays?: number | null;
  transitMinDays?: number | null; transitMaxDays?: number | null;
  currency: "PKR"; eligible: boolean; oneStore?: boolean; warning?: string | null;
  paymentMethods: ("cod" | "safepay_sandbox")[];
};
export type OrderSummary = {
  id: string; reference: string; storeName: string | null; status: string;
  paymentMethod: string | null; paymentState: string; subtotal: number;
  discountTotal: number; total: number; currency: string;
  placedAt: string; updatedAt: string; version: number;
};
export type OrderPage = { items: OrderSummary[]; page: number; pageSize: number;
  total: number; hasMore: boolean };
export type OrderAnalysis = {
  status: "available" | "no_data" | "insufficient_data";
  count: number; statusCounts: Record<string, number>;
  typicalValue: { mean: number; median: number; populationStdDev: number } | null;
  quantity?: { total: number; meanPerOrder: number };
  outliers: { status: "available" | "insufficient_data"; minimum: number;
    count: number | null; upperFence?: number };
  quality: { input: number; duplicatesRemoved: number; invalidRows: number };
};
export type PlacedOrder = {
  orderId: string; reference?: string; total: number; currency: string;
  paymentMethod: "cod" | "safepay_sandbox"; paymentState?: string;
  status?: string; checkoutUrl?: string; alreadyCreated?: boolean;
};
export type OrderDetail = {
  order: OrderSummary & {
    buyerContact: string | null; deliveryAddress: string | null;
    returnPolicy: string | null; completedAt: string | null;
    offlineSettledAt: string | null;
    deliveredAt: string | null; returnDeadlineUtc: string | null; returnRequestWindowOpen:boolean; archived: boolean; shipmentStatus:string|null;
  };
  items: { id: string; listingId: string | null; variantId: string | null;
    title: string; sku: string | null; category: string | null; quantity: number;
    unitPrice: number; baseUnitPrice: number | null; promotion: string | null;
    lineTotal: number }[];
  history: { from: string | null; to: string; actorRole: string;
    note: string | null; at: string }[];
  refunds: {id:string;returnRequestId:string|null;amountMinor:number;state:string;method:string;
    recordedAt:string|null;offlineMethod:string|null;offlineReference:string|null}[];
};

export class CommerceApiError extends Error {
  constructor(message: string, readonly status: number) { super(message); }
}

async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  if (!base) throw new CommerceApiError("The purchase service is not configured.", 503);
  const { data, error } = await getAuthClient().auth.getSession();
  if (error || !data.session?.access_token)
    throw new CommerceApiError("Sign in to continue your purchase.", 401);
  let response: Response;
  try {
    response = await fetch(`${base}${path}`, {
      ...init,
      cache: "no-store",
      headers: {
        Accept: "application/json",
        Authorization: `Bearer ${data.session.access_token}`,
        ...(init.body ? { "Content-Type": "application/json" } : {}),
        ...init.headers,
      },
    });
  } catch {
    throw new CommerceApiError("The purchase service could not be reached. Try again shortly.", 503);
  }
  if (!response.ok) {
    let detail = "";
    try {
      const body = await response.json() as { error?: string; detail?: string; title?: string };
      detail = body.error ?? body.detail ?? body.title ?? "";
    } catch { /* HTTP status remains authoritative. */ }
    throw new CommerceApiError(detail || "The request could not be completed.", response.status);
  }
  return response.status === 204 ? undefined as T : await response.json() as T;
}
export const commerceRequest = request;

export const troveCartEvent = "conflumix-trove-cart";
const cartChanged = () => { if (typeof window !== "undefined") window.dispatchEvent(new Event(troveCartEvent)); };
export const getTroveCart = () => request<{ items: CartItem[]; currency: string }>("/api/trove/cart");
export const addTroveCartItem = (listingId: string, quantity: number, variantId?: string) =>
  request<{ itemId: string }>("/api/trove/cart/items", {
    method: "POST", body: JSON.stringify({ listingId, quantity, variantId: variantId ?? null }),
  }).then(result => { cartChanged(); return result; });
export const updateTroveCartItem = (itemId: string, quantity: number) =>
  request<void>(`/api/trove/cart/items/${encodeURIComponent(itemId)}`, {
    method: "PATCH", body: JSON.stringify({ quantity }),
  }).then(result => { cartChanged(); return result; });
export const removeTroveCartItem = (itemId: string) =>
  request<void>(`/api/trove/cart/items/${encodeURIComponent(itemId)}`, { method: "DELETE" }).then(result => { cartChanged(); return result; });
export const getTroveCheckoutQuote = (city?: string) => request<CheckoutQuote>(
  `/api/trove/checkout/quote${city ? `?city=${encodeURIComponent(city)}` : ""}`,
);
export const placeTroveOrder = (input: {
  checkoutKey: string; expectedTotal: number; paymentMethod: "cod" | "safepay_sandbox";shippingVersion:number;
  recipientName: string; contactEmail: string; contactPhone: string;
  addressLine1: string; area: string; city: string; province: string;
  country: "Pakistan"; postalCode?: string; landmark?: string;
  deliveryInstructions?: string;
}) => request<PlacedOrder>("/api/trove/checkout/orders", { method: "POST", body: JSON.stringify(input) }).then(result => { cartChanged(); return result; });
export const listBuyerTroveOrders = (filters: { q?: string; status?: string; sort?: string; page?: number } = {}) => {
  const params = new URLSearchParams({ page: String(filters.page ?? 1), pageSize: "25" });
  if (filters.q) params.set("q", filters.q);
  if (filters.status && filters.status !== "all") params.set("status", filters.status);
  if (filters.sort) params.set("sort", filters.sort);
  return request<OrderPage>(`/api/trove/orders?${params}`);
};
export const listSellerTroveOrders = (filters: { q?: string; status?: string; sort?: string; page?: number; archived?:boolean } = {}) => {
  const params = new URLSearchParams({ page: String(filters.page ?? 1), pageSize: "25" });
  if (filters.q) params.set("q", filters.q);
  if (filters.status && filters.status !== "all") params.set("status", filters.status);
  if (filters.sort) params.set("sort", filters.sort);
  if (filters.archived) params.set("archived", "true");
  return request<OrderPage>(`/api/seller/trove/orders?${params}`);
};
export const getSellerTroveOrderAnalysis = () => request<OrderAnalysis>("/api/seller/trove/orders/analytics");
export const getActionableTroveOrderCount = () => request<{count:number}>("/api/seller/trove/orders/actionable-count");
export type OrderSectionCounts={all:number;pending:number;confirmed:number;processing:number;completed:number;cancelled:number;archived:number;returns:number};
export const getSellerTroveOrderSectionCounts=()=>request<OrderSectionCounts>("/api/seller/trove/orders/section-counts");
export const getBuyerTroveOrder = (id: string) => request<OrderDetail>(`/api/trove/orders/${encodeURIComponent(id)}`);
export const verifyTroveSafepayOrder = (id: string) => request<{ paymentState: string; providerState?: string }>(
  `/api/trove/orders/${encodeURIComponent(id)}/verify-safepay`, { method: "POST" },
);
export const resumeTroveSafepayOrder = (id: string) => request<{ checkoutUrl: string }>(
  `/api/trove/orders/${encodeURIComponent(id)}/resume-safepay`, { method: "POST" },
);
export const cancelBuyerTroveOrder = (id: string, reason: string) => request<{ status: string }>(
  `/api/trove/orders/${encodeURIComponent(id)}/cancel`, {
    method: "POST", body: JSON.stringify({ reason }),
  },
);
export const cancelSellerTroveOrder=(id:string,reason:string)=>request<{status:string;refundState:string|null}>(
  `/api/seller/trove/orders/${encodeURIComponent(id)}/cancel`,{method:"POST",body:JSON.stringify({reason})});
export const archiveSellerTroveOrder=(id:string)=>request<{archived:boolean}>(
  `/api/seller/trove/orders/${encodeURIComponent(id)}/archive`,{method:"POST"});
export const restoreSellerTroveOrder=(id:string)=>request<{archived:boolean}>(
  `/api/seller/trove/orders/${encodeURIComponent(id)}/restore`,{method:"POST"});
export const recordOfflineTroveRefund=(orderId:string,refundId:string,method:string,reference:string)=>request<{state:string}>(
  `/api/seller/trove/orders/${encodeURIComponent(orderId)}/refunds/${encodeURIComponent(refundId)}/record-offline`,
  {method:"POST",body:JSON.stringify({method,reference})});
export const getSellerTroveOrder = (id: string) => request<OrderDetail>(`/api/seller/trove/orders/${encodeURIComponent(id)}`);
export const changeSellerTroveOrderStatus = (id: string, input: {
  expectedStatus: string; nextStatus: string; version: number; note?: string;
}) => request<{ status: string; version: number }>(`/api/seller/trove/orders/${encodeURIComponent(id)}/status`, {
  method: "POST", body: JSON.stringify(input),
});
export const recordTroveCodSettlement = (id: string) => request<{ paymentState: string }>(
  `/api/seller/trove/orders/${encodeURIComponent(id)}/record-cod-settlement`, { method: "POST" },
);
export type ShippingPolicy = {
  configured: boolean; method?: "seller_delivery" | "courier";
  coverage?: "city" | "selected_cities" | "pakistan";
  selectedCityIds?: string[]; processingMinDays?: number; processingMaxDays?: number;
  transitMinDays?: number; transitMaxDays?: number; deliveryCharge?: number;
  freeDelivery?: boolean; version?: number;
};
export const getTroveShipping = () => request<ShippingPolicy>("/api/seller/trove/shipping");
export const listTroveShippingCities = () => request<{id:string;name:string}[]>("/api/seller/trove/shipping/cities");
export const saveTroveShipping = (input: Required<Omit<ShippingPolicy,"configured">>) =>
  request<{version:number}>("/api/seller/trove/shipping",{method:"PUT",body:JSON.stringify(input)});
export type ShipmentTracking = {
  shipment: {orderId:string;reference:string;orderStatus:string;paymentState:string;
    method:string|null;originalFrom:string|null;originalTo:string|null;
    destination:Record<string,string>|null;shipmentId:string|null;trackingReference:string|null;
    status:string|null;revisedFrom:string|null;revisedTo:string|null;delayReason:string|null;
    courierName:string|null;courierReference:string|null;dispatchedAt:string|null;
    deliveredAt:string|null;version:number|null;recipientName:string|null;
    contactEmail:string|null;contactPhone:string|null};
  events:{type:string;note:string|null;at:string;revisedFrom:string|null;revisedTo:string|null}[];
};
export const getBuyerTroveTracking=(id:string)=>request<ShipmentTracking>(`/api/trove/orders/${encodeURIComponent(id)}/tracking`);
export const getSellerTroveTracking=(id:string)=>request<ShipmentTracking>(`/api/seller/trove/orders/${encodeURIComponent(id)}/tracking`);
export const changeSellerTroveShipment=(id:string,input:{expectedStatus:string;nextStatus:string;version:number;
  note?:string;courierName?:string;courierReference?:string;revisedFrom?:string;revisedTo?:string})=>
  request<{status:string;version:number}>(`/api/seller/trove/orders/${encodeURIComponent(id)}/tracking`,
    {method:"POST",body:JSON.stringify(input)});

export type PersistedNotification={id:string;mode:string;type:string;title:string;body:string|null;
  entityType:string|null;entityId:string|null;href:string|null;seenAt:string|null;readAt:string|null;createdAt:string};
export const listPersistedNotifications=(mode?:string,page=1,unread=false,pageSize=30)=>request<{items:PersistedNotification[];total:number;page:number;pageSize:number}>(
  `/api/notifications?page=${page}&pageSize=${pageSize}&unread=${unread}${mode?`&mode=${encodeURIComponent(mode)}`:""}`);
export const getPersistedUnreadCount=()=>request<{count:number;unreadCount:number;unseenCount:number}>("/api/notifications/counts");
export const markPersistedNotificationRead=(id:string)=>request<void>(`/api/notifications/${encodeURIComponent(id)}/read`,{method:"POST"});
export const markAllPersistedNotificationsRead=()=>request<{updated:number;cutoff:string}>("/api/notifications/read-all",{method:"POST"});
export type SavedAddress={id:string;label:string|null;recipientName:string|null;contactEmail:string|null;
  contactPhone:string|null;line1:string;area:string|null;city:string|null;province:string|null;
  country:string;postalCode:string|null;landmark:string|null;deliveryInstructions:string|null;isDefault:boolean};
export const listSavedAddresses=()=>request<{items:SavedAddress[]}>("/api/account/addresses");
export const saveAddress=(input:{label:string;recipientName:string;contactEmail:string;contactPhone:string;
  line1:string;area:string;city:string;province:string;country:"Pakistan";postalCode:string;
  landmark:string;deliveryInstructions:string;isDefault:boolean})=>request<{id:string}>("/api/account/addresses",
  {method:"POST",body:JSON.stringify(input)});
export type PersistedSavedProduct={id:string;savedAt:string;title:string;price:number|null;stock:number;status:string};
export const listTroveSavedProducts=()=>request<{items:PersistedSavedProduct[]}>("/api/trove/saved-products");
export const saveTroveProduct=(id:string)=>request<void>(`/api/trove/saved-products/${encodeURIComponent(id)}`,{method:"PUT"}).then(result=>{if(typeof window!=="undefined")window.dispatchEvent(new Event("conflumix-saved-items"));return result});
export const removeTroveSavedProduct=(id:string)=>request<void>(`/api/trove/saved-products/${encodeURIComponent(id)}`,{method:"DELETE"}).then(result=>{if(typeof window!=="undefined")window.dispatchEvent(new Event("conflumix-saved-items"));return result});
export const refreshTroveSellerEngagement=()=>request<{products:number;day:string}>("/api/seller/trove/engagement/refresh",{method:"POST"});
export const listTroveStockAlerts=()=>request<{items:{id:string;threshold:number|null}[]}>("/api/seller/trove/stock-alerts");
export const setTroveStockAlert=(id:string,threshold:number|null)=>request<void>(
  `/api/seller/trove/products/${encodeURIComponent(id)}/stock-alert`,{method:"PUT",body:JSON.stringify({threshold})});

export type ReviewOpportunity={itemId:string;orderId:string;orderReference:string;title:string;productId:string|null;eligibility:"eligible"|"reviewed"|"awaiting_delivery"|"payment_unverified"|"listing_unavailable";rating:number|null;reviewStatus:string|null;quantity:number;returnDeadlineUtc:string|null;returnRequestWindowOpen:boolean};
export type SubmittedReview={id:string;orderId:string;itemId:string;productId:string|null;title:string;rating:number;comment:string|null;status:string;createdAt:string};
export const listReviewOpportunities=()=>request<{items:ReviewOpportunity[]}>("/api/trove/reviews/opportunities");
export const listMyTroveReviews=()=>request<{items:SubmittedReview[]}>("/api/trove/reviews/mine");
export const submitTroveReview=(orderId:string,itemId:string,rating:number,comment:string)=>request<{id:string;status:string}>(
  `/api/trove/orders/${encodeURIComponent(orderId)}/items/${encodeURIComponent(itemId)}/review`,
  {method:"POST",body:JSON.stringify({rating,comment})});
export type SellerTroveReview={id:string;productId:string|null;title:string;rating:number;comment:string|null;status:string;createdAt:string;displayName:string};
export const listSellerTroveReviews=(filters:{page?:number;rating?:number;productId?:string}={})=>{const p=new URLSearchParams({page:String(filters.page??1)});if(filters.rating)p.set("rating",String(filters.rating));if(filters.productId)p.set("productId",filters.productId);return request<{items:SellerTroveReview[];page:number;pageSize:number;total:number;hasMore:boolean}>(`/api/seller/trove/reviews?${p}`)};
export type TroveReturn={id:string;orderId:string;itemId:string;title:string;quantity:number;reasonCode:string;explanation:string|null;status:string;decisionReason:string|null;requestedAt:string;decidedAt:string|null;
  instructions:string|null;courierName:string|null;trackingReference:string|null;receivedAt:string|null;restockQuantity:number|null;disposition:string|null;refundState:string;refundId:string|null;
  history:{fromStatus:string|null;toStatus:string;note:string|null;occurredAt:string}[]};
export const listMyTroveReturns=()=>request<{items:TroveReturn[]}>("/api/trove/returns/mine");
export const listSellerTroveReturns=()=>request<{items:TroveReturn[]}>("/api/seller/trove/returns");
export const requestTroveReturn=(orderId:string,itemId:string,reasonCode:string,explanation:string,quantity:number)=>request<{id:string;status:string}>(
  `/api/trove/returns/orders/${encodeURIComponent(orderId)}/items/${encodeURIComponent(itemId)}`,
  {method:"POST",body:JSON.stringify({reasonCode,explanation,quantity})});
export const decideTroveReturn=(id:string,decision:"approved"|"rejected",reason:string,instructions?:string)=>request<{status:string}>(
  `/api/seller/trove/returns/${encodeURIComponent(id)}/decision`,{method:"POST",body:JSON.stringify({decision,reason,instructions})});
export const trackTroveReturn=(id:string,courierName:string,trackingReference:string)=>request<{status:string}>(
  `/api/trove/returns/${encodeURIComponent(id)}/tracking`,{method:"POST",body:JSON.stringify({courierName,trackingReference})});
export const receiveTroveReturn=(id:string,disposition:"restockable"|"damaged",note:string)=>request<{status:string;restocked:number;refundState:string|null}>(
  `/api/seller/trove/returns/${encodeURIComponent(id)}/receive`,{method:"POST",body:JSON.stringify({disposition,note})});
export const completeTroveReturn=(id:string)=>request<{status:string}>(
  `/api/seller/trove/returns/${encodeURIComponent(id)}/complete`,{method:"POST"});
export type ReturnAnalysis={status:"no_data"|"insufficient_data"|"available";requestCount:number;returnedOrderCount:number;completedOrderCount:number;returnRate:number|null;
  reasonFrequency:{reason:string;count:number}[];pareto:{reason:string;count:number;percentage:number;cumulativePercentage:number}[];
  categoryReason:{category:string;reason:string;count:number}[];monthlyTrend:{period:string;count:number}[];
  categoryRates:{category:string;completedOrders:number;returnedOrders:number;returnRate:number|null}[];
  mostFrequentReason:string|null;quality:{input:number;duplicatesRemoved:number;invalidRows:number}};
export const getTroveReturnAnalysis=(filters:{reason?:string;from?:string;to?:string}={})=>{const p=new URLSearchParams();
  Object.entries(filters).forEach(([key,value])=>{if(value)p.set(key,value)});
  return request<ReturnAnalysis>(`/api/seller/trove/returns/analytics?${p}`)};

export const acknowledgePersistedNotifications=(ids:string[])=>request<{updated:number}>("/api/notifications/seen",{method:"POST",body:JSON.stringify({ids})});
