import type {TypedValue} from "@/components/system/dynamic-attribute-fields";
import {attributeCaption,attributePayload,attributeSpec} from "./attribute-contract";
import {getAcquisitionTransition} from "./item-lifecycle";
import { getAuthClient } from "@/lib/auth";
import { signedProductMedia } from "./private-product-media";
import { getCategoryConfiguration, getEffectiveReuseAttributes } from "@/services/category-configuration";
import type { CategoryConfigurationResponse } from "@/types/category-configuration";
import type { CategoryAttribute } from "@/types/category-configuration";
import type { ReuseListing, ReuseCondition, ReuseClassification, ReuseMedia, ReuseRepairDisclosure } from "@/types/reuse";
import type { Locality } from "@/types/marketplace";

const base = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "") ?? "";
const endpoint = `${base}/api/seller/reuse/listings`;
const personalEndpoint = `${base}/api/account/reuse/listings`;
export type ReusePathway = "professional" | "personal";
export type PersonalCategory = { id: string; name: string; attributes: { id: string; label: string; dataType: CategoryAttribute["dataType"]; required: boolean; allowedValues: string[]; sortOrder: number; unit:string|null; validation:Record<string,unknown>|null }[] };
const conditionToApi: Record<ReuseCondition, string> = { New: "new", "Like New": "like_new", Good: "good", Fair: "fair", "Needs Repair": "needs_repair", Refurbished: "refurbished" };
const classificationToApi: Record<ReuseClassification, string> = { "Pre-owned": "pre_owned", Refurbished: "refurbished", Surplus: "surplus" };
const conditionFromApi = Object.fromEntries(Object.entries(conditionToApi).map(([label, code]) => [code, label])) as Record<string, ReuseCondition>;
const classificationFromApi = Object.fromEntries(Object.entries(classificationToApi).map(([label, code]) => [code, label])) as Record<string, ReuseClassification>;
const handoverToApi: Record<string, string> = { "Local pickup": "pickup", "Public-place handover": "meetup", "Seller-arranged local delivery": "delivery" };
const handoverFromApi: Record<string, string> = Object.fromEntries(Object.entries(handoverToApi).map(([label, code]) => [code, label]));

export type ApiReuseListing = {
  locationId?:string|null;
  id: string; categoryId: string | null; customCategoryId: string | null; title: string; description: string;
  askingPrice: number; condition: string; classification: string; status: string; availability: string; sellerType: string;
  brand: string | null; model: string | null; purchaseDate: string | null; usageDuration: string | null;
  reasonForSelling: string | null; warrantyStatus: string | null; accessories: string[]; defects: string[];
  attributes: Record<string, TypedValue>; sellerNotes: string | null; quantity: number; negotiable: boolean;
  handoverMethods: string[]; locality: string | null; version: number; createdAt: string; updatedAt: string;
  paymentMethods: string[];
  contact?: ReuseListing["contact"];
  communityRegion?: string | null; communityCity?: string | null; communityArea?: string | null;
  media: { id: string; objectPath: string; originalFilename: string | null; sortOrder: number; isPrimary: boolean; mimeType: string }[];
  repairs: { id: string; date: string; component: string; type: string; notes: string | null; partsWarranty: string | null }[];
  priceHistory: { id: string; changedAt: string; askingPrice: number }[];
};

export class ReuseApiError extends Error { constructor(message: string, readonly status: number) { super(message); } }
async function call<T>(path = "", init: RequestInit = {}, pathway: ReusePathway = "professional"): Promise<T> {
  if (!base) throw new ReuseApiError("The RELAY listing service is not configured.", 0);
  const { data } = await getAuthClient().auth.getSession();
  if (!data.session?.access_token) throw new ReuseApiError("Sign in to manage RELAY listings.", 401);
  let response: Response;
  try { response = await fetch(`${pathway === "personal" ? personalEndpoint : endpoint}${path}`, { ...init, cache: "no-store", headers: { Accept: "application/json", Authorization: `Bearer ${data.session.access_token}`, ...(init.body ? { "Content-Type": "application/json" } : {}), ...init.headers } }); }
  catch { throw new ReuseApiError("The RELAY listing service could not be reached. Saved records were not changed.", 0); }
  if (!response.ok) {
    let message = response.status === 403 ? "This account cannot manage RELAY listings." : "The RELAY listing request failed.";
    try { const body = await response.json() as { error?: string; title?: string }; message = body.error || body.title || message; } catch {}
    throw new ReuseApiError(message, response.status);
  }
  return await response.json() as T;
}
const nameFor = (config: CategoryConfigurationResponse | PersonalCategory[], id: string | null) => Array.isArray(config)
  ? config.find((item) => item.id === id)?.name ?? ""
  : config.taxonomy.find((item) => item.id === id)?.name ?? config.configuration.customCategories.find((item) => item.id === id)?.name ?? "";
export const categoryOptions = (config: CategoryConfigurationResponse) => [
  ...config.taxonomy.filter((item) => config.configuration.categoryIds.includes(item.id)).map((item) => ({ id: item.id, name: item.name, custom: false })),
  ...config.configuration.customCategories.map((item) => ({ id: item.id, name: item.name, custom: true })),
];
export async function getPersonalReuseCategories(): Promise<PersonalCategory[]> {
  return await call<PersonalCategory[]>("/categories", {}, "personal");
}
export async function getPersonalReuseLocationSuggestion(): Promise<{ city: string | null; area: string | null }> {
  return await call<{ city: string | null; area: string | null }>("/location-suggestion", {}, "personal");
}
export const personalDefinitions = (categories: PersonalCategory[], id: string): CategoryAttribute[] =>
  (categories.find((item) => item.id === id)?.attributes ?? []).map((item) => ({ id: item.id, key: item.label, label: item.label, dataType: item.dataType, unit: item.unit, isRequired: item.required, allowedValues: item.allowedValues, validation: item.validation, sortOrder: item.sortOrder, source: "standard" }));

export async function toReuseListing(item: ApiReuseListing, config: CategoryConfigurationResponse | PersonalCategory[], sellerEmail: string, sellerName: string, pathway: ReusePathway = "professional"): Promise<ReuseListing> {
  const client = getAuthClient();
  const categoryId = item.categoryId ?? item.customCategoryId;
  const definitions = categoryId ? Array.isArray(config) ? personalDefinitions(config, categoryId) : await getEffectiveReuseAttributes(categoryId) : [];
  const attributes = definitions.flatMap((definition) => item.attributes[definition.id] === undefined ? [] : [{ label: definition.label, value: attributeCaption(item.attributes[definition.id]) }]);
  const signed = await signedProductMedia(client,item.media.map(image=>image.objectPath));
  const media: ReuseMedia[] = item.media.map(image => {
    const src = signed.get(image.objectPath);
    if (!src) throw new ReuseApiError("Saved images could not be loaded. Try again before editing this listing.", 503);
    return { id: image.id, src, alt: image.originalFilename ?? item.title, type: image.mimeType === "video/mp4" ? "video" as const : "image" as const, objectPath: image.objectPath };
  });
  const repairHistory: ReuseRepairDisclosure[] = item.repairs.map((value) => ({ id: value.id, date: value.date, component: value.component, type: value.type === "third_party" ? "Third-party" : value.type === "authorized" ? "Authorized" : "DIY", notes: value.notes ?? "", partsWarranty: value.partsWarranty ?? undefined }));
  const status = ({ draft: "Draft", active: "Active", reserved: "Reserved", sold: "Sold", expired: "Expired", removed: "Removed", transitioned: "Transitioned" } as const)[item.status as "draft" | "active" | "reserved" | "sold" | "expired" | "removed" | "transitioned"] ?? "Removed";
  const availability = ({ available: "Available", temporarily_unavailable: "Temporarily unavailable", unavailable: "Unavailable" } as const)[item.availability as "available" | "temporarily_unavailable" | "unavailable"] ?? "Unavailable";
  return { locationId:item.locationId,id: item.id, title: item.title, description: item.description, category: nameFor(config, categoryId), locality: (item.communityArea ?? item.communityCity ?? item.locality ?? "") as Locality, communityRegion: item.communityRegion ?? undefined, communityCity: item.communityCity ?? undefined, communityArea: item.communityArea ?? undefined, createdAt: item.createdAt, updatedAt: item.updatedAt, askingPrice: item.askingPrice, condition: conditionFromApi[item.condition] ?? "Good", classification: classificationFromApi[item.classification] ?? "Pre-owned", status, availability, sellerType: item.sellerType === "individual" ? "Individual" : "Local Business", sellerPathway: pathway, sellerName, sellerVerification: "Unverified", image: media.find(value => value.type === "image")?.src, media, contact: item.contact, negotiable: item.negotiable, brand: item.brand ?? undefined, model: item.model ?? undefined, purchaseDate: item.purchaseDate ?? undefined, usageDuration: item.usageDuration ?? undefined, reasonForSelling: item.reasonForSelling ?? undefined, warrantyStatus: item.warrantyStatus ?? undefined, accessories: item.accessories, defects: item.defects, attributes, persistedAttributeValues:item.attributes, sellerNotes: item.sellerNotes ?? undefined, handoverMethods: item.handoverMethods.map((method) => handoverFromApi[method] ?? method), paymentMethods: item.paymentMethods.map((method) => method === "cod" ? "Cash on Delivery" as const : method === "cash_handover" ? "Cash at Handover" as const : "Safepay" as const), repairHistory, priceHistory: item.priceHistory, ownerEmail: sellerEmail, quantity: item.quantity, lifecycle: item.status === "draft" ? "draft" : "published", version: item.version, demo: false };
}

export async function listOwnedReuseListings(sellerEmail: string, sellerName: string, pathway: ReusePathway = "professional"): Promise<ReuseListing[]> {
  const [items, config] = await Promise.all([call<ApiReuseListing[]>("", {}, pathway), pathway === "personal" ? getPersonalReuseCategories() : getCategoryConfiguration("reuse")]);
  return await Promise.all(items.map((item) => toReuseListing(item, config, sellerEmail, sellerName, pathway)));
}
export type ReuseManagementFilters = { section?: string; search?: string; categoryId?: string; condition?: string; minPrice?: number; maxPrice?: number; negotiable?: boolean; sort?: string; page?: number; pageSize?: number };
export type ReuseManagementCounts = { all: number; published: number; drafts: number; reserved: number; sold: number; deactivated: number };
export const listReuseDashboardListings = () => call<{
  items: Pick<ApiReuseListing, "id" | "title" | "status" | "categoryId" | "customCategoryId" | "createdAt" | "updatedAt">[];
  counts: ReuseManagementCounts;
}>("/management?page=1&pageSize=5");
export async function listManagedReuseListings(filters: ReuseManagementFilters, sellerEmail: string, sellerName: string, pathway: ReusePathway = "professional") {
  const query = new URLSearchParams();
  Object.entries(filters).forEach(([key, value]) => { if (value !== undefined && value !== "") query.set(key, String(value)); });
  const [result, config] = await Promise.all([call<{ items: ApiReuseListing[]; total: number; page: number; pageSize: number; counts: ReuseManagementCounts; commercialSetup: { shippingConfigured: boolean; checkoutSetupNeeded: number } }>(`/management?${query}`, {}, pathway), pathway === "personal" ? getPersonalReuseCategories() : getCategoryConfiguration("reuse")]);
  return { ...result, items: await Promise.all(result.items.map((item) => toReuseListing(item, config, sellerEmail, sellerName, pathway))) };
}
export async function saveReuseCommercialSettings(id: string, version: number, paymentMethods: ("cod" | "safepay")[]) {
  return await call<ApiReuseListing>(`/${encodeURIComponent(id)}/commercial-settings`, {
    method: "PATCH", body: JSON.stringify({ version, paymentMethods }),
  });
}
export async function changeReuseListingStatus(id: string, version: number, action: "publish" | "deactivate" | "reactivate" | "sold", pathway: ReusePathway = "professional") {
  return await call<ApiReuseListing>(`/${encodeURIComponent(id)}/${action}`, { method: "POST", body: JSON.stringify({ version }) }, pathway);
}
export async function removeReuseDraft(id: string, version: number, pathway: ReusePathway = "professional") {
  return await call<{ removed: boolean }>(`/${encodeURIComponent(id)}`, { method: "DELETE", body: JSON.stringify({ version }) }, pathway);
}
export async function getOwnedReuseListing(id: string, sellerEmail: string, sellerName: string, pathway: ReusePathway = "professional"): Promise<ReuseListing> {
  const [item, config] = await Promise.all([call<ApiReuseListing>(`/${encodeURIComponent(id)}`, {}, pathway), pathway === "personal" ? getPersonalReuseCategories() : getCategoryConfiguration("reuse")]);
  return await toReuseListing(item, config, sellerEmail, sellerName, pathway);
}

export async function persistReuseListing(listing: ReuseListing, onPersisted?: (item: ReuseListing) => void, onImagePath?: (imageId: string, path: string) => void, pathway: ReusePathway = "professional", transitionId?:string): Promise<ReuseListing> {
  const config = pathway === "personal" ? await getPersonalReuseCategories() : await getCategoryConfiguration("reuse");
  const category = (Array.isArray(config) ? config.map((item) => ({ ...item, custom: false })) : categoryOptions(config)).find((item) => item.name === listing.category);
  if (listing.category && !category) throw new ReuseApiError("Choose an enabled RELAY category.", 400);
  const definitions = category ? Array.isArray(config) ? personalDefinitions(config, category.id) : await getEffectiveReuseAttributes(category.id) : [];
  const values:Record<string,unknown>={...listing.persistedAttributeValues};
  for(const definition of definitions){
    if(Object.hasOwn(listing.typedAttributes??{},definition.id)){
      values[definition.id]=attributePayload(attributeSpec(definition),listing.typedAttributes![definition.id]);
    }else if(!Object.hasOwn(values,definition.id)){
      const entry=listing.attributes.find(item=>item.label===definition.label);
      if(entry?.value.trim())values[definition.id]=definition.dataType==="number"?entry.value:definition.dataType==="boolean"?entry.value==="true":entry.value;
    }
  }
  if(transitionId&&!listing.version){const transition=await getAcquisitionTransition(transitionId);if(transition.targetMode!=="reuse"||transition.state!=="pending"||pathway!=="personal"||listing.quantity!==transition.quantity)throw new Error("Reload the pending acquisition transition and preserve its eligible quantity.");}
  const write = { locationId:listing.locationId,clearLocation:listing.clearLocation,transitionId:!listing.version?transitionId:undefined,clientId: listing.id, version: listing.version ?? 1, categoryId: category?.custom ? null : category?.id ?? null, customCategoryId: category?.custom ? category.id : null, title: listing.title === "Untitled draft" ? "" : listing.title, description: listing.description, askingPrice: listing.askingPrice, condition: conditionToApi[listing.condition], classification: classificationToApi[listing.classification], brand: listing.brand ?? null, model: listing.model ?? null, purchaseDate: listing.purchaseDate ?? null, usageDuration: listing.usageDuration ?? null, reasonForSelling: listing.reasonForSelling ?? null, warrantyStatus: listing.warrantyStatus ?? null, accessories: listing.accessories ?? [], defects: listing.defects ?? [], attributes: values, sellerNotes: listing.sellerNotes ?? null, quantity: listing.quantity ?? 1, negotiable: listing.negotiable, handoverMethods: pathway === "personal" ? [] : listing.handoverMethods.map((method) => handoverToApi[method] ?? method), paymentMethods: pathway === "personal" ? [] : (listing.paymentMethods ?? []).map((method) => method === "Cash on Delivery" ? "cod" : method === "Cash at Handover" ? "cash_handover" : "safepay"), contact: pathway === "personal" ? listing.contact ?? { phone: null, whatsapp: null, email: null, consent: false } : null, communityRegion: pathway === "personal" ? listing.communityRegion : null, communityCity: pathway === "personal" ? listing.communityCity : null, communityArea: pathway === "personal" ? listing.communityArea : null, locality: pathway === "personal" ? "" : listing.locality, repairs: listing.repairHistory.map((repair) => ({ id: repair.id, date: repair.date, component: repair.component, type: repair.type === "Third-party" ? "third_party" : repair.type === "Authorized" ? "authorized" : "diy", notes: repair.notes, partsWarranty: repair.partsWarranty ?? null })) };
  let saved: ApiReuseListing;
  if (listing.version) saved = await call<ApiReuseListing>(`/${listing.id}`, { method: "PUT", body: JSON.stringify(write) }, pathway);
  else saved = await call<ApiReuseListing>("", { method: "POST", body: JSON.stringify(write) }, pathway);
  const initial = await toReuseListing(saved, config, listing.ownerEmail ?? "", listing.sellerName, pathway);
  onPersisted?.(initial);
  const attached = new Map<string, string>();
  for (const media of listing.media.filter((image) => image.local)) {
    const existing = media.objectPath ? saved.media.find((image) => image.objectPath === media.objectPath) : undefined;
    if (existing) { attached.set(media.id, existing.id); continue; }
    const blob = await fetch(media.src).then((response) => response.blob());
    if (!["image/jpeg", "image/png", "image/webp", ...(pathway === "personal" ? ["video/mp4"] : [])].includes(blob.type) || blob.size > 5 * 1024 * 1024) throw new ReuseApiError("Choose a supported photo or short MP4 video no larger than 5 MB.", 400);
    const { data: user } = await getAuthClient().auth.getUser();
    if (!user.user) throw new ReuseApiError("Sign in again before uploading images.", 401);
    const ext = blob.type === "image/jpeg" ? "jpg" : blob.type === "image/png" ? "png" : blob.type === "video/mp4" ? "mp4" : "webp";
    const path = media.objectPath ?? `${user.user.id}/${crypto.randomUUID()}.${ext}`;
    onImagePath?.(media.id, path);
    const upload = await getAuthClient().storage.from("product-media").upload(path, blob, { contentType: blob.type, upsert: false });
    if (upload.error && String(upload.error.statusCode) !== "409") throw new ReuseApiError(upload.error.message, 0);
    const result = await call<{ id: string; objectPath: string }>(`/${saved.id}/media`, { method: "POST", body: JSON.stringify({ objectPath: path, originalFilename: media.alt }) }, pathway);
    attached.set(media.id, result.id);
  }
  const ids = listing.media.map((media) => media.local ? attached.get(media.id) : media.id).filter((id): id is string => Boolean(id));
  const refreshed = await call<ApiReuseListing>(`/${saved.id}`, {}, pathway);
  for (const media of refreshed.media) if (!ids.includes(media.id)) {
    const removed = await call<{ objectPath: string | null }>(`/${saved.id}/media/${media.id}`, { method: "DELETE" }, pathway);
    if (removed.objectPath) await getAuthClient().storage.from("product-media").remove([removed.objectPath]);
  }
  await call<ApiReuseListing>(`/${saved.id}/media/order`, { method: "PUT", body: JSON.stringify({ mediaIds: ids }) }, pathway);
  saved = await call<ApiReuseListing>(`/${saved.id}`, {}, pathway);
  if (listing.lifecycle === "published" && saved.status === "draft") saved = await call<ApiReuseListing>(`/${saved.id}/publish`, { method: "POST", body: JSON.stringify({ version: saved.version }) }, pathway);
  return await toReuseListing(saved, config, listing.ownerEmail ?? "", listing.sellerName, pathway);
}
