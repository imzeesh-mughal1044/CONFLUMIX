import {Suspense} from "react";
import type { Metadata } from "next";
import { HomePage } from "@/components/public/home-page";

export const metadata: Metadata = { title: "Local exchange, connected", description: "Explore TROVE, RELAY, FORGE, and HAVEN through one connected local marketplace." };
export default function Home() { return <Suspense fallback={<div className="route-loading">Loading marketplace…</div>}><HomePage/></Suspense>; }
