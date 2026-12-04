import type { Metadata } from "next";
import { ProductLanding } from "@/components/products/product-landing";

export const metadata: Metadata = { title: "TROVE", description: "Discover Products Worth Having in the CONFLUMIX TROVE · New Product Marketplace." };

export default function NewProductsPage() { return <ProductLanding/>; }
