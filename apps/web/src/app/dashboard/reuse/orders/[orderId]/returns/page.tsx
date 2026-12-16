import {ReuseReturnsPage} from "@/components/reuse/reuse-returns-page";
export default async function Page({params}:{params:Promise<{orderId:string}>}){
  const {orderId}=await params;return <ReuseReturnsPage orderId={orderId} seller/>;
}
