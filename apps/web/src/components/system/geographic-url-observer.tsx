"use client";
import {Suspense,useEffect} from "react";
import {useSearchParams} from "next/navigation";
import {announceGeographicUrl} from "@/services/geographic-navigation";
function Observer(){const params=useSearchParams(),id=params.get("locationId");useEffect(()=>{announceGeographicUrl()},[id]);return null}
export function GeographicUrlObserver(){return <Suspense fallback={null}><Observer/></Suspense>}
