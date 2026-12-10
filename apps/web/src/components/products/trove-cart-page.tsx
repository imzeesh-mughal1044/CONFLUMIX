"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { PublicShell } from "@/components/public/public-shell";
import { getTroveCart, removeTroveCartItem, updateTroveCartItem, type CartItem } from "@/services/trove-commerce-api";

export function TroveCartPage() {
  const router = useRouter();
  const [items, setItems] = useState<CartItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState<string | null>(null);
  const [error, setError] = useState("");

  async function refresh() {
    try {
      const cart = await getTroveCart();
      setItems(cart.items);
      setError("");
    } catch (cause) {
      const message = cause instanceof Error ? cause.message : "Cart unavailable.";
      if ("status" in (cause as object) && (cause as { status?: number }).status === 401) {
        router.replace("/auth/login?next=%2Fnew-products%2Fcart");
        return;
      }
      setError(message);
    } finally { setLoading(false); }
  }
  useEffect(() => {
    let live = true;
    getTroveCart().then(cart => { if (live) setItems(cart.items); })
      .catch(cause => {
        if (!live) return;
        if ((cause as { status?: number }).status === 401) router.replace("/auth/login?next=%2Fnew-products%2Fcart");
        else setError(cause instanceof Error ? cause.message : "Cart unavailable.");
      }).finally(() => { if (live) setLoading(false); });
    return () => { live = false; };
  }, [router]);

  async function change(item: CartItem, quantity: number) {
    if (quantity < 1 || quantity > 100 || quantity > item.availableQuantity) return;
    setBusy(item.id);
    try { await updateTroveCartItem(item.id, quantity); await refresh(); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "Quantity could not be changed."); }
    finally { setBusy(null); }
  }
  async function remove(item: CartItem) {
    setBusy(item.id);
    try { await removeTroveCartItem(item.id); await refresh(); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "Item could not be removed."); }
    finally { setBusy(null); }
  }

  return <PublicShell><main className="page-container trove-commerce">
    <nav className="product-breadcrumb" aria-label="Breadcrumb"><Link href="/new-products">TROVE</Link><span>›</span><span aria-current="page">Cart</span></nav>
    <div className="trove-commerce__heading"><p className="section-kicker">Your selection</p><h1>TROVE cart</h1><p>Stock and prices are checked again at checkout.</p></div>
    {error && <p className="trove-commerce__error" role="alert">{error}</p>}
    {loading ? <p role="status">Loading your cart…</p> : items.length === 0 ?
      <section className="trove-commerce__panel"><h2>Your cart is empty</h2><p>Explore new products from TROVE sellers.</p><Link className="button button--primary" href="/new-products/browse">Browse products</Link></section> :
      <div className="trove-commerce__grid"><section className="trove-commerce__panel" aria-label="Cart items">
        {items.map(item => <article className="trove-commerce__item" key={item.id}>
          <div><p className="section-kicker">{item.storeName}</p><h2><Link href={`/new-products/${item.listingId}`}>{item.title}</Link></h2>{item.variantLabel && <p>{item.variantLabel}</p>}
            <p>{item.eligible ? `${item.availableQuantity} available` : "Review availability before checkout"}</p></div>
          <div className="trove-commerce__item-actions"><label htmlFor={`qty-${item.id}`}>Quantity</label>
            <input id={`qty-${item.id}`} type="number" min={1} max={Math.min(100,item.availableQuantity)}
              value={item.quantity} disabled={busy === item.id || !item.eligible}
              onChange={event => { const next = Number(event.target.value); if (Number.isInteger(next)) void change(item,next); }} />
            <button type="button" className="button button--quiet" disabled={busy === item.id} onClick={() => void remove(item)}>Remove</button></div>
        </article>)}
      </section><aside className="trove-commerce__panel"><h2>Ready to review?</h2>
        <p>Checkout confirms the current product prices, promotions and stock. Each order belongs to one store.</p>
        {new Set(items.map(item => item.storeId)).size > 1 && <p className="trove-commerce__error">Choose items from one store before checkout.</p>}
        <Link className="button button--primary" aria-disabled={items.some(item => !item.eligible) || new Set(items.map(item => item.storeId)).size > 1}
          href={items.some(item => !item.eligible) || new Set(items.map(item => item.storeId)).size > 1 ? "/new-products/cart" : "/new-products/checkout"}>Review checkout</Link>
      </aside></div>}
  </main></PublicShell>;
}
