import { reuseListings } from "@/data/reuse";
import type { ReuseListing, ReuseQuery } from "@/types/reuse";

const normalize = (value: string) =>
  value.trim().toLocaleLowerCase().replace(/\s+/g, " ");
export const reuseListingEvent = "conflumix-reuse-listings";
const listingKey = "conflumix:reuse:listings:v1";

export function readLocalReuseListings(): ReuseListing[] {
  if (typeof window === "undefined") return [];
  try {
    return JSON.parse(
      localStorage.getItem(listingKey) ?? "[]",
    ) as ReuseListing[];
  } catch {
    return [];
  }
}

export function allReuseListings() {
  const local = readLocalReuseListings();
  return [
    ...local,
    ...reuseListings.filter(
      (fixture) => !local.some((item) => item.id === fixture.id),
    ),
  ];
}

function writeLocalReuseListings(items: ReuseListing[]) {
  localStorage.setItem(listingKey, JSON.stringify(items));
  window.dispatchEvent(new Event(reuseListingEvent));
}

export function saveReuseListing(
  listing: ReuseListing,
  expectedVersion?: number,
) {
  const records = readLocalReuseListings();
  const existing =
    records.find((item) => item.id === listing.id) ??
    reuseListings.find((item) => item.id === listing.id);
  if (
    expectedVersion !== undefined &&
    existing &&
    (existing.version ?? 1) !== expectedVersion
  )
    throw new Error(
      "This listing changed in another session. Reload it before saving again.",
    );
  const next = {
    ...listing,
    updatedAt: new Date().toISOString(),
    version: (existing?.version ?? 0) + 1,
    demo: true,
  };
  writeLocalReuseListings([
    next,
    ...records.filter((item) => item.id !== listing.id),
  ]);
  return next;
}

export async function browseReuse(query: ReuseQuery): Promise<ReuseListing[]> {
  const term = normalize(query.q ?? "");
  const filtered = allReuseListings().filter((item) => {
    if (
      (item.lifecycle ?? "published") !== "published" ||
      item.status === "Removed"
    )
      return false;
    if (
      term &&
      !normalize(
        `${item.title} ${item.description} ${item.category} ${item.locality} ${item.sellerName}`,
      ).includes(term)
    )
      return false;
    if (query.category && item.category !== query.category) return false;
    if (query.min !== undefined && item.askingPrice < query.min) return false;
    if (query.max !== undefined && item.askingPrice > query.max) return false;
    if (query.condition && item.condition !== query.condition) return false;
    if (query.classification && item.classification !== query.classification)
      return false;
    if (query.sellerType && item.sellerType !== query.sellerType) return false;
    if (query.locality && item.locality !== query.locality) return false;
    if (query.availability && item.availability !== query.availability)
      return false;
    return true;
  });
  return [...filtered].sort((a, b) => {
    if (query.sort === "price-low") return a.askingPrice - b.askingPrice;
    if (query.sort === "price-high") return b.askingPrice - a.askingPrice;
    if (query.sort === "price-reduced")
      return (
        (b.previousAskingPrice ? b.previousAskingPrice - b.askingPrice : 0) -
        (a.previousAskingPrice ? a.previousAskingPrice - a.askingPrice : 0)
      );
    return b.createdAt.localeCompare(a.createdAt);
  });
}

export async function getReuseListing(id: string): Promise<ReuseListing | null> {
  if (/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(id)) {
    const base = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "") ?? "";
    if (!base) throw new Error("The RELAY listing service is unavailable.");
    const response = await fetch(`${base}/api/reuse/listings/${encodeURIComponent(id)}`, { cache: "no-store" });
    if (response.status === 404) return null;
    if (!response.ok) throw new Error("The RELAY listing could not be loaded.");
    type PublicListing = { id: string; title: string; description: string; askingPrice: number; condition: string; classification: string; status: string; availability: string; brand: string | null; model: string | null; purchaseDate: string | null; usageDuration: string | null; reasonForSelling: string | null; warrantyStatus: string | null; accessories: string[]; defects: string[]; attributes: { label: string; value: string }[]; sellerNotes: string | null; quantity: number; negotiable: boolean; handoverMethods: string[]; paymentMethods: string[]; locality: string; category: string; sellerName: string; sellerType: string; sellerUserId: string | null; createdAt: string; updatedAt: string; media: { id: string; url: string }[]; repairs: { date: string; component: string; type: string; notes: string | null; partsWarranty: string | null }[] };
    const item = await response.json() as PublicListing;
    const media = item.media.map((image) => ({ id: image.id, src: `${base}${image.url}`, alt: item.title, type: "image" as const }));
    return { id: item.id, title: item.title, description: item.description, category: item.category, locality: item.locality as ReuseListing["locality"], createdAt: item.createdAt, updatedAt: item.updatedAt, askingPrice: item.askingPrice, condition: ({ new: "New", like_new: "Like New", good: "Good", fair: "Fair", needs_repair: "Needs Repair", refurbished: "Refurbished" } as Record<string, ReuseListing["condition"]>)[item.condition] ?? "Good", classification: ({ pre_owned: "Pre-owned", refurbished: "Refurbished", surplus: "Surplus" } as Record<string, ReuseListing["classification"]>)[item.classification] ?? "Pre-owned", status: "Active" as const, availability: "Available" as const, sellerType: item.sellerType === "individual" ? "Individual" as const : "Local Business" as const, sellerName: item.sellerName, sellerUserId: item.sellerUserId, sellerVerification: "Unverified" as const, image: media[0]?.src, media, negotiable: item.negotiable, brand: item.brand ?? undefined, model: item.model ?? undefined, purchaseDate: item.purchaseDate ?? undefined, usageDuration: item.usageDuration ?? undefined, reasonForSelling: item.reasonForSelling ?? undefined, warrantyStatus: item.warrantyStatus ?? undefined, accessories: item.accessories, defects: item.defects, attributes: item.attributes, sellerNotes: item.sellerNotes ?? undefined, handoverMethods: item.handoverMethods.map((method) => ({ pickup: "Local pickup", meetup: "Public-place handover", delivery: "Seller-arranged local delivery" } as Record<string, string>)[method] ?? method), paymentMethods: item.paymentMethods.map((method) => method === "cod" ? "Cash on Delivery" as const : method === "cash_handover" ? "Cash at Handover" as const : "Safepay" as const), repairHistory: item.repairs.map((repair) => ({ id: crypto.randomUUID(), date: repair.date, component: repair.component, type: repair.type === "authorized" ? "Authorized" as const : repair.type === "third_party" ? "Third-party" as const : "DIY" as const, notes: repair.notes ?? "", partsWarranty: repair.partsWarranty ?? undefined })), priceHistory: [], quantity: item.quantity, lifecycle: "published" as const, demo: false } satisfies ReuseListing;
  }
  return (
    allReuseListings().find(
      (item) =>
        item.id === id && (item.lifecycle ?? "published") === "published",
    ) ?? null
  );
}

export function getEditableReuseListing(id: string) {
  return allReuseListings().find((item) => item.id === id) ?? null;
}

export async function getRelatedReuseListings(
  listing: ReuseListing,
  limit = 3,
) {
  return allReuseListings()
    .filter(
      (item) =>
        item.id !== listing.id &&
        item.category === listing.category &&
        item.status !== "Removed" &&
        (item.lifecycle ?? "published") === "published",
    )
    .slice(0, limit);
}
