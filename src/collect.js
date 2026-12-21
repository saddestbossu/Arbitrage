(()=>{
const refs=@REFS@,meta=@META@,records=@RECORDS@,files=@FILES@;
const onlyEvents=@ONLY@;const task=window.__arbTask={id:'@ID@',progress:'Проверяем карточку',done:false};
const pause=n=>new Promise(r=>{const end=Date.now()+n;const finish=()=>{if(task.tick===tick)task.tick=null;r()};const tick=()=>{if(Date.now()>=end)finish()};task.tick=tick;setTimeout(finish,n)});
const visible=el=>!!el?.offsetWidth;
const pick=(root,s)=>[...root.querySelectorAll(s)].filter(visible);
const check=()=>{if(window.__arbTask!==task)throw Error('Проверка отменена');if(visible(document.querySelector('#pravocaptcha-input')))throw Error('КАД запрашивает код проверки')};
const data={first:[],events:[],records:[],links:[],refs:{people:[],references:[]},sources:[],warnings:[],judges:[],acts:[],text:'',court:'',numbers:[]};
const people=new Set(),docs=new Set(),seenRef=new Set();
function merge(el){
 if(onlyEvents)return;const v=refs(el);
 for(const p of v.people){const id=JSON.stringify(p);if(!people.has(id)){people.add(id);data.refs.people.push(p)}}
 for(const ref of v.references){const id=JSON.stringify(ref);if(!seenRef.has(id)||el===document)data.refs.references.push(ref);seenRef.add(id)}
 for(const pair of files(el)){if(!docs.has(pair[1])){docs.add(pair[1]);data.links.push(pair)}}
}
const pager=el=>pick(el,'.js-chrono-pagination')[0];
const active=el=>Number(pager(el)?.querySelector('.js-chrono-pagination-pager-item--active')?.innerText)||1;
const nums=el=>pager(el)?pick(pager(el),'.js-chrono-pagination-pager-item').filter(a=>/^\d+$/.test(a.innerText.trim())):[];
async function until(fn,limit=35){
 for(let j=0;j<limit;j++){check();if(fn())return true;await pause(300)}return false
}
async function pages(label,root,content,add){
 let count=0,last='',first=active(root());
 async function go(to){
 const a=nums(root()).find(x=>Number(x.innerText)===to)||pager(root())?.querySelector(to>active(root())?'.next':'.prev');
 if(!a)return false;
 const before=content()?.innerText;
 a.click();await pause(450);
 const ok=await until(()=>active(root())===to&&content()?.innerText.trim()&&before!==content().innerText);
 if(ok)await pause(320);return ok
 }
 try{
 if(first!==1&&!await go(1))throw Error('не открылась первая страница');
 for(let i=1;;i++){
 check();task.progress=label+' · страница '+i;
 const el=content();if(!el||!el.innerText.trim()||active(root())!==i)throw Error('страница '+i+' недоступна');
 if(last===el.innerText)throw Error('повтор страницы '+i);
 last=el.innerText;add(el,i);merge(el);count++;
 const max=Math.max(i,...nums(root()).map(a=>Number(a.innerText)));
 if(i>=max){if(pager(root())&&nums(root()).length===0)data.warnings.push(label+' — проверьте навигацию в КАД');break}
 if(!await go(i+1))throw Error('не открылась страница '+(i+1))
 }
 }catch(e){data.warnings.push(label+' — '+e.message)}
 data.sources.push([label,count]);
 if(active(root())!==1&&nums(root()).some(x=>Number(x.innerText)===1))await go(1)
}
async function collect(){
 const table=()=>pick(document,'table.b-case-info')[0];
 async function switchTab(sel){
 const el=document.querySelector(sel);
 if(!el)return false;
 if(!el.closest('li')?.classList.contains('selected')){el.click();await pause(550)}
 return until(()=>el.closest('li')?.classList.contains('selected')&&table()?.innerText.trim(),18)
 }
 await switchTab('.case_partps');
 const blocks=()=>pick(document,'.js-chrono-items-container');
 const headers=pick(document,'.js-chrono-item-header');
 const expanded=headers.filter(h=>h.classList.contains('b-chrono-item-header-expanded')).length;
 if(!await until(()=>blocks().length>=Math.max(1,expanded)&&blocks().every(el=>pick(el,'.js-chrono-item').length),20))data.warnings.push('Часть хронологии не загружена');
 data.numbers=@NUMBERS@;
 data.meta=meta();data.court=data.meta.stages.find(s=>/первая/i.test(s.title))?.court||data.meta.stages[0]?.court||'';
 data.text=document.body.innerText;
 merge(document);
 const total=blocks().length;
 if(total<headers.length)data.warnings.push('Раскрыто инстанций: '+total+' из '+headers.length);
 for(let i=0;i<total;i++){
 const root=()=>blocks()[i];
 const content=()=>root()?.querySelector('.js-chrono-items-wrapper')||root();
 const label=data.meta.stages[i]?.title||'Инстанция '+(i+1);
 await pages(label,root,content,(el,page)=>{
 const rows=pick(el,'.js-chrono-item').map(x=>x.innerText.trim()).filter(Boolean);
 if(page===1)data.first.push(...rows);data.events.push(...rows);if(onlyEvents)return;const structured=records(el);data.records.push(...structured.map(r=>({...r,stage:label})));
 if(page>1)data.text+='\n\n'+label+' · '+page+'\n'+rows.join('\n')
 })
 }
 if(!data.events.length)data.warnings.push('События не получены');
 if(onlyEvents)return;if(table())await pages('Участники',()=>document.querySelector('.js-case-sides_paginator')||table(),table,(el,page)=>{
 if(page>1)data.text+='\n\nУчастники · '+page+'\n'+el.innerText
 });else data.warnings.push('Не загружены участники');
 for(const [sel,label,kind] of [['.case_judges','Суды и судьи','judges'],['.case_acts','Судебные акты','acts']]){
 task.progress=label;check();
 if(!await switchTab(sel)){data.warnings.push(label+' — раздел недоступен');continue}
 await pages(label,()=>document.querySelector('.js-case-sides_paginator')||table(),table,(el,page)=>{
 const cells=[...el.querySelectorAll('tbody tr:first-child > td')];
 const heads=[...el.querySelectorAll('thead tr:first-child > *')];
 const before=data[kind].length;
 cells.forEach((cell,j)=>{
 const heading=heads[j]?.innerText.trim()||label;
 const entries=pick(cell,'li');
 for(const item of entries.length?entries:[cell]){
 const text=item.innerText.trim();if(!text)continue;
 const a=item.querySelector('a[href]');const url=a&&a.protocol==='https:'&&/(^|\.)arbitr\.ru$/i.test(a.hostname)&&a.pathname!==location.pathname?a.href:'';
 data[kind].push({heading,text,url})
 }
 });
 if(before===data[kind].length)data[kind].push({heading:label,text:el.innerText.trim(),url:''});
 data.text+='\n\n'+label+' · '+page+'\n'+el.innerText
 })
 }
 await switchTab('.case_partps');
}
collect().catch(e=>data.warnings.push(e.message)).finally(()=>{task.data=data;task.done=true});
return true
})()


