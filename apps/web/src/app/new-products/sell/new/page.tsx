import type { Metadata } from "next";
import { ProductListingForm } from "@/components/products/product-listing-form";

export const metadata: Metadata = { title: "Create TROVE Listing", description: "Create a listing in TROVE, the CONFLUMIX TROVE · New Product Marketplace." };
export default function CreateProductListingPage() { return <ProductListingForm mode="create"/>; }
