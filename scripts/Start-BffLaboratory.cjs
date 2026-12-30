/* Explicitly opt-in local pilot. Not imported by the web app or deployment. */
const {createBffLaboratory}=require('../tests/prototypes/bff-session-server.cjs');
const {bffProviderConfiguration}=require('../tests/prototypes/bff-provider.cjs');
if(process.argv.length!==3||process.argv[2]!=='--loopback-pilot')throw Error('Use --loopback-pilot for the isolated local laboratory.');
const lab=createBffLaboratory({...bffProviderConfiguration(),apiOrigin:'http://localhost:5000',port:3200});
lab.server.on('error',()=>{console.error('Pilot listener unavailable; existing processes were preserved.');process.exitCode=1;});
let stopping=false;
const stop=async()=>{if(stopping)return;stopping=true;await lab.close();};
process.once('SIGINT',()=>void stop());process.once('SIGTERM',()=>void stop());
lab.listen().then(origin=>console.log('Isolated pilot available at '+origin+'; Ctrl+C stops only this pilot. Normal services and cookies are unchanged.')).catch(()=>{console.error('Pilot startup unavailable; private diagnostics withheld.');process.exitCode=1;});
