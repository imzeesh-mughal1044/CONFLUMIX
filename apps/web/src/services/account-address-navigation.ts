const uuid=/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
export function havenDeliveryReturnHref(id:string){return uuid.test(id)?`/dashboard/donations/contributions?sponsorshipId=${encodeURIComponent(id)}&deliveryConsent=1`:null;}
export function safeAddressReturnHref(value:string|null){
 if(!value||!value.startsWith('/')||value.startsWith('//'))return null;
 try{const u=new URL(value,'https://conflumix.invalid');if(u.origin!=='https://conflumix.invalid'||u.pathname!=='/dashboard/donations/contributions'||u.searchParams.get('deliveryConsent')!=='1')return null;return havenDeliveryReturnHref(u.searchParams.get('sponsorshipId')??'');}catch{return null;}
}
export function havenDeliveryAddressHref(id:string,add=false){const back=havenDeliveryReturnHref(id);return back?`/account/settings?returnTo=${encodeURIComponent(back)}${add?'&addressAction=add':''}#addresses`:'/account/settings#addresses';}
