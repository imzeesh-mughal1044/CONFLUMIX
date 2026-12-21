import { Suspense } from "react";
import { ReuseListingForm } from "@/components/reuse/reuse-listing-form";

export default function Page() {
  return <Suspense fallback={<div className="route-loading" role="status">Loading RELAY listing editor…</div>}><ReuseListingForm mode="create" pathway="personal" /></Suspense>;
}
