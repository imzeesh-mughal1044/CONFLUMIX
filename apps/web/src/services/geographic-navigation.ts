"use client";
import {useSyncExternalStore} from "react";
const event="conflumix-geographic-url";
const subscribe=(listener:()=>void)=>{window.addEventListener(event,listener);window.addEventListener("popstate",listener);return()=>{window.removeEventListener(event,listener);window.removeEventListener("popstate",listener)}};
const snapshot=()=>new URLSearchParams(window.location.search).get("locationId")??"";
export function useLocationId(){return useSyncExternalStore(subscribe,snapshot,()=>"")||undefined}
export function announceGeographicUrl(){window.dispatchEvent(new Event(event))}
export function withLocationHref(href:string,locationId?:string){
 if(!locationId||!href.startsWith("/")||href.startsWith("//"))return href;
 const url=new URL(href,"https://conflumix.invalid");
 if(!["/","/marketplace","/discover","/search","/new-products","/new-products/browse","/reuse","/reuse/browse","/tasks","/tasks/browse","/donations","/donations/needs","/donations/resources","/insights","/insights/reuse","/insights/donations","/insights/new-products","/insights/tasks"].includes(url.pathname))return href;
 url.searchParams.set("locationId",locationId);url.searchParams.delete("page");return url.pathname+url.search+url.hash;
}
