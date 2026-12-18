"use client";

import Image from "next/image";
import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useEffect, useRef, useState } from "react";
import { authConfigured, authSessionEvent, getAuthClient, readAuthProfile, readAuthSession, signOutAccount, type AuthSession } from "@/lib/auth";
import { localities } from "@/data/marketplace";
import type { Locality } from "@/types/marketplace";
import { Icon } from "./icons";
import { marketplaceForPath, marketplaceLinks, navigationActive, personalLinks } from "@/services/shared-navigation";
import { SearchBar } from "./search-bar";
import { setNotificationAccount } from "@/services/notifications";
import { NotificationBell } from "@/components/account/notification-bell";
import { ForgeNavigationContext, useForgeNavigationState } from "../tasks/forge-navigation-state";
import { forgeStudioLinks, forgeNavigationIsActive } from "@/services/forge-navigation-policy";
import { HavenNavigationContext, useHavenNavigationState } from "../donations/haven-navigation-state";
import { HavenEntryAction } from "../donations/haven-entry-action";
import { savedItemsEvent } from "@/services/saved-items";
import { listSavedReuse } from "@/services/public-reuse-api";
import { getTroveCart, listTroveSavedProducts, troveCartEvent } from "@/services/trove-commerce-api";
import { getReuseCart } from "@/services/reuse-commerce-api";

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
  const isForgeContext = pathname === "/tasks" || pathname.startsWith("/tasks/") || pathname === "/dashboard/tasks" || pathname.startsWith("/dashboard/tasks/");
  const forgeDisclosure = useRef<HTMLDetailsElement>(null);
  const marketplaceName = marketplaceForPath(pathname);
  const currentMarketplace = marketplaceIdentity.find(item => item.name === marketplaceName);
  const contextLinks = marketplaceName ? marketplaceLinks[marketplaceName] : [];
  const router = useRouter();
  const [menuOpen, setMenuOpen] = useState(false);
  const [searchOpen, setSearchOpen] = useState(false);
  const [locality, setLocality] = useState<Locality>("DHA Phase 6");
  const [session, setSession] = useState<AuthSession | null>(null);
  const [authReady, setAuthReady] = useState(false);
  const havenNavigation = useHavenNavigationState(session, authReady);
  const forgeNavigation = useForgeNavigationState(session, authReady, isForgeContext);
  const forgeDashboardLinks = forgeStudioLinks(forgeNavigation.state);
  const showForgeDashboard = Boolean(session && isForgeContext && forgeDashboardLinks.length);
  const [hasSellerJourney, setHasSellerJourney] = useState(false);
  const [sellerHref, setSellerHref] = useState("/dashboard/new-products");
  const [cartCount,setCartCount]=useState<number|null>(null);
  const [savedCount,setSavedCount]=useState<number|null>(null);
  const accountMenu=useRef<HTMLDetailsElement>(null);
  const sessionEmail = session?.email ?? null;
  useEffect(() => {
    let active = true;
    let revision = 0;
    const sync = () => {
      if (!active) return;
      const current = ++revision;
      void (async () => {
        try {
          const restoredSession = await readAuthSession();
          if (!active || current !== revision) return;
          setNotificationAccount(restoredSession?.email ?? null);
          setSession(restoredSession);
          setHasSellerJourney(false);
          setAuthReady(true);
          if (!restoredSession) return;

          // Profile availability must not erase a valid Supabase session.
          const profile = await readAuthProfile();
          if (!active || current !== revision || !profile) return;
          setSession({ email: profile.email, fullName: profile.fullName || profile.displayName });
          setHasSellerJourney(profile.sellerAccess.hasSellerWorkspace);
          setSellerHref(profile.sellerAccess.primaryMode === "reuse" ? "/dashboard/reuse" : "/dashboard/new-products");
        } catch {
          if (active && current === revision) setAuthReady(true);
        }
      })();
    };
    sync();
    window.addEventListener(authSessionEvent, sync);
    const { data: listener } = authConfigured ? getAuthClient().auth.onAuthStateChange((event: string) => {
      if (event === "SIGNED_OUT") {
        revision += 1;
        setNotificationAccount(null);
        setSession(null);
        setHasSellerJourney(false);
        setSellerHref("/dashboard/new-products");
        setAuthReady(true);
      } else if (event === "SIGNED_IN" || event === "TOKEN_REFRESHED" || event === "USER_UPDATED") {
        queueMicrotask(sync);
      }
    }) : { data: null };
    return () => {
      active = false;
      revision += 1;
      window.removeEventListener(authSessionEvent, sync);
      listener?.subscription.unsubscribe();
    };
  }, []);
  useEffect(() => { setNotificationAccount(sessionEmail); }, [sessionEmail]);
  useEffect(()=>{let active=true;if(!sessionEmail){queueMicrotask(()=>{setCartCount(null);setSavedCount(null)});return}const sync=()=>{if(document.hidden)return;void Promise.allSettled([getTroveCart(),getReuseCart()]).then(([products,reuse])=>{if(active)setCartCount((products.status==="fulfilled"?products.value.items.reduce((sum,item)=>sum+item.quantity,0):0)+(reuse.status==="fulfilled"?reuse.value.items.reduce((sum,item)=>sum+item.quantity,0):0))});void Promise.all([listTroveSavedProducts(),listSavedReuse()]).then(([products,listings])=>{if(active)setSavedCount(products.items.length+listings.items.length)}).catch(()=>{if(active)setSavedCount(null)})};sync();const timer=window.setInterval(sync,30000);window.addEventListener(troveCartEvent,sync);window.addEventListener(savedItemsEvent,sync);window.addEventListener("focus",sync);return()=>{active=false;window.clearInterval(timer);window.removeEventListener(troveCartEvent,sync);window.removeEventListener(savedItemsEvent,sync);window.removeEventListener("focus",sync)}},[sessionEmail]);
  useEffect(()=>{const close=(event:PointerEvent)=>{if(accountMenu.current&&!accountMenu.current.contains(event.target as Node))accountMenu.current.open=false};document.addEventListener("pointerdown",close);return()=>document.removeEventListener("pointerdown",close)},[]);
  useEffect(() => {
    document.body.style.overflow = menuOpen ? "hidden" : "";
    const escape = (event: KeyboardEvent) => { if (event.key === "Escape" && menuOpen) { setMenuOpen(false); document.querySelector<HTMLButtonElement>(".menu-toggle")?.focus(); } };
    if (menuOpen) document.querySelector<HTMLAnchorElement>(".mobile-drawer a")?.focus();
    document.addEventListener("keydown", escape);
    return () => { document.body.style.overflow = ""; document.removeEventListener("keydown", escape); };
  }, [menuOpen]);
  useEffect(() => {
    if (forgeDisclosure.current) forgeDisclosure.current.open = false;
    if (accountMenu.current) accountMenu.current.open = false;
  }, [pathname, menuOpen]);
  useEffect(() => {
    const dismiss = (event: PointerEvent) => {
      if (event.target instanceof Node && forgeDisclosure.current && !forgeDisclosure.current.contains(event.target)) forgeDisclosure.current.open = false;
    };
    document.addEventListener("pointerdown", dismiss);
    return () => document.removeEventListener("pointerdown", dismiss);
  }, []);

  function chooseLocality(value: Locality) {
    setLocality(value);
    if (pathname === "/discover") router.push(`/discover?location=${value.toLowerCase().replaceAll(" ", "-")}`);
  }

  async function logOut() {
    await signOutAccount();
    setNotificationAccount(null);
        setSession(null);
    setMenuOpen(false);
    if(accountMenu.current)accountMenu.current.open=false;
    router.replace("/auth/login");
    router.refresh();
  }

  return <HavenNavigationContext.Provider value={havenNavigation}><ForgeNavigationContext.Provider value={forgeNavigation}><div className="public-app" data-haven-nav={marketplaceName==="HAVEN"?"true":undefined} data-forge-nav={isForgeContext && session ? "true" : undefined}>
    <a className="skip-link" href="#main-content">Skip to content</a>
    <header className="public-header">
      <div className="public-header__inner">
        <Link href="/" className="public-logo" aria-label="CONFLUMIX home"><Image unoptimized={isForgeContext} src="/CONFLUMIX_nav.png" alt="CONFLUMIX" width={990} height={185} priority sizes="(max-width: 767px) 154px, 190px"/></Link>
        <nav className="desktop-nav" aria-label="Primary navigation">
          {nav.map(([label, href]) => <Link key={label} href={href} className={(href === "/marketplace" ? pathname === href : label === marketplaceName) ? "is-active" : ""} aria-current={(href === "/marketplace" ? pathname === href : label === marketplaceName) ? "page" : undefined}>{label}</Link>)}
        </nav>
        <div className="header-actions">
          <button className="icon-action search-toggle" type="button" aria-label="Open search" aria-expanded={searchOpen} onClick={() => setSearchOpen((open) => !open)}><Icon name="search"/></button>
          <label className="locality-control"><Icon name="pin" size={17}/><span className="sr-only">Current locality</span><select value={locality} onChange={(event) => chooseLocality(event.target.value as Locality)}>{localities.map((item) => <option key={item}>{item}</option>)}</select></label>
          {showForgeDashboard && <details className="header-forge-dashboard" ref={forgeDisclosure}
            onKeyDown={event => { if (event.key === "Escape" && forgeDisclosure.current) { forgeDisclosure.current.open = false; forgeDisclosure.current.querySelector("summary")?.focus(); } }}
            onBlur={event => { if (!event.currentTarget.contains(event.relatedTarget)) event.currentTarget.open = false; }}>
            <summary className={forgeDashboardLinks.some(([, href]) => forgeNavigationIsActive(pathname, href)) ? "is-active" : ""}>My Dashboard <Icon name="chevron" size={16}/></summary>
            <nav aria-label="FORGE dashboards">{forgeDashboardLinks.map(([label, href]) => <Link key={href} href={href}
              className={forgeNavigationIsActive(pathname, href) ? "is-active" : ""} aria-current={forgeNavigationIsActive(pathname, href) ? "page" : undefined}
              onClick={() => { if (forgeDisclosure.current) forgeDisclosure.current.open = false; }}>{label}</Link>)}</nav>
          </details>}
          {session&&marketplaceName==="HAVEN"&&<HavenEntryAction className="header-haven-dashboard" dashboard/>}
          {authReady&&!session&&<Link className="account-link" href="/auth/login"><Icon name="user" size={18}/>Sign in</Link>}
          {authReady&&!session&&<Link className="header-register" href="/auth/register">Sign up</Link>}
          {session&&<Link className="header-sell" href={hasSellerJourney?sellerHref:"/become-a-seller"}>{hasSellerJourney?"Shop Manager":"Start selling"}</Link>}
          {session&&<Link className="header-icon-action header-saved" href="/account/saved" aria-label="Saved items" title="Saved items"><Icon name="heart" size={19}/>{savedCount!==null&&savedCount>0&&<span>{savedCount>99?"99+":savedCount}</span>}</Link>}
          {session&&<Link className="header-icon-action header-cart" href="/cart" aria-label={cartCount===null?"Shopping cart":`Shopping cart, ${cartCount} items`} title="Shopping cart"><Icon name="cart" size={20}/>{cartCount!==null&&cartCount>0&&<span>{cartCount>99?"99+":cartCount}</span>}</Link>}
          {session&&<Link className="header-icon-action header-orders" href="/account/orders" aria-label="My orders and transactions" title="My orders and transactions"><Icon name="package" size={20}/></Link>}
          {session&&<NotificationBell key={session.email} expectedAccount={session.email}/>}
          {session&&<details className="header-account" ref={accountMenu} onKeyDown={event=>{if(event.key==="Escape"&&accountMenu.current){accountMenu.current.open=false;accountMenu.current.querySelector("summary")?.focus();}}} onBlur={event=>{if(!event.currentTarget.contains(event.relatedTarget))event.currentTarget.open=false;}}><summary aria-label="User account menu" title="User account"><Icon name="user" size={19}/></summary><div className="header-account__menu"><p>{session.fullName||session.email}</p>{personalLinks.map(([label,href])=><Link key={href} href={href} onClick={()=>{if(accountMenu.current)accountMenu.current.open=false}}>{label}</Link>)}<hr/><Link href={hasSellerJourney?sellerHref:"/become-a-seller"}>{hasSellerJourney?"Shop Manager":"Start Selling"}</Link>{forgeDashboardLinks.map(([label,href])=><Link key={href} href={href}>{label}</Link>)}<HavenEntryAction/><button type="button" onClick={()=>void logOut()}><Icon name="logout" size={18}/>Sign Out</button></div></details>}
          <button className="icon-action menu-toggle" type="button" aria-label={menuOpen ? "Close navigation" : "Open navigation"} aria-expanded={menuOpen} onClick={() => setMenuOpen((open) => !open)}><Icon name={menuOpen ? "close" : "menu"}/></button>
        </div>
      </div>
      {searchOpen && <div className="header-search"><SearchBar compact locality={locality}/></div>}
    </header>
    {currentMarketplace&&<div className="marketplace-identity" aria-label={`${currentMarketplace.name}, ${currentMarketplace.description}`}><div><strong>{currentMarketplace.name}</strong><span>{currentMarketplace.description}</span><p>{currentMarketplace.tagline}</p></div></div>}
    {!!contextLinks.length && <nav className="marketplace-context-nav" aria-label={marketplaceName+" navigation"}><div className="page-container">{contextLinks.map(([label,href])=><Link key={href} href={href} className={navigationActive(pathname,href,contextLinks)?"is-active":""} aria-current={navigationActive(pathname,href,contextLinks)?"page":undefined}>{label}</Link>)}{(marketplaceName==="TROVE"||marketplaceName==="RELAY")&&<Link href={hasSellerJourney?sellerHref:"/become-a-seller"}>{hasSellerJourney?"Shop Manager":"Start Selling"}</Link>}</div></nav>}
    {(pathname==="/dashboard"||pathname.startsWith("/account/")&&pathname!=="/account/donations"&&!pathname.startsWith("/account/donations/"))&&<nav className="personal-context-nav" aria-label="Personal account"><div className="page-container">{personalLinks.map(([label,href])=><Link key={href} href={href} aria-current={navigationActive(pathname,href,personalLinks)?"page":undefined}>{label}</Link>)}</div></nav>}
    {menuOpen && <div className="mobile-drawer" role="dialog" onKeyDown={event=>{if(event.key==="Escape"){setMenuOpen(false);document.querySelector<HTMLButtonElement>(".menu-toggle")?.focus();}}} aria-label="Navigation menu"><nav>{session&&personalLinks.filter(([,href])=>["/dashboard","/account/exchange-activity","/insights"].includes(href)).map(([label,href])=><Link key={href} href={href} onClick={()=>setMenuOpen(false)}>{label}</Link>)}<Link href="/search" onClick={()=>setMenuOpen(false)}>Search<Icon name="chevron" size={17}/></Link>{nav.map(([label, href]) => <Link key={label} href={href} onClick={() => setMenuOpen(false)}>{label}<Icon name="chevron" size={17}/></Link>)}{session&&marketplaceName==="HAVEN"&&<HavenEntryAction onNavigate={()=>setMenuOpen(false)}/>} {showForgeDashboard && <div className="mobile-forge-dashboard">{forgeDashboardLinks.map(([label, href]) => <Link key={href} href={href} className={forgeNavigationIsActive(pathname, href) ? "is-active" : ""} aria-current={forgeNavigationIsActive(pathname, href) ? "page" : undefined} onClick={() => setMenuOpen(false)}>{label}</Link>)}</div>}{session&&<><Link href="/account/saved" onClick={()=>setMenuOpen(false)}>Saved items<Icon name="chevron" size={17}/></Link><Link href="/account/reuse/listings" onClick={()=>setMenuOpen(false)}>My RELAY listings<Icon name="chevron" size={17}/></Link><Link href="/account/reuse/offers" onClick={()=>setMenuOpen(false)}>My RELAY offers<Icon name="chevron" size={17}/></Link><Link href="/cart" onClick={()=>setMenuOpen(false)}>Shopping cart<Icon name="chevron" size={17}/></Link><Link href="/account/orders" onClick={()=>setMenuOpen(false)}>My orders and transactions<Icon name="chevron" size={17}/></Link><Link href="/account/notifications" onClick={()=>setMenuOpen(false)}>Notifications<Icon name="chevron" size={17}/></Link><Link href={hasSellerJourney?sellerHref:"/become-a-seller"} onClick={()=>setMenuOpen(false)}>{hasSellerJourney?"Shop Manager":"Start selling"}<Icon name="chevron" size={17}/></Link><Link href="/account/profile" onClick={()=>setMenuOpen(false)}>My profile<Icon name="chevron" size={17}/></Link><Link href="/account/settings" onClick={()=>setMenuOpen(false)}>Account settings<Icon name="chevron" size={17}/></Link></>}{!session&&<Link href="/auth/register" onClick={()=>setMenuOpen(false)}>Sign up</Link>}</nav><label className="mobile-locality">Locality<select value={locality} onChange={event=>chooseLocality(event.target.value as Locality)}>{localities.map(item=><option key={item}>{item}</option>)}</select></label>{session?<div className="mobile-account-actions"><Link className="button button--primary" href={hasSellerJourney?sellerHref:"/become-a-seller"} onClick={() => setMenuOpen(false)}>{hasSellerJourney?"Shop Manager":"Start selling"}</Link><button className="button button--secondary" type="button" onClick={()=>void logOut()}><Icon name="logout" size={18}/>Log out</button></div>:<Link className="button button--primary" href="/auth/login" onClick={() => setMenuOpen(false)}>Sign in</Link>}</div>}
    <main id="main-content" tabIndex={-1}>{children}</main>
    <footer className="public-footer">
      <div className="public-footer__main">
        <div className="footer-brand"><Image unoptimized={isForgeContext} src="/CONFLUMIX_nav.png" alt="CONFLUMIX" width={990} height={185} sizes="180px"/><p>One platform connecting TROVE, RELAY, FORGE, and HAVEN through a shared exchange ecosystem.</p></div>
        <div><h2>Explore</h2><Link href="/marketplace">Marketplace</Link><Link href="/discover">Local discovery</Link><Link href="/search">Search</Link></div>
        <div><h2>Account</h2><Link href="/dashboard">Personal dashboard</Link><Link href="/account/profile">My profile</Link><Link href="/account/settings">Account settings</Link><Link href="/account/verification">Verification status</Link><Link href="/auth/forgot-password">Account recovery</Link></div>
        <div><h2>Trust & support</h2><Link href="/privacy">Privacy notice</Link><Link href="/terms">Terms</Link><Link href="/auth/required?next=/marketplace">Safety and support</Link></div>
      </div>
      <div className="public-footer__bottom"><span>© 2026 CONFLUMIX</span><span>Designed for responsible local exchange.</span></div>
    </footer>
  </div></ForgeNavigationContext.Provider></HavenNavigationContext.Provider>;
}

export function Breadcrumb({ current }: { current: string }) {
  return <nav className="breadcrumb" aria-label="Breadcrumb"><Link href="/">Home</Link><Icon name="chevron" size={15}/><span aria-current="page">{current}</span></nav>;
}
