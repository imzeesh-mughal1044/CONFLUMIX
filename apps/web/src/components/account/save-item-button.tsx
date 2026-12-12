"use client";
import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { Icon } from "@/components/public/icons";
import { getActiveAuthSession, readAuthSession, type AuthSession } from "@/lib/auth";
import { isItemSaved, removeSavedItem, saveItem, savedItemsEvent } from "@/services/saved-items";
import { listTroveSavedProducts,removeTroveSavedProduct,saveTroveProduct } from "@/services/trove-commerce-api";
import { listSavedReuse, removePublicReuse, savePublicReuse } from "@/services/public-reuse-api";
import type { SavedItemMode } from "@/types/account";

export function SaveItemButton({mode,itemId,returnPath}:{mode:SavedItemMode;itemId:string;returnPath:string}){
  const router=useRouter(),[session,setSession]=useState<AuthSession|null>(null),[saved,setSaved]=useState(false),[busy,setBusy]=useState(false),[error,setError]=useState("");
  useEffect(()=>{let active=true;const sync=()=>{const value=getActiveAuthSession();if(!active)return;setSession(value);
    if(!value){setSaved(false);return}if(mode==="new-products")void listTroveSavedProducts().then(result=>{if(active)setSaved(result.items.some(item=>item.id===itemId))}).catch(()=>{if(active)setError("Saved status unavailable.")});
    else if(mode==="reuse")void listSavedReuse().then(result=>{if(active)setSaved(result.items.some(item=>item.id===itemId))}).catch(()=>{if(active)setError("Saved status unavailable.")});
    else setSaved(isItemSaved(value,mode,itemId))};
    void readAuthSession().then(sync);window.addEventListener(savedItemsEvent,sync);window.addEventListener("focus",sync);
    return()=>{active=false;window.removeEventListener(savedItemsEvent,sync);window.removeEventListener("focus",sync)}},[mode,itemId]);
  async function toggle(){if(!session){router.push(`/auth/login?next=${encodeURIComponent(returnPath)}`);return}
    if(mode==="reuse"){setBusy(true);setError("");try{if(saved)await removePublicReuse(itemId);else await savePublicReuse(itemId);
      setSaved(!saved);window.dispatchEvent(new Event(savedItemsEvent));}catch(cause){setError(cause instanceof Error?cause.message:"Could not update saved listing.")}finally{setBusy(false)}return}
    if(mode!=="new-products"){if(saved)removeSavedItem(session,mode,itemId);else saveItem(session,mode,itemId);setSaved(!saved);return}
    setBusy(true);setError("");try{if(saved)await removeTroveSavedProduct(itemId);else await saveTroveProduct(itemId);
      setSaved(!saved);window.dispatchEvent(new Event(savedItemsEvent));}
    catch(cause){setError(cause instanceof Error?cause.message:"Could not update saved product.")}
    finally{setBusy(false)}}
  return <span><button className={`save-item-button ${saved?"is-saved":""}`} type="button" aria-pressed={saved} disabled={busy} onClick={()=>void toggle()}><Icon name="heart"/>{saved?"Saved":"Save Item"}</button>{error&&<small role="alert">{error}</small>}</span>;
}
