"use client";
import Link from "next/link";
import {useEffect,useState,type ReactNode} from "react";
import {usePathname} from "next/navigation";
import {getAuthClient} from "@/lib/auth";
import type {AuthChangeEvent,Session} from "@supabase/supabase-js";
export function HavenAccountBoundary({children}:{children:ReactNode}){
 const[account,setAccount]=useState<string|null|undefined>(undefined);const path=usePathname();
 useEffect(()=>{let active=true,revision=0;const initial=revision;const client=getAuthClient();void client.auth.getSession().then(({data}:{data:{session:Session|null}})=>{if(active&&revision===initial)setAccount(data.session?.user.id??null);});const {data}=client.auth.onAuthStateChange((_event:AuthChangeEvent,session:Session|null)=>{revision++;if(active)setAccount(session?.user.id??null);});return()=>{active=false;data.subscription.unsubscribe();};},[]);
 if(account===undefined)return <main className="page-container"><p role="status">Loading your account…</p></main>;
 if(account===null)return <main className="page-container"><h1>Sign in to continue</h1><p>Your contribution activity is private.</p><Link className="button button--primary" href={`/auth/login?next=${encodeURIComponent(path)}`}>Sign in</Link></main>;
 return <div key={account}>{children}</div>;
}
