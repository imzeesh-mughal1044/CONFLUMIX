import { getAuthClient } from "@/lib/auth";
import { accountMetadataRead, invalidateAccountMetadata } from "@/lib/account-metadata-reads";
import type { SellerSetup } from "@/types/seller-setup";
import type { ShopSection } from "@/types/shop-section";

export type SellerIntent = "trove" | "reuse" | "both";
export type SellerDraftData = Pick<SellerSetup,
  "sellerType" | "sellerName" | "email" | "phone" | "storeName" | "description" |
  "locationId" | "clearLocation" | "publicContact" | "storeAddress" | "city" | "locality" | "businessName" |
  "businessType" | "representativePosition" | "businessEmail" | "businessPhone" |
  "businessAddress" | "businessRegistration" | "deliveryOptions" | "returnPolicy" |
  "paymentMethod" | "termsAccepted" | "declarationAccepted">;
export type SellerDraft = {
  intent: SellerIntent;
  currentStep: number;
  data: Partial<{ [K in keyof SellerDraftData]: SellerDraftData[K] | null }>;
  status: "draft" | "submitted";
  version: number;
  createdAt: string;
  updatedAt: string;
  submittedAt: string | null;
  documentsReceived: boolean;
  frontPath: string | null;
  backPath: string | null;
};

const apiBaseUrl = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "") ?? "";
export class SellerApiError extends Error {
  constructor(message: string, readonly status: number) { super(message); }
}

async function sellerRequest<T>(path: string, init: RequestInit = {}): Promise<T> {
  if (!apiBaseUrl) throw new Error("The seller service is not configured.");
  const { data, error } = await getAuthClient().auth.getSession();
  if (error || !data.session?.access_token) throw new Error("Sign in to continue seller setup.");
  let response: Response;
  try {
    response = await fetch(`${apiBaseUrl}/api/seller/onboarding${path}`, {
      ...init,
      headers: {
        Accept: "application/json",
        Authorization: `Bearer ${data.session.access_token}`,
        ...(init.body ? { "Content-Type": "application/json" } : {}),
        ...init.headers,
      },
      cache: "no-store",
    });
  } catch {
    throw new Error("The seller service could not be reached. Try again when your connection is restored.");
  }
  if (!response.ok) {
    let detail = "";
    try {
      const body = await response.json() as { error?: string; detail?: string };
      detail = body.error || body.detail || "";
    } catch { /* The status remains authoritative. */ }
    throw new SellerApiError(detail || (response.status === 401 ? "Sign in again to continue." : "The seller request could not be completed."), response.status);
  }
  if (init.method && !["GET","HEAD"].includes(init.method.toUpperCase())) invalidateAccountMetadata();
  return await response.json() as T;
}

export async function getSellerDraft(): Promise<SellerDraft | null> {
  try { return await sellerRequest<SellerDraft>(""); }
  catch (error) {
    if (error instanceof SellerApiError && error.status === 404) return null;
    throw error;
  }
}

export function saveSellerIntent(intent: SellerIntent) {
  return sellerRequest<{ intent: SellerIntent; version: number }>("/intent", {
    method: "POST", body: JSON.stringify({ intent }),
  });
}

export async function activateAdditionalMarketplace(mode: "trove" | "reuse", input: {
  name: string; description: string | null; publicContact: string;
  storeAddress: string; deliveryOptions: string[]; paymentMethod: string;
  returnPolicy: string;
}) {
  if (!apiBaseUrl) throw new Error("The seller service is not configured.");
  const { data, error } = await getAuthClient().auth.getSession();
  if (error || !data.session?.access_token) throw new Error("Sign in to continue seller setup.");
  const response = await fetch(`${apiBaseUrl}/api/seller/marketplaces/${mode}/activate`, {
    method: "POST", cache: "no-store",
    headers: { Accept: "application/json", "Content-Type": "application/json",
      Authorization: `Bearer ${data.session.access_token}` },
    body: JSON.stringify(input),
  });
  if (!response.ok) {
    const body = await response.json().catch(() => ({})) as { error?: string };
    throw new SellerApiError(body.error ?? "The additional marketplace could not be activated.", response.status);
  }
  invalidateAccountMetadata();
  return response.json() as Promise<{ id: string }>;
}

export async function getActiveSellerMarketplaces(): Promise<Array<"trove" | "reuse">> {
  if (!apiBaseUrl) throw new Error("The seller service is not configured.");
  const { data, error } = await getAuthClient().auth.getSession();
  if (error || !data.session?.access_token) throw new Error("Sign in to view seller workspaces.");
  return accountMetadataRead("/api/seller/marketplaces", data.session.user.id, async (signal) => {
    const response = await fetch(`${apiBaseUrl}/api/seller/marketplaces`, {
      cache: "no-store", signal, headers: { Authorization: `Bearer ${data.session.access_token}` },
    });
    if (!response.ok) throw new SellerApiError("Seller workspaces could not be loaded.", response.status);
    return response.json() as Promise<Array<"trove" | "reuse">>;
  });
}

export function draftDataFromSetup(setup: SellerSetup): SellerDraftData {
  const {
    sellerType, sellerName, email, phone, storeName, description, publicContact,
    storeAddress, city, locality, businessName, businessType, representativePosition,
    businessEmail, businessPhone, businessAddress, businessRegistration,
    deliveryOptions, returnPolicy, paymentMethod, termsAccepted, declarationAccepted,
  } = setup;
  return {
    sellerType, sellerName, email, phone, storeName, description, publicContact,
    storeAddress, city, locality, businessName, businessType, representativePosition,
    businessEmail, businessPhone, businessAddress, businessRegistration,
    deliveryOptions, returnPolicy, paymentMethod, termsAccepted, declarationAccepted,
  };
}

export function saveSellerDraft(setup: SellerSetup, currentStep: number, version: number) {
  return sellerRequest<{ version: number }>("", {
    method: "PATCH",
    body: JSON.stringify({ currentStep, version, data: draftDataFromSetup(setup) }),
  });
}

export async function uploadSellerDocument(file: File): Promise<string> {
  if (!["image/jpeg", "image/png", "image/webp"].includes(file.type) || file.size < 1 || file.size > 5 * 1024 * 1024)
    throw new Error("Choose a JPEG, PNG, or WebP image no larger than 5 MB.");
  const client = getAuthClient();
  const { data, error } = await client.auth.getUser();
  if (error || !data.user) throw new Error("Sign in again before uploading documents.");
  const extension = file.type === "image/jpeg" ? "jpg" : file.type === "image/png" ? "png" : "webp";
  const path = `${data.user.id}/${crypto.randomUUID()}.${extension}`;
  const uploaded = await client.storage.from("seller-verification").upload(path, file, {
    contentType: file.type, upsert: false,
  });
  if (uploaded.error) {
    const denied = /row-level security|unauthorized|access denied/i.test(uploaded.error.message);
    throw new Error(denied
      ? "The private document upload was denied by the storage policy. Please try again or contact support."
      : "The private document upload failed. Check your connection and try again.");
  }
  return path;
}

export async function downloadSellerDocument(path: string): Promise<Blob> {
  const { data, error } = await getAuthClient().storage.from("seller-verification").download(path);
  if (error || !data || !["image/jpeg", "image/png", "image/webp"].includes(data.type) || data.size < 1 || data.size > 5 * 1024 * 1024)
    throw new Error("The private image could not be loaded. Check your connection and try again.");
  return data;
}

export function attachSellerDocuments(frontPath: string | null, backPath: string | null, version: number) {
  return sellerRequest<{ version: number; documentsReceived: boolean }>("/documents", {
    method: "POST", body: JSON.stringify({ frontPath, backPath, version }),
  });
}

export function submitSellerDraft(version: number, cnicNumber: string) {
  return sellerRequest<{ sellerId: string; storeId: string; activationStatus: "active"; identityVerificationStatus: "unverified"; hasSellerWorkspace: boolean }>("/submit", {
    method: "POST", body: JSON.stringify({ version, cnicNumber }),
  });
}
export function reopenSellerDraft() {
  return sellerRequest<{ version: number }>("/revise", { method: "POST" });
}

export type SellerStore = { id: string; name: string; status: string; description: string | null; publicContact: string | null; storeAddress: string | null; deliveryOptions: string[]; paymentMethod: string | null; returnPolicy: string | null; logoPath: string | null; bannerPath: string | null };
export async function sellerShopRequest<T>(path: string, init: RequestInit = {}, mode: "trove" | "reuse" = "trove"): Promise<T> {
  if (!apiBaseUrl) throw new Error("The seller service is not configured.");
  const { data, error } = await getAuthClient().auth.getSession();
  if (error || !data.session?.access_token) throw new Error("Sign in to manage your store.");
  const perform = async (signal?: AbortSignal) => {
  const response = await fetch(`${apiBaseUrl}/api/seller/${mode}${path}`, {
    ...init, signal: signal ?? init.signal, cache: "no-store",
    headers: { Accept: "application/json", Authorization: `Bearer ${data.session.access_token}`,
      ...(init.body ? { "Content-Type": "application/json" } : {}), ...init.headers },
  });
  if (!response.ok) {
    let detail = "";
    try { detail = ((await response.json()) as { error?: string }).error || ""; } catch { /* Preserve status. */ }
    throw new SellerApiError(detail || "The store request could not be completed.", response.status);
  }
  if (init.method && !["GET","HEAD"].includes(init.method.toUpperCase())) invalidateAccountMetadata();
  return response.status === 204 ? undefined as T : await response.json() as T;
  };
  return path === "/store" && (!init.method || init.method.toUpperCase() === "GET") && !init.signal
    ? accountMetadataRead(`/api/seller/${mode}/store`, data.session.user.id, perform) : perform();
}
export const getOwnStore = () => sellerShopRequest<SellerStore>("/store");
export const getOwnReuseStore = () => sellerShopRequest<SellerStore>("/store", {}, "reuse");
export const getOwnSections = () => sellerShopRequest<ShopSection[]>("/sections");
export const createOwnSection = (name: string) => sellerShopRequest<ShopSection>("/sections", { method: "POST", body: JSON.stringify({ name }) });
export const renameOwnSection = (id: string, name: string) => sellerShopRequest<ShopSection>(`/sections/${id}`, { method: "PATCH", body: JSON.stringify({ name }) });
export const deleteOwnSection = (id: string) => sellerShopRequest<void>(`/sections/${id}`, { method: "DELETE" });
export const reorderOwnSections = (orderedIds: string[]) => sellerShopRequest<ShopSection[]>("/sections/order", { method: "PUT", body: JSON.stringify({ orderedIds }) });

export function updateOwnStore(store: SellerStore, mode: "trove" | "reuse" = "trove") {
  return sellerShopRequest<SellerStore>("/store", { method: "PATCH", body: JSON.stringify({
    name: store.name, description: store.description, publicContact: store.publicContact,
    storeAddress: store.storeAddress, deliveryOptions: store.deliveryOptions,
    paymentMethod: store.paymentMethod, returnPolicy: store.returnPolicy,
  }) }, mode);
}

export async function uploadStoreMedia(file: File, kind: "logo" | "banner", mode: "trove" | "reuse" = "trove") {
  if (!["image/jpeg", "image/png", "image/webp"].includes(file.type) || file.size < 1 || file.size > 5 * 1024 * 1024)
    throw new Error("Choose a JPEG, PNG, or WebP image no larger than 5 MB.");
  const client = getAuthClient();
  const { data, error } = await client.auth.getUser();
  if (error || !data.user) throw new Error("Sign in again before uploading shop media.");
  const extension = file.type === "image/jpeg" ? "jpg" : file.type === "image/png" ? "png" : "webp";
  const objectPath = `${data.user.id}/${crypto.randomUUID()}.${extension}`;
  const bucket = client.storage.from("seller-shop-media");
  const uploaded = await bucket.upload(objectPath, file, { contentType: file.type, upsert: false });
  if (uploaded.error) throw new Error("The shop image upload failed. Try again.");
  let result: { objectPath: string; previousPath: string | null };
  try {
    result = await sellerShopRequest<{ objectPath: string; previousPath: string | null }>("/store/media", {
      method: "POST", body: JSON.stringify({ kind, objectPath }),
    }, mode);
  } catch (cause) {
    await bucket.remove([objectPath]);
    throw cause;
  }
  if (result.previousPath) {
    try { await bucket.remove([result.previousPath]); } catch { /* Keep the newly attached image. */ }
  }
  return result.objectPath;
}
