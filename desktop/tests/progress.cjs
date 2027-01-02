const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict');
const src=fs.readFileSync('ui/main.js','utf8');
const nodes={checking:{hidden:true},checkBar:{removeAttribute(k){delete this[k]}}};
let channel,fail=false;
const ctx={lang:'fr',t:k=>k,$:k=>nodes[k],text:(k,v)=>nodes[k]=v,
 window:{__TAURI__:{core:{Channel:class{}}}},
 invoke:async(op,{progress})=>{
  channel=progress;
  assert.equal(nodes.checking.hidden,false);
  const event={index:1,modules:19,title:'Visuals',done:12,total:0};
  progress.onmessage(event);
  assert.match(nodes.checkCount,/inventory.*12/);
  assert.equal(nodes.checkModule,'2 / 19 · Visuals');
  progress.onmessage({...event,total:24});
  assert.equal(nodes.checkBar.value,1.5/19);
  assert.match(nodes.checkCount,/checked.*12.*24/);
  if(fail)throw Error('offline');
  progress.onmessage({finishing:true});
  assert.equal(nodes.checkBar.value,undefined);
 }};
vm.runInNewContext(src.slice(src.indexOf('function showCheck'),src.indexOf('async function run')),ctx);
(async()=>{
 await ctx.api('scan');assert(nodes.checking.hidden);
 fail=true;await assert.rejects(ctx.api('scan'),/offline/);assert(nodes.checking.hidden);
 const before=nodes.checkCount;channel.onmessage({finishing:true});assert.equal(nodes.checkCount,before);
 console.log('Progress OK');
})().catch(err=>{console.error(err);process.exitCode=1});
