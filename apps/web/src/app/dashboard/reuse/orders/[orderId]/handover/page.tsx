import {ReuseHandoverPage} from "@/components/reuse/reuse-handover-page";
export default async function Page({params}:{params:Promise<{orderId:string}>}){
  const {orderId}=await params;return <ReuseHandoverPage orderId={orderId} seller/>;
}
