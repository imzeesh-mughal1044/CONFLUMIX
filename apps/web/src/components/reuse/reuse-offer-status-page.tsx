"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useCallback, useEffect, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { readAuthProfile } from "@/lib/auth";
import { actOnReuseOffer, getReuseOfferThread, type ReuseOfferThread } from "@/services/reuse-offer-api";

const money = new Intl.NumberFormat("en-PK", { style: "currency", currency: "PKR", maximumFractionDigits: 2 });
const date = new Intl.DateTimeFormat("en-PK", { dateStyle: "medium", timeStyle: "short" });

export function ReuseOfferStatusPage({ offerId }: { offerId: string }) {
  const router = useRouter();
  const [thread, setThread] = useState<ReuseOfferThread | null>(null);
  const [actorId, setActorId] = useState("");
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const load = useCallback(async () => {
    setLoading(true);
    try {
      const profile = await readAuthProfile();
      if (!profile) { router.replace(`/auth/login?next=${encodeURIComponent(`/reuse/offers/${offerId}`)}`); return; }
      const record = await getReuseOfferThread(offerId);
      setActorId(profile.accountId); setThread(record); setError("");
    } catch (cause) { setError(cause instanceof Error ? cause.message : "The negotiation could not be loaded."); }
    finally { setLoading(false); }
  }, [offerId, router]);
  useEffect(() => { queueMicrotask(() => void load()); }, [load]);

  async function respond(action: "accept" | "reject" | "withdraw") {
    if (!thread || busy) return;
    setBusy(true); setError("");
    try { await actOnReuseOffer(thread.id, action, thread.version); await load(); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "The negotiation could not be updated."); }
    finally { setBusy(false); }
  }

  if (loading && !thread) return <PublicShell><div className="route-loading" role="status">Loading private RELAY negotiation…</div></PublicShell>;
  if (!thread) return <PublicShell><main className="reuse-offer-state page-container"><h1>Offer unavailable</h1><p role="alert">{error}</p><button className="button button--primary" onClick={() => void load()}>Try again</button></main></PublicShell>;
  const isBuyer = actorId === thread.buyerId;
  const isTurn = thread.status === "open" && thread.lastActorId !== actorId;
  const canWithdraw = thread.status === "open" && isBuyer;
  return <PublicShell><main className="reuse-offer-page"><div className="page-container">
    <nav className="reuse-detail-breadcrumb" aria-label="Breadcrumb"><Link href="/reuse">RELAY</Link><span>/</span><span aria-current="page">Private offer</span></nav>
    <header><p className="section-kicker">Private RELAY negotiation</p><h1>Offer status</h1><p>Only this buyer and seller can read this persisted history.</p></header>
    {error && <p className="field-error" role="alert">{error}</p>}
    <section className="reuse-lifecycle-grid" aria-label="Offer and exchange state">
      <article className="reuse-lifecycle-state is-attention"><span>Negotiation</span><strong>{thread.status}</strong><p>Current proposal {money.format(thread.currentAmount ?? 0)}</p></article>
      <article className="reuse-lifecycle-state is-neutral"><span>Reservation</span><strong>{thread.reservationStatus ?? "None"}</strong><p>{thread.reservationExpiresAt ? `Expires ${date.format(new Date(thread.reservationExpiresAt))}` : "No item hold yet"}</p></article>
      <article className="reuse-lifecycle-state is-neutral"><span>Transaction</span><strong>Not completed</strong><p>An accepted offer is not a purchase or payment.</p></article>
    </section>
    <div className="reuse-offer-status-layout"><section><div className="reuse-detail-section__heading"><div><p className="section-kicker">Recorded activity</p><h2>Offers and responses</h2></div></div>
      <p>Original asking price: <strong>{money.format(thread.askingPrice)}</strong></p>
      {thread.status==="accepted"&&<p>Agreed price: <strong>{money.format(thread.currentAmount??0)}</strong>
        {thread.reservationCreatedAt&&<> · Accepted <time dateTime={thread.reservationCreatedAt}>{date.format(new Date(thread.reservationCreatedAt))}</time></>}
      </p>}
      <ol className="reuse-offer-timeline">{thread.history.map((event) => <li key={event.id}><div><span>{event.action} · {event.actorId === thread.buyerId ? "Buyer" : event.actorId === thread.sellerId ? "Seller" : "System"}</span><time dateTime={event.at}>{date.format(new Date(event.at))}</time></div>{event.amount !== null && <strong>{money.format(event.amount)}</strong>}{event.message && <p>{event.message}</p>}</li>)}</ol>
    </section><aside><h2>Next action</h2>
      {isTurn ? <><Link className="button button--secondary" href={`/reuse/${thread.listingId}/offer?offerId=${thread.id}`}>Counteroffer</Link><button className="button button--primary" disabled={busy} onClick={() => void respond("accept")}>Accept current proposal</button><button className="button button--secondary" disabled={busy} onClick={() => void respond("reject")}>Reject proposal</button></> : <p>{thread.status === "open" ? "Waiting for the other participant." : `This negotiation is ${thread.status}.`}</p>}
      {isBuyer&&thread.professionalCheckout&&thread.status==="accepted"&&thread.reservationStatus==="active"&&thread.reservationId&&<>
        <Link className="button button--primary" href={`/reuse/checkout?reservationId=${thread.reservationId}`}>Proceed to Checkout</Link>
        <Link className="button button--secondary" href={`/reuse/reservations/${thread.reservationId}`}>View reservation</Link>
      </>}
      {canWithdraw && <button className="button button--secondary" disabled={busy} onClick={() => void respond("withdraw")}>Withdraw offer</button>}
      <Link className="button button--secondary" href={`/reuse/${thread.listingId}`}>View listing</Link>
    </aside></div>
  </div></main></PublicShell>;
}
