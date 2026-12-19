import type { Metadata } from "next";
import { Suspense } from "react";
import { AccountHistoryPage } from "@/components/account/account-history-page";
export const metadata:Metadata={title:"Reviews & Feedback"};
export default function Page(){return <Suspense fallback={null}><AccountHistoryPage section="reviews"/></Suspense>}
