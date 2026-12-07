import type { Metadata } from "next";
import { SellerProductsLive } from "@/components/seller/seller-products-live";
export const metadata: Metadata = { title: "Manage TROVE Listings" };
export default function Page() { return <SellerProductsLive/>; }
