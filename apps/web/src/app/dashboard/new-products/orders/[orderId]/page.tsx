import type { Metadata } from "next";
import { PersistedOrderDetailsPage } from "@/components/seller/persisted-order-details-page";
export const metadata:Metadata={title:"Order Details"};
export default async function Page({params}:{params:Promise<{orderId:string}>}){return <PersistedOrderDetailsPage orderId={(await params).orderId}/>}
