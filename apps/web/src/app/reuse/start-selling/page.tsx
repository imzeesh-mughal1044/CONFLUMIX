import Link from "next/link";
import { PublicShell } from "@/components/public/public-shell";

export default function Page() {
  return <PublicShell><main className="page-container reuse-selling-pathways">
    <p className="section-kicker">RELAY · Sell an item</p>
    <h1>How would you like to sell?</h1>
    <p>Choose the path that matches this item. Both paths appear in the same RELAY marketplace.</p>
    <div className="reuse-selling-pathways__grid">
      <section><h2>Sell a personal item</h2><p>List an item you own using your CONFLUMIX account. A shop is not required.</p><Link className="button button--primary" href="/account/reuse/listings/new">Sell a personal item</Link></section>
      <section><h2>Sell through a shop</h2><p>Manage used, refurbished or surplus stock through your RELAY Seller Center.</p><Link className="button button--secondary" href="/reuse/sell/new">Sell through a shop</Link></section>
    </div>
  </main></PublicShell>;
}
