import {authoringCategories,categoryAncestry,resolveAuthoringCategory} from "./trove-authoring-categories";
import {attributePayload,attributeSpec,attributeCaption} from "./attribute-contract";
import type {TypedValue} from "@/components/system/dynamic-attribute-fields";
import { getAuthClient } from "@/lib/auth";
import { signedProductMedia } from "./private-product-media";
import { getCategoryConfiguration } from "@/services/category-configuration";
import type { CategoryAttribute, TaxonomyCategory } from "@/types/category-configuration";
import type { ListingFormData, ListingImage } from "@/types/product-listing";

const apiBaseUrl = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "") ?? "";
type ApiAttribute = { standardAttributeId: string | null; customAttributeId: string | null; value: unknown; label: string };
type ApiMedia = { id: string; objectPath: string; originalFilename: string | null; mimeType: string; sortOrder: number; isPrimary: boolean };
export type ApiProduct = {listingSpecs?:import("@/components/products/listing-specifications-editor").ListingSpecification[];variants?:import("@/types/products").ProductVariant[];locationId?:string|null; id: string; title: string; description: string; price: number | null; quantity: number | null; sku: string | null; sectionId: string | null; standardCategoryId: string | null; customCategoryId: string | null; status: "draft" | "published" | "deactivated" | "archived" | "sold_out"; version: number; delivery: string | null; cancellation: string | null; returns: string | null; attributes: ApiAttribute[]; media: ApiMedia[] };
export type ProductQuality = { score: number; canPublish: boolean; blockingErrors: string[]; imageCount: number; requiredAttributeCount: number; completedRequiredAttributeCount: number };
export type BulkPreviewItem = { productId: string; title: string; before: number | string; after: number | string; version: number; status: string };
export type BulkPreviewResponse = { operation: string; selected: number; eligible: number; excluded: number; items: BulkPreviewItem[]; readOnly: boolean };
export type BulkExecutionResponse = { operationId: string; changed: number; selected: number; status: string; alreadyExecuted: boolean };
export type BulkApiOperation = "set_price" | "set_quantity" | "deactivate" | "archive";
export type PriceAdjustment = "fixed" | "increase_percent" | "decrease_percent" | "increase_amount" | "decrease_amount";
export type BulkHistoryItem = { operationId: string; operationType: string; status: string; parameters: { value?: number; adjustment?: PriceAdjustment }; createdAt: string; executedAt: string | null; parentOperationId: string | null; changed: number; rolledBack: boolean };
export type BulkHistoryDetail = { operationId: string; operationType: string; status: string; items: { productId: string; title: string; outcome: string; before: Record<string, number | string | null> | null; after: Record<string, number | string | null> | null; beforeVersion: number | null; reason: string | null }[] };
export type BulkRollbackPreview = { operationId: string; consumed: boolean; selected: number; eligible: number; excluded: number; items: { productId: string; title: string; field: string; before: number | string | null; after: number | string | null; current: number | string | null; version: number; eligible: boolean; reason: string | null }[] };
export type BulkRollbackResult = { operationId: string; alreadyExecuted: boolean; restored: number; skipped: number };

export const listBulkHistory = () => request<BulkHistoryItem[]>("/bulk/history");
export const getBulkHistoryDetail = (id: string) => request<BulkHistoryDetail>(`/bulk/${encodeURIComponent(id)}/history`);
export const previewBulkRollback = (id: string) => request<BulkRollbackPreview>(`/bulk/${encodeURIComponent(id)}/rollback-preview`);
export const executeBulkRollback = (id: string, rollbackOperationId: string) => request<BulkRollbackResult>(`/bulk/${encodeURIComponent(id)}/rollback`, { method: "POST", body: JSON.stringify({ rollbackOperationId }) });

export class ProductApiError extends Error {
  constructor(message: string, readonly status: number) {
    super(message);
    this.name = "ProductApiError";
  }
}

export async function previewBulkProducts(operation: BulkApiOperation, productIds: string[], value?: number, versions?: Record<string, number>, adjustment?: PriceAdjustment) {
  return request<BulkPreviewResponse>("/bulk/preview", { method: "POST", body: JSON.stringify({ operation, productIds, value, versions, adjustment }) });
}

export async function executeBulkProducts(operation: BulkApiOperation, productIds: string[], value?: number, versions?: Record<string, number>, operationId?: string, adjustment?: PriceAdjustment) {
  return request<BulkExecutionResponse>("/bulk/execute", { method: "POST", body: JSON.stringify({ operation, productIds, value, versions, operationId, adjustment }) });
}

async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  if (!apiBaseUrl) throw new Error("The product service is not configured.");
  const { data } = await getAuthClient().auth.getSession();
  if (!data.session?.access_token) throw new Error("Sign in to manage product listings.");
  let response: Response;
  try {
    response = await fetch(`${apiBaseUrl}/api/seller/trove/products${path}`, { ...init, cache: "no-store", headers: { Accept: "application/json", Authorization: `Bearer ${data.session.access_token}`, ...(init.body ? { "Content-Type": "application/json" } : {}), ...init.headers } });
  } catch {
    throw new ProductApiError("The product service could not be reached. Check that the API is running and try again.", 0);
  }
  if (!response.ok) {
    let message = response.status === 403
      ? "Your current account is not authorized to manage this TROVE store."
      : response.status === 429
        ? "Too many product requests were made. Wait a moment and try again."
        : "The product request could not be completed.";
    try {
      const body=await response.json() as {error?:string;detail?:string;title?:string;reference?:string};
      message=body.error||body.detail||body.title||message;
      if (body.reference) message=`${message} Reference: ${body.reference}`;
    } catch {}
    throw new ProductApiError(message, response.status);
  }
  const result = response.status === 204 ? undefined as T : await response.json() as T;
  if (typeof window !== "undefined" && init.method && !["GET", "HEAD"].includes(init.method) && !path.endsWith("/preview")) {
    window.dispatchEvent(new Event("conflumix-trove-products-changed"));
  }
  return result;
}

async function resolve(data: ListingFormData) {
  const response = await getCategoryConfiguration();
  const category = resolveAuthoringCategory(response,data.category,data.subcategory,data.selectedCategoryId);
  if (!category && !data.category && !data.subcategory) return { standardCategoryId: null, customCategoryId: null, attributes: [] };
  if (!category || !category.custom&&!response.configuration.categoryIds.includes(category.id)) throw new Error("Choose a category enabled for this TROVE store.");
  let definitions: CategoryAttribute[] = [];
  const { data: session } = await getAuthClient().auth.getSession();
  let result: Response;
  try {
    result = await fetch(`${apiBaseUrl}/api/seller/trove/categories/effective/${category.id}`, { headers: { Authorization: `Bearer ${session.session?.access_token ?? ""}` }, cache: "no-store" });
  } catch {
    throw new ProductApiError("The category service could not be reached. Try again before saving the listing.", 0);
  }
  if (!result.ok) {
    let message = "The selected category configuration could not be loaded.";
    try { const body=await result.json() as {error?:string;detail?:string;title?:string}; message=body.error||body.detail||body.title||message; } catch {}
    throw new ProductApiError(message, result.status);
  }
  definitions = await result.json() as CategoryAttribute[];
  const attributes = definitions.flatMap((definition) => {
    const raw = data.attributes[definition.label];
    if (raw === undefined || raw.trim() === "") return [];
    const changed=Object.hasOwn(data.typedAttributes??{},definition.label);
    const original=Object.hasOwn(data.persistedAttributeValues??{},definition.label);
    const value:unknown=changed&&definition.validation?.typed?attributePayload(attributeSpec(definition),data.typedAttributes![definition.label]):!changed&&original?(definition.dataType==="number"&&!definition.validation?.typed?Number(raw):data.persistedAttributeValues![definition.label]):definition.dataType === "number" ? Number(raw) : definition.dataType === "boolean" ? raw === "true" : definition.dataType === "multi_choice" ? (changed?data.typedAttributes![definition.label]:raw.split(",").map((v) => v.trim()).filter(Boolean)) : raw;
    return [{ standardAttributeId: definition.source === "standard" ? definition.id : null, customAttributeId: definition.source === "seller" ? definition.id : null, value }];
  });
  return { standardCategoryId: category.custom?null:category.id, customCategoryId: category.custom?category.id:null, attributes };
}

function payload(data: ListingFormData, resolved: Awaited<ReturnType<typeof resolve>>, clientId: string) { return { locationId:data.locationId,clearLocation:data.clearLocation,clientId,listingSpecs:data.listingSpecs??[],variants:data.variants,title:data.title,description:data.description,price:data.price.trim()===""?null:Number(data.price),quantity:data.quantity.trim()===""?null:Number(data.quantity),sku:data.sku||null,sectionId:data.sectionId||null,...resolved,delivery:data.delivery||null,cancellation:data.cancellation||null,returns:data.returns||null,version:data.version??1 }; }

export type SaveProductHooks = { onPersisted?: (product: ApiProduct) => void; onMediaPersisted?: (imageId: string, media: ApiMedia) => void; onImagePath?: (imageId: string, path: string | undefined) => void };
export async function saveProduct(data: ListingFormData, hooks: SaveProductHooks = {}): Promise<ApiProduct> {
  if (data.sectionId && !/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(data.sectionId))
    throw new ProductApiError("The selected shop section is from an older local draft. Choose a saved section or No Section, then try again.", 400);
  const resolved=await resolve(data);
  const clientId=data.id??crypto.randomUUID();
  let current:ApiProduct|null=null;
  if(data.id){try{current=await getProduct(data.id)}catch(error){if(!(error instanceof ProductApiError&&error.status===404))throw error;}}
  if(current&&data.version&&current.version!==data.version)throw new ProductApiError("This listing changed in another session. Refresh it before saving again.",409);
  let saved:ApiProduct;
  if(current){saved=await request<ApiProduct>(`/${current.id}`,{method:"PUT",body:JSON.stringify(payload({...data,version:current.version},resolved,clientId))});}
  else {try{saved=await request<ApiProduct>("",{method:"POST",body:JSON.stringify(payload(data,resolved,clientId))});}
    catch(error){try{saved=await getProduct(clientId);}catch{throw error;}}}
  hooks.onPersisted?.(saved);
  const uploadedMedia=new Map<string,ApiMedia>();
  for (const image of data.images) if (image.local) {
    const attached=image.objectPath? (await getProduct(saved.id)).media.find((media)=>media.objectPath===image.objectPath):undefined;
    const media=attached??await uploadProductImage(saved.id,image,(path)=>hooks.onImagePath?.(image.id,path));
    uploadedMedia.set(image.id,media);hooks.onMediaPersisted?.(image.id,media);
  }
  const keptIds=new Set(data.images.filter((image)=>!image.local).map((image)=>image.id));
  for(const media of uploadedMedia.values())keptIds.add(media.id);
  const latest=await getProduct(saved.id);
  for(const media of latest.media)if(!keptIds.has(media.id)){const removed=await request<{objectPath:string|null}>(`/${saved.id}/media/${media.id}`,{method:"DELETE"});if(removed.objectPath)await getAuthClient().storage.from("product-media").remove([removed.objectPath]);}
  const mediaIds=data.images.map((image)=>{
    if(!image.local)return image.id;
    const media=uploadedMedia.get(image.id);
    if(!media)throw new ProductApiError("The image upload did not return a saved media record. Try saving the draft again.",500);
    return media.id;
  });
  if(mediaIds.length)await request<void>(`/${saved.id}/media/order`,{method:"PUT",body:JSON.stringify({mediaIds})});
  return await getProduct(saved.id);
}
export const getProduct=(id:string)=>request<ApiProduct>(`/${encodeURIComponent(id)}`);
export const deleteUnpublishedDraft=(id:string,version:number)=>request<void>(`/${encodeURIComponent(id)}?version=${version}`,{method:"DELETE"});
export type ProductListFilters={search?:string;status?:"draft"|"published"|"deactivated"|"archived"|"sold_out"|"";section?:"all"|"published"|"drafts"|"sold_out"|"deactivated"|"archived";availability?:"in_stock"|"out_of_stock"|"low_stock"|"";sort?:string;page?:number;pageSize?:number};
export type ProductSectionCounts={all:number;published:number;drafts:number;soldOut:number;deactivated:number;archived:number};
export const getProductSectionCounts=()=>request<ProductSectionCounts>("/section-counts");
export const listOwnedProducts=(filters:ProductListFilters={})=>{const params=new URLSearchParams();for(const [key,value] of Object.entries(filters))if(value)params.set(key,String(value));return request<ApiProduct[]>(params.size?`?${params}`:"");};
export async function listAllOwnedProducts(filters: Omit<ProductListFilters,"page"|"pageSize"> = {}) {
  const products: ApiProduct[] = [];
  for (let page = 1; page <= 100; page++) {
    const batch = await listOwnedProducts({ ...filters, page, pageSize: 100 });
    products.push(...batch);
    if (batch.length < 100) return products;
  }
  throw new Error("This store has more products than this bulk view can safely load. Narrow the selection before continuing.");
}
export const updateProductPrice=(id:string,price:number,version:number)=>request<ApiProduct>(`/${id}/price`,{method:"PATCH",body:JSON.stringify({price,version})});
export const updateProductQuantity=(id:string,quantity:number,version:number)=>request<ApiProduct>(`/${id}/quantity`,{method:"PATCH",body:JSON.stringify({quantity,version})});
export const updateProductSection=(id:string,sectionId:string|null,version:number)=>request<ApiProduct>(`/${id}/section`,{method:"PATCH",body:JSON.stringify({sectionId,version})});
export const updateProductStatus=(id:string,status:"draft"|"published"|"deactivated"|"archived"|"sold_out",version:number)=>request<ApiProduct>(`/${id}/status`,{method:"PATCH",body:JSON.stringify({status,version})});
export const getProductQuality=(id:string)=>request<ProductQuality>(`/${encodeURIComponent(id)}/quality`);
export const publishProduct=(id:string,version:number)=>request<ApiProduct>(`/${encodeURIComponent(id)}/publish`,{method:"POST",body:JSON.stringify({version})});

async function uploadProductImage(id:string,image:ListingImage,onPath?:(path:string|undefined)=>void):Promise<ApiMedia>{
  const client=getAuthClient();
  const blob=await fetch(image.src).then((response)=>response.blob());
  if(!["image/jpeg","image/png","image/webp"].includes(blob.type)||blob.size>5*1024*1024)
    throw new Error("Choose a JPEG, PNG, or WebP image no larger than 5 MB.");
  const {data:user}=await client.auth.getUser();
  if(!user.user)throw new Error("Sign in again before uploading images.");
  const ext=blob.type==="image/jpeg"?"jpg":blob.type==="image/png"?"png":"webp";
  const objectPath=image.objectPath??`${user.user.id}/${crypto.randomUUID()}.${ext}`;
  onPath?.(objectPath);
  if(!image.objectPath){const upload=await client.storage.from("product-media").upload(objectPath,blob,{contentType:blob.type,upsert:false});
  if(upload.error)throw new Error(upload.error.message||"The product image upload failed.");}
  try{
    return await request<ApiMedia>(`/${id}/media`,{method:"POST",body:JSON.stringify({objectPath,originalFilename:image.name})});
  }catch(error){
    // The API may have committed the attachment before its response was lost.
    // Check the owner-scoped listing before deleting an uploaded object.
    try{
      const product=await getProduct(id);
      const attached=product.media.find((media)=>media.objectPath===objectPath);
      if(attached)return attached;
      await client.storage.from("product-media").remove([objectPath]);
      onPath?.(undefined);
    }catch{ /* Keep the object if attachment state cannot be established safely. */ }
    throw error;
  }
}

export async function productToListing(product:ApiProduct, taxonomy?:TaxonomyCategory[]):Promise<ListingFormData>{const config=await getCategoryConfiguration();const categories=authoringCategories(config);const selected=categories.find(x=>x.id===(product.standardCategoryId??product.customCategoryId));const parent=selected?categoryAncestry(categories,selected.id).at(-1):undefined;void taxonomy;const client=getAuthClient();const urls=await signedProductMedia(client,product.media.map(media=>media.objectPath));const images=product.media.map(media=>({id:media.id,src:urls.get(media.objectPath)??"",name:media.originalFilename??"Product image",local:false}));return{listingSpecs:product.listingSpecs??[],selectedCategoryId:selected?.id,locationId:product.locationId,id:product.id,version:product.version,title:product.title,category:(parent?.name??"") as ListingFormData["category"],subcategory:selected?.parentId?selected.name:"",description:product.description,price:product.price===null?"":String(product.price),quantity:product.quantity===null?"":String(product.quantity),sku:product.sku??"",sectionId:product.sectionId??undefined,tags:[],images,persistedAttributeValues:Object.fromEntries(product.attributes.map(a=>[a.label,a.value])),attributes:Object.fromEntries(product.attributes.map(a=>[a.label,attributeCaption(a.value as TypedValue)])),variants:product.variants??[],delivery:product.delivery??"",cancellation:product.cancellation??"",returns:product.returns??"",status:product.status};}
