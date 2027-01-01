/* Exact known-value guard for browser artifacts. Never prints matched values. */
const fs=require('node:fs'),path=require('node:path');
const output=process.argv[2];if(!output)throw Error('Specify external report path.');
const secrets=JSON.parse(fs.readFileSync(path.join(process.env.APPDATA,'Microsoft/UserSecrets/358379f0-303c-4c1f-93b2-43f9d9d8cb9e/secrets.json'),'utf8'));
const candidates=[];
for(const [name,value]of Object.entries(secrets)){
 if(typeof value!=='string'||value.length<16)continue;
 if(/Secret|Password|Analytics:ApiKey|Safepay:ApiKey|ConnectionStrings/i.test(name)&&!/Publishable/i.test(name))candidates.push({name,value});
 if(/ConnectionStrings/i.test(name)){
  const match=value.match(/(?:^|;)\s*(?:password|pwd)\s*=\s*(?:"((?:[^"]|"")*)"|([^;]*))/i);
  const password=(match?.[1]?.replace(/""/g,'"')??match?.[2])?.trim();
  if(password?.length>=12)candidates.push({name:name+':password-component',value:password});
 }
}
const roots=['apps/web/.tmp/geography-web-production/static','apps/web/public'];
const files=[];function walk(root){for(const item of fs.readdirSync(root,{withFileTypes:true})){const file=path.join(root,item.name);if(item.isDirectory())walk(file);else if(/\.(?:js|json|html|css|map|txt)$/i.test(file))files.push(file)}}
for(const root of roots){if(!fs.existsSync(root))throw Error('Browser artifact root unavailable');walk(root)}
const findings=[];let bytes=0;
for(const file of files){const value=fs.readFileSync(file,'utf8');bytes+=Buffer.byteLength(value);for(const candidate of candidates){
 if(value.includes(candidate.value)||value.includes(JSON.stringify(candidate.value).slice(1,-1)))findings.push({file:file.replaceAll('\\','/'),setting:candidate.name});
}}
const report={utc:new Date().toISOString(),files:files.length,bytes,knownPrivateCandidates:candidates.length,findings,
 limitation:'Exact configured-value and escaped-literal scan of browser/static text only. No values retained; not proof of all possible secrets, history, server logs or deployed configuration.'};
fs.writeFileSync(output,JSON.stringify(report,null,2));console.log(JSON.stringify({files:files.length,knownPrivateCandidates:candidates.length,findings:findings.length}));
if(findings.length)process.exitCode=1;
