"use client";

import {useEffect,useId,useRef,useState,type FormEvent,type ReactNode} from "react";
import "./haven-participation-dialog.css";

type Props={title:string;organization:string;needTitle:string;price:string;maximum:number;enabled:boolean;summary:ReactNode;onBack:()=>void;onConfirm:(quantity:number)=>Promise<void>};

export function HavenParticipationDialog({title,organization,needTitle,price,maximum,enabled,summary,onBack,onConfirm}:Props){
 const dialog=useRef<HTMLDialogElement>(null),submitting=useRef(false),heading=useId(),help=useId();
 const[quantity,setQuantity]=useState(String(maximum)),[consent,setConsent]=useState(false),[busy,setBusy]=useState(false),[error,setError]=useState("");
 useEffect(()=>{dialog.current?.showModal();},[]);
 async function submit(event:FormEvent<HTMLFormElement>){
  event.preventDefault();if(submitting.current||!consent)return;
  const cap=Number(quantity);
  if(enabled===false&&(!Number.isInteger(cap)||cap<1||cap>maximum)){setError(`Enter a whole number between 1 and ${maximum}.`);return;}
  submitting.current=true;setBusy(true);setError("");
  try{await onConfirm(enabled?1:cap);}catch(e){setError(e instanceof Error?e.message:"We couldn’t update participation. Please try again.");}finally{submitting.current=false;setBusy(false);}
 }
 return <dialog ref={dialog} className="haven-panel haven-participation-dialog" aria-labelledby={heading} aria-describedby={help} onCancel={event=>{if(submitting.current)event.preventDefault();else onBack();}}>
  <form onSubmit={event=>void submit(event)} aria-busy={busy}>
   <header><p className="section-kicker">Seller participation</p><h2 id={heading}>{enabled?"Disable sponsored purchases":"Enable sponsored purchases"}</h2><p id={help}>{enabled?"Stop accepting new sponsored purchases for this opportunity.":"Let independent sponsors purchase eligible items for this organization."}</p></header>
   <section className="haven-participation-product" aria-label="Product and recipient"><h3>{title}</h3><p>{organization}</p><p>{needTitle}</p><dl><dt>Listing price</dt><dd>{price}</dd></dl>{summary}</section>
   {!enabled&&<label className="haven-participation-quantity">Eligible quantity cap<input type="number" min={1} max={maximum} step={1} required value={quantity} disabled={busy} onChange={e=>setQuantity(e.target.value)} aria-describedby={`${help}-quantity`}/><small id={`${help}-quantity`}>Up to {maximum} units, based on available stock and the remaining need.</small></label>}
   <label className="haven-participation-consent"><input type="checkbox" checked={consent} disabled={busy} onChange={e=>setConsent(e.target.checked)}/><span>I explicitly confirm this seller participation change. It does not create a sale, donation, payment or stock reservation.</span></label>
   {error&&<p className="haven-participation-error" role="alert">{error}</p>}
   <footer><button className="button button--secondary" type="button" disabled={busy} onClick={onBack}>Back</button><button className="button button--primary" type="submit" disabled={busy||!consent||(!enabled&&maximum<1)}>{busy&&<span className="haven-participation-spinner" aria-hidden="true"/>}{busy?"Saving participation…":"Confirm participation"}</button></footer>
  </form>
 </dialog>;
}
