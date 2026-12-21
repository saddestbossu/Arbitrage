(root=document)=> {
 const items=new Map();
 for(const a of root.querySelectorAll('a[href]')){
 if(a.protocol!=='https:'||!/(^|\.)arbitr\.ru$/i.test(a.hostname)||!a.offsetWidth)continue;
 if(!/pdfdocument|\/document\/|\/download\/|\/attachment|\/file\/|\.(pdf|docx?|xlsx?|rtf|txt|jpg|jpeg|png|tiff?|zip|rar|7z|xml|mp3|wav|mp4)$/i.test(a.pathname))continue;
 const row=a.closest('.js-chrono-item,.js-chrono-item-header,tr');
 const date=row?.innerText.match(/\d{2}\.\d{2}\.\d{4}/)?.[0]||'';
 const label=(a.innerText.trim()||a.title||row?.querySelector('.case-type')?.innerText||a.pathname.split('/').pop()).trim();
 const key=a.origin+a.pathname+a.search;
 if(!items.has(key))items.set(key,[(date?date+'  ·  ':'')+label,a.href]);
 }
 return [...items.values()]
}

