(root=document)=>{
 const clean=t=>(t||'').replace(/\s+/g,' ').trim();
 const safe=a=>a&&a.protocol==='https:'&&/(^|\.)arbitr\.ru$/i.test(a.hostname)?a.href:'';
 const people=[];
 for(const table of (root.matches?.('table.b-case-info')?[root]:root.querySelectorAll('table.b-case-info'))){
 const roles=[...table.querySelectorAll('thead tr:first-child > *')].map(e=>clean(e.textContent));
 for(const cell of table.querySelectorAll('tbody td.plaintiffs,tbody td.defendants,tbody td.third,tbody td.others')){
 const role=roles[cell.cellIndex]||'Участники';
 for(const item of cell.querySelectorAll('li')){
 const a=item.querySelector('a'),copy=item.cloneNode(true);
 copy.querySelectorAll('.js-rolloverHtml').forEach(n=>n.remove());
 const name=clean(a?.textContent)||clean(copy.textContent);
 const details=clean(item.querySelector('.js-rolloverHtml')?.textContent);
 const url=safe(a);
 if(name&&!people.some(p=>p.role===role&&p.name===name&&p.url===url&&p.details===details))people.push({role,name,url,details});
 }
 }
 }
 const references=[];
 const actions={'Отслеживать дело':'track','Отправить на печать':'print','Подать документы в суд':'submit','Ввести код':'code','ВОЙТИ':'login'};
 for(const a of root.querySelectorAll('a[href]')){
 const name=clean(a.innerText);
 if(!a.offsetWidth||!name)continue;
 let cmd=actions[name]||'';
 if(a.hash==='#login')cmd='login';
 const url=safe(a);
 if(cmd||(url&&!(a.pathname===location.pathname&&a.host===location.host&&a.hash)))references.push({name,url,cmd});
 }
 return {people,references};
}

