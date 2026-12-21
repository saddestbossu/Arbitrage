(()=>{
const n='@NUM@',q=s=>document.querySelector(s),f=q('#sug-cases input'),b=q('button[alt="Найти"]');
if(q('#pravocaptcha-input')?.offsetWidth)return 'captcha';
if(@START@&&f&&b){f.focus();f.classList.remove('g-ph');f.value=n;for(let e of ['input','change'])f.dispatchEvent(new Event(e,{bubbles:true}));f.dispatchEvent(new KeyboardEvent('keyup',{key:'5',keyCode:53,bubbles:true}));f.classList.remove('g-ph');b.click();return 'submitted'}
for(let a of document.querySelectorAll('#b-cases a[href]'))if(a.innerText.replace(/\s/g,'').replace('A','А')===n&&a.origin===location.origin&&/^\/card\/[a-f0-9-]+$/i.test(a.pathname))return a.href;
return /По вашему запросу ничего не найдено/i.test(document.body.innerText)?'empty':'wait'
})()


