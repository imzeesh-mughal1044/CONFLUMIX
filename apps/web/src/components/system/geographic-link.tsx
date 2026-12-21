"use client";
import Link from "next/link";
import type {ComponentProps} from "react";
import {useLocationId,withLocationHref} from "@/services/geographic-navigation";

/** Preserve public discovery scope without copying it to record-authoring destinations. */
export function GeographicLink({href,...props}:ComponentProps<typeof Link>){
 const locationId=useLocationId();
 return <Link {...props} href={typeof href==="string"?withLocationHref(href,locationId):href}/>;
}
