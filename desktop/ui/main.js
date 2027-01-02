"use strict";
const $=id=>document.getElementById(id), storage=localStorage, invoke=window.__TAURI__.core.invoke;
const tabs=['mods','multi','diagnostics','settings'],langs=Object.keys(languages);
let lang=storage.lang||navigator.language.split('-')[0], items=[],profiles=JSON.parse(storage.profiles||'[]'),plan=null,live={},busy=false,signed=false,confirmTask;
const t=k=>strings[k]?.[langs.indexOf(lang)]||strings[k]?.[0]||k;
const text=(id,v)=>$(id).textContent=v, val=id=>$(id).value;
function el(tag,s,cls){const x=document.createElement(tag);x.textContent=s;if(cls)x.className=cls;return x}
function options(id,entries){$(id).replaceChildren(...entries.map(([key,s])=>new Option(s,key)))}
function tab(id){for(const k of tabs){$(k).hidden=k!==id;$('nav'+k).classList.toggle('active',k===id)}}
function locale(){
 document.documentElement.lang=lang;
 document.querySelectorAll('[data-t]').forEach(x=>x.textContent=t(x.dataset.t));
 document.querySelectorAll('[data-label]').forEach(x=>{x.placeholder=t(x.dataset.label);x.setAttribute('aria-label',x.placeholder)});
 for(const k of tabs)text('nav'+k,t(k));
}
function selected(){let p=profiles[Number(val('profile'))];return items.filter(m=>m.base||val('profile')==='extended'||p?.ids.includes(m.id))}
function profilesMenu(key){
 options('profile',[['official',t('official')+' · '+items.filter(m=>m.base).length],['extended',t('extended')+' · '+items.length],...profiles.map((p,i)=>[i,p.name+' · '+p.ids.length])]);
 $('profile').value=key;if(!val('profile'))$('profile').value='official';
}
function input(){return {config:val('config').trim(),roots:val('roots').split('\n').map(s=>s.trim()).filter(Boolean),ids:selected().map(m=>m.id),deep:!!plan?.deep,token:plan?.token||''}}
function showCheck(p){
 const bar=$('checkBar');
 if(p.finishing){
  bar.removeAttribute('value');text('checkModule',t('working'));text('checkCount','');return
 }
 const {index,modules,title,done,total}=p;
 text('checkModule',(index+1)+' / '+modules+' · '+title);
 const n=x=>x.toLocaleString(lang);
 if(total){
  bar.value=(index+done/total)/modules;
  text('checkCount',t('checked')+' · '+n(done)+' / '+n(total))
 }else{
  bar.value=index/modules;
  text('checkCount',t('inventory')+' · '+n(done))
 }
}
async function api(op,i={}){
 if(!['scan','apply','live','download'].includes(op))return invoke('action',{op,input:i,progress:new window.__TAURI__.core.Channel()});
 const progress=new window.__TAURI__.core.Channel();
 let active=true;
 progress.onmessage=p=>{if(active)showCheck(p)};
 showCheck({finishing:true});$('checking').hidden=false;
 try{return await invoke('action',{op,input:i,progress})}
 finally{active=false;$('checking').hidden=true}
}
async function run(fn){
 if(busy)return;busy=true;text('msg',t('working'));$('msg').className='busy';
 document.querySelectorAll('section,nav,header').forEach(x=>x.inert=true);
 try{const msg=await fn();text('msg',msg||'')}
 catch(e){text('msg',t('failed')+' · '+t(String(e)))}
 finally{busy=false;$('msg').className='';document.querySelectorAll('section,nav,header').forEach(x=>x.inert=false)}
}
function promptBox(title,body,cb){
 text('title',title);$('body').replaceChildren(body);confirmTask=cb;$('modal').showModal();$('cancel').focus()
}
$('cancel').onclick=()=>$('modal').close();
$('form').onsubmit=e=>{e.preventDefault();$('modal').close();run(confirmTask)};
function reset(){plan=null;live={};text('msg','');text('log','');render()}
function details(label,lines){const d=el('details','');d.append(el('summary',label+' · '+lines.length),el('div',lines.join('\n')));return d}
function compare(){
 const code=val('peer').trim().toUpperCase();
 text('match',!code||!plan?.signature?'':t(code===plan.signature?'same':'different'))
}
function render(){
 const list=plan?.rows||selected(),q=val('filter').toLocaleLowerCase();
 const tbody=$('rows');tbody.replaceChildren();
 list.forEach((m,i)=>{
 if(!(m.title+' '+m.id).toLocaleLowerCase().includes(q))return;
 const r=el('tr',''),name=el('td',m.title),s=live[m.id]?.status;
 name.title=m.id+' · '+(m.manifest||'—');if(m.detail)name.append(el('small',m.detail,'bad'));
 r.append(el('td',String(i+1).padStart(2,'0')),name,el('td',m.current||'—',m.current&&m.current!==i+1?'warn':''),el('td',t(m.status||'—'),!m.status?'':m.status==='ok'?'ok':m.status==='newer'?'warn':'bad'),el('td',t(s||'—'),s==='ok'?'ok':'warn'));tbody.append(r)
 });
 const problem=Object.values(live).some(r=>r.status!=='ok');
 text('summary',plan?t(!plan.ready||problem?'blocked':plan.changed?'changed':'ready')+' · '+list.length:t('profile')+' · '+list.length);
 $('apply').disabled=!plan?.ready||!plan.changed||problem;
 $('download').disabled=!Object.values(live).some(r=>r.status==='download');
 options('saves',(plan?.backups||[]).map(s=>[s,s]));$('restore').disabled=!val('saves');
 text('sig',plan?.signature||'—');compare();$('extras').replaceChildren(details(t('extras'),plan?.extras||[]));
 $('clashes').replaceChildren();
 if(plan?.deep){
 $('clashes').append(el('p',t('conflicts')+' · '+plan.conflicts.length));
 for(const [path,mods]of plan.conflicts)$('clashes').append(details(path,mods))
 }
 text('bottom',plan?.extras.length?t('extras')+' · '+plan.extras.length:plan?.signature||'Squad Armoury Manager')
}
async function scan(deep=false){
 const i={...input(),deep};reset();
 if(!i.config){tab('settings');throw 'config'}
 plan={...await api('scan',i),deep};render()
}
async function online(){
 await scan();
 live=Object.fromEntries((await api('live',input())).map(r=>[r.id,r]));render()
}
function editor(){
 const p=profiles[Number(val('profile'))],box=el('div',''),name=el('input','');
 name.value=p?.name||'';name.required=true;name.maxLength=42;name.placeholder=t('profile');box.append(name);
 const checks=[];for(const m of items){
 const label=el('label',''),c=el('input','');c.type='checkbox';c.checked=selected().includes(m);c.disabled=m.base;

 checks.push(c);label.append(c,' '+m.title);box.append(label)}
 if(p){const del=el('button',t('remove'));del.type='button';del.onclick=()=>{$('modal').close();promptBox(t('remove'),p.name,()=>{profiles.splice(profiles.indexOf(p),1);saveProfiles('official')})};box.append(del)}
 promptBox(t('edit'),box,()=>{
 if(!name.value.trim())throw 'profile';
 const obj={name:name.value.trim(),ids:items.filter((_,i)=>checks[i].checked).map(m=>m.id)};
 const idx=p?profiles.indexOf(p):profiles.length;profiles[idx]=obj;saveProfiles(String(idx));return t('saved')
 })
}
function saveProfiles(key){storage.profiles=JSON.stringify(profiles);profilesMenu(key);$('profile').onchange()}
async function init(retry=false){
 const info=await api('init');items=info.items;signed=info.signed;
 if(info.version)text('appVersion','Manager '+info.version);
 if(info.smoke){profilesMenu('official');render();return invoke('smoke_done',{count:$('rows').children.length})}
 profilesMenu(storage.profile||'official');
 options('configs',info.paths.configs.map(x=>[x,x]));
 const saved=JSON.parse(storage.paths||'null');
 $('config').value=(!retry&&saved?.config)||(info.paths.configs.length===1?info.paths.configs[0]:'');
 $('roots').value=(retry||!saved?info.paths.roots:saved.roots).join('\n');
 $('auto').checked=storage.auto==='1'||(signed&&storage.auto===undefined);
 reset();
 if(!retry&&$('auto').checked) return startupUpdates();
}
async function refresh(){
 const changed=await api('catalog');items=(await api('init')).items;reset();
 return t(changed?'saved':'ok')
}
async function startupUpdates(){
 // A failed catalogue request must not suppress a signed application update.
 let result;
 try{result=await refresh()}catch(e){result=t('failed')+' · '+t('catalog')}
 if(!signed)return result;
 try{const message=await upgrade();if(message&&message!==t("ok"))return message}catch(e){return result+' · '+t('upgrade')+' · '+t('failed')}
 return result
}
async function upgrade(){
 if(!signed)return t('signed');
 const version=await invoke('update',{version:''});
 if(!version)return t('ok');
 const install=async()=>t(await invoke('update',{version}));
 promptBox(t('upgrade'),version,install)
}
for(const k of tabs){const b=el('button','');b.id='nav'+k;b.onclick=()=>tab(k);$('tabs').append(b)}
options('lang',Object.entries(languages));if(!languages[lang])lang='en';$('lang').value=lang;
$('lang').onchange=()=>{lang=storage.lang=val('lang');locale();profilesMenu(val('profile'));text('msg','');render()};
$('profile').onchange=()=>{storage.profile=val('profile');reset()};
$('config').oninput=$('roots').oninput=reset;$('peer').oninput=compare;$('filter').oninput=render;
$('auto').onchange=()=>{
 storage.auto=$('auto').checked?'1':'0';
};
$('edit').onclick=editor;
const actions={
 scan:()=>scan(),deep:()=>scan(true),audit:()=>scan(true),live:online,
 download:()=>{const req=plan.rows.filter(m=>live[m.id]?.status==='download');
 promptBox(t('force'),t('warning')+'\n\n'+req.map(m=>m.title).join('\n'),async()=>{
 const rows=await api('download',{...input(),request:req.map(m=>m.id)});
 live=Object.fromEntries(rows.map(r=>[r.id,r]));render();return t('queued')+' · '+rows.filter(r=>r.status==='queued').length+'   /   '+t('live')
 })},
 apply:()=>promptBox(t('apply'),plan.rows.map((r,j)=>(j+1)+'   '+r.title).join('\n')+'\n\n'+t('disable')+'\n'+plan.disable.join('\n')+'\n'+t('extras')+'\n'+plan.extras.join('\n'),async()=>{await api('apply',input());await scan();return t('saved')}),
 restore:async()=>{const i={...input(),backup:val('saves')},p=await api('preview',i);
 promptBox(t('restore'),i.backup+'\n\n'+p.lists[0].join('\n')+'\n\n'+t('disable')+'\n'+p.lists[1].join('\n'),async()=>{await api('restore',{...i,token:p.token});await scan();return t('saved')})},
 detect:()=>init(true),remember:()=>{storage.paths=JSON.stringify(input());return t('saved')},
 read:async()=>{const data=await api('logs',input());text('log',data.join('\n')||'—')},
 catalog:refresh,upgrade,github:()=>api('github'),link:()=>api(val('profile')==='official'?'official':'extended')
};
for(const [id,fn]of Object.entries(actions))$(id).onclick=()=>run(fn);
locale();tab('mods');run(()=>init());
