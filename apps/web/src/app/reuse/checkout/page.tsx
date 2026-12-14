import { ReuseCheckoutPage } from "@/components/reuse/reuse-checkout-page";

export default async function Page({searchParams}:{searchParams:Promise<{reservationId?:string;listingId?:string;quantity?:string}>}){
  const query=await searchParams;
  return <ReuseCheckoutPage reservationId={query.reservationId??""} listingId={query.listingId??""} quantity={Number(query.quantity??"1")}/>;
}
