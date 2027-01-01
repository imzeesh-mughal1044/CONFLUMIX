/* Pure fixtures: no provider network, account/factor/password changes or emails. */
const assert = require('node:assert/strict');
const fs = require('node:fs');
const ts = require('../../apps/web/node_modules/typescript');
require.extensions['.ts'] = (module, filename) => module._compile(ts.transpileModule(fs.readFileSync(filename,'utf8'), {compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022}}).outputText, filename);
const {handleAccountSecurity} = require('../../apps/web/src/lib/account-security-handler.ts');
const {SecurityActionBudget,hasRecentAuthentication} = require('../../apps/web/src/lib/account-security-policy.ts');
const {passwordFeedback} = require('../../apps/web/src/lib/password-feedback.ts');
let checks=0;
function check(condition,label){assert.ok(condition,label);checks++;}
const now=Date.now()/1000;
function fixture({aal='aal1',age=0,factors=[],verified=true}={}) {
 const calls=[];
 const auth={
  getUser:async()=>({data:{user:{id:'fixture-owner'}},error:null}),
  getClaims:async()=>({data:{claims:{sub:'fixture-owner',aal,amr:[{method:aal==='aal2'?'totp':'password',timestamp:now-age}]}},error:verified?null:{code:'invalid_jwt'}}),
  mfa:{listFactors:async()=>({data:{all:factors},error:null}),enroll:async()=>{calls.push('enroll');return{data:{id:'fixture-factor',totp:{secret:'fixture-only',qr_code:'fixture-only'}},error:null}},unenroll:async()=>{calls.push('remove');return{error:null}}},
  updateUser:async()=>{calls.push('password');return{error:null}},
  reauthenticate:async()=>{calls.push('reauthenticate');return{error:null}},
 };
 const budget=new SecurityActionBudget();
 return {calls,request:async(body,options={})=>handleAccountSecurity(new Request('http://localhost:3000/auth/security',{method:'POST',headers:{'content-type':'application/json',origin:'http://localhost:3000',...options.headers},body:typeof body==='string'?body:JSON.stringify(body)}),{auth},budget)};
}
(async()=>{
 const password={action:'change-password',password:'Moss9!At',confirmPassword:'Moss9!At'};
 let f=fixture();let r=await f.request(password,{headers:{origin:'https://unapproved.invalid'}});
 check(r.status===403&&f.calls.length===0,'Cross-origin change denied before provider writes');
 check((await f.request({...password,password:'1234567',confirmPassword:'1234567'})).status===400,'Server rejects below-eight password');
 check((await f.request({...password,confirmPassword:'other'})).status===400,'Server rejects confirmation mismatch');
 check((await f.request('x'.repeat(8193))).status===413,'Actual byte limit enforced');
 check((await f.request('not-json')).status===400,'Malformed JSON rejected');
 check((await f.request(password)).status===200&&f.calls[0]==='password','Eight-character new password accepted with recent verified primary auth');
 f=fixture({age:301});check((await f.request(password)).status===403&&f.calls.length===0,'Old primary auth cannot change password');
 f=fixture({verified:false});check((await f.request(password)).status===401&&f.calls.length===0,'Unverified claims cannot step up');
 const factor={id:'own-factor',factor_type:'totp',status:'verified'};
 f=fixture({factors:[factor]});check((await f.request(password)).status===403,'Enrolled owner needs MFA before sensitive change');
 f=fixture({aal:'aal2',age:301,factors:[factor]});check((await f.request(password)).status===403,'Old MFA is not fresh step-up');
 f=fixture({aal:'aal2',factors:[factor]});check((await f.request({action:'remove-factor',factorId:'foreign'})).status===404&&f.calls.length===0,'Foreign factor cannot be removed');
 check((await f.request({action:'remove-factor',factorId:'own-factor'})).status===200&&f.calls[0]==='remove','Fresh MFA permits own factor removal');
 f=fixture();check((await f.request({action:'enroll-totp',label:'My authenticator'})).status===200&&f.calls[0]==='enroll','Optional enrollment uses actual provider API boundary');
 f=fixture();for(let i=0;i<5;i++)await f.request({action:'reauthenticate'});
 r=await f.request({action:'reauthenticate'});check(r.status===429&&Number(r.headers.get('retry-after'))>0&&f.calls.length===5,'Per-account sensitive operation limit and retry guidance');
 check(!hasRecentAuthentication({aal:'aal2',amr:[{method:'totp',timestamp:now+60}]},true),'Future AMR rejected');
 check(!hasRecentAuthentication({aal:'aal2',amr:['totp']},true),'Untimestamped method is not proof of recent authentication');
 check(passwordFeedback('password123').includes('Easy-to-guess'),'Local common-pattern guidance');
 check(passwordFeedback('unrelated words can form a long passphrase').includes('Long passphrase'),'Passphrase guidance without forced character classes');
 check(passwordFeedback('')==='','No misleading strength score for empty input');
 console.log(`PASS: ${checks} server password, CSRF, MFA recency/ownership, body-limit, abuse-limit and advisory assertions; zero provider writes.`);
})().catch(error=>{console.error(error.message);process.exitCode=1});
