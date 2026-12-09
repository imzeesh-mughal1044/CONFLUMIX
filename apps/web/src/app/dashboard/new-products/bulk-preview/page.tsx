import type { Metadata } from "next";
import { BulkPreviewPage } from "@/components/seller/bulk-preview-page";
export const metadata: Metadata = { title: "Bulk Operations" };
export default function Page(){ return <BulkPreviewPage/>; }
