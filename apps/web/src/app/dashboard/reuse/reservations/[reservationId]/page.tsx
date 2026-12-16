import { ReuseReservationsPage } from "@/components/reuse/reuse-reservations-page";
export default async function Page({params}:{params:Promise<{reservationId:string}>}){
  const {reservationId}=await params;return <ReuseReservationsPage reservationId={reservationId}/>;
}
