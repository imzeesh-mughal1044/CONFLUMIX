import { ReuseTrackingPage } from "@/components/reuse/reuse-tracking-page";
export default async function Page({params}:{params:Promise<{orderId:string}>}){
  const {orderId}=await params;return <ReuseTrackingPage orderId={orderId} seller/>;
}
