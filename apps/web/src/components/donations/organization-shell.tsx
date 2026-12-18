"use client";
import Link from "next/link";
import { usePathname } from "next/navigation";
import type { ReactNode } from "react";
import { PublicShell } from "@/components/public/public-shell";
import "./organization.css";

export function OrganizationShell({children}:{children:ReactNode}){
  const path=usePathname();
  return <PublicShell><div className="page-container haven-workspace"><aside className="haven-sidebar"><p className="section-kicker">HAVEN</p><h2>Organization Studio</h2><nav aria-label="Organization Studio"><Link href="/dashboard/donations" aria-current={path==="/dashboard/donations"?"page":undefined}>Overview</Link><Link href="/dashboard/donations/profile" aria-current={path.includes("profile")||path.includes("register")?"page":undefined}>Organization profile</Link><Link href="/donations/needs/new" aria-current={path==="/donations/needs/new"?"page":undefined}>Publish need</Link><Link href="/dashboard/donations/needs" aria-current={path.startsWith("/dashboard/donations/needs")?"page":undefined}>Manage needs</Link><Link href="/dashboard/donations/matching" aria-current={path==="/dashboard/donations/matching"?"page":undefined}>Matching opportunities</Link><Link href="/donations/needs">Explore needs</Link><Link href="/donations">HAVEN home</Link></nav><p>One account across CONFLUMIX.</p></aside><div className="haven-main">{children}</div></div></PublicShell>;
}
