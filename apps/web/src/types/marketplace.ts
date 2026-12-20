export type MarketplaceMode = "new-products" | "reuse" | "tasks" | "donations";
/** Legacy display label. Stable geographic identity is a separate locationId. */
export type Locality = string;

type ListingBase = {
  id: string;
  mode: MarketplaceMode;
  title: string;
  description: string;
  category: string;
  locality: string;
  distanceKm?:number|null;
  createdAt: string;
  status: string;
  featured?: boolean;
  visual: string;
  href?: string;
  image?: string | null;
  sellerLogo?: string | null;
  hasVariants?: boolean;
  variantPriceFrom?: number | null;
  publisher?: string | null;
  deadline?: string | null;
  sellerHref?: string | null;
  availableQuantity?: number | null;
  ratingCount?: number | null;
  ratingAverage?: number | null;
};

export type NewProductListing = ListingBase & {
  mode: "new-products";
  price: number | null;
  seller: string;
  stock: string;
};

export type ReuseListing = ListingBase & {
  mode: "reuse";
  price: number | null;
  seller: string;
  condition: "Like new" | "Good" | "Fair";
};

export type TaskListing = ListingBase & {
  mode: "tasks";
  budget: number | null;
  skill: string;
  workStyle: "Remote" | "Local" | "Hybrid";
};

export type DonationListing = ListingBase & {
  mode: "donations";
  kind: "offer" | "need";
  organization: string;
  quantity: string;
  condition?: string;
  urgency: 1 | 2 | 3;
};

export type MarketplaceListing = NewProductListing | ReuseListing | TaskListing | DonationListing;
export type SortOption = "recommended" | "newest" | "price-low" | "price-high" | "alphabetical" | "urgency" | "distance";

export type DiscoveryQuery = {
  locationId?: string;
  query?: string;
  mode?: MarketplaceMode | "all";
  locality?: string;
  category?: string;
  status?: string;
  condition?: string;
  donationKind?: "offer" | "need";
  sort?: SortOption;
  limit?: number;
  page?: number;
  min?: number;
  max?: number;
};

export type DiscoveryResult = {
  items: MarketplaceListing[];
  total: number;
  categories: string[];
  localities?: string[];
  page?: number;
  pageSize?: number;
};

