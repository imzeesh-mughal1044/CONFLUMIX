"use client";
import Link from "next/link";
import {Icon} from "@/components/public/icons";
import {accountExploreLinks,navigationActive,personalLinks,withinRoute,type NavigationLink} from "@/services/shared-navigation";
import {forgeNavigationIsActive} from "@/services/forge-navigation-policy";
import "./account-navigation.css";

type WorkspaceState={links:NavigationLink[];loading:boolean;error:boolean;retry:()=>void};
const icons:Record<string,React.ComponentProps<typeof Icon>["name"]>={
 '/dashboard':'user','/account/profile':'user','/account/activity':'arrow','/account/orders':'package',
 '/account/reviews':'heart','/account/saved':'heart','/account/exchange-activity':'arrow',
 '/account/notifications':'bell','/account/orders#account-insights':'spark','/account/settings':'user',
 '/insights':'spark','/become-a-seller':'plus',
};
export function workspaceActive(pathname:string,href:string){
 if(href.startsWith('/dashboard/tasks/'))return forgeNavigationIsActive(pathname,href);
 if(href==='/dashboard/new-products')return withinRoute(pathname,'/dashboard/new-products')||withinRoute(pathname,'/dashboard/seller-center/new-products')||withinRoute(pathname,'/new-products/sell');
 if(href==='/dashboard/reuse')return withinRoute(pathname,'/dashboard/reuse')||withinRoute(pathname,'/dashboard/seller-center/reuse')||withinRoute(pathname,'/reuse/sell');
 return pathname===href||pathname.startsWith(`${href}/`);
}
export function AccountNavigation({pathname,fragment,workspaces,onNavigate}:{pathname:string;fragment:string;workspaces:WorkspaceState;onNavigate:()=>void}){
 const link=([label,href]:NavigationLink,active:boolean,workspace=false)=><Link key={href} href={href} onClick={onNavigate} aria-current={active?'page':undefined} className={active?'is-active':undefined}><Icon name={workspace?'shop':icons[href]??'arrow'} size={18}/><span>{label}</span></Link>;
 return <div className="account-navigation">
  <section className="account-navigation__group" aria-label="Personal account links"><h2 className="account-navigation__heading">Personal Account</h2>{personalLinks.map(item=>link(item,navigationActive(pathname,item[1],personalLinks,fragment)))}</section>
  <section className="account-navigation__group" aria-label="Your Workspaces"><h2 className="account-navigation__heading">Your Workspaces</h2>{workspaces.links.map(item=>link(item,workspaceActive(pathname,item[1]),true))}
   {workspaces.loading&&<small className="account-navigation__message" role="status">Checking workspace access…</small>}
   {workspaces.error&&<div className="account-navigation__message" role="status">Some workspace access could not be checked.<button type="button" onClick={workspaces.retry}>Retry workspace access</button></div>}
   {!workspaces.loading&&!workspaces.error&&!workspaces.links.length&&<small className="account-navigation__message">No activated workspaces. You can explore all four marketplaces.</small>}
  </section>
  <section className="account-navigation__group" aria-label="Explore"><h2 className="account-navigation__heading">Explore</h2>{accountExploreLinks.map(item=>link(item,navigationActive(pathname,item[1],accountExploreLinks)))}</section>
 </div>;
}
