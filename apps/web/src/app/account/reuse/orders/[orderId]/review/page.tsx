import {ReuseReviewsPage} from "@/components/reuse/reuse-reviews-page";
export default async function Page({params}:{params:Promise<{orderId:string}>}){
  const {orderId}=await params;return <ReuseReviewsPage orderId={orderId}/>;
}
