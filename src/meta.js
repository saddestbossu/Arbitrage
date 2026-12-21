()=>{
 const value=(el,sel)=>el.querySelector(sel)?.textContent.trim().replace(/\s+/g,' ')||'';
 const stages=[...document.querySelectorAll('.js-chrono-item-header')].filter(el=>el.offsetWidth).map(el=>{
 const a=el.querySelector('.b-case-result a');
 return {title:value(el,'.l-col strong'),date:value(el,'.b-reg-date'),court:value(el,'.b-case-instance').replace(/[АA]\d{2,3}-\d+\/\d{4}/i,'').trim(),result:value(el,'.b-case-result'),url:a?.protocol==='https:'&&a.hostname==='kad.arbitr.ru'&&/pdfdocument/i.test(a.pathname)?a.href:'',meeting:el.innerText.match(/Следующее заседание\s*:\s*([^\n]+)/i)?.[1]?.replace(/\s+,/g,',')||''}
 });
 return {status:value(document,'.b-case-header-desc'),category:value(document,'#case-category'),date:value(document,'.b-case-header .case-date'),duration:value(document,'.b-case-header .case-dur'),stages}
}
