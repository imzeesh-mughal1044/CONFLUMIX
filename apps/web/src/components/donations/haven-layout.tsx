"use client";
import type {ReactNode} from "react";
import {usePathname} from "next/navigation";
import "./haven-layout.css";

/** Retain fixes only for legacy public screens; approved HAVEN pages own their CSS. */
export function HavenLayout({children}:{children:ReactNode}){
 const path=usePathname();
 const legacy=path==="/insights/donations"||path.startsWith("/insights/donations/")||/^\/donations\/resources\/[^/]+\/claim$/.test(path);
 return legacy?<div className="haven-layout">{children}</div>:<>{children}</>;
}
