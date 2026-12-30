/* Isolated HTTP laboratory only. No application routes/imports or global flag.
 * Provider clients/tokens/PKCE verifiers live only in this bounded process.
 * A restart deliberately requires pilot sign-in; this is not a durable rollout. */
const http = require('node:http');
const {randomBytes,randomUUID} = require('node:crypto');
const {performance} = require('node:perf_hooks');

function createBffLaboratory({createProvider,apiOrigin,providerOrigin,port=0,clock=Date.now,transport=fetch}) {
  const upstream=new URL(apiOrigin),provider=new URL(providerOrigin);
  const loopback=u=>['localhost','127.0.0.1','[::1]'].includes(u.hostname);
  if((upstream.protocol!=='https:'&&!(upstream.protocol==='http:'&&loopback(upstream)))||upstream.pathname!=='/'||upstream.username||upstream.password||upstream.search||upstream.hash||provider.protocol!=='https:')throw Error('Fixed trusted origins required.');
  const sessions=new Map(),ttl=30*60*1000,maxSessions=8;
  let active=0,loginWindow=0,loginAttempts=0;
  const cookieName='conflumix-bff-lab';
  const metrics={requests:0,refreshes:0,failures:0,totalMs:0};
  const origin=()=>`http://127.0.0.1:${server.address()?.port||port}`;
  function expire(){for(const [id,s] of sessions)if(s.expires<=clock()){s.closed=true;sessions.delete(id);}}
  function cookie(id,remember=false){return `${cookieName}=${id}; HttpOnly; SameSite=Lax; Path=/${remember?'; Max-Age=1800':''}`;}
  function newSession(){expire();if(sessions.size>=maxSessions)throw Error('Pilot session capacity');const id=randomBytes(32).toString('hex'),s={client:createProvider(),expires:clock()+ttl,closed:false,queue:Promise.resolve()};sessions.set(id,s);return{id,s};}
  function identify(req){const match=(req.headers.cookie||'').split(';').map(x=>x.trim()).find(x=>x.startsWith(cookieName+'='));const id=match?.slice(cookieName.length+1);return{id,s:id&&sessions.get(id)};}
  async function identity(s){
    // One refresh owner per pilot session, including concurrent browser tabs.
    const work=s.queue.then(async()=>{
      if(s.closed||s.expires<=clock())return null;
      const current=await s.client.auth.getSession();
      if(current.error||!current.data.session)return null;
      if(current.data.session.expires_at*1000<=clock()+60000){
        const refreshed=await s.client.auth.refreshSession();if(refreshed.error||!refreshed.data.session)return null;metrics.refreshes++;
      }
      const verified=await s.client.auth.getUser();if(verified.error||!verified.data.user)return null;
      const session=await s.client.auth.getSession();
      if(session.error||session.data.session?.user.id!==verified.data.user.id||s.closed)return null;
      return{user:verified.data.user,token:session.data.session.access_token};
    });
    s.queue=work.then(()=>undefined,()=>undefined);return work;
  }
  async function read(req,max){const parts=[];let size=0;for await(const chunk of req){size+=chunk.length;if(size>max||parts.length>=4096){const e=Error('Bound');e.status=413;throw e;}parts.push(chunk);}return Buffer.concat(parts);}
  function send(res,status,value,headers={}){
    res.writeHead(status,{'cache-control':'private, no-store','x-content-type-options':'nosniff','referrer-policy':'no-referrer',...headers});
    res.end(value===undefined?undefined:typeof value==='string'||Buffer.isBuffer(value)?value:JSON.stringify(value));
  }
  async function closeSession(id,s){if(!s)return;s.closed=true;sessions.delete(id);await s.queue;await s.client.auth.signOut({scope:'local'});}
  const server=http.createServer(async(req,res)=>{
    const start=performance.now();metrics.requests++;expire();
    const controller=new AbortController(),timeout=setTimeout(()=>controller.abort(),20000);timeout.unref();
    res.on('close',()=>{if(!res.writableEnded)controller.abort();});
    try{
      if(req.headers.host!==new URL(origin()).host||!['127.0.0.1','::ffff:127.0.0.1','::1'].includes(req.socket.remoteAddress))return send(res,403);
      const url=new URL(req.url,origin()),mutation=!['GET','HEAD'].includes(req.method);
      if(mutation&&(req.headers.origin!==origin()||(req.headers['sec-fetch-site']&&req.headers['sec-fetch-site']!=='same-origin')))return send(res,403);
      if(active>=4)return send(res,503,undefined,{'retry-after':'1'});
      active++;
      try{
        const {id,s}=identify(req);
        if(url.pathname==='/'&&req.method==='GET')return send(res,200,
          '<!doctype html><html lang="en"><meta charset="utf-8"><title>CONFLUMIX isolated authentication laboratory</title><h1>Isolated authentication laboratory</h1><p>This pilot uses separate process-memory sessions. Normal application cookies remain unchanged.</p><form id="login"><label>Email <input name="email" type="email" autocomplete="username" required></label><label>Password <input name="password" type="password" autocomplete="current-password" required></label><button>Sign in to pilot</button></form><button id="google" type="button">Continue with Google pilot</button><button id="logout" type="button">Sign out of pilot only</button><p id="status" role="status"></p><p><a href="/session">Verify pilot identity</a> <a href="/bff/api/account/profile">Read own profile through pilot</a></p><script src="/lab.js" defer></script></html>',
          {'content-type':'text/html; charset=utf-8','content-security-policy':"default-src 'self'; script-src 'self'; object-src 'none'; base-uri 'none'; frame-ancestors 'none'; form-action 'self'"});
        if(url.pathname==='/lab.js'&&req.method==='GET')return send(res,200,
          `const status=document.querySelector('#status');document.querySelector('#login').addEventListener('submit',async e=>{e.preventDefault();const form=e.currentTarget;try{const r=await fetch('/session/login',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({email:form.elements.email.value,password:form.elements.password.value})});status.textContent=r.ok?'Pilot signed in. Verify the identity before any operation.':'Pilot sign-in unavailable.';}catch{status.textContent='Pilot service unavailable.';}finally{form.elements.password.value='';}});document.querySelector('#google').addEventListener('click',async()=>{try{const r=await fetch('/session/oauth',{method:'POST'});if(!r.ok)throw Error();const data=await r.json();location.assign(data.url);}catch{status.textContent='Google pilot unavailable. Check the approved redirect configuration.';}});document.querySelector('#logout').addEventListener('click',async()=>{try{const r=await fetch('/session/logout',{method:'POST'});status.textContent=r.ok?'Pilot signed out.':'Pilot sign-out could not be confirmed.';}catch{status.textContent='Pilot service unavailable.';}});`,
          {'content-type':'application/javascript; charset=utf-8'});
        if(url.pathname==='/health'&&req.method==='GET')return send(res,200,{status:'isolated laboratory'});
        if(url.pathname==='/session/login'&&req.method==='POST'){
          if(clock()-loginWindow>=60000){loginWindow=clock();loginAttempts=0;}if(++loginAttempts>20)return send(res,429,undefined,{'retry-after':'60'});
          if(!req.headers['content-type']?.startsWith('application/json'))return send(res,415);
          const input=JSON.parse((await read(req,8192)).toString('utf8'));
          if(typeof input.email!=='string'||input.email.length>254||typeof input.password!=='string'||Buffer.byteLength(input.password)>1024)return send(res,400);
          // Login deliberately accepts existing passwords; prospective policy is
          // enforced by the existing creation/change boundaries, not by login.
          const next=newSession();
          try{
            const result=await next.s.client.auth.signInWithPassword({email:input.email,password:input.password});
            if(result.error||!await identity(next.s)){next.s.closed=true;sessions.delete(next.id);return send(res,401,{error:'Sign-in unavailable.'});}
            await closeSession(id,s);
            return send(res,200,{authenticated:true},{'set-cookie':cookie(next.id,input.remember===true),'content-type':'application/json'});
          }catch(error){next.s.closed=true;sessions.delete(next.id);throw error;}
        }
        if(url.pathname==='/session/oauth'&&req.method==='POST'){
          const next=newSession();
          try{
            const result=await next.s.client.auth.signInWithOAuth({provider:'google',options:{redirectTo:origin()+'/oauth/callback',skipBrowserRedirect:true,queryParams:{prompt:'select_account'}}});
            if(result.error||!result.data.url)throw Error('OAuth unavailable');
            const target=new URL(result.data.url);
            if(target.origin!==provider.origin||target.pathname!=='/auth/v1/authorize')throw Error('OAuth destination');
            next.s.oauth=true;next.s.expires=clock()+5*60*1000;
            return send(res,200,{url:target.href},{'set-cookie':cookie(next.id),'content-type':'application/json'});
          }catch(error){next.s.closed=true;sessions.delete(next.id);throw error;}
        }
        if(url.pathname==='/oauth/callback'&&req.method==='GET'){
          const code=url.searchParams.get('code');
          if(!s?.oauth||!code||code.length>4096)return send(res,400);
          const result=await s.client.auth.exchangeCodeForSession(code);
          if(result.error||!await identity(s))return send(res,401);
          // Rotate the opaque cookie after authentication; no legacy cookie touched.
          const rotated=randomBytes(32).toString('hex');sessions.delete(id);s.oauth=false;s.expires=clock()+ttl;sessions.set(rotated,s);
          return send(res,303,undefined,{'location':'/session','set-cookie':cookie(rotated)});
        }
        if(url.pathname==='/session/logout'&&req.method==='POST'){
          await closeSession(id,s);return send(res,204,undefined,{'set-cookie':`${cookieName}=; HttpOnly; SameSite=Lax; Path=/; Max-Age=0`});
        }
        if(!s)return send(res,401);
        const auth=await identity(s);if(!auth)return send(res,401);
        if(url.pathname==='/session'&&req.method==='GET')return send(res,200,{authenticated:true,userId:auth.user.id},{'content-type':'application/json'});
        if(url.pathname==='/storage/upload'&&req.method==='POST'){
          const bucket=url.searchParams.get('bucket'),objectPath=url.searchParams.get('path'),type=req.headers['content-type'];
          if(!['product-media','seller-verification'].includes(bucket)||!objectPath||!new RegExp('^'+auth.user.id+'/[a-f0-9-]{36}\\.(jpg|png|webp|mp4)$','i').test(objectPath))return send(res,400);
          const data=await read(req,5*1024*1024);
          if(!data.length||!['image/jpeg','image/png','image/webp',...(bucket==='product-media'?['video/mp4']:[])].includes(type))return send(res,415);
          // Normal owner SDK and existing RLS; no privileged key. Association is
          // still a separate authenticated API operation. Public shop uploads
          // require the reviewed quarantine/release gate before pilot support.
          const result=await s.client.storage.from(bucket).upload(objectPath,data,{contentType:type,upsert:false});
          return send(res,result.error?422:201,result.error?{error:'Upload rejected.'}:{objectPath},{'content-type':'application/json'});
        }
        if(!url.pathname.startsWith('/bff/api/')||/%2f|%5c|\\|%2e/i.test(req.url))return send(res,404);
        if(!['GET','HEAD','POST','PUT','PATCH','DELETE'].includes(req.method))return send(res,405);
        const destination=new URL(url.pathname.slice(4)+url.search,upstream);
        if(destination.origin!==upstream.origin)return send(res,400);
        const headers=new Headers({authorization:'Bearer '+auth.token,accept:req.headers.accept||'application/json'});
        if(req.headers['content-type'])headers.set('content-type',req.headers['content-type']);
        const body=mutation?await read(req,8*1024*1024):undefined;
        if(s.closed)return send(res,401);
        const response=await transport(destination,{method:req.method,headers,body,redirect:'manual',cache:'no-store',signal:controller.signal});
        if(response.status>=300&&response.status<400){await response.body?.cancel();return send(res,502);}
        const outgoing={};for(const name of ['content-type','content-disposition','retry-after'])if(response.headers.has(name))outgoing[name]=response.headers.get(name);
        const parts=[];let size=0;
        if(response.body)for await(const chunk of response.body){size+=chunk.length;if(size>8*1024*1024)throw Error('Response bound');parts.push(Buffer.from(chunk));}
        outgoing['server-timing']=`bff;dur=${(performance.now()-start).toFixed(1)}`;
        return send(res,response.status,req.method==='HEAD'?undefined:Buffer.concat(parts),outgoing);
      }finally{active--;}
    }catch(error){metrics.failures++;if(!res.headersSent)send(res,error.status===413?413:error instanceof SyntaxError?400:503,{error:'Laboratory request unavailable.'});else res.destroy();}
    finally{clearTimeout(timeout);metrics.totalMs+=performance.now()-start;}
  });
  server.requestTimeout=25000;server.headersTimeout=10000;server.maxHeadersCount=50;
  return{server,origin,metrics,sessions,listen:()=>new Promise(resolve=>server.listen(port,'127.0.0.1',()=>resolve(origin()))),close:async()=>{
    const remaining=[...sessions.entries()];
    for(const [id,s] of remaining)await closeSession(id,s).catch(()=>undefined);
    sessions.clear();await new Promise(resolve=>server.close(resolve));
  }};
}
module.exports={createBffLaboratory};
