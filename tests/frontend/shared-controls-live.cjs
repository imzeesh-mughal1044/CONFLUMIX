// Actual React controls in a standalone fixture; not authenticated persistence evidence.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),{createRequire}=require('node:module');
const root=path.resolve(__dirname,'../..'),web=path.join(root,'apps/web'),installed=createRequire(path.join(web,'package.json'));
const webpack=installed('next/dist/compiled/webpack/webpack').webpack;
const dir=path.join(root,'tmp/shared-controls-visual');fs.mkdirSync(dir,{recursive:true});
const loader=path.join(dir,'typescript-loader.cjs'),empty=path.join(dir,'empty-loader.cjs');
fs.writeFileSync(loader,`const ts=require(${JSON.stringify(installed.resolve('typescript'))});module.exports=function(source){return ts.transpileModule(source,{fileName:this.resourcePath,compilerOptions:{module:ts.ModuleKind.ESNext,target:ts.ScriptTarget.ES2022,jsx:ts.JsxEmit.ReactJSX}}).outputText}`);
fs.writeFileSync(empty,'module.exports=function(){return ""}');
const extraCss=['src/components/system/dynamic-attribute-fields.css','src/components/system/theme-controls.css','src/components/system/searchable-choice.css','src/components/system/feedback.css','src/components/products/listing-specifications-editor.css'].map(file=>fs.readFileSync(path.join(web,file),'utf8')).join('\n');
(async()=>{
 await new Promise((resolve,reject)=>{const compiler=webpack({mode:'development',target:'web',devtool:false,entry:path.join(__dirname,'fixtures/shared-controls.tsx'),output:{path:dir,filename:'controls.js'},cache:false,resolve:{extensions:['.tsx','.ts','.js'],modules:[path.join(web,'node_modules'),'node_modules'],alias:{'@':path.join(web,'src'),'next/navigation$':path.join(__dirname,'fixtures/verification-navigation.cjs')}},module:{rules:[{test:/\.tsx?$/,use:loader},{test:/\.css$/,use:empty}]},performance:{hints:false}});compiler.run((error,stats)=>compiler.close(()=>error||stats.hasErrors()?reject(error||new Error(stats.toString({all:false,errors:true}))):resolve()))});
 const {chromium}=createRequire(path.join(root,'tmp/shared-testing/package.json'))('playwright');
 const browser=await chromium.launch({headless:true,executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe'}),results=[],errors=[];
 try{const page=await browser.newPage();page.on('pageerror',error=>errors.push(error.message));
  await page.goto('http://localhost:3000/donations',{waitUntil:'networkidle',timeout:120000});
  const styles=await page.locator('link[rel="stylesheet"]').evaluateAll(elements=>elements.map(element=>element.href));assert.ok(styles.length,'Actual compiled application styles must be available');
  const compiled=await Promise.all(styles.map(async href=>{const response=await page.request.get(href);assert.equal(response.status(),200);return response.text()}));const css=compiled.join('\n')+'\n'+extraCss;
  for(const width of [1920,1440,1024,768,390]){
   await page.setViewportSize({width,height:1100});await page.setContent(`<base href="http://localhost:3000/"><meta name="viewport" content="width=device-width,initial-scale=1"><style>${css}</style><div id="root"></div>`);await page.addScriptTag({path:path.join(dir,'controls.js')});
   await page.getByRole('heading',{name:'Controlled shared component verification'}).waitFor();
   const choice=page.locator('.shared-choice summary').first();await choice.click();const search=page.getByRole('searchbox',{name:'Search manufacturer or actual descriptive brand values'});await search.fill('Actual local maker');await page.getByRole('button',{name:'Use “Actual local maker”',exact:true}).click();assert.match(await page.locator('#values').innerText(),/Actual local maker/);
   await choice.focus();await page.keyboard.press('ArrowDown');await search.fill('Regional maker');await page.getByRole('button',{name:'Regional maker',exact:true}).waitFor();await search.press('ArrowDown');await page.keyboard.press('End');assert.equal(await page.getByRole('button',{name:'Regional maker',exact:true}).evaluate(e=>e===document.activeElement),true);await page.keyboard.press('Escape');assert.equal(await choice.evaluate(e=>e===document.activeElement),true);
   const confirm=page.locator('#confirm-fixture');await confirm.click();const dialog=page.getByRole('dialog',{name:'Confirm action'});await dialog.waitFor();assert.equal(await dialog.getByRole('button',{name:'Cancel',exact:true}).evaluate(e=>e===document.activeElement),true);await page.screenshot({path:path.join(dir,`confirm-${width}.png`)});await page.keyboard.press('Escape');await dialog.waitFor({state:'hidden'});await page.getByRole('status').filter({hasText:'Cancelled'}).waitFor();assert.equal(await confirm.evaluate(e=>e===document.activeElement),true);
   const geometry=await page.locator('.shared-attribute-field').evaluateAll(elements=>elements.map(e=>({width:e.getBoundingClientRect().width,height:e.getBoundingClientRect().height,overflow:e.scrollWidth>e.clientWidth+1})));assert.ok(geometry.every(e=>e.width>=220&&!e.overflow),JSON.stringify({width,geometry}));assert.equal(await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth),false);
   await page.screenshot({path:path.join(dir,`controls-${width}.png`),fullPage:true});results.push({width,passed:true,fields:geometry});
  }
  assert.deepEqual(errors,[]);fs.writeFileSync(path.join(dir,'results.json'),JSON.stringify({kind:'controlled actual React/CSS components, not authenticated acceptance',results,errors},null,2));console.log(`PASS ${results.length} responsive populated shared-control fixtures, custom choice, keyboard/focus and confirmation cancellation.`);
 }finally{await browser.close()}
})().catch(error=>{console.error(error);process.exitCode=1});
