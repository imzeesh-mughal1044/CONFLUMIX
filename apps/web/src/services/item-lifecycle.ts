import type { AuthSession } from "@/lib/auth";
import { readBuyerOrders,statusLabel } from "./orders";
import type { OrderItemSnapshot,OrderRecord } from "@/types/orders";

export type ItemLifecycleEvidence={order:OrderRecord;item:OrderItemSnapshot;ownershipEstablished:false;eligible:false;state:"Purchase in progress"|"Purchase cancelled"|"Return in progress"|"Purchase completed — ownership unconfirmed";restrictions:string[]};
export function readItemLifecycleEvidence(itemId:string,session:AuthSession):ItemLifecycleEvidence|null{
 const match=readBuyerOrders(session.email,session.fullName).flatMap(order=>order.items.filter(item=>item.productId===itemId||item.id===itemId).map(item=>({order,item}))).sort((a,b)=>b.order.createdAt.localeCompare(a.order.createdAt))[0];if(!match)return null;const {order,item}=match,returning=order.status.startsWith("return-")||order.status==="returned",state:ItemLifecycleEvidence["state"]=order.status==="cancelled"?"Purchase cancelled":returning?"Return in progress":order.status==="completed"?"Purchase completed — ownership unconfirmed":"Purchase in progress",restrictions:string[]=[];if(order.status!=="completed")restrictions.push(`The order is ${statusLabel(order.status)}; only a reliably completed acquisition could support ownership review.`);if(returning)restrictions.push("A return lifecycle is recorded for this order.");restrictions.push("The order records a demo checkout selection and no real payment collection or delivery confirmation.");restrictions.push("No account-level ownership ledger or transfer record exists.");restrictions.push("Reuse and Donation listings do not currently store an original-order or owned-item relationship.");return {order,item,ownershipEstablished:false,eligible:false,state,restrictions};
}

// Persisted acquisition reader. Legacy synchronous evidence is retained only for old callers.
import {accountRequest} from "./account-api";
export type OwnedItem={id:string;mode:"trove"|"reuse";listingId:string;title:string;quantity:number;eligibleQuantity:number|null;transitions?:{id:string;targetMode:string;quantity:number;state:string;destinationId:string|null;createdAt:string}[];acquiredAt:string;reference:string;transactionHref:string};
export type OwnedItemResult={items:OwnedItem[];transitionState:string;transitionReason:string;definition:string};
export const getOwnedItems=(signal?:AbortSignal)=>accountRequest<OwnedItemResult>("/api/account/owned-items",{signal});
export const getOwnedItem=(id:string,signal?:AbortSignal)=>accountRequest<OwnedItemResult>(`/api/account/items/${encodeURIComponent(id)}/lifecycle`,{signal});

export type AcquisitionTransition={id:string;sourceId:string;sourceMode:"trove"|"reuse";targetMode:"reuse"|"haven";quantity:number;state:string;destinationId:string|null;source:{title:string}};
export const getAcquisitionTransition=(id:string,signal?:AbortSignal)=>accountRequest<AcquisitionTransition>(`/api/account/item-transitions/${encodeURIComponent(id)}`,{signal});
export const beginAcquisitionTransition=(id:string,destination:string,quantity:number,clientRequestId:string)=>accountRequest<{id:string;state:string;destinationId?:string|null;workflowHref?:string}>(`/api/account/items/${encodeURIComponent(id)}/transitions`,{method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify({destination,quantity,clientRequestId})});
export const cancelAcquisitionTransition=(id:string)=>accountRequest(`/api/account/item-transitions/${encodeURIComponent(id)}/cancel`,{method:"POST"});
