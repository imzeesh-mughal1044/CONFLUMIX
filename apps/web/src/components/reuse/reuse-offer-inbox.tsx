"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { readAuthProfile } from "@/lib/auth";
import { listReuseOfferThreads, type ReuseOfferSummary } from "@/services/reuse-offer-api";

const money = new Intl.NumberFormat("en-PK", { style: "currency", currency: "PKR", maximumFractionDigits: 2 });
const date = new Intl.DateTimeFormat("en-PK", { dateStyle: "medium", timeStyle: "short" });

export function ReuseOfferInbox({ role }: { role: "buying" | "selling" }) {
  const router = useRouter();
  const [items, setItems] = useState<ReuseOfferSummary[]>([]);
  const [state, setState] = useState<"loading" | "ready" | "error">("loading");
  const [error, setError] = useState("");
  const [page, setPage] = useState(1);
  const [total, setTotal] = useState(0);
  useEffect(() => {
    let active = true;
    void (async () => {
      try {
        const profile = await readAuthProfile();
        if (!profile) { router.replace(`/auth/login?next=${encodeURIComponent(location.pathname)}`); return; }
        const result = await listReuseOfferThreads(role, page);
        if (active) { setItems(result.items); setTotal(result.total); setState("ready"); }
      } catch (cause) { if (active) { setError(cause instanceof Error ? cause.message : "Offers could not be loaded."); setState("error"); } }
    })();
    return () => { active = false; };
  }, [role, page, router]);
  return <PublicShell><main className="page-container reuse-offer-inbox">
    <header><p className="section-kicker">RELAY · {role === "selling" ? "Selling" : "Buying"}</p><h1>{role === "selling" ? "Incoming offers" : "My offers"}</h1><p>Private offers and counteroffers for your account.</p></header>
    {state === "loading" && <p role="status">Loading offers…</p>}
    {state === "error" && <p role="alert">{error}</p>}
    {state === "ready" && !items.length && <p>No offers in this section yet.</p>}
    {state === "ready" && <div className="reuse-offer-inbox__list">{items.map((item) => <article key={item.id}>
      <div><h2>{item.listingTitle}</h2><p>{item.status} · Updated {date.format(new Date(item.updatedAt))}</p><p>Asking {money.format(item.askingPrice)} · Latest proposal {money.format(item.currentAmount)}</p></div>
      <Link className="button button--secondary" href={`/reuse/offers/${item.id}`}>View negotiation</Link>
    </article>)}</div>}
    {total > 20 && <nav className="reuse-pagination" aria-label="Offer pages"><button disabled={page === 1} onClick={() => setPage(page - 1)}>Previous</button><span>Page {page}</span><button disabled={page * 20 >= total} onClick={() => setPage(page + 1)}>Next</button></nav>}
  </main></PublicShell>;
}
