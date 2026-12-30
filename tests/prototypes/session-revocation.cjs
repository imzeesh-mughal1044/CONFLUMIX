/* Isolated policy adapter. The caller must already have verified JWT issuer,
 * audience, signature, expiry and subject. No route or migration activates it. */
const uuid=/^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;
function revocationGuard(lookup,{now=()=>Date.now()/1000,timeoutMs=500}={}){
 if(timeoutMs<10||timeoutMs>2000)throw Error('Bounded decision deadline');
 return async function decide(claims,requestMemo=new Map()){
  const instant=now();
  if(!uuid.test(claims.sub||'')||!uuid.test(claims.session_id||'')||!Number.isFinite(claims.exp)||claims.exp<=instant)return{status:401,reason:'invalid_session_claims'};
  const key=claims.sub+':'+claims.session_id;
  // Request-local only. A positive decision cannot outlive the HTTP request.
  if(!requestMemo.has(key))requestMemo.set(key,(async()=>{
   const controller=new AbortController();let timer;
   try{
    const result=await Promise.race([lookup(claims.sub,claims.session_id,controller.signal),new Promise((_,reject)=>{timer=setTimeout(()=>{controller.abort();reject(Error('deadline'));},timeoutMs);})]);
    if(result?.active!==true)return{status:result?.active===false?401:503,reason:result?.active===false?'revoked_or_expired':'authority_unavailable'};
    if(!Number.isFinite(result.validUntil)||result.validUntil<=now()||claims.exp<=now())return{status:401,reason:'expired'};
    return{status:200,reason:'active'};
   }catch{return{status:503,reason:'authority_unavailable'};}
   finally{clearTimeout(timer);}
  })());
  const result=await requestMemo.get(key);
  return claims.exp<=now()?{status:401,reason:'expired'}:result;
 };
}
module.exports={revocationGuard};
