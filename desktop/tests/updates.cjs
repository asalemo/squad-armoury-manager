const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict');
const read=f=>fs.readFileSync('ui/'+f,'utf8');
const src=read('main.js');
const calls=[],ctx={signed:true,refresh:async()=>{throw Error('offline')},t:k=>k,
 promptBox:(title,v,accept)=>{ctx.accept=accept},
 invoke:async(cmd,{version})=>{assert.equal(cmd,'update');calls.push(version);return version?'installed':'2.1.0'}};
vm.createContext(ctx);
vm.runInContext(read('lang.js')+'\n'+read('more.js')+'\nthis.labels=strings.upgrade',ctx);
assert.equal(ctx.labels.filter(Boolean).length,10);
vm.runInContext(src.slice(src.indexOf('async function startupUpdates'),src.indexOf('for(const k of tabs){const b=')),ctx);
(async()=>{
 await ctx.startupUpdates();assert.deepEqual(calls,['']);
 await ctx.accept();assert.deepEqual(calls,['','2.1.0']);
 calls.length=0;await ctx.startupUpdates();assert.deepEqual(calls,['']);
 calls.length=0;await ctx.upgrade();assert.deepEqual(calls,['']);
 ctx.signed=false;calls.length=0;await ctx.startupUpdates();assert.deepEqual(calls,[]);
 console.log('Update flow OK');
})().catch(err=>{console.error(err);process.exitCode=1});
