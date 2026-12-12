import { TroveOrderResultPage } from "@/components/products/trove-order-result-page";

export default async function Page({ params }: {
  params: Promise<{ orderId: string }>;
}) {
  const { orderId } = await params;
  return <TroveOrderResultPage orderId={orderId} />;
}
