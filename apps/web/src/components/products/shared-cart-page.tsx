"use client";

import Link from "next/link";
import { useCallback, useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { PublicShell } from "@/components/public/public-shell";
import { getTroveCart, type CartItem } from "@/services/trove-commerce-api";
import { getReuseCart, removeReuseCartItem, type ReuseCartItem } from "@/services/reuse-commerce-api";

const money=new Intl.NumberFormat("en-PK",{style:"currency",currency:"PKR",maximumFractionDigits:0});

export function SharedCartPage(){
  const router=useRouter();
  const [trove,setTrove]=useState<CartItem[]>([]);
  const [reuse,setReuse]=useState<ReuseCartItem[]>([]);
  const [loading,setLoading]=useState(true);
  const [busy,setBusy]=useState<string|null>(null);
  const [error,setError]=useState("");
  const refresh=useCallback(async()=>{
    const [products,items]=await Promise.all([getTroveCart(),getReuseCart()]);
    setTrove(products.items);setReuse(items.items);setError("");
  },[]);
  useEffect(()=>{let live=true;void Promise.all([getTroveCart(),getReuseCart()]).then(([products,items])=>{
    if(live){setTrove(products.items);setReuse(items.items);}
  }).catch(cause=>{if(!live)return;
    if((cause as {status?:number}).status===401)router.replace("/auth/login?next=%2Fcart");
    else setError(cause instanceof Error?cause.message:"Cart could not be loaded.");
  }).finally(()=>{if(live)setLoading(false)});return()=>{live=false}},[router]);
  async function remove(item:ReuseCartItem){setBusy(item.id);
    try{await removeReuseCartItem(item.id);await refresh();}
    catch(cause){setError(cause instanceof Error?cause.message:"The item could not be removed.");}
    finally{setBusy(null);}}
  function checkout(item:ReuseCartItem){
    router.push(`/reuse/checkout?listingId=${encodeURIComponent(item.listingId)}&quantity=${item.quantity}`);
  }
  return <PublicShell><main className="page-container trove-commerce">
    <div className="trove-commerce__heading"><p className="section-kicker">Your selection</p><h1>Shopping cart</h1>
      <p>TROVE and RELAY orders are checked out separately. Cart items are not reservations.</p></div>
    {error&&<p className="trove-commerce__error" role="alert">{error}</p>}
    {loading?<p role="status">Loading your cart…</p>:<div className="trove-commerce__stack">
      <section className="trove-commerce__panel" aria-labelledby="trove-cart-heading">
        <h2 id="trove-cart-heading">TROVE · New products</h2>
        {trove.length? <><p>{trove.length} product {trove.length===1?"line":"lines"} in your TROVE cart.</p>
          {trove.map(item=><p key={item.id}><Link href={`/new-products/${item.listingId}`}>{item.title}</Link> · {money.format(item.basePrice??item.priceAtAdd)} × {item.quantity}</p>)}
          <Link className="button button--secondary" href="/new-products/cart">Review TROVE cart</Link></>:
          <p>No TROVE products in your cart.</p>}
      </section>
      <section className="trove-commerce__panel" aria-labelledby="reuse-cart-heading">
        <h2 id="reuse-cart-heading">RELAY · Pre-owned products</h2>
        {reuse.length?reuse.map(item=><article className="trove-commerce__item" key={item.id}>
          <div><h3><Link href={`/reuse/${item.listingId}`}>{item.title}</Link></h3>
            <p>{item.condition} · {item.storeName} · Quantity {item.quantity}</p>
            <p>Current asking price: <strong>{money.format(item.currentPrice)}</strong></p>
            {item.priceChanged&&<p role="status">Price changed from {money.format(item.priceAtAdd)}. Review the current checkout quote.</p>}
            {!item.eligible&&<p className="trove-commerce__error">This item is currently unavailable.</p>}</div>
          <div className="trove-commerce__item-actions">
            <button className="button button--primary" type="button" disabled={busy!==null||!item.eligible}
              onClick={()=>void checkout(item)}>{busy===item.id?"Checking…":"Checkout this item"}</button>
            <button className="button button--quiet" type="button" disabled={busy!==null}
              onClick={()=>void remove(item)}>Remove</button>
          </div>
        </article>):<p>No RELAY items in your cart.</p>}
      </section>
    </div>}
  </main></PublicShell>;
}
