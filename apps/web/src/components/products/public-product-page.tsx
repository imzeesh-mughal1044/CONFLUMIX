"use client";
import {DetailEngagement} from "@/components/system/engagement-observer";

import Link from "next/link";
import { useEffect, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { getPublicTroveProduct, toProduct } from "@/services/public-product-api";
import type { Product } from "@/types/products";
import { ProductDetailsPage, ProductNotFound } from "./product-details-page";

const uuid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

export function PublicProductPage({ identifier }: { identifier: string }) {
  const [product, setProduct] = useState<Product>();
  const [state, setState] = useState<"loading" | "ready" | "missing" | "error">("loading");
  useEffect(() => {
    let active = true;
    if (!uuid.test(identifier)) {
      queueMicrotask(() => { if (active) setState("missing"); });
      return () => { active = false; };
    }
    const refresh=()=>{if(document.hidden)return;void getPublicTroveProduct(identifier).then((value) => {
      if (active) { setProduct(toProduct(value)); setState("ready"); }
    }).catch((error: unknown) => {
      if (active) setState(error instanceof Error && error.message === "Product not found." ? "missing" : "error");
    });};
    refresh();window.addEventListener("focus",refresh);
    return () => { active = false;window.removeEventListener("focus",refresh); };
  }, [identifier]);
  if (state === "loading") return <PublicShell><main className="page-container" role="status">Loading product…</main></PublicShell>;
  if (state === "missing") return <ProductNotFound />;
  if (state === "error" || !product) return <PublicShell><main className="page-container" role="alert"><h1>Product details unavailable</h1><p>We could not load this product right now.</p><Link href="/new-products/browse">Browse TROVE</Link></main></PublicShell>;
  return <><DetailEngagement entityType="product" entityId={product.id}/><ProductDetailsPage key={`${product.id}:${product.stock}:${product.detail?.variants?.map(item=>`${item.id}:${item.stock}`).join(",")??""}`} product={product} /></>;
}
