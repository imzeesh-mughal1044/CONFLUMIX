import type { Metadata } from "next";
import { PersistedOrdersPage } from "@/components/seller/persisted-orders-page";
export const metadata:Metadata={title:"TROVE Orders"};
export default function Page(){return <PersistedOrdersPage/>}
