"use client";
import {useEffect,useState} from "react";
import {CategoryGrid} from "@/components/public/category-grid";
import {CategoryCard} from "@/components/public/category-card";
import {getNeedOptions,getNeeds} from "@/services/haven-needs";

export function HavenCategorySection(){
 const [items,setItems]=useState<{id:string;name:string;count:number|null}[]>([]),[error,setError]=useState(""),[loading,setLoading]=useState(true),[attempt,setAttempt]=useState(0);
 useEffect(()=>{let active=true;queueMicrotask(()=>{if(active)setLoading(true)});void getNeedOptions().then(async options=>{
  if(!active)return [];
  const categories=options.categories.filter(c=>c.mode==="haven"&&!c.parentId);
  return Promise.all(categories.map(async category=>{try{const data=await getNeeds(new URLSearchParams({categoryId:category.id}).toString());return {id:category.id,name:category.name,count:data.total??null};}catch{return {id:category.id,name:category.name,count:null};}}));
 }).then(rows=>{if(active){setItems(rows);setError("");}}).catch(()=>{if(active)setError("Resource categories are unavailable. Please retry.");}).finally(()=>{if(active)setLoading(false);});return()=>{active=false};},[attempt]);
 return <section className="donation-section"><div className="page-container"><div className="compact-heading"><div><p className="section-kicker">Explore resource needs</p><h2>Browse by category</h2></div></div>{loading?<p role="status">Loading resource categories...</p>:error?<p role="alert">{error} <button onClick={()=>setAttempt(n=>n+1)}>Retry</button></p>:<CategoryGrid>{items.map(c=><CategoryCard key={c.id} mode="haven" id={c.id} name={c.name} count={c.count} noun="needs" href={`/donations/needs?categoryId=${encodeURIComponent(c.id)}`}/>)}</CategoryGrid>}{!loading&&!error&&items.some(c=>c.count===null)&&<button className="button button--secondary" onClick={()=>setAttempt(n=>n+1)}>Retry unavailable counts</button>}</div></section>;
}
