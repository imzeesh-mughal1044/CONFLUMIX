import type { ProductVariant } from "./products";
import type {TypedValue} from "@/components/system/dynamic-attribute-fields";

export type ListingStatus = "draft" | "published" | "deactivated" | "archived" | "sold_out";
export type ListingImage = {
  id: string;
  src: string;
  name: string;
  local: boolean;
  objectPath?: string;
};
export type ListingVideo = {
  id: string;
  src: string;
  name: string;
  local: boolean;
};
export type ListingFormData = {
  listingSpecs?:import("@/components/products/listing-specifications-editor").ListingSpecification[];
  typedAttributes?:Record<string,TypedValue>;
  persistedAttributeValues?:Record<string,unknown>;
  locationId?:string|null;
  clearLocation?:boolean;
  id?: string;
  version?: number;
  storeId?: string;
  sectionId?: string;
  title: string;
  category: string;
  selectedCategoryId?:string;
  subcategory: string;
  description: string;
  price: string;
  quantity: string;
  images: ListingImage[];
  video?: ListingVideo;
  sku: string;
  tags: string[];
  attributes: Record<string, string>;
  variants: ProductVariant[];
  delivery: string;
  cancellation: string;
  returns: string;
  status: ListingStatus;
};
export type ListingErrors = Record<string, string>;
