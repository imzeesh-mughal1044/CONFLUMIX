"use client";

import {engagementAttributes} from "@/services/engagement-tracking";
import {useState} from "react";
import Image from "next/image";
import { canOptimizePublicMedia } from "@/lib/public-media-optimization";
import {GeographicLink as Link} from "@/components/system/geographic-link";
import {SellerIdentity} from "@/components/public/seller-identity";
import { Icon } from "@/components/public/icons";
import { SaveItemButton } from "@/components/account/save-item-button";
import type { ReuseListing } from "@/types/reuse";

const money = new Intl.NumberFormat("en-PK", { style: "currency", currency: "PKR", maximumFractionDigits: 0 });

export function ReuseCard({ listing, eagerImage = false }: { listing: ReuseListing; eagerImage?: boolean }) {
  const [failedSource,setFailedSource]=useState<string|null>(null);
  return <article {...engagementAttributes("reuse_listing",listing.id,`/reuse/${listing.id}`)} className="reuse-card">
    <Link className="reuse-card__image" href={`/reuse/${listing.id}`} aria-label={`View ${listing.title}`}>
      {listing.image&&failedSource!==listing.image ? <Image src={listing.image} alt={listing.title} fill loading={eagerImage?"eager":"lazy"} fetchPriority={eagerImage?"high":"auto"} onError={()=>setFailedSource(listing.image??null)} sizes="(max-width: 767px) 50vw, 240px" unoptimized={!listing.demo && !canOptimizePublicMedia(listing.image)}/> : <span><Icon name="package" size={34}/><small>Image unavailable</small></span>}
      {listing.demo && <b>Demo</b>}
    </Link>
    <div className="reuse-card__body">
      <div className="reuse-card__meta"><span>{listing.sellerPathway === "personal" ? "Community Listing" : "Professional Seller"}</span><span>{listing.condition}</span></div>
      <h3><Link href={`/reuse/${listing.id}`}>{listing.title}</Link></h3>
      <div className="reuse-card__price"><strong>{money.format(listing.askingPrice)}</strong>{listing.previousAskingPrice && <del>{money.format(listing.previousAskingPrice)}</del>}</div>
      <p>{listing.category} · {listing.negotiable?"Negotiable":"Fixed price"}</p><p>{listing.locality} · {listing.sellerType} · {listing.availability}</p>
      <SellerIdentity name={listing.sellerName} href={listing.sellerUserId?`/users/${listing.sellerUserId}`:undefined} logo={listing.sellerPhotoUrl??(listing.storeId?`${process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/,"")??""}/api/stores/${listing.storeId}/logo`:undefined)}/>
      {listing.quantity!=null&&<p>{listing.quantity>0?`${listing.quantity} available`:"Currently unavailable"}</p>}
      <SaveItemButton mode="reuse" itemId={listing.id} returnPath={`/reuse/${listing.id}`}/>
    </div>
  </article>;
}
