const {chromium}=require('playwright'),assert=require('node:assert/strict'),http=require('node:http'),fs=require('node:fs'),z=require('node:zlib');
const items=z.gunzipSync(fs.readFileSync('../build/catalogue.gz')).toString().split('\n').filter(l=>/^\d/.test(l)).map(l=>{
 const [id,code,title,local]=l.split('\t');
 return {id,title,code,base:code!=='17-Amis'&&(local!=='-'||['2988658895','2988659037','2983861458'].includes(id))}
});
const server=http.createServer((req,res)=>{
 const f=req.url==='/'?'index.html':req.url.slice(1);
 if(!['index.html','lang.js','more.js','main.js','style.css'].includes(f)){res.writeHead(404).end();return}
 res.setHeader('content-type',f.endsWith('.js')?'application/javascript':f.endsWith('css')?'text/css':'text/html');
 res.end(fs.readFileSync('ui/'+f))
});
(async()=>{
 await new Promise(r=>server.listen(0,'127.0.0.1',r));
 const browser=await chromium.launch({executablePath:process.env.CHROMIUM_PATH,args:['--disable-gpu']});
 try{
 const p=await browser.newPage({locale:'fr',viewport:{width:1150,height:780}});
 p.setDefaultTimeout(4500);const errors=[];p.on('pageerror',e=>errors.push(e.message));
 await p.addInitScript(items=>{
 window.calls=[];window.__TAURI__={core:{invoke:async(cmd,{op,input})=>{
 calls.push(op);
 if(op==='init')return {items,paths:{configs:['/test/Configuration/Gladius.xml'],roots:[]}};
 if(op==='scan')return {rows:items.filter(i=>input.ids.includes(i.id)).map((m,i)=>({...m,current:i<2?2-i:i+1,status:'ok'})),ready:true,changed:true,extras:[],disable:[],backups:['Gladius-1.xml'],conflicts:[],signature:'1C6BF82EB646',token:'abc'};
 if(op==='live'){if(!window.tested){window.tested=true;throw 'steam'}return [{id:input.ids[0],status:'download'}]}
 if(op==='download'){if(input.request.length!==1||input.token!=='abc')throw 'stale';return [{id:input.ids[0],status:'queued'}]}
 if(op==='preview')return {lists:[['a'],[]],token:'abc'};
 return null;
 }}}
 },items);
 await p.goto('http://127.0.0.1:'+server.address().port);
 await p.waitForSelector('tbody tr');assert.deepEqual(await p.evaluate(()=>calls),['init']);
 assert.equal(await p.locator('tbody tr').count(),14);
 await p.selectOption('#profile','extended');await p.focus('#scan');await p.keyboard.press('Enter');
 assert.equal(await p.locator('tbody tr').count(),29);
 assert.equal(await p.evaluate(()=>Object.values(strings).every(a=>a.length===Object.keys(languages).length&&a.every(Boolean))),true);
 await p.screenshot({path:'target/manager.png'});
 await p.click('#apply');await p.keyboard.press('Escape');
 assert.equal(await p.evaluate(()=>calls.includes('apply')),false);
 await p.click('#live');assert.match(await p.innerText('#msg'),/Steam/);
 await p.click('#live');await p.click('#download');await p.click('#accept');assert.match(await p.innerText('#msg'),/1/);
 await p.click('#navmulti');await p.fill('#peer','1c6bf82eb646');assert.match(await p.innerText('#match'),/identiques/);
 await p.click('#navmods');await p.click('#edit');await p.fill('#body input:first-child:not([type=checkbox])','Test');await p.click('#accept');
 await p.setViewportSize({width:800,height:580});
 for(const l of ['ru','zh','de','es','en','it','pt','pl','ja','fr']){
 await p.selectOption('#lang',l);
 assert(await p.evaluate(()=>document.documentElement.scrollWidth<=innerWidth&&document.querySelector('.scroll').clientHeight>=125),l)
 }
 await p.click('#scan');await p.click('#navsettings');await p.click('#restore');await p.click('#cancel');
 await p.click('#navmods');await p.fill('#filter','wildlands');assert.equal(await p.locator('tbody tr').count(),1);
 assert.deepEqual(errors,[]);console.log('UI OK: two sizes, ten languages, both collections, profile, dialogs, keyboard, error recovery, Steam mock, signature, filter');
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1}).finally(()=>server.close());
