"use client";
import {ThemeSelect} from "@/components/system/theme-select";
import Link from "next/link";
import { useEffect,useState,type FormEvent } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { commerceRequest,getTroveShipping,listTroveShippingCities,saveTroveShipping,type ShippingPolicy } from "@/services/trove-commerce-api";

type Form={method:"seller_delivery"|"courier";coverage:"city"|"selected_cities"|"pakistan";
 selectedCityIds:string[];processingMinDays:number;processingMaxDays:number;
 transitMinDays:number;transitMaxDays:number;deliveryCharge:number;freeDelivery:boolean;version:number};
const empty:Form={method:"seller_delivery",coverage:"pakistan",selectedCityIds:[],
 processingMinDays:1,processingMaxDays:2,transitMinDays:2,transitMaxDays:5,
 deliveryCharge:0,freeDelivery:true,version:0};
export function TroveShippingPage({marketplace="trove"}:{marketplace?:"trove"|"reuse"}){
 const reuse=marketplace==="reuse";
 const savePolicy=(value:Required<Omit<ShippingPolicy,"configured">>)=>reuse?
   commerceRequest<{version:number}>("/api/seller/reuse/shipping",{method:"PUT",body:JSON.stringify(value)}):saveTroveShipping(value);
 const [form,setForm]=useState<Form>(empty),[cities,setCities]=useState<{id:string;name:string}[]>([]);
 const [loading,setLoading]=useState(true),[busy,setBusy]=useState(false),[error,setError]=useState("");
 const [configured,setConfigured]=useState(false);
 const [notice,setNotice]=useState("");
 useEffect(()=>{let live=true;Promise.all(marketplace==="reuse"?[
   commerceRequest<ShippingPolicy>("/api/seller/reuse/shipping"),
   commerceRequest<{id:string;name:string}[]>("/api/seller/reuse/shipping/cities")]:[
   getTroveShipping(),listTroveShippingCities()])
   .then(([value,options])=>{if(!live)return;setCities(options);setConfigured(value.configured);if(value.configured)setForm({
     method:value.method??"seller_delivery",coverage:value.coverage??"pakistan",
     selectedCityIds:value.selectedCityIds??[],processingMinDays:value.processingMinDays??1,
     processingMaxDays:value.processingMaxDays??2,transitMinDays:value.transitMinDays??2,
     transitMaxDays:value.transitMaxDays??5,deliveryCharge:value.deliveryCharge??0,
     freeDelivery:value.freeDelivery??false,version:value.version??0});})
   .catch(cause=>{if(live)setError(cause instanceof Error?cause.message:"Shipping settings unavailable.");})
   .finally(()=>{if(live)setLoading(false)});return()=>{live=false}},[marketplace]);
 const set=<K extends keyof Form>(key:K,value:Form[K])=>setForm(current=>({...current,[key]:value}));
 async function submit(event:FormEvent<HTMLFormElement>){
   event.preventDefault();if(busy)return;setBusy(true);setError("");setNotice("");
   try{const result=await savePolicy({...form,deliveryCharge:form.freeDelivery?0:form.deliveryCharge});
     set("version",result.version);setConfigured(true);setNotice("Delivery settings saved. New checkout quotes use these terms.");}
   catch(cause){setError(cause instanceof Error?cause.message:"Could not save shipping settings.");}
   finally{setBusy(false)}
 }
 return <PublicShell><main className="page-container shipping-page">
   <header className="shipping-page__hero"><div><Link href={reuse?"/dashboard/reuse":"/dashboard/new-products"}>← Seller dashboard</Link>
     <p className="section-kicker">{reuse?"RELAY":"TROVE"} Seller Center</p><h1>Shipping &amp; Fulfillment</h1>
     <p>Set honest delivery commitments for new orders. Existing order snapshots stay as recorded.</p></div></header>
   {error&&<p className="trove-commerce__error" role="alert">{error}</p>}
   {notice&&<p className="management-result" role="status">{notice}</p>}
   {!loading&&!configured&&<p className="trove-commerce__error" role="status">Delivery is not configured. Buyers cannot place an order until you save accurate coverage, timing and charges below. The form values are examples only.</p>}
   {loading?<p role="status">Loading delivery settings…</p>:<form onSubmit={event=>void submit(event)} className="shipping-page__form">
     <section className="order-panel"><h2>Delivery method and coverage</h2>
       <label>Method<ThemeSelect value={form.method} onChange={e=>set("method",e.target.value as Form["method"])}>
         <option value="seller_delivery">Seller managed delivery</option><option value="courier">Third-party courier (manual updates)</option>
       </ThemeSelect></label>
       <label>Coverage<ThemeSelect value={form.coverage} onChange={e=>set("coverage",e.target.value as Form["coverage"])}>
         <option value="city">Within store city</option><option value="selected_cities">Selected cities</option>
         <option value="pakistan">Nationwide in Pakistan</option>
       </ThemeSelect></label>
       {form.coverage==="selected_cities"&&<fieldset><legend>Covered cities</legend>
         {cities.map(city=><label className="shipping-page__check" key={city.id}>
           <input type="checkbox" checked={form.selectedCityIds.includes(city.id)}
             onChange={e=>set("selectedCityIds",e.target.checked?[...form.selectedCityIds,city.id]:
               form.selectedCityIds.filter(id=>id!==city.id))}/>{city.name}</label>)}</fieldset>}
     </section>
     <section className="order-panel"><h2>Processing and transit</h2><p>Calendar days from COD placement or verified digital payment.</p>
       <div className="shipping-page__two">
         <label>Minimum processing days<input type="number" min={0} max={30} required value={form.processingMinDays} onChange={e=>set("processingMinDays",Number(e.target.value))}/></label>
         <label>Maximum processing days<input type="number" min={0} max={30} required value={form.processingMaxDays} onChange={e=>set("processingMaxDays",Number(e.target.value))}/></label>
         <label>Minimum transit days<input type="number" min={0} max={45} required value={form.transitMinDays} onChange={e=>set("transitMinDays",Number(e.target.value))}/></label>
         <label>Maximum transit days<input type="number" min={0} max={45} required value={form.transitMaxDays} onChange={e=>set("transitMaxDays",Number(e.target.value))}/></label>
       </div>
       <p>Current range: {form.processingMinDays+form.transitMinDays}–{form.processingMaxDays+form.transitMaxDays} calendar days.</p>
     </section>
     <section className="order-panel"><h2>Delivery charge</h2>
       <label className="shipping-page__check"><input type="checkbox" checked={form.freeDelivery}
         onChange={e=>set("freeDelivery",e.target.checked)}/>Offer free delivery</label>
       {!form.freeDelivery&&<label>Charge in PKR<input type="number" min={0} max={100000} step=".01"
         required value={form.deliveryCharge} onChange={e=>set("deliveryCharge",Number(e.target.value))}/></label>}
       <p>The checkout API adds this charge to the current product total before payment.</p>
     </section>
     <button className="button button--primary" type="submit" disabled={busy}>{busy?"Saving…":"Save delivery settings"}</button>
   </form>}
 </main></PublicShell>;
}
