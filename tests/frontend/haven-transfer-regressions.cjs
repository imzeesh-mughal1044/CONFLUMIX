// File-format regression only; no browser/API/database writes.
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),Module=require('node:module');
const web=path.resolve('apps/web'),installed=Module.createRequire(path.join(web,'package.json')),ts=installed('typescript');
for(const ext of ['.ts','.tsx'])require.extensions[ext]=(module,file)=>module._compile(ts.transpileModule(fs.readFileSync(file,'utf8'),{compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022,esModuleInterop:true},fileName:file}).outputText,file);
const original=Module._load;Module._load=function(id,parent,main){return original.call(this,id.startsWith('@/')?path.join(web,'src',id.slice(2)):id,parent,main);};
const{parseHavenResourceTable,downloadDonationExport}=require(path.join(web,'src/services/donation-import-export.ts'));
(async()=>{let checks=0;const check=(a,b)=>{assert.deepEqual(a,b);checks++;};
const rows=await parseHavenResourceTable(new File(['title,description,quantity\r\n"Books, used","Line one\nLine two with ""quotes""",2'],'resources.csv',{type:'text/csv'}));check(rows[1],['Books, used','Line one\nLine two with "quotes"','2']);
const Excel=installed('exceljs'),workbook=new Excel.Workbook();workbook.addWorksheet('Resources').addRows([['title','quantity'],['Community books',4]]);const data=await workbook.xlsx.writeBuffer();check(await parseHavenResourceTable(new File([data],'resources.xlsx')),[['title','quantity'],['Community books','4']]);
workbook.addWorksheet('Unexpected second sheet').addRow(['x']);await assert.rejects(()=>workbook.xlsx.writeBuffer().then(buffer=>parseHavenResourceTable(new File([buffer],'multiple.xlsx'))));checks++;
for(const file of [new File(['title'],'empty.csv'),new File(['x'.repeat(2*1024*1024+1)],'large.csv'),new File(['title\n'+Array(101).fill('row').join('\n')],'rows.csv'),new File(['title\nrow'],'wrong.txt')]){await assert.rejects(()=>parseHavenResourceTable(file));checks++;}
let captured,download;const create=URL.createObjectURL,revoke=URL.revokeObjectURL;URL.createObjectURL=blob=>(captured=blob,'blob:controlled');URL.revokeObjectURL=()=>{};global.document={createElement:()=>({set download(value){download=value;},set href(value){},click(){}})};
try{await downloadDonationExport([{title:'Books, used',quantity:2}],'csv');assert(download.endsWith('.csv'));const csv=await captured.text();assert(csv.includes('"Books, used"'));checks++;await downloadDonationExport([{title:'Books',quantity:2}],'xlsx');assert(download.endsWith('.xlsx'));const decoded=new Excel.Workbook();await decoded.xlsx.load(await captured.arrayBuffer());check(decoded.worksheets[0].getRow(2).getCell(1).text,'Books');}finally{URL.createObjectURL=create;URL.revokeObjectURL=revoke;delete global.document;}
console.log(`PASS: ${checks} CSV/XLSX quoting, multiline, round-trip export, single-sheet and bounded import checks; no business writes.`);
})().catch(error=>{console.error(error.message);process.exitCode=1;});
