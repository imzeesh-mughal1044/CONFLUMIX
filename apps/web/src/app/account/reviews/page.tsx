import type { Metadata } from "next";
import { Suspense } from "react";
import { TroveReviewsPage } from "@/components/account/trove-reviews-page";
export const metadata:Metadata={title:"Reviews & Feedback"};
export default function Page(){return <Suspense fallback={null}><TroveReviewsPage/></Suspense>}
