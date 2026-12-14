import { ReuseOrdersPage } from "@/components/reuse/reuse-orders-page";
export default async function Page({params}:{params:Promise<{orderId:string}>}){
  const {orderId}=await params;return <ReuseOrdersPage seller orderId={orderId}/>;
}
