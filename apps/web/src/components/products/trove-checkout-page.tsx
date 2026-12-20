"use client";
import {ThemeSelect} from "@/components/system/theme-select";

import Link from "next/link";
import { getUserProfile } from "@/services/account-profile";
import { useEffect, useRef, useState, type FormEvent } from "react";
import { useRouter } from "next/navigation";
import { PublicShell } from "@/components/public/public-shell";
import { getTroveCheckoutQuote, listSavedAddresses, placeTroveOrder, saveAddress, type CheckoutQuote, type SavedAddress } from "@/services/trove-commerce-api";

const money = new Intl.NumberFormat("en-PK", { style: "currency", currency: "PKR" });

export function TroveCheckoutPage() {
  const router = useRouter();
  const [quote, setQuote] = useState<CheckoutQuote | null>(null);
  const [loading, setLoading] = useState(true);
  const [quotePending, setQuotePending] = useState(false);
  const [quotedCity, setQuotedCity] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [recipientName, setRecipientName] = useState("");
  const [contactEmail, setContactEmail] = useState("");
  const [contactPhone, setContactPhone] = useState("");
  const [addressLine1, setAddressLine1] = useState("");
  const [area, setArea] = useState("");
  const [city, setCity] = useState("");
  const [province, setProvince] = useState("");
  const [postalCode, setPostalCode] = useState("");
  const [landmark, setLandmark] = useState("");
  const [deliveryInstructions, setDeliveryInstructions] = useState("");
  const [savedAddresses,setSavedAddresses]=useState<SavedAddress[]>([]);
  const [saveForLater,setSaveForLater]=useState(false);
  const [method, setMethod] = useState<"cod" | "safepay_sandbox">("cod");
  const key = useRef<string | null>(null);
  const errorRef = useRef<HTMLParagraphElement>(null);

  useEffect(() => {
    void getUserProfile().then(value=>{setRecipientName(current=>current||value.fullName);setContactEmail(current=>current||value.email);setContactPhone(current=>current||value.phone);}).catch(()=>{});
    void listSavedAddresses().then(value=>setSavedAddresses(value.items)).catch(()=>{});
  }, []);
  function chooseAddress(id:string){const address=savedAddresses.find(item=>item.id===id);if(!address)return;
    setRecipientName(address.recipientName??"");setContactEmail(address.contactEmail??"");
    setContactPhone(address.contactPhone??"");setAddressLine1(address.line1);setArea(address.area??"");
    updateCity(address.city??"");setProvince(address.province??"");setPostalCode(address.postalCode??"");
    setLandmark(address.landmark??"");setDeliveryInstructions(address.deliveryInstructions??"");}
  function updateCity(value:string){if(value!==city)setQuotePending(true);setCity(value)}
  useEffect(() => {
    let live = true;
    const timer = window.setTimeout(() => getTroveCheckoutQuote(city.trim()).then(value => { if (live) {setQuote(value);setQuotedCity(city.trim());setError("");} })
      .catch(cause => {
        if (!live) return;
        setQuotedCity("");
        if ((cause as { status?: number }).status === 401) router.replace("/auth/login?next=%2Fnew-products%2Fcheckout");
        else setError(cause instanceof Error ? cause.message : "Checkout is unavailable.");
      }).finally(() => { if (live) {setLoading(false);setQuotePending(false);} }), 300);
    return () => { live = false; window.clearTimeout(timer); };
  }, [router, city]);
  useEffect(() => { if (error) errorRef.current?.focus(); }, [error]);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!quote?.eligible || busy || quotePending || quotedCity!==city.trim()) return;
    if (!quote.paymentMethods.includes(method)) { setError("This payment method is currently unavailable. Refresh checkout."); return; }
    if (!recipientName.trim() || !contactEmail.trim() || !contactPhone.trim() ||
        !addressLine1.trim() || !area.trim() || !city.trim() || !province) {
      setError("Complete every required delivery field."); return;
    }
    setBusy(true);
    setError("");
    key.current ??= crypto.randomUUID();
    try {
      const order = await placeTroveOrder({
        checkoutKey: key.current, expectedTotal: quote.total, paymentMethod: method,shippingVersion:quote.shippingVersion??0,
        recipientName: recipientName.trim(), contactEmail: contactEmail.trim(), contactPhone: contactPhone.trim(),
        addressLine1: addressLine1.trim(), area: area.trim(), city: city.trim(), province,
        country: "Pakistan", postalCode: postalCode.trim(), landmark: landmark.trim(),
        deliveryInstructions: deliveryInstructions.trim(),
      });
      if(saveForLater){try{await saveAddress({label:"Delivery address",recipientName:recipientName.trim(),
        contactEmail:contactEmail.trim(),contactPhone:contactPhone.trim(),line1:addressLine1.trim(),
        area:area.trim(),city:city.trim(),province,country:"Pakistan",postalCode:postalCode.trim(),
        landmark:landmark.trim(),deliveryInstructions:deliveryInstructions.trim(),isDefault:savedAddresses.length===0});
      }catch{ /* The order succeeded; address saving must not trigger a second checkout. */ }}
      if (order.paymentMethod === "safepay_sandbox" && order.checkoutUrl) {
        window.location.assign(order.checkoutUrl); return;
      }
      router.push(`/new-products/checkout/result?orderId=${encodeURIComponent(order.orderId)}`);
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : "Order could not be placed.");
      if ((cause as { status?: number }).status === 409) {
        key.current = null;
        try { setQuote(await getTroveCheckoutQuote(city.trim())); } catch { /* Keep the first error visible. */ }
      }
    } finally { setBusy(false); }
  }

  const quoteReady=Boolean(quote)&&!quotePending&&quotedCity===city.trim();
  const missingDelivery=quoteReady&&quote?.shippingVersion==null&&(quote?.items.length??0)>0&&quote?.oneStore!==false;
  const canSubmit=quoteReady&&Boolean(quote?.eligible)&&!busy;

  return <PublicShell><main className="page-container trove-commerce">
    <nav className="product-breadcrumb" aria-label="Breadcrumb"><Link href="/new-products">TROVE</Link><span>›</span><Link href="/new-products/cart">Cart</Link><span>›</span><span aria-current="page">Checkout</span></nav>
    <div className="trove-commerce__heading"><p className="section-kicker">Secure review</p><h1>Checkout</h1><p>Current prices and stock are confirmed when your order is placed.</p></div>
    {error && <p className="trove-commerce__error" role="alert" tabIndex={-1} ref={errorRef}>{error}</p>}
    {loading ? <p role="status">Checking current prices and stock…</p> : !quote ?
      <section className="trove-commerce__panel"><h2>Checkout is unavailable</h2><p>We could not load a current order quote. Refresh this page or return to your cart.</p><Link href="/new-products/cart">Return to cart</Link></section> : !quote.items.length ?
      <section className="trove-commerce__panel"><h2>Your cart is empty</h2><Link href="/new-products/browse">Browse TROVE products</Link></section> :
      <form onSubmit={event => void submit(event)} className="trove-commerce__grid">
        <div className="trove-commerce__stack"><section className="trove-commerce__panel"><h2>Delivery details</h2>
          {savedAddresses.length>0&&<label className="trove-checkout__saved">Use a saved address<ThemeSelect defaultValue="" onChange={event=>chooseAddress(event.target.value)}><option value="">Enter a different address</option>{savedAddresses.map(address=><option value={address.id} key={address.id}>{address.label||"Saved address"} · {address.city||address.line1}</option>)}</ThemeSelect></label>}
          <div className="trove-commerce__fields">
            <label>Recipient name<input required maxLength={120} autoComplete="name" value={recipientName} onChange={event => setRecipientName(event.target.value)} /></label>
            <label>Email<input required type="email" maxLength={254} autoComplete="email" value={contactEmail} onChange={event => setContactEmail(event.target.value)} /></label>
            <label>Phone<input required type="tel" maxLength={24} autoComplete="tel" value={contactPhone} onChange={event => setContactPhone(event.target.value)} /></label>
            <label>House/building and street<input required maxLength={160} autoComplete="address-line1" value={addressLine1} onChange={event => setAddressLine1(event.target.value)} /></label>
            <label>Area or village<input required maxLength={120} autoComplete="address-line2" value={area} onChange={event => setArea(event.target.value)} /></label>
            <label>City<input required maxLength={100} autoComplete="address-level2" value={city} onChange={event => updateCity(event.target.value)} /></label>
            <label>Province or territory<ThemeSelect required value={province} onChange={event => setProvince(event.target.value)}><option value="">Select region</option>{["Punjab","Sindh","Khyber Pakhtunkhwa","Balochistan","Islamabad Capital Territory","Azad Jammu and Kashmir","Gilgit-Baltistan"].map(value => <option key={value}>{value}</option>)}</ThemeSelect></label>
            <label>Country<input readOnly value="Pakistan" /></label>
            <label>Postal code <span>(optional)</span><input maxLength={20} autoComplete="postal-code" value={postalCode} onChange={event => setPostalCode(event.target.value)} /></label>
            <label>Landmark <span>(optional)</span><input maxLength={160} value={landmark} onChange={event => setLandmark(event.target.value)} /></label>
            <label className="trove-commerce__fields-wide">Delivery instructions <span>(optional)</span><textarea maxLength={500} rows={3} value={deliveryInstructions} onChange={event => setDeliveryInstructions(event.target.value)} /></label>
          </div>
          <label className="trove-checkout__save"><input type="checkbox" checked={saveForLater} onChange={event=>setSaveForLater(event.target.checked)} /> Save these details for a future checkout</label>
          <p>Delivery coverage and charges are confirmed by the seller’s saved shipping settings. Your order keeps a snapshot of these details.</p>
        </section><fieldset className="trove-commerce__panel"><legend>Payment method</legend>
          <label className="trove-commerce__option"><input type="radio" name="payment" checked={method === "cod"} onChange={() => setMethod("cod")} /><span><strong>Cash on Delivery</strong><small>Payment remains uncollected until the seller records the cash settlement.</small></span></label>
          {quote.paymentMethods.includes("safepay_sandbox") && <label className="trove-commerce__option"><input type="radio" name="payment" checked={method === "safepay_sandbox"} onChange={() => setMethod("safepay_sandbox")} /><span><strong>Safepay Sandbox</strong><small>Test payment only. You will continue on Safepay’s hosted checkout.</small></span></label>}
        </fieldset></div>
        <aside className="trove-commerce__panel"><h2>Order review</h2>
          {quote.items.map(item => <div className="trove-commerce__summary-line" key={`${item.listingId}-${item.variantId ?? "base"}`}><span>{item.title} × {item.quantity}{item.promotion && <small> · {item.promotion}</small>}</span><strong>{money.format(item.lineTotal)}</strong></div>)}
          <div className="trove-commerce__summary-line"><span>Subtotal</span><span>{money.format(quote.subtotal)}</span></div>
          {quote.discountTotal > 0 && <div className="trove-commerce__summary-line"><span>Promotion savings</span><span>−{money.format(quote.discountTotal)}</span></div>}
          <div className="trove-commerce__summary-line"><span>Delivery</span><span>{!quoteReady ? "Checking coverage…" : quote.shippingVersion==null ? "Seller setup required" : quote.deliveryCharge == null ? "Enter city" : money.format(quote.deliveryCharge)}</span></div>
          <div className="trove-commerce__summary-line trove-commerce__total"><span>Total</span><strong>{money.format(quote.total)}</strong></div>
          {quote.processingMinDays != null && quote.transitMinDays != null && <p className="trove-commerce__fineprint">Estimated delivery after order acceptance: {quote.processingMinDays + quote.transitMinDays}–{(quote.processingMaxDays ?? 0) + (quote.transitMaxDays ?? 0)} calendar days. COD starts when placed; Safepay starts after verified payment.</p>}
          {missingDelivery ? <div className="trove-commerce__notice" role="status"><strong>Delivery is not available from this seller yet</strong><p>The seller must save delivery coverage, timing and charges before an order or Safepay payment can begin. Your cart is still saved.</p><Link href="/new-products/cart">Review cart</Link></div> : quote.warning && quoteReady && <p className="trove-commerce__error" role="status">{quote.warning}</p>}
          <button className="button button--primary" type="submit" disabled={!canSubmit}>{busy ? "Placing order…" : !quoteReady ? "Checking delivery…" : !quote.eligible ? "Checkout unavailable" : method === "cod" ? "Place COD order" : "Continue to Safepay Sandbox"}</button>
          <p className="trove-commerce__fineprint">A Safepay return page does not confirm payment. Your order updates only after server verification.</p>
        </aside>
      </form>}
  </main></PublicShell>;
}
