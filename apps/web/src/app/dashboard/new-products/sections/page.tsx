import type { Metadata } from "next";
import { ShopSectionsPage } from "@/components/seller/shop-sections-page";

export const metadata: Metadata = { title: "TROVE Shop Sections", description: "Organize TROVE Shop listings into seller-defined sections." };

export default function Page() { return <ShopSectionsPage/>; }
