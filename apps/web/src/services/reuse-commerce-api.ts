import { commerceRequest, troveCartEvent } from "@/services/trove-commerce-api";

const cartChanged = () => { if (typeof window !== "undefined") window.dispatchEvent(new Event(troveCartEvent)); };

export type ReuseCartItem = {
  id: string; listingId: string; quantity: number; priceAtAdd: number;
  currentPrice: number; title: string; condition: string; status: string;
  availability: string; availableQuantity: number; storeId: string;
  storeName: string; eligible: boolean; priceChanged: boolean;
};
export type ReuseReservation = {
  id: string; listingId: string; title: string; status: string; source: string;
  quantity: number; price: number; originalPrice: number; expiresAt: string;
  version: number; renewalCount: number; offerId: string | null; hasOrder: boolean;
  canCheckout: boolean;
  role: "buyer" | "seller"; canRenew: boolean; canCancel: boolean;
  proposedRenewedExpiry: string | null; renewalLimit: number;
};
export type ReuseQuote = {
  reservationId: string; listingId: string; title: string; condition: string;
  quantity: number; price: number; originalAskingPrice: number;
  expiresAt: string | null; fulfillment: "delivery" | "local_collection";
  availableFulfillmentMethods: string[]; deliveryCharge: number; total: number;
  currency: "PKR"; eligible: boolean; warning: string | null;
  shippingVersion: number; deliveryMethod: string;
  processingMinDays: number | null; processingMaxDays: number | null;
  transitMinDays: number | null; transitMaxDays: number | null;
  paymentMethods: ("cod" | "cash_handover" | "safepay_sandbox")[];
};
export type ReuseOrderSummary = {
  id: string; reference: string; title: string; condition: string | null;
  status: string; paymentState: string; paymentMethod: string | null;
  deliveryMethod: string | null; agreedPrice: number; deliveryCharge: number;
  total: number; quantity: number; createdAt: string; version: number;
  returnStatus?: string | null;
  shipmentStatus?: string | null;
};
export type ReuseOrderListSummary = { total: number; pending: number; open: number; processing: number; completed: number; cancelled: number; cashUncollected: number; sandboxPending: number; paymentsRecorded: number; collectedCompletedOrderValue: number };
export type ReuseOrderDetail = {
  order: ReuseOrderSummary & {
    listingId: string; reservationId: string | null; offerId: string | null;
    originalAskingPrice: number | null; address: string | null;
    recipientName: string | null; contactEmail: string | null;
    contactPhone: string | null; updatedAt: string; completedAt: string | null;
    cancellationReason: string | null; estimateFrom: string | null;
    estimateTo: string | null; shipmentStatus: string | null;
    trackingReference: string | null;
  };
  history: { from: string | null; to: string; note: string | null; at: string }[];
  shipmentId: string | null; role: "buyer" | "seller";
};

export const getReuseCart = () => commerceRequest<{ items: ReuseCartItem[]; currency: string }>("/api/reuse/cart");
export const recordReuseListingView = (listingId: string) =>
  commerceRequest<void>(`/api/reuse/listings/${encodeURIComponent(listingId)}/view`, { method: "POST" });
export const addReuseCartItem = (listingId: string, quantity = 1) =>
  commerceRequest<{ itemId: string }>("/api/reuse/cart/items", { method: "POST", body: JSON.stringify({ listingId, quantity }) })
    .then(result => { cartChanged(); return result; });
export const removeReuseCartItem = (id: string) =>
  commerceRequest<void>(`/api/reuse/cart/items/${encodeURIComponent(id)}`, { method: "DELETE" })
    .then(result => { cartChanged(); return result; });
export const createDirectReuseReservation = (listingId: string, quantity = 1) =>
  commerceRequest<ReuseReservation>("/api/reuse/reservations/direct", {
    method: "POST", body: JSON.stringify({ listingId, quantity }),
  });
export const listReuseReservations = () =>
  commerceRequest<{ items: ReuseReservation[]; sellerActiveCount: number }>("/api/reuse/reservations");
export const getReuseReservation = (id: string) =>
  commerceRequest<ReuseReservation>(`/api/reuse/reservations/${encodeURIComponent(id)}`);
export const renewReuseReservation = (id: string, version: number) =>
  commerceRequest<{ expiresAt: string; version: number }>(`/api/reuse/reservations/${encodeURIComponent(id)}/renew`, {
    method: "POST", body: JSON.stringify({ version }),
  });
export const cancelReuseReservation = (id: string, version: number, reason: string) =>
  commerceRequest<{ status: string }>(`/api/reuse/reservations/${encodeURIComponent(id)}/cancel`, {
    method: "POST", body: JSON.stringify({ version, reason }),
  });
export const getReuseCheckoutQuote = (id: string, city: string, fulfillment: string, direct = false, quantity = 1) => {
  const params = new URLSearchParams({ [direct ? "listingId" : "reservationId"]: id, city, fulfillment });
  if (direct) params.set("quantity", String(quantity));
  return commerceRequest<ReuseQuote>(`/api/reuse/checkout/quote?${params}`);
};
export const placeReuseOrder = (input: {
  checkoutKey: string; reservationId?: string; listingId?: string; quantity?: number; expectedTotal: number;
  fulfillment: "delivery" | "local_collection";
  paymentMethod: "cod" | "cash_handover" | "safepay_sandbox";
  shippingVersion: number; recipientName: string; contactEmail: string;
  contactPhone: string; addressLine1?: string; area?: string;
  city?: string; province?: string; country?: string;
  postalCode?: string; landmark?: string; deliveryInstructions?: string;
}) => commerceRequest<{ orderId: string; reference: string; total: number;
  paymentMethod: string; paymentState: string; checkoutUrl?: string }>(
  "/api/reuse/checkout/orders", { method: "POST", body: JSON.stringify(input) },
).then(result => { cartChanged(); return result; });
export const listBuyerReuseOrders = () =>
  commerceRequest<{ items: ReuseOrderSummary[] }>("/api/reuse/orders");
export const listSellerReuseOrders = () =>
  commerceRequest<{ items: ReuseOrderSummary[]; summary: ReuseOrderListSummary }>("/api/seller/reuse/orders");
export const getBuyerReuseOrder = (id: string) =>
  commerceRequest<ReuseOrderDetail>(`/api/reuse/orders/${encodeURIComponent(id)}`);
export const getSellerReuseOrder = (id: string) =>
  commerceRequest<ReuseOrderDetail>(`/api/seller/reuse/orders/${encodeURIComponent(id)}`);
export const cancelReuseOrder = (id: string, version: number, reason: string, seller: boolean) =>
  commerceRequest<{ status: string }>(`${seller ? "/api/seller/reuse" : "/api/reuse"}/orders/${encodeURIComponent(id)}/cancel`, {
    method: "POST", body: JSON.stringify({ version, reason }),
  });
export const recordReuseCashSettlement = (id: string) =>
  commerceRequest<{ paymentState: string }>(`/api/seller/reuse/orders/${encodeURIComponent(id)}/record-cash-settlement`, { method: "POST" });
export const verifyReuseSafepayOrder = (id: string) =>
  commerceRequest<{ status: string; paymentState: string }>(`/api/reuse/orders/${encodeURIComponent(id)}/verify-safepay`, { method: "POST" });
export const resumeReuseSafepayOrder = (id: string) =>
  commerceRequest<{ checkoutUrl: string }>(`/api/reuse/orders/${encodeURIComponent(id)}/resume-safepay`, { method: "POST" });

export type ReuseTracking = {
  shipment: {orderId:string;reference:string;orderStatus:string;paymentState:string;
    method:string|null;originalFrom:string|null;originalTo:string|null;
    shipmentId:string|null;trackingReference:string|null;status:string|null;
    revisedFrom:string|null;revisedTo:string|null;delayReason:string|null;
    courierName:string|null;courierReference:string|null;dispatchedAt:string|null;
    deliveredAt:string|null;version:number|null;
    recipientName:string|null;contactEmail:string|null;contactPhone:string|null;
    destination:{line1?:string;area?:string;city?:string;province?:string;
      country?:string;postalCode?:string;landmark?:string;instructions?:string}|null};
  events:{type:string;note:string|null;at:string;revisedFrom:string|null;revisedTo:string|null}[];
};
export const getReuseTracking=(id:string,seller=false)=>commerceRequest<ReuseTracking>(
  `${seller?"/api/seller/reuse":"/api/reuse"}/orders/${encodeURIComponent(id)}/tracking`);
export const changeReuseShipment=(id:string,input:{expectedStatus:string;nextStatus:string;version:number;
  note?:string;courierName?:string;courierReference?:string;revisedFrom?:string;revisedTo?:string})=>
  commerceRequest<{status:string;version:number}>(`/api/seller/reuse/orders/${encodeURIComponent(id)}/tracking`,
    {method:"POST",body:JSON.stringify(input)});

export type ReuseHandover={role:"buyer"|"seller";orderStatus:string;paymentState:string;
  status:string;version:number;window:string|null;locationGuidance:string|null;
  proposedAt:string|null;buyerAcceptedAt:string|null;completedAt:string|null;
  issue:string|null;inspectionStatus:string;inspectionOutcome:string|null;
  inspectionCompletedAt:string|null;inspectionReason:string|null;
  buyerConfirmed:string|null;sellerConfirmed:string|null};
export const getReuseHandover=(id:string,seller=false)=>commerceRequest<ReuseHandover>(
  `${seller?"/api/seller/reuse":"/api/reuse"}/orders/${encodeURIComponent(id)}/handover`);
export const proposeReuseHandover=(id:string,version:number,window:string,locationGuidance:string)=>
  commerceRequest<{status:string;version:number}>(`/api/seller/reuse/orders/${encodeURIComponent(id)}/handover/propose`,
    {method:"POST",body:JSON.stringify({version,window,locationGuidance})});
export const confirmReuseHandoverTime=(id:string,version:number)=>
  commerceRequest<{status:string;version:number}>(`/api/reuse/orders/${encodeURIComponent(id)}/handover/confirm-time`,
    {method:"POST",body:JSON.stringify({version})});
export const inspectReuseHandover=(id:string,version:number,outcome:"accepted"|"rejected",reason?:string)=>
  commerceRequest<{status:string;version:number}>(`/api/reuse/orders/${encodeURIComponent(id)}/handover/inspection`,
    {method:"POST",body:JSON.stringify({version,outcome,reason})});
export const confirmReuseHandover=(id:string,version:number,seller=false)=>
  commerceRequest<{status:string;version:number}>(
    `${seller?"/api/seller/reuse":"/api/reuse"}/orders/${encodeURIComponent(id)}/handover/confirm`,
    {method:"POST",body:JSON.stringify({version})});

export type ReuseReturn={orderId:string;orderStatus:string;completedAt:string|null;
  returnDeadline:string|null;normalWindowOpen:boolean;lateClaimReasons:string[];
  quantity:number;paymentState:string;agreedPrice:number;request:null|{
    id:string;status:string;reasonCode:string;explanation:string|null;requestedAt:string;
    decisionReason:string|null;instructions:string|null;courierName:string|null;
    courierReference:string|null;receivedAt:string|null;disposition:string|null;
    assessmentNote:string|null;refundId:string|null;refundState:string|null;
    refundAmountMinor:number|null}};
const returnPath=(orderId:string,seller=false)=>
  `${seller?"/api/seller/reuse":"/api/reuse"}/orders/${encodeURIComponent(orderId)}/returns`;
export const getReuseReturn=(orderId:string,seller=false)=>commerceRequest<ReuseReturn>(returnPath(orderId,seller));
export const requestReuseReturn=(orderId:string,reasonCode:string,explanation:string)=>
  commerceRequest<{requestId:string;status:string}>(returnPath(orderId),
    {method:"POST",body:JSON.stringify({reasonCode,explanation})});
export const decideReuseReturn=(orderId:string,requestId:string,decision:"approved"|"rejected",reason:string,instructions:string)=>
  commerceRequest<{status:string}>(`${returnPath(orderId,true)}/${encodeURIComponent(requestId)}/decision`,
    {method:"POST",body:JSON.stringify({decision,reason,instructions})});
export const setReuseReturnCourier=(orderId:string,requestId:string,name:string,reference:string)=>
  commerceRequest<{recorded:boolean}>(`${returnPath(orderId)}/${encodeURIComponent(requestId)}/courier`,
    {method:"POST",body:JSON.stringify({name,reference})});
export const receiveReuseReturn=(orderId:string,requestId:string,disposition:"restockable"|"damaged",
  assessmentNote:string,conditionConfirmed:boolean)=>
  commerceRequest<{status:string;refundState:string|null;restocked:number}>(
    `${returnPath(orderId,true)}/${encodeURIComponent(requestId)}/receive`,
    {method:"POST",body:JSON.stringify({disposition,assessmentNote,conditionConfirmed})});
export const recordReuseOfflineRefund=(orderId:string,requestId:string,method:string,reference:string)=>
  commerceRequest<{state:string}>(`${returnPath(orderId,true)}/${encodeURIComponent(requestId)}/record-offline-refund`,
    {method:"POST",body:JSON.stringify({method,reference})});
export const completeReuseReturn=(orderId:string,requestId:string)=>
  commerceRequest<{status:string}>(`${returnPath(orderId,true)}/${encodeURIComponent(requestId)}/complete`,
    {method:"POST"});

export type ReuseReview={id:string;rating:number;comment:string|null;createdAt:string;
  displayName?:string;verifiedPurchase?:boolean;title?:string;orderId?:string};
export const getPublicReuseReviews=(listingId:string)=>commerceRequest<{
  summary:{count:number;average:number|null;distribution:number[]};items:ReuseReview[]}>(
    `/api/reuse/listings/${encodeURIComponent(listingId)}/reviews`);
export const getMyReuseReview=(orderId:string)=>commerceRequest<{
  eligible:boolean;review:ReuseReview|null}>(`/api/reuse/orders/${encodeURIComponent(orderId)}/review`);
export const submitReuseReview=(orderId:string,rating:number,comment:string)=>
  commerceRequest<{id:string;status:string}>(`/api/reuse/orders/${encodeURIComponent(orderId)}/review`,
    {method:"POST",body:JSON.stringify({rating,comment})});
export const getSellerReuseReviews=()=>commerceRequest<{items:ReuseReview[]}>("/api/seller/reuse/reviews");
