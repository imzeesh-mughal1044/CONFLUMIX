"use client";
import {useEffect,useState} from "react";
import {readAuthProfile,type AuthSession} from "@/lib/auth";
import {getActiveSellerMarketplaces} from "@/lib/seller-api";
import {getHavenOrganization} from "@/services/haven-organization";
import {accountChanged} from "@/services/account-api";
import {eligibleWorkspaceLinks} from "@/services/shared-navigation";
import type {ForgeNavigationState} from "@/services/forge-navigation-policy";

export function useWorkspaceNavigation(session:AuthSession|null,authReady:boolean,forge:ForgeNavigationState){
 const [snapshot,setSnapshot]=useState<{session:AuthSession;sellerModes:string[];organization:boolean;error:boolean}|null>(null);
 const [revision,setRevision]=useState(0);
 useEffect(()=>{
  if(!authReady||!session)return;let active=true;let sequence=0;let controller:AbortController|undefined;
  const load=async()=>{const current=++sequence;controller?.abort();controller=new AbortController();
   const results=await Promise.allSettled([
    readAuthProfile().then(profile=>profile?.status==='active'&&profile.sellerAccess.hasSellerWorkspace?getActiveSellerMarketplaces():[]),
    getHavenOrganization(controller.signal),
   ]);
   if(!active||current!==sequence)return;
   setSnapshot({session,sellerModes:results[0].status==='fulfilled'?results[0].value:[],
    organization:results[1].status==='fulfilled'&&results[1].value.eligible===true,
    error:results.some(r=>r.status==='rejected')});
  };
  void load();window.addEventListener('focus',load);window.addEventListener(accountChanged,load);
  const channel=typeof BroadcastChannel!=='undefined'?new BroadcastChannel(accountChanged):null;if(channel)channel.onmessage=()=>void load();
  return()=>{active=false;sequence++;controller?.abort();window.removeEventListener('focus',load);window.removeEventListener(accountChanged,load);channel?.close()};
 },[session,authReady,revision]);
 const current=session&&snapshot?.session===session?snapshot:null;
 return {links:session?eligibleWorkspaceLinks({sellerModes:current?.sellerModes??[],organization:current?.organization??false,
   publisher:forge.status==='ready'&&forge.publisher,solver:forge.status==='ready'&&forge.solver}):[],
  loading:Boolean(session&&(!authReady||!current||forge.status==='loading')),
  error:Boolean(session&&(current?.error||forge.status==='error')),retry:()=>setRevision(v=>v+1)};
}
