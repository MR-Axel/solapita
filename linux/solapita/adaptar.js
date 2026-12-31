// Ajusta la interfaz de Windows a Ubuntu sin tocar web/. Corre al terminar de cargar la página.
(()=>{
const $=i=>document.getElementById(i),etiqueta=e=>e&&e.closest('label');
const arr=etiqueta($('arw'));if(arr)arr.querySelector('span').textContent='Abrir al iniciar sesión';
document.querySelectorAll('h3.gt').forEach(h=>{if(h.textContent==='De Windows')h.textContent='De Ubuntu'});
// la hora y los widgets son de Windows
[$('kw'),document.querySelector('[data-k=hora]')].forEach(c=>{const l=etiqueta(c);if(l)l.hidden=true});
// la interfaz no conoce el acceso a la terminal: se lo pasa al grupo del sistema cada vez que redibuja
const de=$('as1'),a=$('as0');
if(de&&a)new MutationObserver(()=>{for(const f of [...de.children]){const s=f.querySelector('label>span:not(.caj)');if(s&&s.firstChild&&s.firstChild.textContent==='Terminal')a.append(f)}}).observe(de,{childList:true});
})();
