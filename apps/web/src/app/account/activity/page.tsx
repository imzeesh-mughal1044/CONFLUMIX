import type { Metadata } from "next";
import { Suspense } from "react";
import { ActivityPage } from "@/components/account/activity-page";
export const metadata:Metadata={title:"My Activity"};
export default function Page(){return <Suspense fallback={null}><ActivityPage/></Suspense>}
