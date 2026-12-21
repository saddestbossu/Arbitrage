(root=document)=>{
 const clean=t=>(t||'').trim().replace(/\s+/g,' ');
 return [...root.querySelectorAll('.js-chrono-item')].filter(e=>e.offsetWidth&&e.innerText.trim()).map(e=>{
 const pick=s=>clean(e.querySelector(s)?.innerText);
 const urls=[...e.querySelectorAll('a[href]')].filter(a=>a.protocol==='https:'&&/(^|\.)arbitr\.ru$/i.test(a.hostname));
 return {date:e.innerText.match(/\d{2}\.\d{2}\.\d{4}/)?.[0]||'',kind:pick('.case-type'),who:pick('.case-subject'),title:pick('.b-case-result').replace(/^\[Подписано\]\s*/i,''),files:[...new Set(urls.filter(a=>/pdfdocument|\/document\/|\/download\/|\/attachment|\/file\/|\.(pdf|docx?|xlsx?|rtf|txt|jpg|jpeg|png|tiff?|zip|rar|7z|xml|mp3|wav|mp4)$/i.test(a.pathname)).map(a=>a.href))],publication:urls.find(a=>/PublishReport/i.test(a.pathname))?.href||''}
 })
}

