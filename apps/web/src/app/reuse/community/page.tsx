import { Suspense } from "react";
import { ReuseBrowser } from "@/components/reuse/reuse-browser";
import { PageLoadingState } from "@/components/system/async-state";

export default function CommunityListingsPage() {
  return <Suspense fallback={<PageLoadingState label="Loading community listings" kind="reuse" />}><ReuseBrowser pathway="personal" /></Suspense>;
}
