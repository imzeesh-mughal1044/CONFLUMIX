/** Public catalogue scope only. Never use this helper for mutations or private account reads. */
export function publicGeographicParams(input:URLSearchParams){
 const params=new URLSearchParams(input);
 if(typeof window!=="undefined"&&!params.has("locationId")){
  const id=new URLSearchParams(window.location.search).get("locationId");
  if(id)params.set("locationId",id);
 }
 if(params.get("locationId")){params.delete("locality");params.delete("localityId");}
 return params;
}
