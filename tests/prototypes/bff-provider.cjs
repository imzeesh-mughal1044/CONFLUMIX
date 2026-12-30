// Real supported SDK adapter for the explicitly started loopback laboratory.
// Public configuration only. Session/PKCE storage is per-client process memory.
const fs=require('node:fs');
const {createClient}=require('../../apps/web/node_modules/@supabase/supabase-js');
function bffProviderConfiguration(){
 const text=fs.readFileSync('apps/web/.env.local','utf8');
 const read=name=>{const line=text.split(/\r?\n/).find(x=>x.startsWith(name+'='));return line?.slice(name.length+1).trim().replace(/^(["'])(.*)\1$/,'$2');};
 const url=read('NEXT_PUBLIC_SUPABASE_URL'),key=read('NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY');
 if(!url||!key||new URL(url).protocol!=='https:')throw Error('Existing public provider configuration required.');
 return{providerOrigin:new URL(url).origin,createProvider:()=>{
  const storage=new Map();return createClient(url,key,{global:{fetch:(input,init)=>fetch(input,{...init,redirect:'error',signal:init?.signal?AbortSignal.any([init.signal,AbortSignal.timeout(15000)]):AbortSignal.timeout(15000)})},auth:{flowType:'pkce',detectSessionInUrl:false,autoRefreshToken:false,persistSession:true,
   storage:{getItem:k=>storage.get(k)||null,setItem:(k,v)=>storage.set(k,v),removeItem:k=>storage.delete(k)}}});
 }};
}
module.exports={bffProviderConfiguration};
