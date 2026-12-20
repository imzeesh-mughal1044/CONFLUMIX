"use client";
import {ThemeSelect} from "@/components/system/theme-select";

import Link from "next/link";
import { getUserProfile } from "@/services/account-profile";
import { useEffect, useRef, useState, type FormEvent } from "react";
import { useRouter } from "next/navigation";
import { PublicShell } from "@/components/public/public-shell";
import { listSavedAddresses, saveAddress, type SavedAddress } from "@/services/trove-commerce-api";
import { getReuseCheckoutQuote, placeReuseOrder, type ReuseQuote } from "@/services/reuse-commerce-api";

const money=new Intl.NumberFormat("en-PK",{style:"currency",currency:"PKR"});
const localTime=new Intl.DateTimeFormat("en-PK",{dateStyle:"medium",timeStyle:"short",timeZone:"Asia/Karachi"});

export function ReuseCheckoutPage({reservationId,listingId,quantity=1}:{reservationId:string;listingId:string;quantity?:number}){
  const router=useRouter();
  const direct=Boolean(listingId&&!reservationId);
  const checkoutId=direct?listingId:reservationId;
  const [quote,setQuote]=useState<ReuseQuote|null>(null);
  const [loading,setLoading]=useState(true);
  const [busy,setBusy]=useState(false);
  const [error,setError]=useState("");
  const [city,setCity]=useState("");
  const [quotedCity,setQuotedCity]=useState("");
  const [quotedFulfillment,setQuotedFulfillment]=useState<"delivery"|"local_collection"|null>(null);
  const fulfillment="delivery" as const;
  const [method,setMethod]=useState<"cod"|"safepay_sandbox">("cod");
  const [name,setName]=useState("");const [email,setEmail]=useState("");const [phone,setPhone]=useState("");
  const [street,setStreet]=useState("");const [area,setArea]=useState("");const [province,setProvince]=useState("");
  const [postal,setPostal]=useState("");const [landmark,setLandmark]=useState("");const [instructions,setInstructions]=useState("");
  const [addresses,setAddresses]=useState<SavedAddress[]>([]);const [saveForLater,setSaveForLater]=useState(false);
  const [now,setNow]=useState(0);
  const key=useRef<string|null>(null);
  useEffect(()=>{void getUserProfile().then(value=>{setName(current=>current||value.fullName);setEmail(current=>current||value.email);setPhone(current=>current||value.phone);}).catch(()=>{});
    void listSavedAddresses().then(value=>setAddresses(value.items)).catch(()=>{});
    const timer=window.setInterval(()=>setNow(Date.now()),1000);return()=>window.clearInterval(timer);
  },[]);
  useEffect(()=>{
    if(!checkoutId)return;
    let live=true;const timer=window.setTimeout(()=>{
      void getReuseCheckoutQuote(checkoutId,city.trim(),fulfillment,direct,quantity).then(value=>{
        if(live){
          setQuote(value);setQuotedCity(city.trim());setQuotedFulfillment(fulfillment);setError("");
          setMethod(current=>value.paymentMethods.includes(current)?current:
            value.paymentMethods.includes("cod")?"cod":
            value.paymentMethods.includes("safepay_sandbox")?"safepay_sandbox":"cod");}
      }).catch(cause=>{if(!live)return;
        if((cause as {status?:number}).status===401)router.replace(`/auth/login?next=${encodeURIComponent(`/reuse/checkout?${direct?"listingId":"reservationId"}=${checkoutId}`)}`);
        else setError(cause instanceof Error?cause.message:"Checkout quote could not be loaded.");
      }).finally(()=>{if(live)setLoading(false)});
    },250);return()=>{live=false;window.clearTimeout(timer)};
  },[checkoutId,direct,quantity,city,fulfillment,router]);
  function chooseAddress(id:string){const address=addresses.find(entry=>entry.id===id);if(!address)return;
    setName(address.recipientName??"");setEmail(address.contactEmail??"");setPhone(address.contactPhone??"");
    setStreet(address.line1);setArea(address.area??"");setCity(address.city??"");setProvince(address.province??"");
    setPostal(address.postalCode??"");setLandmark(address.landmark??"");setInstructions(address.deliveryInstructions??"");}
  async function submit(event:FormEvent<HTMLFormElement>){event.preventDefault();
    if(!quote?.eligible||busy||quotedCity!==city.trim()||quotedFulfillment!==fulfillment||!quote.paymentMethods.includes(method))return;
    setBusy(true);setError("");key.current??=crypto.randomUUID();
    try{
      const order=await placeReuseOrder({checkoutKey:key.current,...(direct?{listingId,quantity}:{reservationId}),expectedTotal:quote.total,
        fulfillment,paymentMethod:method,shippingVersion:quote.shippingVersion,
        recipientName:name.trim(),contactEmail:email.trim(),contactPhone:phone.trim(),
        addressLine1:street.trim(),area:area.trim(),city:city.trim(),province,country:"Pakistan",
        postalCode:postal.trim(),landmark:landmark.trim(),deliveryInstructions:instructions.trim()});
      if(saveForLater)try{
        await saveAddress({label:"Delivery address",recipientName:name.trim(),contactEmail:email.trim(),
          contactPhone:phone.trim(),line1:street.trim(),area:area.trim(),city:city.trim(),province,
          country:"Pakistan",postalCode:postal.trim(),landmark:landmark.trim(),
          deliveryInstructions:instructions.trim(),isDefault:addresses.length===0});
      }catch{/* The order succeeded; address saving cannot start a second checkout. */}
      if(order.checkoutUrl){window.location.assign(order.checkoutUrl);return;}
      router.push(`/reuse/checkout/result/${order.orderId}`);
    }catch(cause){setError(cause instanceof Error?cause.message:"Order could not be placed.");
      if((cause as {status?:number}).status===409){key.current=null;
        void getReuseCheckoutQuote(checkoutId,city.trim(),fulfillment,direct,quantity).then(setQuote).catch(()=>{});}}
    finally{setBusy(false);}}
  const seconds=quote?.expiresAt?Math.max(0,Math.ceil((new Date(quote.expiresAt).getTime()-now)/1000)):0;
  const remaining=`${Math.floor(seconds/3600)}h ${Math.floor(seconds%3600/60)}m`;
  const ready=quote?.eligible&&quotedCity===city.trim()&&quotedFulfillment===fulfillment&&(direct||seconds>0)&&quote.paymentMethods.includes(method);
  return <PublicShell><main className="page-container trove-commerce">
    <nav className="product-breadcrumb" aria-label="Breadcrumb"><Link href="/reuse">RELAY</Link><span>›</span><Link href="/cart">Cart</Link><span>›</span><span aria-current="page">Checkout</span></nav>
    <div className="trove-commerce__heading"><p className="section-kicker">RELAY purchase</p><h1>Checkout</h1>
      <p>Review the current price, condition, fulfillment and payment before placing an order.</p></div>
    {error&&<p className="trove-commerce__error" role="alert">{error}</p>}
    {!checkoutId?<p className="trove-commerce__error">Choose a listing or reservation to check out.</p>:
    loading&&!quote?<p role="status">Loading your reservation and current delivery options…</p>:
    !quote?<Link href="/reuse/reservations">View your reservations</Link>:
    <form className="trove-commerce__grid" onSubmit={event=>void submit(event)}>
      <div className="trove-commerce__stack">
        <section className="trove-commerce__panel"><h2>{direct?"Item for purchase":"Item and reservation"}</h2>
          <p><Link href={`/reuse/${quote.listingId}`}>{quote.title}</Link> · {quote.condition} · Quantity {quote.quantity}</p>
          {direct?<p role="status">Reviewing checkout does not reserve this item. Availability and price are checked again when you confirm the order.</p>:<>
            <p>Reserved until <time dateTime={quote.expiresAt!}>{localTime.format(new Date(quote.expiresAt!))} PKT</time></p>
            <p role="status">Time remaining: {remaining}. The server enforces the deadline.</p>
            <Link href={`/reuse/reservations/${quote.reservationId}`}>View, renew or cancel this reservation</Link></>}
        </section>
        <fieldset className="trove-commerce__panel"><legend>Payment method</legend>
          {quotedFulfillment!==fulfillment?<p role="status">Loading payment options for this fulfillment method…</p>:
          quote.paymentMethods.length===0?<p role="status">This seller has not enabled COD or Safepay for this listing. Checkout becomes available after the seller completes delivery and payment setup.</p>:
          quote.paymentMethods.filter((value):value is "cod"|"safepay_sandbox"=>value!=="cash_handover").map(value=><label className="trove-commerce__option" key={value}>
            <input type="radio" name="payment" checked={method===value} onChange={()=>setMethod(value)}/>
            <span><strong>{value==="cod"?"Cash on Delivery":"Safepay Sandbox"}</strong>
              <small>{value==="safepay_sandbox"?"Test payment on Safepay's hosted page. A redirect is not payment proof.":"Offline cash is recorded by the seller after completion."}</small></span>
          </label>)}
        </fieldset>
        <section className="trove-commerce__panel"><h2>Fulfillment</h2>
          {quote.availableFulfillmentMethods.includes("delivery")?<p>Seller delivery or courier</p>:<p role="status">This listing has no seller delivery option yet.</p>}
          {addresses.length>0&&<label>Use a saved address<ThemeSelect defaultValue="" onChange={event=>chooseAddress(event.target.value)}>
            <option value="">Enter a different address</option>{addresses.map(address=><option key={address.id} value={address.id}>{address.label||"Saved address"} · {address.city||address.line1}</option>)}
          </ThemeSelect></label>}
          <div className="trove-commerce__fields">
            <label>Recipient name<input required maxLength={120} value={name} autoComplete="name" onChange={event=>setName(event.target.value)}/></label>
            <label>Email<input required type="email" maxLength={254} value={email} autoComplete="email" onChange={event=>setEmail(event.target.value)}/></label>
            <label>Phone<input required type="tel" maxLength={24} value={phone} autoComplete="tel" onChange={event=>setPhone(event.target.value)}/></label>
            <>
              <label>House/building and street<input required maxLength={160} value={street} onChange={event=>setStreet(event.target.value)}/></label>
              <label>Area or village<input required maxLength={120} value={area} onChange={event=>setArea(event.target.value)}/></label>
              <label>City<input required maxLength={100} value={city} onChange={event=>setCity(event.target.value)}/></label>
              <label>Province or territory<ThemeSelect required value={province} onChange={event=>setProvince(event.target.value)}>
                <option value="">Select region</option>{["Punjab","Sindh","Khyber Pakhtunkhwa","Balochistan","Islamabad Capital Territory","Azad Jammu and Kashmir","Gilgit-Baltistan"].map(region=><option key={region}>{region}</option>)}
              </ThemeSelect></label>
              <label>Country<input readOnly value="Pakistan"/></label>
              <label>Postal code (optional)<input maxLength={20} value={postal} onChange={event=>setPostal(event.target.value)}/></label>
              <label>Landmark (optional)<input maxLength={160} value={landmark} onChange={event=>setLandmark(event.target.value)}/></label>
              <label className="trove-commerce__fields-wide">Delivery instructions (optional)<textarea maxLength={500} value={instructions} onChange={event=>setInstructions(event.target.value)}/></label>
            </>
          </div>
          <label className="trove-checkout__save"><input type="checkbox" checked={saveForLater} onChange={event=>setSaveForLater(event.target.checked)}/>Save address for later</label>
        </section>
      </div>
      <aside className="trove-commerce__panel"><h2>Order review</h2>
        <div className="trove-commerce__summary-line"><span>Original asking price</span><span>{money.format(quote.originalAskingPrice)}</span></div>
        <div className="trove-commerce__summary-line"><span>{quote.price!==quote.originalAskingPrice?"Agreed price":"Listed price"} × {quote.quantity}</span><strong>{money.format(quote.price*quote.quantity)}</strong></div>
        <div className="trove-commerce__summary-line"><span>Delivery</span><span>{money.format(quote.deliveryCharge)}</span></div>
        <div className="trove-commerce__summary-line trove-commerce__total"><span>Final total</span><strong>{money.format(quote.total)}</strong></div>
        {quote.warning&&<p className="trove-commerce__error" role="status">{quote.warning}</p>}
        {quotedCity!==city.trim()&&<p role="status">Updating the delivery quote for this city…</p>}
        {quote.processingMinDays!==null&&quote.transitMinDays!==null&&<p>Estimated delivery: {quote.processingMinDays+quote.transitMinDays}–{(quote.processingMaxDays??0)+(quote.transitMaxDays??0)} days after the applicable order/payment step.</p>}
        <button className="button button--primary" type="submit" disabled={!ready||busy}>{busy?"Placing order…":ready?"Confirm RELAY order":"Checkout unavailable"}</button>
      </aside>
    </form>}
  </main></PublicShell>;
}
