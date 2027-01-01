// Existing credentials only. No factor/password/provider changes or credential/session export.
const assert=require('node:assert/strict'),fs=require('node:fs');
const {createClient}=require('../../apps/web/node_modules/@supabase/supabase-js');
const {readDemoCredential,loadDemoEnvironment}=require('../local-demo-credentials.cjs');
const output=process.argv[2];if(!output)throw Error('External evidence path required.');
const env=loadDemoEnvironment('community'),url=env.SUPABASE_URL,key=env.SUPABASE_PUBLISHABLE_KEY;
const report={utc:new Date().toISOString(),settings:{},results:[],invalidCredentials:null,scope:'Normal SDK authentication/refresh/local logout; session values stay inside SDK memory. No token/cookie extraction or password/factor/provider mutation.'};
const save=()=>fs.writeFileSync(output,JSON.stringify(report,null,2));
(async()=>{
 const settings=await fetch(url+'/auth/v1/settings',{headers:{apikey:key},signal:AbortSignal.timeout(30000)});assert.equal(settings.status,200);
 const body=await settings.json();
 report.settings={httpStatus:200,availablePublicFields:Object.keys(body),emailAutoConfirm:body.mailer_autoconfirm??body.email_autoconfirm??null,emailProviderEnabled:body.external?.email??null,googleProviderEnabled:body.external?.google??null,passwordMinimumPublicValue:body.password_min_length??null,otpExpiryPublicValue:body.mailer_otp_exp??null,otpLengthPublicValue:body.mailer_otp_length??null};save();
 for(const role of ['community','professional','haven']){
  const credential=readDemoCredential(role),client=createClient(url,key,{auth:{persistSession:false,autoRefreshToken:false,detectSessionInUrl:false}});
  let stage='sign-in';
  try{
   const signed=await client.auth.signInWithPassword({email:credential.DEMO_EMAIL,password:credential.DEMO_PASSWORD});assert.ok(!signed.error);
   const identity=signed.data.user?.email?.toLowerCase()===credential.DEMO_EMAIL.toLowerCase();assert.ok(identity);
   const issuedTokenLifetimeSeconds=signed.data.session?.expires_in??null;
   stage='verified-user';const user=await client.auth.getUser();assert.ok(!user.error&&user.data.user?.id===signed.data.user.id);
   const googleIdentityAlreadyLinked=!!user.data.user.identities?.some(x=>x.provider==='google');
   stage='read-only-factor-state';const factors=await client.auth.mfa.listFactors();assert.ok(!factors.error);
   const assurance=await client.auth.mfa.getAuthenticatorAssuranceLevel();assert.ok(!assurance.error);
   stage='normal-provider-refresh';const refreshed=await client.auth.refreshSession();assert.ok(!refreshed.error&&refreshed.data.user?.id===signed.data.user.id);
   stage='local-logout';const logout=await client.auth.signOut({scope:'local'});assert.ok(!logout.error);
   const after=await client.auth.getUser();assert.ok(after.error&&!after.data.user);
   report.results.push({role,passed:true,genuineAuthentication:identity,verifiedIdentity:true,issuedTokenLifetimeSeconds,normalProviderRefresh:true,localLogout:true,postLogoutUnauthenticated:true,totpFactorCount:factors.data.totp?.length??0,currentAssuranceLevel:assurance.data.currentLevel,nextAssuranceLevel:assurance.data.nextLevel,googleIdentityAlreadyLinked});
  }catch{report.results.push({role,passed:false,stage,category:'Acceptance unavailable; private provider diagnostics withheld'});process.exitCode=1;}
  finally{await client.auth.signOut({scope:'local'}).catch(()=>{});save();}
 }
 const credential=readDemoCredential('community'),invalid=createClient(url,key,{auth:{persistSession:false,autoRefreshToken:false}});
 const rejected=await invalid.auth.signInWithPassword({email:credential.DEMO_EMAIL,password:'Configuration04-deliberately-incorrect-credential-6d59d2'});
 report.invalidCredentials={passed:rejected.error?.code==='invalid_credentials',observedCategory:rejected.error?.code==='over_request_rate_limit'?'rate_limited':rejected.error?.code==='invalid_credentials'?'invalid_credentials':'other',attempts:1};
 if(!report.invalidCredentials.passed)process.exitCode=1;
 save();console.log(JSON.stringify({roles:report.results.length,passed:report.results.filter(x=>x.passed).length,invalidCredentialRejected:report.invalidCredentials.passed}));
})().catch(()=>{save();console.error('Provider acceptance unavailable; private diagnostics withheld.');process.exitCode=1;});
