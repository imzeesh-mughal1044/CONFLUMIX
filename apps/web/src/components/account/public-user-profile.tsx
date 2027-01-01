"use client";
import {RatingStars} from "@/components/system/star-rating";
import Image from "next/image";
import Link from "next/link";
import {useEffect,useState} from "react";
import {getPublicUserProfile,type PublicProfile} from "@/services/account-profile";
import {accountApiBase,AccountApiError} from "@/services/account-api";
import {PublicShell} from "@/components/public/public-shell";

type Profile=PublicProfile&{listings:{id:string;mode:string;title:string;price:number}[]};
export function PublicUserProfile({userId}:{userId:string}){
 const [profile,setProfile]=useState<Profile|null>(null),[loading,setLoading]=useState(true),[error,setError]=useState("");
 useEffect(()=>{const controller=new AbortController();void getPublicUserProfile(userId,controller.signal).then(value=>{if(!controller.signal.aborted)setProfile(value as Profile)}).catch(cause=>{if(!controller.signal.aborted)setError(cause instanceof AccountApiError&&cause.status===404?"This public profile is unavailable or private.":"Public profile information could not be loaded. Please retry.")}).finally(()=>{if(!controller.signal.aborted)setLoading(false)});return()=>controller.abort()},[userId]);
 if(loading)return <PublicShell><div className="public-profile-state" role="status">Loading public profile?</div></PublicShell>;
 if(!profile)return <PublicShell><div className="public-profile-state"><p className="section-kicker">Public profile</p><h1>Profile unavailable</h1><p role="alert">{error}</p><Link className="button button--secondary" href="/marketplace">Return to Marketplace</Link></div></PublicShell>;
 const initials=profile.displayName.split(/\s+/).slice(0,2).map(part=>part[0]).join("").toUpperCase();
 return <PublicShell><main className="public-profile-page"><div className="page-container"><header className="public-profile-header"><div className="public-profile-avatar">{profile.hasPhoto?<Image src={`${accountApiBase}/api/users/${profile.accountId}/photo`} alt="" width={132} height={132} unoptimized/>:<span aria-hidden="true">{initials||"C"}</span>}</div><div><p className="section-kicker">Marketplace participant</p><h1>{profile.displayName}</h1><div className="public-profile-roles">{profile.stores.map(store=><span key={store.id}>{store.mode==='trove'?'TROVE':'RELAY'} seller</span>)}</div><p>{profile.bio||"No public description has been added."}</p>{profile.locality&&<small>{profile.locality}</small>}</div><div className="public-profile-actions"><Link className="button button--primary" href="#public-listings">View Listings</Link>{profile.stores.map(store=><Link key={store.id} href={`/stores/${store.id}`}>View {store.name}</Link>)}<Link href="/marketplace">Return to Marketplace</Link></div></header>
 {profile.ratings.length>0&&<section className="public-profile-summary" aria-label="Marketplace feedback">{profile.ratings.map(item=><div key={item.mode}>{item.mode==='forge'?<RatingStars value={Number(item.average)} count={item.count}/>:<strong>{Number(item.average).toFixed(1)} / 5</strong>}<span>{item.mode==='trove'?'TROVE product / purchase':item.mode==='reuse'?'RELAY product / purchase':item.mode==='forge'?'FORGE participant':'HAVEN'} feedback ? {item.count} ratings</span></div>)}</section>}
 <section className="public-listings" id="public-listings"><h2>Public listings</h2>{profile.listings.length?<div className="public-listing-grid">{profile.listings.map(item=><Link key={`${item.mode}:${item.id}`} href={`/${item.mode==='trove'?'new-products':'reuse'}/${item.id}`}><span>{item.mode==='trove'?'TROVE':'RELAY'}</span><h3>{item.title}</h3><strong>PKR {Number(item.price).toLocaleString('en-PK')}</strong></Link>)}</div>:<div className="dashboard-empty"><strong>No public listings</strong><p>No eligible public listings are currently available.</p></div>}</section></div></main></PublicShell>;
}
