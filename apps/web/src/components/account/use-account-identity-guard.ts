"use client";
import {useEffect,useRef} from "react";
import {getAuthClient} from "@/lib/auth";

/** Discard private forms immediately when the authenticated identity changes. */
export function useAccountIdentityGuard(clear:()=>void){
 const identity=useRef<string|null|undefined>(undefined);
 useEffect(()=>{
  const {data}=getAuthClient().auth.onAuthStateChange((_event:string,session:{user:{id:string}}|null)=>{
   const next=session?.user.id??null;
   if(identity.current!==undefined&&identity.current!==next){clear();window.location.reload()}
   identity.current=next;
  });return()=>data.subscription.unsubscribe();
 },[clear]);
}
