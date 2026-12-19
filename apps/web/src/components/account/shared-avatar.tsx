"use client";
import Image from "next/image";
import {useEffect,useState} from "react";
import {getProfilePhoto,getUserProfile} from "@/services/account-profile";
import {accountChanged} from "@/services/account-api";
import {getAuthClient} from "@/lib/auth";

export function SharedAvatar({email,size=28,fallback="C"}:{email:string;size?:number;fallback?:string}){
 const account=email.toLowerCase();
 const [image,setImage]=useState<{account:string;source:string}|null>(null);
 // Never render a previous account's photo while its replacement is loading.
 const source=image?.account===account?image.source:"";
 useEffect(()=>{
  let active=true,sequence=0,url="";
  const pendingUrls=new Set<string>();
  function dispose(value:string){if(value){URL.revokeObjectURL(value);pendingUrls.delete(value)}}
  function clear(){dispose(url);url="";setImage(null)}
  async function load(){
   const current=++sequence;
   let pending="";
   try{
    const profile=await getUserProfile();
    if(!active||current!==sequence)return;
    if(profile.email.toLowerCase()!==account){clear();return}
    pending=profile.hasPhoto?await getProfilePhoto():"";
    if(pending)pendingUrls.add(pending);
    if(!active||current!==sequence){dispose(pending);return}
    // The session can change between the profile and photograph requests.
    const session=await getAuthClient().auth.getSession();
    if(!active||current!==sequence||session.error||session.data.session?.user.email?.toLowerCase()!==account){
     dispose(pending);
     if(active&&current===sequence)clear();
     return;
    }
    dispose(url);
    url=pending;
    pendingUrls.delete(pending);
    setImage({account,source:url});
   }catch{
    dispose(pending);
    if(active&&current===sequence)clear();
   }
  }
  void load();
  const channel=typeof BroadcastChannel!=="undefined"?new BroadcastChannel(accountChanged):null;
  if(channel)channel.onmessage=()=>void load();
  window.addEventListener(accountChanged,load);
  window.addEventListener("conflumix-forge-profile-changed",load);
  return()=>{
   active=false;sequence++;
   window.removeEventListener(accountChanged,load);
   window.removeEventListener("conflumix-forge-profile-changed",load);
   channel?.close();
   dispose(url);
   for(const pending of pendingUrls)dispose(pending);
  };
 },[account]);
 return source?<Image src={source} alt="" width={size} height={size} unoptimized style={{width:size,height:size,borderRadius:'50%',objectFit:'cover'}}/>:<span aria-hidden="true">{fallback.slice(0,1).toUpperCase()}</span>;
}
