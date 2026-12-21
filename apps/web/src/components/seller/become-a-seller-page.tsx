"use client";
import {ThemeSelect} from "@/components/system/theme-select";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { readAuthProfile, readAuthSession } from "@/lib/auth";
import { activateAdditionalMarketplace, getActiveSellerMarketplaces, getSellerDraft, saveSellerIntent, type SellerDraft, type SellerIntent } from "@/lib/seller-api";

const choices: { id: SellerIntent; eyebrow: string; title: string; description: string; points: string[] }[] = [
  { id: "trove", eyebrow: "TROVE · New Product Marketplace", title: "Sell on TROVE", description: "Create a dedicated TROVE store for new products and continue through seller setup.", points: ["Build your TROVE seller profile", "Choose product categories", "Create and manage listings"] },
  { id: "reuse", eyebrow: "RELAY · Pre-Owned Marketplace", title: "Sell on RELAY", description: "Set up a RELAY seller profile for second-hand, unused, or reusable products.", points: ["RELAY-specific store setup", "Choose reusable product categories", "Manage RELAY listings independently"] },
  { id: "both", eyebrow: "TROVE + RELAY", title: "Sell in Both Marketplaces", description: "Complete TROVE setup first, then continue to RELAY with your shared owner details already filled in.", points: ["One shared owner profile", "A separate store name can be entered for RELAY", "TROVE onboarding comes first"] },
];

export function BecomeASellerPage() {
  const router = useRouter();
  const [record, setRecord] = useState<SellerDraft | null>(null);
  const [identityStatus, setIdentityStatus] = useState<string | null>(null);
  const [primaryMode, setPrimaryMode] = useState<string | null>(null);
  const [activeModes, setActiveModes] = useState<Array<"trove" | "reuse">>([]);
  const [additionalName, setAdditionalName] = useState("");
  const [additionalAddress, setAdditionalAddress] = useState("");
  const [additionalContact, setAdditionalContact] = useState("");
  const [additionalPolicy, setAdditionalPolicy] = useState("");
  const [additionalPayment, setAdditionalPayment] = useState("cash-on-pickup");
  const [additionalDelivery, setAdditionalDelivery] = useState<string[]>(["pickup"]);
  const [selected, setSelected] = useState<SellerIntent | null>(null);
  const [state, setState] = useState<"loading" | "ready" | "saving" | "error">("loading");
  const [error, setError] = useState("");

  useEffect(() => {
    let active = true;
    void (async () => {
      const session = await readAuthSession();
      if (!active) return;
      if (!session) { router.replace("/auth/login?next=%2Fbecome-a-seller"); return; }
      try {
        const [draft, profile, modes] = await Promise.all([getSellerDraft(), readAuthProfile(), getActiveSellerMarketplaces()]);
        if (!active) return;
        setRecord(draft);
        setIdentityStatus(profile?.sellerAccess.identityStatus ?? null);
        setPrimaryMode(profile?.sellerAccess.primaryMode ?? null);
        setActiveModes(modes);
        setAdditionalName(draft?.data.storeName ?? "");
        setAdditionalAddress(draft?.data.storeAddress ?? "");
        setAdditionalContact(draft?.data.publicContact ?? "");
        setSelected(draft?.intent ?? null);
        setState("ready");
      } catch (cause) {
        if (!active) return;
        setError(cause instanceof Error ? cause.message : "Seller setup could not be loaded.");
        setState("error");
      }
    })();
    return () => { active = false; };
  }, [router]);

  async function continueJourney() {
    if (!selected) return;
    setState("saving");
    setError("");
    try {
      await saveSellerIntent(selected);
      router.push(`/dashboard/seller-center/setup?marketplace=${selected === "reuse" ? "reuse" : "new-products"}`);
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : "Your seller choice could not be saved.");
      setState("ready");
    }
  }

  async function activateAdditional(mode: "trove" | "reuse") {
    setState("saving"); setError("");
    try {
      await activateAdditionalMarketplace(mode, {
        name: additionalName, description: null, publicContact: additionalContact,
        storeAddress: additionalAddress, deliveryOptions: additionalDelivery,
        paymentMethod: additionalPayment, returnPolicy: additionalPolicy,
      });
      router.push(mode === "reuse" ? "/dashboard/seller-center/reuse/categories" : "/dashboard/seller-center/new-products/categories");
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : "Marketplace activation failed.");
      setState("ready");
    }
  }

  if (state === "loading") return <PublicShell><div className="seller-entry-loading" role="status">Loading seller options…</div></PublicShell>;
  if (state === "error") return <PublicShell><div className="seller-entry page-container" role="alert"><h1>Seller setup is unavailable</h1><p>{error}</p><button type="button" className="button button--primary" onClick={() => window.location.reload()}>Try again</button></div></PublicShell>;

  return <PublicShell><div className="seller-entry page-container">
    <nav className="seller-back"><Link href="/">← Home</Link></nav>
    <header className="seller-entry__hero"><p className="section-kicker">Start selling</p><h1>Choose your seller marketplace</h1><p>Your account starts as a customer account. Seller tools are added only after you choose and complete a marketplace setup.</p></header>
    {record?.status === "draft" && <section className="seller-resume"><div><span>Seller setup in progress</span><h2>Continue where you left off</h2><p>Your draft is saved to your account and can be resumed on another device.</p></div><Link className="button button--primary" href={`/dashboard/seller-center/setup?marketplace=${record.intent === "reuse" ? "reuse" : "new-products"}`}>Continue seller setup</Link></section>}
    {record?.status === "submitted" && <section className="seller-resume"><div><span>Seller setup complete</span><h2>{identityStatus === "requires_changes" ? "Corrections requested" : identityStatus === "rejected" ? "Seller access restricted" : "Your shop workspace is active"}</h2><p>{identityStatus === "requires_changes" ? "Update the requested seller information before continuing." : identityStatus === "rejected" ? "Shop management is unavailable for this account. Contact support about the moderation decision." : "Your completed profile activated seller access automatically. Product publication remains subject to category and listing-quality requirements."}</p></div>{identityStatus !== "rejected" && <Link className="button button--primary" href={identityStatus === "requires_changes" ? "/dashboard/seller-center/setup" : record.intent === "reuse" ? "/dashboard/reuse" : "/dashboard/seller-center/new-products/categories"}>{identityStatus === "requires_changes" ? "Revise seller setup" : record.intent === "reuse" ? "Open Shop Manager" : "Continue seller setup"}</Link>}</section>}
    {record?.status === "submitted" && identityStatus !== "requires_changes" && identityStatus !== "rejected" && primaryMode && !activeModes.includes(primaryMode === "trove" ? "reuse" : "trove") && <section className="seller-resume" aria-labelledby="additional-marketplace-heading"><div>
      <span>One shared seller identity</span><h2 id="additional-marketplace-heading">Add {primaryMode === "trove" ? "RELAY" : "TROVE"}</h2>
      <p>Confirm the details for your additional marketplace store. Your completed identity documents and seller profile are reused.</p>
      <label>Store name<input value={additionalName} onChange={(event) => setAdditionalName(event.target.value)} maxLength={120} required /></label>
      <label>Store address<input value={additionalAddress} onChange={(event) => setAdditionalAddress(event.target.value)} maxLength={300} required /></label>
      <label>Public contact<input value={additionalContact} onChange={(event) => setAdditionalContact(event.target.value)} maxLength={80} required /></label>
      <label>Store return or handover policy<textarea value={additionalPolicy} onChange={(event) => setAdditionalPolicy(event.target.value)} maxLength={2000} required /></label>
      <label>Preferred offline payment method<ThemeSelect value={additionalPayment} onChange={(event) => setAdditionalPayment(event.target.value)}><option value="cash-on-pickup">Cash on pickup</option><option value="cash-on-delivery">Cash on delivery</option><option value="bank-transfer">Bank transfer</option></ThemeSelect></label>
      <fieldset><legend>Delivery and handover options</legend>{([['pickup','Pickup'],['local-delivery','Local delivery'],['shipping','Shipping']] as const).map(([value,label]) => <label key={value}><input type="checkbox" checked={additionalDelivery.includes(value)} onChange={() => setAdditionalDelivery((current) => current.includes(value) ? current.filter((item) => item !== value) : [...current,value])}/>{label}</label>)}</fieldset>
    </div><button className="button button--primary" type="button" disabled={state === "saving" || !additionalName.trim() || !additionalAddress.trim() || !additionalContact.trim() || !additionalPolicy.trim() || !additionalDelivery.length} onClick={() => void activateAdditional(primaryMode === "trove" ? "reuse" : "trove")}>{state === "saving" ? "Activating…" : `Activate ${primaryMode === "trove" ? "RELAY" : "TROVE"}`}</button></section>}
    <fieldset className="seller-choice"><legend>Choose where you want to sell</legend><div className="seller-choice__grid">{choices.map((choice) => <label key={choice.id} className={selected === choice.id ? "is-selected" : ""}><input type="radio" name="marketplace" value={choice.id} checked={selected === choice.id} onChange={() => setSelected(choice.id)} disabled={record?.status === "submitted"}/><span className="seller-choice__check" aria-hidden="true"/><span className="section-kicker">{choice.eyebrow}</span><strong>{choice.title}</strong><p>{choice.description}</p><ul>{choice.points.map((point) => <li key={point}>{point}</li>)}</ul></label>)}</div></fieldset>
    {error && <p role="alert" className="field-error">{error}</p>}
    <div className="seller-entry__actions"><button className="button button--primary" type="button" disabled={!selected || state === "saving" || record?.status === "submitted"} onClick={() => void continueJourney()}>{state === "saving" ? "Saving…" : "Continue to seller setup"}</button><Link className="button button--secondary" href="/marketplace">Keep browsing</Link></div>
  </div></PublicShell>;
}
