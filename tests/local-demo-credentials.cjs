const fs=require('node:fs'),path=require('node:path'),{execFileSync}=require('node:child_process');
const root=process.env.CONFLUMIX_DEMO_DIR||'F:/CONFLUMIX-DEMO';
function readDemoCredential(role){
 if(!['community','professional','haven'].includes(role))throw Error('Unknown approved credential role.');
 try{
  const value=JSON.parse(execFileSync('powershell.exe',['-NoProfile','-NonInteractive','-ExecutionPolicy','Bypass','-File',path.resolve(__dirname,'../scripts/Read-ConflumixDemoCredential.ps1'),'-Role',role],{encoding:'utf8',timeout:30000,stdio:['ignore','pipe','pipe']}));
  if(!value.DEMO_EMAIL||!value.DEMO_PASSWORD)throw Error();
  return value;
 }catch{throw Error('Approved encrypted local credential unavailable; use the masked setup command under the configured Windows user.');}
}
function loadDemoEnvironment(role='community'){
 const values=Object.fromEntries(fs.readFileSync(path.join(root,'.env'),'utf8').split(/\r?\n/).filter(l=>l&&!l.startsWith('#')&&l.includes('=')).map(l=>[l.slice(0,l.indexOf('=')).trim(),l.slice(l.indexOf('=')+1).trim()]));
 delete values.DEMO_PASSWORD;
 const publicFile=path.resolve(__dirname,'../apps/web/.env.local');
 if(fs.existsSync(publicFile))for(const line of fs.readFileSync(publicFile,'utf8').split(/\r?\n/)){
  const index=line.indexOf('=');if(index<0)continue;const key=line.slice(0,index).trim();
  if(key.startsWith('NEXT_PUBLIC_'))values[key]=line.slice(index+1).trim().replace(/^(["'])(.*)\1$/,'$2');
 }
 return {...values,...readDemoCredential(role)};
}
module.exports={readDemoCredential,loadDemoEnvironment};
