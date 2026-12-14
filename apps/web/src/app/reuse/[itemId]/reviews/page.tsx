import {ReuseReviewsPage} from "@/components/reuse/reuse-reviews-page";
export default async function Page({params}:{params:Promise<{itemId:string}>}){
  const {itemId}=await params;return <ReuseReviewsPage listingId={itemId}/>;
}
