"use client";
import {useEffect,useId,useRef,useSyncExternalStore,type ReactNode} from "react";
import {usePathname} from "next/navigation";
import "./feedback.css";

type Request={kind:"confirm"|"prompt"|"message";message:string;initial:string;resolve:(value:string|boolean|null)=>void;key:string};
const queue:Request[]=[],listeners=new Set<()=>void>();
const emit=()=>listeners.forEach(fn=>fn());
function request(kind:Request['kind'],message:string,initial=""):Promise<string|boolean|null>{
 if(typeof window==="undefined")return Promise.resolve(kind==="confirm"?false:null);
 const key=kind+":"+message;
 // Repeated clicks must not queue a second consequential operation.
 if(queue.some(item=>item.key===key))return Promise.resolve(kind==="confirm"?false:null);
 return new Promise(resolve=>{queue.push({kind,message,initial,resolve,key});emit()});
}
export async function confirmAction(message:string){return await request("confirm",message)===true}
export async function promptAction(message:string,initial=""){const value=await request("prompt",message,initial);return typeof value==="string"?value:null}
export async function showMessage(message:string){await request("message",message)}
function finish(value:string|boolean|null){const next=queue.shift();next?.resolve(value);emit()}
function subscribe(fn:()=>void){listeners.add(fn);return()=>{listeners.delete(fn)}}
const snapshot=()=>queue[0]??null,serverSnapshot=()=>null;

export function FeedbackProvider({children}:{children:ReactNode}){
 const current=useSyncExternalStore(subscribe,snapshot,serverSnapshot),dialog=useRef<HTMLDialogElement>(null),input=useRef<HTMLInputElement>(null),cancel=useRef<HTMLButtonElement>(null),id=useId(),pathname=usePathname();
 useEffect(()=>{return()=>{while(queue.length)finish(null)}},[pathname]);
 useEffect(()=>{if(!current)return;const element=dialog.current;const prior=document.activeElement instanceof HTMLElement?document.activeElement:null;element?.showModal();if(current.kind==="prompt")input.current?.focus();else cancel.current?.focus();return()=>{element?.close();if(prior?.isConnected)prior.focus()}},[current]);
 const destructive=Boolean(current&&/^(remove|delete|discard|withdraw|cancel|reject|close|archive)\b/i.test(current.message));
 return <>{children}{current&&<dialog ref={dialog} className="shared-feedback-dialog" aria-labelledby={`${id}-title`} aria-describedby={`${id}-message`} onCancel={event=>{event.preventDefault();finish(current.kind==="confirm"?false:null)}}><form onSubmit={event=>{event.preventDefault();finish(current.kind==="prompt"?input.current?.value??"":true)}}><h2 id={`${id}-title`}>{current.kind==="confirm"?"Confirm action":current.kind==="prompt"?"Provide details":"CONFLUMIX"}</h2><p id={`${id}-message`}>{current.message}</p>{current.kind==="prompt"&&<label htmlFor={`${id}-value`}>Response<input key={current.key} ref={input} id={`${id}-value`} defaultValue={current.initial} maxLength={4000}/></label>}<footer>{current.kind!=="message"&&<button ref={cancel} type="button" className="button button--secondary" onClick={()=>finish(current.kind==="confirm"?false:null)}>Cancel</button>}<button ref={current.kind==="message"?cancel:undefined} type="submit" className={`button ${destructive?'shared-feedback-danger':'button--primary'}`}>{current.kind==="message"?"Close":current.kind==="confirm"?"Confirm action":"Continue"}</button></footer></form></dialog>}</>;
}

export function InlineFeedback({kind,children,id}:{kind:"success"|"error"|"warning"|"info";children:ReactNode;id?:string}){return <div id={id} className={`shared-feedback-inline shared-feedback-inline--${kind}`} role={kind==="error"?"alert":"status"}>{children}</div>}
