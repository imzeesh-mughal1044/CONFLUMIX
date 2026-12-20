"use client";
import {useLocationId} from "@/services/geographic-navigation";
import {useEffect,useState} from "react";
import {getPublicModeInsights,type PublicModeInsights} from "@/services/public-mode-insights";
export function usePublicModeInsights(mode:"reuse"|"donations",filters:Record<string,string>){
 const locationId=useLocationId();
 const[data,setData]=useState<PublicModeInsights|null>(null),[error,setError]=useState(""),[loading,setLoading]=useState(true),[attempt,setAttempt]=useState(0);
 useEffect(()=>{
  const controller=new AbortController();
  queueMicrotask(()=>{if(controller.signal.aborted)return;setLoading(true);setData(null);setError("");void getPublicModeInsights(mode,filters,controller.signal).then(result=>{if(!controller.signal.aborted)setData(result)}).catch(cause=>{if(!controller.signal.aborted)setError(cause instanceof Error?cause.message:"Public Insights unavailable.")}).finally(()=>{if(!controller.signal.aborted)setLoading(false)})});
  return()=>controller.abort();
 },[mode,filters,attempt,locationId]);
 return{data,error,loading,reload:()=>setAttempt(value=>value+1)};
}
