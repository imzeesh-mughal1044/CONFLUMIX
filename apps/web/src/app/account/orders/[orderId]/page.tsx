import { TroveTrackingPage } from "@/components/account/trove-tracking-page";

export default async function Page({ params }: { params: Promise<{ orderId: string }> }) {
  const { orderId } = await params;
  return <TroveTrackingPage orderId={orderId} />;
}
