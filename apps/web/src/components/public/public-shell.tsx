"use client";

import Image from "next/image";
import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { authSessionEvent, readAuthProfile, signOutAccount, type AuthSession } from "@/lib/auth";
import { localities } from "@/data/marketplace";
import type { Locality } from "@/types/marketplace";
import { Icon } from "./icons";
import { SearchBar } from "./search-bar";
import { notificationEvent, unreadNotificationCount } from "@/services/notifications";

const nav = [
  ["Marketplace", "/marketplace"], ["TROVE", "/new-products"], ["RELAY", "/reuse"], ["FORGE", "/tasks"], ["HAVEN", "/donations"],
] as const;

const marketplaceIdentity = [
  { match: ["/new-products", "/dashboard/new-products", "/dashboard/seller-center"], name: "TROVE", description: "New products marketplace", tagline: "Discover Products Worth Having." },
  { match: ["/reuse", "/dashboard/reuse"], name: "RELAY", description: "Pre-Owned Marketplace", tagline: "Give Products Another Life." },
  { match: ["/tasks", "/dashboard/tasks"], name: "FORGE", description: "Task & Skill Marketplace", tagline: "Turn Skills Into Solutions." },
  { match: ["/donations", "/dashboard/donations"], name: "HAVEN", description: "Donation & Social Impact Marketplace", tagline: "Connecting Resources With Real Needs." },
] as const;

export function PublicShell({ children }: { children: React.ReactNode }) {
  const pathname = usePathname();
  const currentMarketplace = marketplaceIdentity.find((item) => item.match.some((prefix) => pathname.startsWith(prefix)));
  const router = useRouter();
  const [menuOpen, setMenuOpen] = useState(false);
  const [searchOpen, setSearchOpen] = useState(false);
  const [locality, setLocality] = useState<Locality>("DHA Phase 6");
  const [session, setSession] = useState<AuthSession | null>(null);
  const [hasSellerJourney, setHasSellerJourney] = useState(false);
  const [unread,setUnread]=useState(()=>session?unreadNotificationCount(session):0);
  useEffect(()=>{let active=true;const sync=()=>{void readAuthProfile().then(profile=>{if(!active)return;setSession(profile?{email:profile.email,fullName:profile.fullName||profile.displayName}:null);setHasSellerJourney(Boolean(profile?.sellerAccess.hasSellerWorkspace))}).catch(()=>{if(active){setSession(null);setHasSellerJourney(false)}})};sync();window.addEventListener(authSessionEvent,sync);return()=>{active=false;window.removeEventListener(authSessionEvent,sync)}},[]);
  useEffect(()=>{const sync=()=>setUnread(session?unreadNotificationCount(session):0);window.addEventListener(notificationEvent,sync);window.addEventListener("focus",sync);return()=>{window.removeEventListener(notificationEvent,sync);window.removeEventListener("focus",sync)}},[session]);
  useEffect(() => { document.body.style.overflow = menuOpen ? "hidden" : ""; return () => { document.body.style.overflow = ""; }; }, [menuOpen]);

  function chooseLocality(value: Locality) {
    setLocality(value);
    if (pathname === "/discover") router.push(`/discover?location=${value.toLowerCase().replaceAll(" ", "-")}`);
  }

  async function logOut() {
    await signOutAccount();
    setSession(null);
    setMenuOpen(false);
    router.replace("/auth/login");
    router.refresh();
  }

  return <div className="public-app">
    <a className="skip-link" href="#main-content">Skip to content</a>
    <header className="public-header">
      <div className="public-header__inner">
        <Link href="/" className="public-logo" aria-label="CONFLUMIX home"><Image src="/CONFLUMIX_nav.png" alt="CONFLUMIX" width={990} height={185} priority sizes="(max-width: 767px) 154px, 190px"/></Link>
        <nav className="desktop-nav" aria-label="Primary navigation">
          {nav.map(([label, href]) => <Link key={label} href={href} className={(label === "Marketplace" && pathname === "/marketplace") || (label === "TROVE" && pathname.startsWith("/new-products")) || (label === "RELAY" && pathname.startsWith("/reuse")) || (label === "FORGE" && pathname.startsWith("/tasks")) || (label === "HAVEN" && pathname.startsWith("/donations")) ? "is-active" : ""}>{label}</Link>)}
        </nav>
        <div className="header-actions">
          <button className="icon-action search-toggle" type="button" aria-label="Open search" aria-expanded={searchOpen} onClick={() => setSearchOpen((open) => !open)}><Icon name="search"/></button>
          <label className="locality-control"><Icon name="pin" size={17}/><span className="sr-only">Current locality</span><select value={locality} onChange={(event) => chooseLocality(event.target.value as Locality)}>{localities.map((item) => <option key={item}>{item}</option>)}</select></label>
          {!session&&<Link className="account-link" href="/auth/login"><Icon name="user" size={18}/>Sign in</Link>}
          {session&&<Link className="header-sell" href={hasSellerJourney?"/dashboard":"/become-a-seller"}>{hasSellerJourney?"Dashboard":"Start selling"}</Link>}
          {session&&<Link className="header-notifications" href="/account/notifications" aria-label={`${unread} unread notifications`}><Icon name="bell" size={19}/>{unread>0&&<span>{unread>99?"99+":unread}</span>}</Link>}
          {session&&<button className="header-signout" type="button" onClick={()=>void logOut()}><Icon name="logout" size={18}/><span>Log out</span></button>}
          <button className="icon-action menu-toggle" type="button" aria-label={menuOpen ? "Close navigation" : "Open navigation"} aria-expanded={menuOpen} onClick={() => setMenuOpen((open) => !open)}><Icon name={menuOpen ? "close" : "menu"}/></button>
        </div>
      </div>
      {searchOpen && <div className="header-search"><SearchBar compact locality={locality}/></div>}
    </header>
    {currentMarketplace&&<div className="marketplace-identity" aria-label={`${currentMarketplace.name}, ${currentMarketplace.description}`}><div><strong>{currentMarketplace.name}</strong><span>{currentMarketplace.description}</span><p>{currentMarketplace.tagline}</p></div></div>}
    {menuOpen && <div className="mobile-drawer" role="dialog" aria-modal="true" aria-label="Navigation menu"><nav>{nav.map(([label, href]) => <Link key={label} href={href} onClick={() => setMenuOpen(false)}>{label}<Icon name="chevron" size={17}/></Link>)}{session&&<><Link href={hasSellerJourney?"/dashboard":"/become-a-seller"} onClick={()=>setMenuOpen(false)}>{hasSellerJourney?"Dashboard":"Start selling"}<Icon name="chevron" size={17}/></Link><Link href="/account/profile" onClick={()=>setMenuOpen(false)}>My profile<Icon name="chevron" size={17}/></Link></>}</nav>{session?<div className="mobile-account-actions"><Link className="button button--primary" href={hasSellerJourney?"/dashboard":"/become-a-seller"} onClick={() => setMenuOpen(false)}>{hasSellerJourney?"Dashboard":"Start selling"}</Link><button className="button button--secondary" type="button" onClick={()=>void logOut()}><Icon name="logout" size={18}/>Log out</button></div>:<Link className="button button--primary" href="/auth/login" onClick={() => setMenuOpen(false)}>Sign in</Link>}</div>}
    <main id="main-content" tabIndex={-1}>{children}</main>
    <footer className="public-footer">
      <div className="public-footer__main">
        <div className="footer-brand"><Image src="/CONFLUMIX_nav.png" alt="CONFLUMIX" width={990} height={185} sizes="180px"/><p>One platform connecting TROVE, RELAY, FORGE, and HAVEN through a shared exchange ecosystem.</p></div>
        <div><h2>Explore</h2><Link href="/marketplace">Marketplace</Link><Link href="/discover">Local discovery</Link><Link href="/search">Search</Link></div>
        <div><h2>Account</h2><Link href="/dashboard">Personal dashboard</Link><Link href="/account/profile">My profile</Link><Link href="/account/settings">Account settings</Link><Link href="/account/verification">Verification status</Link><Link href="/auth/forgot-password">Account recovery</Link></div>
        <div><h2>Trust & support</h2><Link href="/privacy">Privacy notice</Link><Link href="/terms">Terms</Link><Link href="/auth/required?next=/marketplace">Safety and support</Link></div>
      </div>
      <div className="public-footer__bottom"><span>© 2026 CONFLUMIX</span><span>Designed for responsible local exchange.</span></div>
    </footer>
  </div>;
}

export function Breadcrumb({ current }: { current: string }) {
  return <nav className="breadcrumb" aria-label="Breadcrumb"><Link href="/">Home</Link><Icon name="chevron" size={15}/><span aria-current="page">{current}</span></nav>;
}
