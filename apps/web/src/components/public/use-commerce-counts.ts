"use client";
import {useEffect,useState} from "react";
import {getTroveCart,listTroveSavedProducts,troveCartEvent} from "@/services/trove-commerce-api";
import {getReuseCart} from "@/services/reuse-commerce-api";
import {listSavedReuse} from "@/services/public-reuse-api";
import {savedItemsEvent} from "@/services/saved-items";

/** Display only complete, current-account results; unavailable is never zero. */
export function useCommerceCounts(account:string|null){
  const [counts,setCounts]=useState<{account:string|null;cart:number|null;saved:number|null}>({account:null,cart:null,saved:null});
  useEffect(()=>{
    if(!account)return;
    let active=true,revision=0;
    const sync=()=>{
      if(document.hidden)return;
      const request=++revision;
      const update=(key:"cart"|"saved",value:number|null)=>{
        if(active&&request===revision)setCounts(current=>({...current,...(current.account===account?{}:{cart:null,saved:null}),account,[key]:value}));
      };
      void Promise.all([getTroveCart(),getReuseCart()]).then(([trove,reuse])=>update("cart",[...trove.items,...reuse.items].reduce((sum,item)=>sum+item.quantity,0))).catch(()=>update("cart",null));
      void Promise.all([listTroveSavedProducts(),listSavedReuse()]).then(([trove,reuse])=>update("saved",trove.items.length+reuse.items.length)).catch(()=>update("saved",null));
    };
    sync();
    const timer=window.setInterval(sync,30000);
    window.addEventListener(troveCartEvent,sync);window.addEventListener(savedItemsEvent,sync);window.addEventListener("focus",sync);document.addEventListener("visibilitychange",sync);
    return()=>{active=false;revision++;window.clearInterval(timer);window.removeEventListener(troveCartEvent,sync);window.removeEventListener(savedItemsEvent,sync);window.removeEventListener("focus",sync);document.removeEventListener("visibilitychange",sync)};
  },[account]);
  return account&&counts.account===account?counts:{cart:null,saved:null};
}
