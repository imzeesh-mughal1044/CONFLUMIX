// Two fresh browser contexts, normal sign-in and genuine read-only ownership checks.
// Passwords come from the existing helper's OS-protected local configuration.
const assert=require('node:assert/strict');
const {fs,path,chromium,login}=require('./relay-resale-browser.cjs');
const output=path.resolve('.tmp/sidebar-standardization');
(async()=>{const browser=await chromium.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true});const sessions=[];
try{for(let attempt=1;attempt<=2;attempt++){
 const context=await browser.newContext({viewport:{width:1440,height:1000}});const page=await context.newPage();
 let identity=null,organization=null;
 page.on('response',async r=>{try{if(r.status()!==200)return;const pathname=new URL(r.url()).pathname;if(pathname==='/api/auth/me'){const x=await r.json();identity={email:x.email,accountId:x.accountId};}if(pathname==='/api/haven/organization/me'){const x=await r.json();organization={eligible:x.eligible,id:x.organization?.id,name:x.organization?.profile?.name};}}catch{/* Response can be cancelled on context disposal. */}});
 try{
  await login(page,'haven','/dashboard/donations');
  await page.waitForFunction(()=>document.querySelector('.workspace-identity__name')?.textContent==='Khidmat-e-Khalq',undefined,{timeout:90000});
  for(let i=0;i<120&&(!identity||!organization);i++)await page.waitForTimeout(500);
  assert.equal(identity?.email?.toLowerCase(),'skill.learn1603@gmail.com');assert.equal(identity?.accountId,'0826982b-b2b0-4bd1-a6ef-1ef16022ca6a');
  assert.equal(organization?.eligible,true);assert.equal(organization?.id,'0eeb2164-2d24-44c5-a336-6a4f6e82ba28');
  assert.equal(new URL(page.url()).pathname,'/dashboard/donations');
  sessions.push({attempt,status:'PASS',identity,organization,freshContext:true,sessionExported:false});
  await page.screenshot({path:path.join(output,`haven-reusable-auth-${attempt}.png`)});
  console.log(`HAVEN fresh browser sign-in ${attempt}: PASS`);
 }catch{sessions.push({attempt,status:'INCOMPLETE',sessionExported:false});process.exitCode=1;console.log(`HAVEN fresh browser sign-in ${attempt}: incomplete; no sensitive diagnostics emitted`);}finally{await context.close();}
}}
finally{await browser.close();fs.writeFileSync(path.join(output,'haven-browser-auth.json'),JSON.stringify({sessions,passwordsOrTokensSaved:false},null,2));}
})().catch(()=>{console.error('HAVEN browser verification stopped; sensitive diagnostics suppressed.');process.exitCode=1;});
