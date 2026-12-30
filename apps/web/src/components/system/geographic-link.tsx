"use client";
import Link from "next/link";
import {useState,type ComponentProps} from "react";
import {useLocationId,withLocationHref} from "@/services/geographic-navigation";

/** Preserve public discovery scope without copying it to record-authoring destinations. */
export function GeographicLink({href,prefetch,onMouseEnter,onFocus,...props}:ComponentProps<typeof Link>){
 const locationId=useLocationId();
 const [intent,setIntent]=useState(false);
 // Large listing grids must not preload every visible destination at startup.
 // Pointer/keyboard intent restores framework prefetch; explicit callers win.
 return <Link {...props} prefetch={prefetch===undefined?(intent?null:false):prefetch}
  onMouseEnter={event=>{setIntent(true);onMouseEnter?.(event)}}
  onFocus={event=>{setIntent(true);onFocus?.(event)}}
  href={typeof href==="string"?withLocationHref(href,locationId):href}/>;
}
