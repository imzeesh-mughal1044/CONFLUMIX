"use client";
import {engagementAttributes} from "@/services/engagement-tracking";

import Image from "next/image";
import { canOptimizePublicMedia } from "@/lib/public-media-optimization";
import {useState} from "react";
import {SaveItemButton} from "@/components/account/save-item-button";
import Link from "next/link";
import { modeMeta } from "@/data/marketplace";
import type { MarketplaceListing } from "@/types/marketplace";
import { SellerIdentity } from "./seller-identity";
import { Icon } from "./icons";

const money = new Intl.NumberFormat("en-PK", { style: "currency", currency: "PKR", maximumFractionDigits: 0 });

function primaryMeta(item: MarketplaceListing) {
  if(item.mode==="new-products"&&item.hasVariants)return item.variantPriceFrom==null?"See option prices":`From ${money.format(item.variantPriceFrom)}`;
  if (item.mode === "new-products") return item.price==null?"Price not recorded":money.format(item.price);
  if (item.mode === "reuse") return `${item.price==null?"Price not recorded":money.format(item.price)} · ${item.condition.replaceAll("_"," ")}`;
  if (item.mode === "tasks") return item.budget==null?"Budget not recorded":`${money.format(item.budget)} budget`;
  return `${item.kind === "offer" ? "Resource offered" : "Community need"} · ${item.quantity}`;
}

export function ListingCard({ item }: { item: MarketplaceListing; onOpen?: (item: MarketplaceListing) => void }) {
 const [failedSource,setFailedSource]=useState<string|null>(null);
 const href=item.href;
 if(!href)return null;
 return <article {...engagementAttributes(item.mode==="new-products"?"product":item.mode==="reuse"?"reuse_listing":item.mode==="tasks"?"task":item.kind==="need"?"need":"resource",item.id,href)} className={`listing-card listing-card--${item.mode}`}>
  <Link href={href} className={`listing-visual visual--${item.visual}`} aria-label={item.title}>{item.image&&failedSource!==item.image?<Image src={item.image} alt={item.title} fill unoptimized={!canOptimizePublicMedia(item.image)} onError={()=>setFailedSource(item.image??null)} sizes="(max-width:767px) 50vw,25vw"/>:<><span aria-hidden="true">{item.category.slice(0,1)}</span><small>{modeMeta[item.mode].short}</small></>}</Link>
  <div className="listing-card__body"><div className="listing-card__top"><span className="mode-badge">{modeMeta[item.mode].short}</span><span className="listing-status">{item.status.replaceAll("_"," ")}</span></div>
   <h3><Link href={href}>{item.title}</Link></h3><p className="listing-primary">{primaryMeta(item)}</p>
   {item.mode!=="donations"&&!item.hasVariants&&item.availableQuantity!=null&&<p>{item.availableQuantity>0?`${item.availableQuantity} available`:"Out of stock"}</p>}
   <p className="listing-description">{item.description}</p>
   {item.mode==="donations"?<p>{item.organization}</p>:item.mode==="tasks"?<><p>{item.skill}</p><p>Publisher: {item.publisher??"Public name unavailable"}</p>{item.deadline&&<p>Deadline: {new Intl.DateTimeFormat("en-PK",{dateStyle:"medium"}).format(new Date(item.deadline))}</p>}</>:<SellerIdentity name={item.seller} href={item.sellerHref??undefined} logo={item.sellerLogo??undefined}/>}

   {item.ratingCount!=null&&<p>{item.ratingCount?`? ${item.ratingAverage} (${item.ratingCount} reviews)`:"No reviews yet"}</p>}
   {(item.mode==="new-products"||item.mode==="reuse")&&<SaveItemButton mode={item.mode} itemId={item.id} returnPath={href}/>}
   {item.distanceKm!=null&&<p className="listing-location-distance" title="Approximate straight-line distance between recorded settlement points, not addresses or travel routes.">Approx. {item.distanceKm.toLocaleString("en-PK",{maximumFractionDigits:1})} km between location points</p>}
   <div className="listing-footer"><span><Icon name="pin" size={15}/>{item.locality||"Location not specified"}</span></div>
  </div>
 </article>;
}

