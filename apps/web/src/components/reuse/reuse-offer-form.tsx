"use client";

import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { useEffect, useRef, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { readAuthProfile } from "@/lib/auth";
import { getReuseListing } from "@/services/reuse";
import { actOnReuseOffer, createReuseOffer, getReuseOfferThread, type ReuseOfferThread } from "@/services/reuse-offer-api";
import type { ReuseListing } from "@/types/reuse";

const money = new Intl.NumberFormat("en-PK", { style: "currency", currency: "PKR", maximumFractionDigits: 2 });

export function ReuseOfferForm({ itemId }: { itemId: string }) {
  const router = useRouter();
  const offerId = useSearchParams().get("offerId");
  const clientId = useRef(crypto.randomUUID());
  const [listing, setListing] = useState<ReuseListing | null>(null);
  const [thread, setThread] = useState<ReuseOfferThread | null>(null);
  const [actorId, setActorId] = useState("");
  const [state, setState] = useState<"loading" | "ready" | "blocked">("loading");
  const [reason, setReason] = useState("");
  const [amount, setAmount] = useState("");
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");
  const [submitting, setSubmitting] = useState(false);

  useEffect(() => {
    let active = true;
    void (async () => {
      try {
        const profile = await readAuthProfile();
        if (!active) return;
        if (!profile) { router.replace(`/auth/login?next=${encodeURIComponent(`/reuse/${itemId}/offer${offerId ? `?offerId=${offerId}` : ""}`)}`); return; }
        const item = await getReuseListing(itemId);
        if (!active) return;
        if (!item || item.demo || item.status !== "Active" || item.availability !== "Available" || !item.negotiable) {
          setReason("This listing is unavailable for persisted price negotiation."); setState("blocked"); return;
        }
        setListing(item); setActorId(profile.accountId);
        if (offerId) {
          const record = await getReuseOfferThread(offerId);
          if (!active) return;
          if (record.listingId !== itemId || record.status !== "open" || record.lastActorId === profile.accountId) {
            setReason("This negotiation is closed or awaiting the other participant."); setState("blocked"); return;
          }
          setThread(record); setAmount(String(record.currentAmount ?? ""));
        }
        setState("ready");
      } catch (cause) { if (active) { setReason(cause instanceof Error ? cause.message : "The offer could not be loaded."); setState("blocked"); } }
    })();
    return () => { active = false; };
  }, [itemId, offerId, router]);

  async function submit(event: React.FormEvent) {
    event.preventDefault();
    const value = Number(amount);
    if (!amount.trim() || !Number.isFinite(value) || value <= 0 || Math.round(value * 100) !== value * 100) {
      setError("Enter a positive PKR amount with no more than two decimal places."); return;
    }
    if (message.length > 500) { setError("Keep the message within 500 characters."); return; }
    if (!listing || !actorId || submitting) return;
    setSubmitting(true); setError("");
    try {
      const result = thread
        ? await actOnReuseOffer(thread.id, "counter", thread.version, value, message)
        : await createReuseOffer(listing.id, value, message, clientId.current);
      router.push(`/reuse/offers/${result.id}`);
    } catch (cause) { setError(cause instanceof Error ? cause.message : "The offer could not be submitted."); setSubmitting(false); }
  }

  if (state === "loading") return <PublicShell><div className="route-loading" role="status">Loading RELAY offer…</div></PublicShell>;
  if (state === "blocked" || !listing) return <PublicShell><main className="reuse-offer-state page-container"><p className="section-kicker">Offer unavailable</p><h1>This negotiation cannot continue</h1><p>{reason}</p><Link className="button button--secondary" href={`/reuse/${itemId}`}>Return to listing</Link></main></PublicShell>;
  return <PublicShell><main className="reuse-offer-page"><div className="page-container">
    <nav className="reuse-detail-breadcrumb" aria-label="Breadcrumb"><Link href="/reuse">RELAY</Link><span>/</span><Link href={`/reuse/${itemId}`}>{listing.title}</Link></nav>
    <header><p className="section-kicker">Private RELAY negotiation</p><h1>{thread ? "Make a counteroffer" : "Make an offer"}</h1><p>Your offer is saved to your account. Submission does not reserve or purchase the item.</p></header>
    <div className="reuse-offer-layout"><aside className="reuse-offer-summary"><p className="section-kicker">{listing.category}</p><h2>{listing.title}</h2><strong>{money.format(listing.askingPrice)}</strong><p>{listing.condition} · {listing.locality}</p></aside>
    <section className="reuse-offer-form-panel"><form onSubmit={submit} noValidate>
      {thread && <p>Current proposal: <strong>{money.format(thread.currentAmount ?? 0)}</strong></p>}
      <label htmlFor="offer-amount">{thread ? "Counteroffer" : "Offer"} amount (PKR)<input id="offer-amount" inputMode="decimal" required value={amount} onChange={(event) => setAmount(event.target.value)} /></label>
      <label htmlFor="offer-message">Message (optional)<textarea id="offer-message" maxLength={500} rows={4} value={message} onChange={(event) => setMessage(event.target.value)} /></label>
      {error && <p className="field-error" role="alert">{error}</p>}
      <div className="reuse-offer-actions"><Link className="button button--secondary" href={thread ? `/reuse/offers/${thread.id}` : `/reuse/${itemId}`}>Back</Link><button className="button button--primary" type="submit" disabled={submitting}>{submitting ? "Submitting…" : thread ? "Submit counteroffer" : "Submit offer"}</button></div>
    </form></section></div>
  </div></main></PublicShell>;
}
