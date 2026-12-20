import { Suspense } from "react";
import { ReuseListingForm } from "@/components/reuse/reuse-listing-form";

export default async function Page({ params }: { params: Promise<{ itemId: string }> }) {
  const { itemId } = await params;
  return <Suspense fallback={<div className="route-loading" role="status">Loading RELAY listing editor…</div>}><ReuseListingForm mode="edit" itemId={itemId} pathway="personal" /></Suspense>;
}
