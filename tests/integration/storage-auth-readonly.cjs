const __demoCredentialProtection=require('../local-demo-credentials.cjs');
/* Existing accounts only. No uploads, record edits, provider settings, passwords,
 * browser-session extraction or saved capabilities. Signing is an owner read. */
const fs=require('node:fs'),assert=require('node:assert/strict');
const {createClient}=require('../../apps/web/node_modules/@supabase/supabase-js');
const {accounts}=require('../frontend/relay-resale-browser.cjs');
const output=process.argv[2];if(!output)throw Error('Specify external redacted result path.');
const config=__demoCredentialProtection.loadDemoEnvironment('community');
const url=config.NEXT_PUBLIC_SUPABASE_URL,key=config.NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY;
if(new URL(url).hostname!=='ddjwwkhvtcmuwkjjukbk.supabase.co')throw Error('Unexpected project.');
const report={utc:new Date().toISOString(),checks:[],identities:[],failures:[]};
const check=(condition,label)=>{assert.ok(condition,label);report.checks.push(label)};
const clients=[];
(async()=>{
 for(const role of ['community','professional']){
  const client=createClient(url,key,{auth:{persistSession:false,autoRefreshToken:false,detectSessionInUrl:false}});clients.push(client);
  const credential=accounts[role];const signed=await client.auth.signInWithPassword({email:credential.DEMO_EMAIL,password:credential.DEMO_PASSWORD});
  check(!signed.error&&Boolean(signed.data.session),'Existing '+role+' sign-in');
  const identity=await client.auth.getUser();check(!identity.error&&identity.data.user?.email?.toLowerCase()===credential.DEMO_EMAIL.toLowerCase(),'Provider-verified '+role+' identity');
  const claims=await client.auth.getClaims();check(!claims.error&&claims.data?.claims.sub===identity.data.user.id,'Verified '+role+' JWT claims');
  const factors=await client.auth.mfa.listFactors();check(!factors.error,'Read-only '+role+' factor inventory');
  report.identities.push({role,identityVerified:true,aal:claims.data.claims.aal,verifiedFactorCount:factors.data.all.filter(f=>f.status==='verified').length,
    recentTimestampedAmr:claims.data.claims.amr?.some(value=>typeof value.timestamp==='number'&&Date.now()/1000-value.timestamp>=-30&&Date.now()/1000-value.timestamp<=300)??false});
 }
 const owner=clients[0];const session=(await owner.auth.getSession()).data.session;
 const response=await fetch('http://localhost:5000/api/seller/trove/products?pageSize=20',{headers:{Authorization:'Bearer '+session.access_token},signal:AbortSignal.timeout(30000)});
 check(response.status===200,'Existing TROVE owner accepted by live JWT/API boundary');
 const products=await response.json();const media=products.flatMap(product=>product.media??[]).find(image=>image.mimeType?.startsWith('image/'));
 check(Boolean(media?.objectPath),'Existing owner image available without upload');
 const unsigned=new URL('/storage/v1/object/public/product-media/'+media.objectPath.split('/').map(encodeURIComponent).join('/'),url);
 const publicAttempt=await fetch(unsigned,{headers:{apikey:key},signal:AbortSignal.timeout(15000)});await publicAttempt.arrayBuffer();
 check([400,401,403,404].includes(publicAttempt.status),'Private product bucket denies anonymous public-object delivery');
 const foreign=await clients[1].storage.from('product-media').createSignedUrl(media.objectPath,10);
 check(!foreign.data?.signedUrl,'Foreign account cannot sign the owner image');
 const capability=await owner.storage.from('product-media').createSignedUrl(media.objectPath,1);
 check(!capability.error&&Boolean(capability.data?.signedUrl),'Owner can issue a short-lived signed read');
 const valid=await fetch(capability.data.signedUrl,{headers:{'Cache-Control':'no-cache'},signal:AbortSignal.timeout(15000)});await valid.arrayBuffer();
 check(valid.status===200,'Authorized signed image read succeeds');
 await new Promise(resolve=>setTimeout(resolve,4000));
 const expired=await fetch(capability.data.signedUrl,{headers:{'Cache-Control':'no-cache'},signal:AbortSignal.timeout(15000)});await expired.arrayBuffer();
 report.expiredSignedReadStatus=expired.status;
 check([400,401,403].includes(expired.status),'Expired signed read is denied');
})().catch(error=>{report.failures.push({category:error.name,check:error instanceof assert.AssertionError?error.message.split('\n')[0]:'Read-only provider/storage verification unavailable'});process.exitCode=1;}).finally(async()=>{
 for(const client of clients)try{await client.auth.signOut({scope:'local'})}catch{/* no other device action */}
 fs.writeFileSync(output,JSON.stringify(report,null,2));console.log(JSON.stringify({checks:report.checks.length,failures:report.failures.length}));
});
