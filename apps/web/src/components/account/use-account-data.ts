"use client";
import {useCallback,useEffect,useState} from "react";
import {useRouter} from "next/navigation";
import {authSessionEvent,readAuthSession} from "@/lib/auth";
import {accountChanged,accountRequest} from "@/services/account-api";
import {useAccountIdentityGuard} from "./use-account-identity-guard";

/** Bound session lookup as well as HTTP; navigation cancellation stays silent. */
export async function loadAccountPageData<T>(path:string,signal:AbortSignal,timeoutMs=25000):Promise<T|null>{
 const request=new AbortController();
 let timer:ReturnType<typeof setTimeout>|undefined,onAbort=()=>{};
 const interrupted=new Promise<never>((_resolve,reject)=>{
  onAbort=()=>{request.abort();reject(new DOMException("Account request cancelled","AbortError"))};
  if(signal.aborted){onAbort();return}
  signal.addEventListener("abort",onAbort,{once:true});
  timer=setTimeout(()=>{request.abort();reject(new Error("Account information took too long to load. Please retry."))},timeoutMs);
 });
 try{return await Promise.race([interrupted,(async()=>{
  const session=await readAuthSession();
  if(request.signal.aborted)throw new DOMException("Account request cancelled","AbortError");
  return session?accountRequest<T>(path,{signal:request.signal}):null;
 })()])}finally{clearTimeout(timer);signal.removeEventListener("abort",onAbort);request.abort()}
}

export function useAccountData<T>(path:string,next:string){
 const router=useRouter(),[data,setData]=useState<T|null>(null),[loading,setLoading]=useState(true),[error,setError]=useState(""),[revision,setRevision]=useState(0);
 const retry=useCallback(()=>setRevision(n=>n+1),[]);
 useAccountIdentityGuard(()=>{setData(null);setLoading(true)});
 useEffect(()=>{const controller=new AbortController();
  queueMicrotask(()=>{if(controller.signal.aborted)return;setLoading(true);setData(null);setError("");void (async()=>{try{const value=await loadAccountPageData<T>(path,controller.signal);if(controller.signal.aborted)return;if(value===null){router.replace(`/auth/login?next=${encodeURIComponent(next)}`);return}setData(value)}catch(cause){if(!controller.signal.aborted)setError(cause instanceof Error?cause.message:"Account information is unavailable.")}finally{if(!controller.signal.aborted)setLoading(false)}})();});
  return()=>controller.abort();
 },[path,next,router,revision]);
 useEffect(()=>{const change=()=>{setData(null);retry()};window.addEventListener(authSessionEvent,change);window.addEventListener(accountChanged,change);window.addEventListener("focus",retry);
  const channel=typeof BroadcastChannel!=="undefined"?new BroadcastChannel(accountChanged):null;if(channel)channel.onmessage=change;
  return()=>{window.removeEventListener(authSessionEvent,change);window.removeEventListener(accountChanged,change);window.removeEventListener("focus",retry);channel?.close()};
 },[retry]);return {data,loading,error,retry};
}
