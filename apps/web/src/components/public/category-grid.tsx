"use client";
import {Children,isValidElement,useSyncExternalStore,useState,type ReactNode} from "react";
import "./category-card.css";

const subscribe=(update:()=>void)=>{window.addEventListener("resize",update);return()=>window.removeEventListener("resize",update)};
const viewportLimit=()=>innerWidth<768?8:innerWidth<1280?9:12;
export function CategoryGrid({children}:{children:ReactNode}){
 const limit=useSyncExternalStore(subscribe,viewportLimit,()=>12),[expanded,setExpanded]=useState(false);
 const cards=Children.toArray(children).map((node,index)=>({node,index,count:isValidElement<{count?:number|null}>(node)?node.props.count:null})).sort((a,b)=>Number((b.count??0)>0)-Number((a.count??0)>0)||a.index-b.index);
 const shown=expanded?cards:cards.slice(0,limit);
 return <div className="public-category-section"><div className="public-category-grid" data-tile-count={shown.length}>{shown.map(c=>c.node)}</div>{cards.length>limit&&<div className="public-category-expand"><button className="button button--secondary" type="button" aria-expanded={expanded} onClick={()=>setExpanded(value=>!value)}>{expanded?"Show fewer categories":`View all ${cards.length} categories`}</button></div>}</div>;
}
