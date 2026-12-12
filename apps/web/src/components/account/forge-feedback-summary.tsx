"use client";
import Link from "next/link";
import {useEffect,useState} from "react";
import {getTaskFeedback,type TaskFeedbackPage} from "@/services/task-feedback-api";
export function ForgeFeedbackSummary(){
 const [data,setData]=useState<TaskFeedbackPage|null>(null),[error,setError]=useState("");
 useEffect(()=>{const controller=new AbortController();void getTaskFeedback("received",1,controller.signal).then(setData).catch(e=>{if(!controller.signal.aborted)setError(e instanceof Error?e.message:"Feedback unavailable.");});return()=>controller.abort();},[]);
 return <section className="dashboard-section" aria-label="FORGE feedback summary"><p className="section-kicker">Completed FORGE assignments</p><h2>Your task feedback</h2>{error?<p role="alert">{error}</p>:data?<p>{data.counts.received} published reviews received · {data.counts.submitted} reviews submitted.</p>:<p role="status">Loading persisted feedback…</p>}<Link href="/account/reviews">Reviews &amp; Feedback</Link></section>;
}
