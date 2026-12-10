import { TroveOrderResultPage } from "@/components/products/trove-order-result-page";

export default async function Page({ searchParams }: {
  searchParams: Promise<{ orderId?: string | string[]; order_id?: string | string[] }>;
}) {
  const query = await searchParams;
  const value = typeof query.orderId === "string" ? query.orderId : query.order_id;
  const orderId = typeof value === "string"
    ? value.match(/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}/i)?.[0] ?? null
    : null;
  return <TroveOrderResultPage orderId={orderId} />;
}
