import type { Metadata } from "next";
import { HavenMatchingPage } from "@/components/donations/haven-matching";

export const metadata:Metadata={title:"HAVEN urgency and cause matching"};
export default async function Page({searchParams}:{searchParams:Promise<{role?:string}>}){const query=await searchParams;return <HavenMatchingPage initialRole={query.role==="seller"?"seller":"organization"}/>}
