import type {MarketplaceListing,MarketplaceMode} from "@/types/marketplace";
export const homepageModes:MarketplaceMode[]=["new-products","reuse","tasks","donations"];
const ordinal=(a:string,b:string)=>a<b?-1:a>b?1:0;

/** Each source is already ordered by publication time, mode and ID. Its first
 * five include every possible member of the global first four. No cached
 * business state or new eligibility rule is introduced by this projection. */
export function nearbyHomepageSamples(items:MarketplaceListing[],mode:"all"|MarketplaceMode){
  return items.filter(x=>mode==="all"||x.mode===mode).sort((a,b)=>
    Date.parse(b.createdAt)-Date.parse(a.createdAt)||ordinal(a.mode,b.mode)||ordinal(a.id,b.id)).slice(0,4);
}

/** Two public source requests at once, leaving headroom in the four-slot API
 * pool. Deliver completed modes independently; a failed mode is never zero. */
export async function loadHomepageSamples(load:(mode:MarketplaceMode)=>Promise<MarketplaceListing[]>,
  publish:(mode:MarketplaceMode,items:MarketplaceListing[])=>void,signal:AbortSignal){
  let cursor=0;const failed:MarketplaceMode[]=[];
  const worker=async()=>{while(cursor<homepageModes.length&&!signal.aborted){
    const mode=homepageModes[cursor++];
    try{const items=await load(mode);if(!signal.aborted)publish(mode,items);}
    catch{if(!signal.aborted)failed.push(mode);}
  }};
  await Promise.all([worker(),worker()]);return failed;
}
