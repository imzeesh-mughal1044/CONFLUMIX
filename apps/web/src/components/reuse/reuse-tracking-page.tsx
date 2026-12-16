import Link from "next/link";
import { PublicShell } from "@/components/public/public-shell";
import { ReuseShipmentPanel } from "@/components/reuse/reuse-shipment-panel";

export function ReuseTrackingPage({ orderId, seller = false }: { orderId: string; seller?: boolean }) {
  return <PublicShell><main className="page-container trove-tracking">
    <nav className="product-breadcrumb" aria-label="Breadcrumb"><Link href={seller ? "/dashboard/reuse/orders" : "/account/reuse/orders"}>RELAY orders</Link><span>›</span><span aria-current="page">Tracking</span></nav>
    <header><p className="section-kicker">RELAY fulfillment</p><h1>{seller ? "Manage delivery" : "Track your order"}</h1>
      <p>Order milestones and delivery commitments are recorded here.</p></header>
    <ReuseShipmentPanel orderId={orderId} seller={seller}/>
  </main></PublicShell>;
}
