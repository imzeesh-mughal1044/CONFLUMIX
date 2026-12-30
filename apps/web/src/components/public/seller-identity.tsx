"use client";
import Image from "next/image";
import {GeographicLink as Link} from "@/components/system/geographic-link";
import {useState} from "react";
export function SellerIdentity({name,href,logo}:{name:string;href?:string;logo?:string}){
 const [failed,setFailed]=useState(false);
 const content=<><span className="seller-identity__avatar" aria-hidden="true">{logo&&!failed?<Image src={logo} alt="" width={28} height={28} unoptimized onError={()=>setFailed(true)}/>:name.trim().slice(0,1).toUpperCase()}</span><span>{name}</span></>;
 return <div className="seller-identity">{href?<Link href={href} aria-label={`Visit ${name}`}>{content}</Link>:<span>{content}</span>}</div>;
}
