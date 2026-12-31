// idioma: el texto en español es la clave; IDI lo pone la app antes de cargar la página
const IDI=window.IDI||{l:'es',c:'es-AR',t:{}},_=s=>Object.hasOwn(IDI.t,s)?IDI.t[s]:s,Tf=(s,...a)=>_(s).replace(/\{(\d)\}/g,(m,n)=>a[n]);
if(IDI.l!='es'){document.documentElement.lang=IDI.l;const w=document.createTreeWalker(document.body,5);for(let n;n=w.nextNode();)if(n.nodeType==3){const t=n.data.trim();if(t&&_(t)!=t)n.data=n.data.replace(t,()=>_(t))}else for(const a of['title','aria-label','placeholder','alt'])if(n.hasAttribute(a))n.setAttribute(a,_(n.getAttribute(a)))}
const $=i=>document.getElementById(i),W=window.chrome&&chrome.webview,manda=o=>W&&W.postMessage(o);
const dd=n=>String(n).padStart(2,'0'),hijos=(id,f)=>[...$(id).children].forEach((b,n)=>b.onclick=()=>f(n)),marca=(id,n)=>[...$(id).children].forEach((b,i)=>b.classList.toggle('on',i==n));
// buscador
const G='<svg viewBox="0 0 48 48" style="stroke:none"><path fill="#EA4335" d="M24 9.500c3.540 0 6.710 1.220 9.210 3.600l6.850-6.850C35.900 2.380 30.470 0 24 0 14.620 0 6.510 5.380 2.560 13.220l7.980 6.190C12.430 13.720 17.740 9.500 24 9.500z"/><path fill="#4285F4" d="M46.980 24.550c0-1.570-.150-3.090-.380-4.550H24v9.020h12.940c-.580 2.960-2.260 5.480-4.780 7.180l7.730 6c4.510-4.180 7.090-10.360 7.090-17.650z"/><path fill="#FBBC05" d="M10.530 28.590c-.480-1.450-.760-2.990-.760-4.590s.270-3.140.760-4.590l-7.980-6.190C.920 16.460 0 20.120 0 24c0 3.880.920 7.540 2.560 10.780l7.970-6.190z"/><path fill="#34A853" d="M24 48c6.480 0 11.930-2.130 15.890-5.810l-7.730-6c-2.150 1.450-4.920 2.300-8.160 2.300-6.260 0-11.570-4.220-13.470-9.910l-7.980 6.190C6.510 42.620 14.620 48 24 48z"/></svg>',
 ln=(c,d)=>'<svg viewBox="0 0 24 24" style="--c:'+c+'">'+d+'</svg>',
 BU={google:['Google',G],perplexity:['Perplexity',ln('#4db6ac','<path d="M12 3v18M6 4l6 6 6-6v6H6zM12 10l-6 6v5l6-5M12 10l6 6v5l-6-5M6 10H4v7h2M18 10h2v7h-2"/>')],chatgpt:['ChatGPT',ln('#8fb3a5','<path d="M4 6h16v10H11l-4 4v-4H4zM8 11h.1M12 11h.1M16 11h.1"/>')],claude:['Claude',ln('#d98a5f','<path d="M12 4v16M4 12h16M6.500 6.500l11 11M17.500 6.500l-11 11"/>')],youtube:['YouTube',ln('#e06c62','<rect x="3" y="6" width="18" height="12" rx="3"/><path d="M10 9.500l5 2.500-5 2.500z"/>')],maps:['Google Maps',ln('#6fae6f','<path d="M12 21s7-6 7-11a7 7 0 10-14 0c0 5 7 11 7 11z"/><circle cx="12" cy="10" r="2.500"/>')],wikipedia:['Wikipedia',ln('#b8c2c8','<path d="M3 6l4.500 12L12 7l4.500 11L21 6"/>')],github:['GitHub',ln('#8f7fe0','<path d="M8 8l-4 4 4 4M16 8l4 4-4 4M13 6l-2 12"/>')]};
let PB={activos:['google','perplexity'],actual:'google'};
function buscadores(p){if(p&&Array.isArray(p.activos)){const a=p.activos.filter(k=>BU[k]);if(a.length)PB={activos:a,actual:a.includes(p.actual)?p.actual:a[0]}}
 const b=BU[PB.actual],n=PB.activos.length;$('mb').innerHTML=b[1];$('mb').disabled=n<2;$('mb').title=n<2?b[0]:_('Buscador: ')+b[0]+_('. Tocá para cambiar');$('mb').setAttribute('aria-label',$('mb').title);$('q').placeholder=_('Buscar en ')+b[0];$('mm').hidden=true;
 $('mm').replaceChildren(...PB.activos.map(k=>{const x=document.createElement('button');x.innerHTML=BU[k][1];x.append(BU[k][0]);x.classList.toggle('on',k==PB.actual);x.onclick=()=>motor(k);return x}));
 $('bs').replaceChildren(...Object.keys(BU).map(k=>{const d=document.createElement('div'),l=document.createElement('label'),s=document.createElement('span'),c=document.createElement('input');d.className='pr';l.innerHTML=BU[k][1];s.textContent=BU[k][0];c.type='checkbox';c.className='pal';c.checked=PB.activos.includes(k);c.disabled=c.checked&&n==1;c.onchange=()=>{PB.activos=c.checked?[...PB.activos,k]:PB.activos.filter(x=>x!=k);prefs()};l.append(s,c);d.append(l);return d}))}
const prefs=()=>{buscadores(PB);manda({op:'pref',texto:JSON.stringify(PB)})};
function motor(k){PB.actual=k;prefs();$('q').focus()}
$('mb').onclick=e=>{e.stopPropagation();const a=PB.activos;if(a.length==2)motor(a[(a.indexOf(PB.actual)+1)%2]);else $('mm').hidden=!$('mm').hidden};
document.addEventListener('click',()=>$('mm').hidden=true);document.addEventListener('keydown',e=>{if(e.key=='Escape')$('mm').hidden=true});
buscadores();
$('fb').onsubmit=e=>{e.preventDefault();const v=$('q').value.trim();if(v){manda({op:'buscar',m:PB.actual,q:v});$('q').value=''}};
// reloj: r es lo que se ve. El cronómetro (c) y el temporizador (t) siguen solos aunque se vea otra cosa
let R={r:0,fin:0,c:{cor:0,ini:0,acu:0},t:{cor:0,fin:0,res:0,av:0}};
const guarda=()=>{R.fin=R.t.cor?R.t.fin:0;manda({op:'timer',fin:R.fin,texto:JSON.stringify(R)});tic()};
const fm=ms=>{const t=Math.floor(ms/1000),h=Math.floor(t/3600);return(h?h+':':'')+dd(Math.floor(t/60)%60)+':'+dd(t%60)},pon=(e,x)=>{if(e.textContent!=x)e.textContent=x};
const DB={Listo:'M6 12.500l4 4 8-9',Pausar:'M9 6v12M15 6v12',Iniciar:'M8 5.500v13l11-6.500z',Seguir:'M8 5.500v13l11-6.500z'};
function boton(t){const b=$('play');if(b.title==t)return;b.title=t;b.setAttribute('aria-label',t);b.innerHTML='<svg viewBox="0 0 24 24"><path d="'+DB[t]+'"/></svg>'}
function tic(){const a=new Date(),n=+a,h=dd(a.getHours())+':'+dd(a.getMinutes()),{c,t}=R;
 if(t.cor&&n>=t.fin){t.cor=t.res=0;t.av=1;R.r=2;R.fin=0;manda({op:'reloj',texto:JSON.stringify(R)})}
 const r=R.r,mc=c.acu+(c.cor?n-c.ini:0),b=$('mr').children;
 pon($('hora'),r==0?h:r==1?fm(mc):fm(Math.ceil((t.cor?t.fin-n:t.res)/1000)*1000));$('hora').title=r==0?_('Tocá para iniciar el cronómetro'):'';
 pon(b[0],r?h:_('Hora'));[0,1,2].forEach(i=>b[i].classList.toggle('on',i==r));b[1].classList.toggle('vivo',!!c.cor&&r!=1);b[2].classList.toggle('vivo',!!t.cor&&r!=2);
 $('rel').className=(r==2&&t.av?'fin ':'')+(r?'':'esh');const eli=r==2&&!t.cor&&!t.res&&!t.av;
 $('sub').hidden=!(r==0||r==2&&t.av);pon($('sub'),r==0?a.toLocaleDateString(IDI.c,{weekday:'long',day:'numeric',month:'long'}):_('¡Terminó!'));
 $('tm').hidden=!eli;$('play').hidden=r==0||eli;boton(r==2&&t.av?_('Listo'):(r==1?c:t).cor?_('Pausar'):r==1&&!mc?_('Iniciar'):_('Seguir'));$('cero').hidden=r==0||eli||r==2&&!!t.av||r==1&&!mc}
function arranca(m){if(!(m>0&&m<=1440))return;R.t={cor:1,fin:Date.now()+m*6e4,res:0,av:0};guarda()}
function juega(){const n=Date.now(),{c,t}=R;if(R.r==1){if(c.cor){c.acu+=n-c.ini;c.cor=0}else{c.ini=n;c.cor=1}}else if(t.av)t.av=0;else if(t.cor){t.res=Math.max(1,t.fin-n);t.cor=0}else if(t.res){t.fin=n+t.res;t.res=0;t.cor=1}else return $('min').focus();guarda()}
$('hora').onclick=()=>{if(R.r==0){R.r=1;if(R.c.cor)return guarda()}juega()};$('play').onclick=juega;
$('cero').onclick=()=>{if(R.r==1)R.c={cor:0,ini:0,acu:0};else R.t={cor:0,fin:0,res:0,av:0};guarda()};
hijos('mr',n=>{R.r=n;guarda()});[...$('tm').querySelectorAll('button')].forEach(b=>b.onclick=()=>arranca(+b.textContent));
$('min').onkeydown=e=>{if(e.key=='Enter'){arranca(parseFloat($('min').value.replace(',','.')));$('min').value=''}};
setInterval(tic,250);tic();
// notas y checks
let L=null,ti=0;
hijos('tip',n=>{ti=n;marca('tip',n);borrador(false);$('t').setAttribute('aria-label',n?_('Agregar nota'):_('Agregar check'));$('t').focus()});
const TN=['#d98a5f','#e0b04f','#6fae6f','#4db6ac','#5b9bd5','#8f7fe0','#d5738f','#98a4ac'],NT=[_('Naranja'),_('Amarillo'),_('Verde'),_('Turquesa'),_('Azul'),_('Violeta'),_('Rosa'),_('Gris')];let NA2=null;
const color=x=>TN.includes(x.c)?x.c:TN[0],dibujo=k=>EX[k]||IC[k]||'';
function marca2(x){const m=document.createElement('i');m.className='mk';m.style.setProperty('--c',color(x));if(dibujo(x.i))m.innerHTML='<svg viewBox="0 0 24 24">'+dibujo(x.i)+'</svg>';return m}
// "turno eco sábado", "llamar mañana 18:30", "en 20 minutos": la fecha sale del texto
const SM=['domingo','lunes','martes','miercoles','jueves','viernes','sabado'],MS=['enero','febrero','marzo','abril','mayo','junio','julio','agosto','septiembre','octubre','noviembre','diciembre'];
// lo mismo en inglés ("call mom tomorrow 6:30pm") y en portugués ("ligar amanhã 18h30")
const DIAS={en:['sunday','monday','tuesday','wednesday','thursday','friday','saturday'],pt:['domingo','segunda','terca','quarta','quinta','sexta','sabado']},MESES={en:['january','february','march','april','may','june','july','august','september','october','november','december'],pt:['janeiro','fevereiro','marco','abril','maio','junho','julho','agosto','setembro','outubro','novembro','dezembro']};
function fechaDe(t,ah,l){const cr=t.toLowerCase(),s=cr.normalize('NFD').replace(/[\u0300-\u036f]/g,''),en=l=='en',y=ah.getFullYear(),d=new Date(y,ah.getMonth(),ah.getDate()),mas=n=>new Date(y,ah.getMonth(),ah.getDate()+n);let m,c=null,ho=null;
 if(m=(en?/\bin (\d{1,3}) ?(minutes?|mins?|m|hours?|hrs?|h)\b/:/\b(?:em|daqui a) (\d{1,3}) ?(minutos?|min|horas?|hs|h)\b/).exec(s))return{f:+ah+m[1]*(m[2][0]=='m'?6e4:36e5),h:1};
 if((en?/\bday after tomorrow\b/:/\bdepois de amanha\b/).test(s))c=mas(2);else if((en?/\btomorrow\b/:/\bamanha\b/).test(s))c=mas(1);else if((en?/\b(today|tonight)\b/:/\bhoje\b/).test(s))c=mas(0);
 const pon=(dd1,mm,aa)=>{if(!(dd1>0&&dd1<32&&mm>=0&&mm<12))return;c=new Date(aa?+aa%100+2000:y,mm,+dd1);if(!aa&&c<d)c.setFullYear(y+1)};
 if(!c&&(m=/\b(\d{1,2})[\/-](\d{1,2})(?:[\/-](\d{2,4}))?\b/.exec(s)))IDI.c=='en-US'&&en?pon(m[2],m[1]-1,m[3]):pon(m[1],m[2]-1,m[3]);
 const ms=MESES[l].map(x=>en?x.slice(0,3)+'(?:'+x.slice(3)+')?':x).join('|'),cual=x=>MESES[l].findIndex(z=>z.slice(0,3)==x.slice(0,3));
 if(!c&&en&&(m=new RegExp('\\b('+ms+') (\\d{1,2})(?:st|nd|rd|th)?\\b(?![:.]\\d)').exec(s)))pon(m[2],cual(m[1]));
 if(!c&&(m=new RegExp('\\b(\\d{1,2})'+(en?'(?:st|nd|rd|th)?(?: of)? ':' de ')+'('+ms+')\\b').exec(s)))pon(m[1],cual(m[2]));
 if(!c&&(m=new RegExp('\\b('+DIAS[l].join('|')+')\\b').exec(s)))c=mas((DIAS[l].indexOf(m[1])-d.getDay()+7)%7);
 if(en){if(m=/\b(1[0-2]|0?[1-9])(?:[:.]([0-5]\d))? ?([ap])\.?m\b/.exec(s))ho=[m[1]%12+(m[3]=='p'?12:0),+(m[2]||0)];else if(m=/\b([01]?\d|2[0-3]):([0-5]\d)\b/.exec(s))ho=[+m[1],+m[2]];
  else if(m=/\bat (1\d|2[0-3]|0?\d)\b(?![\/:-])/.exec(s))ho=[+m[1]+(m[1]>0&&m[1]<8?12:0),0]; // "at 5" es a la tarde
  else if(/\bnoon\b/.test(s))ho=[12,0]}
 else if((m=/\b([01]?\d|2[0-3])(?:[:.]|h)([0-5]\d)\b/.exec(s))||(m=/(?:^|\s)às? ([01]?\d|2[0-3])()(?!\d|[\/:-])/.exec(cr))||(m=/\b([01]?\d|2[0-3])() ?(?:hs?|horas)\b/.exec(s)))ho=[+m[1],+(m[2]||0)];else if(/\bmeio[- ]dia\b/.test(s))ho=[12,0];
 if(!c&&!ho)return null;if(!c){c=new Date(d);c.setHours(...ho);if(c<=ah)c.setDate(c.getDate()+1)}else if(ho)c.setHours(...ho);else c.setHours(9);return{f:+c,h:ho?1:0}}
function fecha(t,ah=new Date()){if(IDI.l!='es')return fechaDe(t,ah,IDI.l);const s=t.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g,''),d=new Date(ah.getFullYear(),ah.getMonth(),ah.getDate());let m,di=null,ho=null;
 if(m=/\ben (\d{1,3}) ?(min|minutos?|h|hs|horas?)\b/.exec(s))return{f:+ah+m[1]*(m[2][0]=='m'?6e4:36e5),h:1};
 if(/\bpasado manana\b/.test(s))di=2;else if(/\bmanana\b/.test(s)&&!/\b(a|de|por) la manana\b/.test(s.replace(/\bmanana (a|de|por) la manana\b/,'')))di=1;else if(/\bhoy\b/.test(s))di=0;
 let c=di==null?null:new Date(d.getFullYear(),d.getMonth(),d.getDate()+di);
 if(!c&&(m=/\b(\d{1,2})[\/-](\d{1,2})(?:[\/-](\d{2,4}))?\b/.exec(s))&&m[1]>0&&m[1]<32&&m[2]>0&&m[2]<13){c=new Date(m[3]?+m[3]%100+2000:d.getFullYear(),m[2]-1,+m[1]);if(!m[3]&&c<d)c.setFullYear(c.getFullYear()+1)}
 if(!c&&(m=new RegExp('\\b(\\d{1,2}) de ('+MS.join('|')+')\\b').exec(s))&&m[1]<32){c=new Date(d.getFullYear(),MS.indexOf(m[2]),+m[1]);if(c<d)c.setFullYear(c.getFullYear()+1)}
 if(!c&&(m=new RegExp('\\b('+SM.join('|')+')\\b').exec(s)))c=new Date(d.getFullYear(),d.getMonth(),d.getDate()+(SM.indexOf(m[1])-d.getDay()+7)%7);
 if((m=/\b([01]?\d|2[0-3])[:.]([0-5]\d) ?(?:hs?)?\b/.exec(s))||(m=/\ba las? ([01]?\d|2[0-3])()\b/.exec(s))||(m=/\b([01]?\d|2[0-3])() ?hs?\b/.exec(s)))ho=[+m[1],+(m[2]||0)];
 if(!c&&!ho)return null;if(!c){c=new Date(d);c.setHours(...ho);if(c<=ah)c.setDate(c.getDate()+1)}else if(ho)c.setHours(...ho);else c.setHours(9);
 return{f:+c,h:ho?1:0}}
// una fecha puesta a mano manda sobre la que diga el texto
const CAL='<svg viewBox="0 0 24 24"><rect x="4" y="5" width="16" height="15" rx="2"/><path d="M4 10h16M8 3v4M16 3v4"/></svg>',limpio=t=>t.replace(/\r\n?/g,'\n').replace(/[ \t\u00a0]+/g,' ').replace(/ ?\n ?/g,'\n').replace(/\n{3,}/g,'\n\n').trim();let FE=null;
function ponFecha(x,d,hm){const f=new Date(d);f.setHours(...(hm||[9,0]),0,0);x.f=+f;x.h=hm?1:0;x.fm=1;if(x.f<=Date.now())x.av=1;else delete x.av}
function sacaFecha(x){for(const k of['f','h','av','fm'])delete x[k]}
// hecho: se eligió o se sacó una fecha. cierra: salir sin cambiar nada
function panelFecha(x,hecho,cierra){const d=document.createElement('div'),a=document.createElement('div'),b=document.createElement('div'),f=document.createElement('input'),h=document.createElement('input'),bt=(t,g,c)=>{const e=document.createElement('button');e.type='button';e.textContent=t;e.className=c||'';e.onclick=g;return e},
 ic=(p,t,g,c)=>{const e=bt('',g,'fi1 '+(c||''));e.innerHTML='<svg viewBox="0 0 24 24"><path d="'+p+'"/></svg>';e.title=t;e.setAttribute('aria-label',t);return e},
 dia=n=>{const y=new Date();return new Date(y.getFullYear(),y.getMonth(),y.getDate()+n)},v=x.f?new Date(x.f):null,hm=()=>h.value?h.value.split(':').map(Number):null,en=m=>()=>{x.f=Date.now()+m*6e4;x.h=x.fm=1;delete x.av;hecho()},
 // con solo la hora vale hoy, o mañana si ya pasó
 lee1=()=>{if(f.value){const p=f.value.split('-');return+p[0]<2000?null:new Date(+p[0],p[1]-1,+p[2])}const t=hm();if(!t)return null;const y=dia(0);y.setHours(...t);return dia(y<=new Date()?1:0)},
 ya=()=>{const c=lee1();if(!c)return f.focus();ponFecha(x,c,hm());hecho()},va=ic('M5 12.500l4.500 4.500L19 7.500',_('Guardar la fecha'),ya,'va'),mira=()=>{va.disabled=!lee1()};
 d.className='ed fp';f.type='date';h.type='time';f.setAttribute('aria-label',_('Día'));h.setAttribute('aria-label',_('Hora, opcional'));if(v){f.value=v.getFullYear()+'-'+dd(v.getMonth()+1)+'-'+dd(v.getDate());if(x.h)h.value=dd(v.getHours())+':'+dd(v.getMinutes())}
 f.oninput=h.oninput=mira;mira();f.onkeydown=h.onkeydown=e=>{if(e.key=='Enter'){e.preventDefault();ya()}};
 a.append(bt('10 min',en(10)),bt(_('1 hora'),en(60)),...(x.f?[[_('Mañana'),1]]:[[_('Mañana'),1],[_('1 semana'),7]]).map(([t,n])=>bt(t,()=>{ponFecha(x,dia(n),hm());hecho()})));if(x.f)a.append(bt(_('Quitar'),()=>{sacaFecha(x);hecho()},'qu'));
 b.append(f,h,ic('M6 6l12 12M18 6L6 18',_('Cancelar'),cierra),va);d.append(a,b);return d}
function pone(x){if(x.fm)return;const r=x.n?null:fecha(x.t);if(r){x.f=r.f;x.h=r.h;if(r.f<=Date.now())x.av=1;else delete x.av}else{delete x.f;delete x.h;delete x.av}}
function cuando(x){const d=new Date(x.f),a=new Date(),q=(new Date(d.getFullYear(),d.getMonth(),d.getDate())-new Date(a.getFullYear(),a.getMonth(),a.getDate()))/864e5;return(Math.round(q)==0?_('Hoy'):Math.round(q)==1?_('Mañana'):d.toLocaleDateString(IDI.c,{weekday:'short',day:'numeric',month:'short'}).replace(',','').replace(/^./,z=>z.toUpperCase()))+(x.h?' '+dd(d.getHours())+':'+dd(d.getMinutes()):'')}
let VH=false; // hechos desplegados
// colores e íconos, desplegados debajo de una nota o del cuadro mientras se escribe
function estilo(x,hecho){const d=document.createElement('div'),a=document.createElement('div'),b=document.createElement('div');d.className='ed';a.className='co';b.className='ic2';
 TN.forEach((c,n)=>{const e=document.createElement('button');e.type='button';e.style.setProperty('--c',c);e.title=NT[n];e.setAttribute('aria-label',NT[n]);e.className=c==color(x)?'on':'';e.onclick=()=>{x.c=c;hecho()};a.append(e)});
 ['',...SET.slice(0,-1)].forEach(k=>{const e=document.createElement('button');e.type='button';e.title=k?'':_('Sin ícono');e.setAttribute('aria-label',k||_('Sin ícono'));e.className=(x.i||'')==k?'on':'';e.append(marca2({c:x.c,i:k}));e.onclick=()=>{x.i=k;hecho()};b.append(e)});d.append(a,b);return d}
// tocar el texto lo edita ahí mismo: Enter o salir guarda, Esc deja el que estaba
function edita(s,x,e){if(s.isContentEditable)return;s.contentEditable='plaintext-only';s.parentNode.classList.add('ab');s.focus();const g=getSelection(),r=e&&document.caretRangeFromPoint(e.clientX,e.clientY);if(r&&s.contains(r.startContainer)){g.removeAllRanges();g.addRange(r)}else{g.selectAllChildren(s);g.collapseToEnd()}
 let no=false;s.onkeydown=k=>{k.stopPropagation();if(k.key=='Enter'&&!k.shiftKey&&!k.isComposing){k.preventDefault();s.blur()}else if(k.key=='Escape'){no=true;s.blur()}};
 s.onblur=()=>{s.onblur=s.onkeydown=null;const t=limpio(s.innerText);s.contentEditable='false';s.parentNode.classList.remove('ab');if(!no&&t&&t!=x.t){x.t=t;pone(x);notas()}else s.textContent=x.t}}
function pinta(){const y=$('l').scrollTop;const una=(x,n)=>{const d=document.createElement('div');d.className='f'+(x.n?' nota':'')+(x.ok?' ok':'')+(x.n&&NA2==x?' ab':'');
 if(x.n){const m=document.createElement('button');m.type='button';m.className='mb';m.title=_('Color e ícono');m.setAttribute('aria-label',_('Color e ícono de la nota'));m.setAttribute('aria-expanded',NA2==x);m.append(marca2(x));m.onclick=()=>{NA2=NA2==x?null:x;borrador(false);pinta()};d.append(m)}
 else{const c=document.createElement('input');c.type='checkbox';c.checked=!!x.ok;c.setAttribute('aria-label',x.t);c.onchange=()=>{x.ok=c.checked;notas()};d.append(c)}
 const s=document.createElement('span');s.textContent=x.t;s.title=_('Tocá para editar. Shift+Enter baja de renglón');s.onclick=e=>edita(s,x,e);const q=document.createElement('button');q.type='button';q.className='eq';q.textContent='×';q.setAttribute('aria-label',_('Borrar'));q.onclick=()=>{if(NA2==x)NA2=null;L.splice(n,1);notas()};d.append(s);if(x.f&&!x.ok){const c=document.createElement('button');c.type='button';c.className='fe'+(x.f<Date.now()&&(x.h||new Date(x.f).toDateString()!=new Date().toDateString())?' ya':'');c.textContent=cuando(x);c.title=_('Te aviso ese día')+(x.h?_(' a esa hora'):_(' a las 9'))+_('. Tocá para cambiarla o sacarla');c.onclick=()=>{FE=FE==x?null:x;NA2=null;pinta()};d.append(c)}else if(!x.ok){const c=document.createElement('button');c.type='button';c.className='cal';c.innerHTML=CAL;c.title=_('Recordármelo');c.setAttribute('aria-label',_('Recordármelo'));c.onmousedown=e=>e.preventDefault();c.onclick=()=>{if(s.isContentEditable)s.blur();FE=FE==x?null:x;NA2=null;pinta()};d.append(c)}d.append(q);
 return x.n&&NA2==x?[d,estilo(x,notas)]:FE==x&&!x.ok?[d,panelFecha(x,()=>{FE=null;notas()},()=>{FE=null;pinta()})]:[d]};
 const he=(L||[]).filter(x=>x.ok).length,z=[];(L||[]).forEach((x,n)=>{if(!x.ok)z.push(...una(x,n))});
 if(he){const d=document.createElement('div'),v=document.createElement('button'),w=document.createElement('button');d.className='he';v.type=w.type='button';v.textContent=(VH?'▾ ':'▸ ')+he+(he==1?_(' hecho'):_(' hechos'));v.setAttribute('aria-expanded',VH);v.onclick=()=>{VH=!VH;pinta()};w.textContent=_('Vaciar');w.title=_('Se puede deshacer con Ctrl+Z');w.onclick=()=>{L=L.filter(x=>!x.ok);notas()};d.append(v);if(VH)d.append(w);z.push(d);if(VH)L.forEach((x,n)=>{if(x.ok)z.push(...una(x,n))})}
 $('l').replaceChildren(...z);$('l').scrollTop=y;const e=$('l').querySelector('.ed');if(e)e.scrollIntoView({block:'nearest'})}
// el estilo de la nota que se está escribiendo
let BO={},BA=false,BF=false;
function borrador(v){BA=v&&ti==1;$('gl').replaceChildren(...(ti?[marca2(BO)]:[]));$('gl').className=ti?'n':'';$('gl').title=ti?_('Color e ícono'):'';$('gl').disabled=!ti;const z=$('ne');z.replaceChildren(...(BA?[estilo(BO,()=>{borrador(true);$('t').focus()})]:BF?[panelFecha(BO,()=>{BF=false;borrador(false);$('t').focus()},()=>{BF=false;borrador(false);$('t').focus()})]:[]));$('gf').innerHTML=CAL;$('gf').classList.toggle('on',!!BO.f);$('gf').title=BO.f?_('Fecha: ')+cuando(BO):_('Recordármelo')}
function crece(){const t=$('t');$('fn').classList.toggle('alto',t.value.includes('\n')||t.value.length>24);t.style.height='auto';t.style.height=Math.min(t.scrollHeight,170)+'px'}
$('gf').onclick=()=>{BF=!BF;NA2=FE=null;pinta();borrador(false)};$('t').oninput=crece;$('t').onkeydown=e=>{if(e.key=='Enter'&&!e.shiftKey&&!e.isComposing){e.preventDefault();$('fn').requestSubmit()}};
$('gl').onclick=()=>{if(!ti)return;NA2=FE=null;BF=false;pinta();borrador(!BA)};
// cada cambio guarda cómo estaba la lista, para Ctrl+Z y Ctrl+Y
let PA='[]',AT=[],AD=[];
const envia=()=>{PA=JSON.stringify(L);pinta();manda({op:'notas',texto:PA})};
function notas(){if(JSON.stringify(L)!=PA){AT.push(PA);if(AT.length>50)AT.shift();AD=[]}envia()}
function vuelve(de,a){if(!L||!de.length)return;a.push(PA);L=JSON.parse(de.pop());NA2=null;envia()}
document.addEventListener('keydown',e=>{
 if(e.key=='Escape'&&(NA2||BA||FE||BF)){NA2=FE=null;BF=false;borrador(false);pinta();return}
 if(!e.ctrlKey||e.altKey||$('vp').hidden)return;const k=e.key.toLowerCase(),d=document.activeElement;
 if(k!='z'&&k!='y'||d&&(d.isContentEditable||/^(INPUT|TEXTAREA)$/.test(d.tagName)&&d.type!='checkbox'&&d.value))return; // con texto a medio escribir, deshace el texto
 e.preventDefault();if(k=='y'||e.shiftKey)vuelve(AD,AT);else vuelve(AT,AD)});
$('fn').onsubmit=e=>{e.preventDefault();const v=limpio($('t').value);if(v&&L){NA2=FE=null;BF=false;{const{c,i,...q}=BO,x=ti?{t:v,n:1,...BO}:{t:v,...q};pone(x);L.unshift(x)}BO={};borrador(false);$('t').value='';crece();notas()}};
borrador(false);
// agenda
let hoy=new Date().toDateString(),M=new Date(new Date().getFullYear(),new Date().getMonth(),1),S=hoy,K=[],E={};
function lee(c){const comp=new ICAL.Component(ICAL.parse(c.texto));comp.getAllSubcomponents('vtimezone').forEach(z=>{const id=z.getFirstPropertyValue('tzid');if(!ICAL.TimezoneService.has(id))ICAL.TimezoneService.register(z)});
 const p={},ex={};for(const v of comp.getAllSubcomponents('vevent')){const u=v.getFirstPropertyValue('uid');if(v.hasProperty('recurrence-id'))(ex[u]=ex[u]||[]).push(v);else p[u]=v}
 const r=[];for(const u in p)r.push(new ICAL.Event(p[u],{exceptions:ex[u]||[]}));for(const u in ex)if(!p[u])ex[u].forEach(v=>r.push(new ICAL.Event(v)));return r}
// reunión por video y dirección de un evento
const VIDEO=/^(meet\.google\.com|([\w-]+\.)*zoom\.us|teams\.(microsoft|live)\.com|([\w-]+\.)*webex\.com|whereby\.com)$/i;
function sala(e){const txt=[e.component.getFirstPropertyValue('x-google-conference'),e.location,e.component.getFirstPropertyValue('url'),e.description].filter(Boolean).join(' ').replace(/&amp;/g,'&');for(const u of txt.match(/https:\/\/[^\s"'<>\\)\]]+/g)||[])try{const x=new URL(u);if(VIDEO.test(x.hostname)&&x.pathname.length>1&&!/^\/(tel|telredirect)/.test(x.pathname))return x.href}catch{}return''}
const lugar=e=>{const l=(e.location||'').trim();return/https?:\/\//i.test(l)||/^(google meet|zoom|microsoft teams|reuni[oó]n de microsoft teams|online|virtual|remoto)\b/i.test(l)?'':l};
const DIB={v:'<rect x="3" y="7" width="12" height="10" rx="2.500"/><path d="M15 11l6-3.500v9L15 13"/>',m:'<path d="M12 21s7-6 7-11a7 7 0 10-14 0c0 5 7 11 7 11z"/><circle cx="12" cy="10" r="2.500"/>'};
function ir(d,t,f){const b=document.createElement('button');b.className='ic ir';b.title=t;b.setAttribute('aria-label',t);b.innerHTML='<svg viewBox="0 0 24 24">'+DIB[d]+'</svg>';b.onclick=f;return b}
function expande(){const sd=new Date(S),fm1=new Date(M.getFullYear(),M.getMonth()+1,1),s30=new Date(sd.getFullYear(),sd.getMonth(),sd.getDate()+2);E=reparte(new Date(Math.min(M,sd)),new Date(Math.max(fm1,s30)))}
function reparte(a,z){const E={};
 const pone=(e,i,f,c)=>{if(e.component.getFirstPropertyValue('status')=='CANCELLED')return;const s=i.toJSDate(),t=f?f.toJSDate():s;if(s>=z||t<a)return;
  for(let d=new Date(s.getFullYear(),s.getMonth(),s.getDate()),k=0;k<62&&(k==0||d<t);d.setDate(d.getDate()+1),k++)if(d>=a&&d<z)(E[d.toDateString()]=E[d.toDateString()]||[]).push({o:i.isDate||k?0:+s,fin:+t,h:i.isDate||k?_('todo el día'):dd(s.getHours())+':'+dd(s.getMinutes()),t:e.summary||_('(sin título)'),c:c.color,v:sala(e),m:lugar(e)})};
 for(const c of K)for(const e of c.ev||[])try{if(!e.isRecurring()){pone(e,e.startDate,e.endDate,c);continue}
  const it=e.iterator();for(let n,k=0;k<20000&&(n=it.next());k++){if(n.toJSDate()>=z)break;const o=e.getOccurrenceDetails(n);pone(o.item,o.startDate,o.endDate,c)}
 }catch(x){console.warn('evento sin leer',x)}
 for(const k in E)E[k].sort((a,b)=>a.o-b.o);return E}
// sin elección propia, en pantallas bajas arranca compacta
const baja0=()=>innerHeight<900&&$('vj').hidden;let VA=localStorage.agenda||(baja0()?'hoy':'mes');if(VA!='hoy')VA='mes';
addEventListener('resize',()=>{if(localStorage.agenda||!$('vj').hidden||!$('vi').hidden)return;const v=innerHeight<900?'hoy':'mes';if(v!=VA){VA=v;age()}});
const VN={mes:['hoy',_('Ver solo hoy y mañana')],hoy:['mes',_('Ver el mes')]};
// "mié 30" o "mié 30 dic", siempre corto
const corta=(d,m)=>{const f=(o)=>d.toLocaleDateString(IDI.c,o).replace('.','');const w=f({weekday:'short'}).slice(0,3);return w[0].toUpperCase()+w.slice(1)+' '+d.getDate()+(m?' '+f({month:'short'}).slice(0,3):'')};
function cambia(){VA=VN[VA][0];localStorage.agenda=VA;if(VA=='hoy'){S=hoy;M=new Date(new Date().getFullYear(),new Date().getMonth(),1)}else{const d=new Date(S);M=new Date(d.getFullYear(),d.getMonth(),1)}age()}
function age(){expande();$('ag').className='v'+VA;$('vi2').innerHTML='<svg viewBox="0 0 24 24"><path d="'+(VA=='hoy'?'M7 14l5-5 5 5':'M7 10l5 5 5-5')+'"/></svg>';$('vi2').title=VN[VA][1];$('vi2').setAttribute('aria-label',VN[VA][1]);
 const sd=new Date(S);$('mt').textContent=VA=='hoy'?corta(sd,1):M.toLocaleDateString(IDI.c,{month:'long',year:'numeric'}).replace(' de ',' ');
 const c=[...({es:'LMMJVSD',en:'MTWTFSS',pt:'STQQSSD'})[IDI.l]].map(x=>{const e=document.createElement('small');e.textContent=x;return e}),dia=d=>{const b=document.createElement('button'),k=d.toDateString();b.textContent=d.getDate();b.className=(k==hoy?'hoy ':'')+(k==S?'sel ':'')+(E[k]?'ev':'')+'';b.onclick=()=>{S=k;age()};c.push(b)},gris=n=>{const x=document.createElement('i');x.textContent=new Date(M.getFullYear(),M.getMonth(),n).getDate();c.push(x)};
 {const u=new Date(M.getFullYear(),M.getMonth()+1,0).getDate();for(let i=(M.getDay()+6)%7;i--;)gris(-i);for(let n=1;n<=u;n++)dia(new Date(M.getFullYear(),M.getMonth(),n));for(let n=u+1;c.length<49;n++)gris(n)}
 $('d').replaceChildren(...c);if($('ev').dataset.d!=S){$('ev').dataset.d=S;$('ev').scrollTop=0}lista()}
function fila(e){const d=document.createElement('div'),s=document.createElement('span');d.className='e';d.dataset.o=e.o||'';d.dataset.f=e.fin||'';d.style.setProperty('--c',e.c);const t=document.createElement('time');t.textContent=e.h;s.textContent=e.t;d.append(t,s);if(e.v)d.append(ir('v',_('Entrar a la reunión'),()=>manda({op:'reunion',url:e.v})));if(e.m)d.append(ir('m',_('Ver en el mapa: ')+e.m,()=>manda({op:'mapa',q:e.m})));return d}
// hoy muestra también mañana; otro día, solo ese
let HC=null; // si hay calendarios cargados: null todavía no se sabe
// el evento en curso se marca y queda a la vista; los que ya pasaron, más suaves
function ahora(ver){const n=Date.now();let a=null,s=null;document.querySelectorAll('#ev .e').forEach(d=>{const o=+d.dataset.o,f=+d.dataset.f;if(!o)return;const v=o<=n&&n<f;d.classList.toggle('va',v);d.classList.toggle('fue',f<=n);if(v&&!a)a=d;if(o>n&&!s)s=d});if(!ver)return;const e=$('ev'),d=a||s;if(!d){if(S==hoy&&e.querySelector('.fue'))e.scrollTop=0;return}const y=d.offsetTop;if(S==hoy&&y+d.offsetHeight>e.clientHeight)e.scrollTop=y-(e.querySelector('h3')||{offsetHeight:0}).offsetHeight-2}
setInterval(()=>ahora(false),30000);
function lista(){$('nue').hidden=!K.length&&HC===false;if(!K.length&&HC!==false){const x=document.createElement('div');x.className='nada';x.textContent=HC===null?'':HC;return $('ev').replaceChildren(x)}
 if(!K.length){const d=document.createElement('div'),x=document.createElement('button');d.className='vacio inv';d.innerHTML='<svg viewBox="0 0 24 24"><rect x="4" y="5" width="16" height="15" rx="2"/><path d="M4 10h16M8 3v4M16 3v4M12 12.500v5M9.500 15h5"/></svg>';x.textContent=_('Conectar mis calendarios');x.onclick=()=>vista(true,4);d.append(x);return $('ev').replaceChildren(d)}
 const b=new Date(S),man=new Date();man.setDate(man.getDate()+1);const nom=d=>{const k=d.toDateString(),q=Math.round((d-new Date(new Date().getFullYear(),new Date().getMonth(),new Date().getDate()))/864e5);return k==hoy?_('Hoy'):k==man.toDateString()?_('Mañana'):VA=='hoy'?(q==-1?_('Ayer'):q>0?Tf('En {0} días',q):Tf('Hace {0} días',-q)):corta(d,d.getMonth()!=M.getMonth())};
 const r=[],tit=(t,x)=>{const h=document.createElement('h3');h.textContent=t;if(x){const s=document.createElement('span');s.textContent=x;h.append(s)}r.push(h)};
 for(let i=0;i<(S==hoy&&VA=='mes'?2:1);i++){const d=new Date(b.getFullYear(),b.getMonth(),b.getDate()+i),v=E[d.toDateString()]||[];if(v.length||S==hoy&&VA=='mes'){tit(nom(d),v.length?'':_('sin eventos'));v.forEach(e=>r.push(fila(e)))}
  else{tit(nom(d));const x=document.createElement('div');x.className='vacio';x.innerHTML='<svg viewBox="0 0 24 24"><rect x="4" y="5" width="16" height="15" rx="2"/><path d="M4 10h16M8 3v4M16 3v4M9.500 15h5"/></svg>';x.append(_('Sin eventos'));r.push(x)}}
 $('ev').replaceChildren(...r);const k=S+VA+r.length;ahora(lista.k!=k);lista.k=k}
// evento nuevo en el día elegido: hoy, a la próxima hora en punto; otro día, a las 10
function nuevo(){const d=new Date(S),a=new Date();d.setHours(S==hoy?a.getHours()+1:10,0,0,0);const f=x=>x.getFullYear()+dd(x.getMonth()+1)+dd(x.getDate())+'T'+dd(x.getHours())+'0000',z=new Date(+d+36e5);return f(d)+'/'+f(z)}
$('nue').onclick=()=>manda({op:'evento',f:nuevo()});
const mes=n=>{if(VA=='hoy'){const d=new Date(S);d.setDate(d.getDate()+n);S=d.toDateString();M=new Date(d.getFullYear(),d.getMonth(),1)}else M=new Date(M.getFullYear(),M.getMonth()+n,1);age()};$('vi2').onclick=cambia;$('mt').onclick=()=>{if(VA=='hoy'&&S!=hoy){S=hoy;M=new Date(new Date().getFullYear(),new Date().getMonth(),1);age()}else cambia()};$('ant').onclick=()=>mes(-1);$('sig').onclick=()=>mes(1);age();
setInterval(()=>{const h=new Date().toDateString();if(h!=hoy){if(S==hoy){S=h;M=new Date(new Date().getFullYear(),new Date().getMonth(),1)}hoy=h;age()}},30000);
// lo que empieza en las próximas 48 horas, para avisar cinco minutos antes
let PX=[],YA=new Set(),VR=true;
function proximos(){const n=new Date(),r=reparte(new Date(n.getFullYear(),n.getMonth(),n.getDate()),new Date(+n+1728e5));PX=[];for(const k in r)for(const e of r[k])if(e.o>+n-6e4)PX.push(e)}
function vigila(){const n=Date.now();if(VR)for(const e of PX){const k=e.o+e.t;if(e.o-n<=3e5&&e.o-n>-6e4&&!YA.has(k)){YA.add(k);const f=Math.round((e.o-n)/6e4);manda({op:'avisa',tipo:'evento',t:e.t,d:(f>0?Tf('En {0} min',f):_('Ahora'))+' · '+e.h,v:e.v,m:e.v?'':e.m})}}
 let c=false;for(const x of L||[])if(x.f&&!x.ok&&!x.av&&x.f<=n){x.av=1;c=true;manda({op:'avisa',tipo:'check',t:x.t.split('\n')[0],d:cuando(x),v:'',m:''})}if(c)envia();else if(L&&L.some(x=>x.f)&&!$('l').querySelector('[contenteditable=plaintext-only]')&&vigila.d!=new Date().toDateString()){vigila.d=new Date().toDateString();pinta()}}
setInterval(vigila,15000);
// configuración: 0 barra, 1 mostrar, 2 fijar, 3 accesos, 4 calendarios, 5 juegos. En Windows las solapas se dibujan afuera de la barra
let PN=0;const avisaSolapas=()=>manda({op:'solapas',v:!$('vc').hidden,n:PN});new MutationObserver(avisaSolapas).observe($('vc'),{attributes:true,attributeFilter:['hidden']});
function pest(n){PN=n;marca('pe',n);[0,1,2,3,4,5].forEach(i=>$('p'+i).hidden=i!=n);scrollTo(0,0);avisaSolapas()}
const vista=(c,n)=>{$('vp').hidden=c;$('vc').hidden=!c;$('ae').textContent=$('ce').textContent='';if(c)pest(n||0)};
hijos('pe',pest);$('cf').onclick=()=>vista(true,PN);$('vol').onclick=()=>vista(false);$('ggl').onclick=()=>manda({op:'google'});
let CL=[],F=null; // F: formulario abierto; id 0 es uno nuevo
function abre(c){F=F&&F.id==c.id?null:{id:c.id,nombre:c.nombre,url:'',seg:0};$('ce').textContent='';cals(CL);const i=$('cs').querySelector(c.id?'[name=url]':'[name=nombre]');if(i)i.focus()}
function cals(l){CL=l;sinc();const co=l.filter(c=>c.tiene);HC=co.length?(co.some(c=>c.estado=='leyendo'||c.estado=='conectado')?_('Leyendo tus calendarios…'):_('No pude leer tus calendarios. Reintento en un minuto.')):false;if(!K.length)lista();const fo=document.activeElement&&document.activeElement.name;
 $('cs').replaceChildren(...l.concat(F&&F.id==0?[{id:0,nombre:'',color:'#98a4ac',estado:''}]:[]).map(c=>{const d=document.createElement('div');d.className='c';d.style.setProperty('--c',c.color);
  if(c.id){const a=document.createElement('button'),m=document.createElement('em');m.textContent=_(c.estado);if(c.estado=='conectado')m.className='bien';a.append(c.nombre,m);a.onclick=()=>abre(c);d.append(a)}
  if(F&&F.id==c.id){const f=document.createElement('form'),campo=(n,p,t)=>{const i=document.createElement('input');i.name=n;i.type=t;i.placeholder=p;i.setAttribute('aria-label',p);i.autocomplete='off';i.value=F[n];i.oninput=()=>F[n]=i.value;f.append(i)};
   campo('nombre',_('Nombre'),'text');campo('url',c.tiene?_('Cambiar dirección secreta'):_('Dirección secreta'),'password');
   const e=document.createElement('button'),g=document.createElement('button');e.type='button';e.className='el';e.textContent=!c.id?_('Cancelar'):F.seg?_('¿Seguro?'):_('Eliminar');e.onclick=()=>{if(!c.id){F=null;cals(CL)}else if(F.seg){F=null;manda({op:'calborrar',id:c.id})}else{F.seg=1;e.textContent=_('¿Seguro?')}};
   g.className='gu';g.textContent=_('Guardar');f.onsubmit=x=>{x.preventDefault();manda({op:'cal',id:c.id,nombre:F.nombre.trim(),url:F.url.trim()})};f.append(e,g);d.append(f)}return d}));
 if(fo&&F){const i=$('cs').querySelector('[name='+fo+']');if(i)i.focus()}}
let HS='';const sinc=t=>{$('cb').hidden=!CL.some(c=>c.tiene);$('cy').open=!CL.length;$('cr').textContent=t||_('↻ Actualizar ahora')+(HS?_(' (última: ')+HS+')':'')};$('cr').onclick=()=>{sinc(_('Actualizando…'));manda({op:'sinc'})};sinc();
$('cn').onclick=()=>{if(!F||F.id)abre({id:0,nombre:''})};
// iconos de arriba
$('pin').onclick=()=>manda({op:'fijar'});$('esc').onclick=()=>manda({op:'esconder'});
function iconos(m){$('pin').classList.toggle('on',m.fijada);$('pin').title=m.fijada?_('Dejar de fijar'):_('Siempre en primer plano');$('esc').title=_('Esconder')}
// red. Velocidades en megas (Mb/s), como las vende el proveedor
const mb=x=>(x<10?x.toFixed(1):String(Math.round(x))).replace('.',IDI.l=='en'?'.':',');let RD={};
const TX={cable:_('Sin conexión a la red'),internet:_('Sin internet'),dns:_('El DNS no responde'),cablelento:_('El cable anda más lento'),cortes:_('Se pierden datos'),ruido:_('Conexión inestable'),lenta:_('Responde lento'),baja:_('Velocidad baja')};
function red(m){RD=m;const mal=['cable','internet','dns'].includes(m.estado);$('red').className=m.estado=='bien'?'':mal?'mal':'medio';$('rt').textContent=TX[m.estado]||'↓ '+mb(m.baja*8/1e6)+'   ↑ '+mb(m.sube*8/1e6)+' Mb/s';$('red').title=_('Tocá para ver el detalle de tu conexión');if(!$('pr').hidden)panel()}
function panel(){const m=RD,f=(a,b,c,x)=>{const d=document.createElement('div'),n=document.createElement('span'),v=document.createElement('b'),h=document.createElement('small');n.textContent=a;v.textContent=b;h.textContent=c;if(x)d.className='ojo';d.append(n,v,h);return d},no=x=>x>0?_('lo normal: ')+x:'aprendiendo';
 $('pt').replaceChildren(f(_('Bajada'),m.vd?mb(m.vd)+' Mb/s':_('sin medir'),m.vb?_('lo normal: ')+mb(m.vb):m.vd?_('primera medición'):'',m.estado=='baja'),f(_('Subida'),m.vu?mb(m.vu)+' Mb/s':_('sin medir'),''),f(_('Respuesta'),m.ms+' ms',no(m.base),m.estado=='lenta'),f(_('Variación'),m.ruido+' ms',m.base>0?_('lo normal: ')+m.ruidoBase:'',m.estado=='ruido'),f(_('Pérdida'),m.perdida+' %','',m.estado=='cortes'),f(_('Cable o wifi'),m.enlace?mb(m.enlace)+' Mb/s':'','',m.estado=='cablelento'));
 $('pm').disabled=m.probando;$('pm').textContent=m.probando?_('Midiendo…'):_('Medir ahora')+(m.cuando?_(' (última: ')+m.cuando+')':'')}
$('red').onclick=e=>{e.stopPropagation();if(RD.estado=='cable')return manda({op:'red',m:'ajustes'});$('pr').hidden=!$('pr').hidden;if(!$('pr').hidden)panel()};
$('pr').onclick=e=>e.stopPropagation();document.addEventListener('click',()=>$('pr').hidden=true);$('pm').onclick=()=>{$('pm').disabled=true;manda({op:'red',m:'medir'})};
// lo que se reproduce
let MU={},MO=true;
function musica(m){MU=m||MU;$('mu').hidden=!MO||!MU.titulo;if($('mu').hidden)return;$('mn').textContent=$('mn').title=MU.titulo;$('ma').textContent=MU.artista||'';$('ma').hidden=!MU.artista;$('mi').hidden=!MU.tapa;if(MU.tapa)$('mi').src=MU.tapa;
 $('m2').innerHTML='<svg viewBox="0 0 24 24">'+(MU.suena?'<path d="M9 6v12M15 6v12"/>':'<path d="M8 5.500v13l11-6.500z"/>')+'</svg>';$('m2').title=MU.suena?_('Pausar'):_('Reproducir');$('m2').setAttribute('aria-label',$('m2').title);$('m2').className=MU.suena?'suena':'';avance();$('m1').disabled=!MU.ant;$('m3').disabled=!MU.sig}
function avance(){const p=$('mp');p.hidden=!(MU.dura>0);if(p.hidden||$('mu').hidden)return;const s=Math.min(MU.dura,MU.pos+(MU.suena?(Date.now()-MU.cuando)/1000:0));p.firstChild.style.width=Math.max(0,100*s/MU.dura)+'%'}
setInterval(()=>{if(MU.suena)avance()},1000);
[['m1','ant'],['m2','pausa'],['m3','sig']].forEach(([i,k])=>$(i).onclick=()=>manda({op:'musica',m:k}));
const rango=(i,k)=>{const r=$('t'+i),n=()=>$('n'+i).textContent=r.value+' %';r.oninput=()=>{n();manda({op:'jclara',k:k,v:+r.value})};r.onchange=()=>manda({op:'jclara',k:k,v:+r.value,fin:true});return v=>{r.value=v;n()}},r1=rango(1,'barra'),r2=rango(2,'panel');
// el ancho se aplica al soltar: en el momento, la barra se movería debajo del mouse
const verAncho=()=>{$('n3').textContent=$('t3').value+' %';$('an3').hidden=$('t3').value=='100'},anchoA=v=>{$('t3').value=v;verAncho();manda({op:'ancho',v:+v})};$('t3').oninput=verAncho;$('t3').onchange=()=>anchoA($('t3').value);$('an3').onclick=()=>anchoA(100);
function general(m){$('arw').checked=m.arranque;for(const c of [$('kw'),document.querySelector('[data-k=hora]')])c.closest('label').style.display=m.once?'':'none';r1(m.claraBarra);r2(m.claraPanel);$('t3').closest('.ra').hidden=!m.ancho;$('t3').value=m.ancho||100;verAncho();MO=m.musica;musica();$('gj').hidden=!m.juego;const ia=(m.ias||[]).map(x=>NI[x]);$('gi').textContent=ia.length?_('Conecta a tu IA instalada'):_('Sin IA instalada, abre la web');$('gi').title=ia.length?_('Encontré ')+ia.join(', '):_('No encontré Claude Code, Codex ni Antigravity. Podés usar ChatGPT, Claude, Gemini o Perplexity en el navegador.');$('red').style.visibility=m.red?'':'hidden';
 document.querySelectorAll('#vc .pal[data-k]').forEach(c=>c.checked=!!m[c.dataset.k]);VC=m.clima;VR=m.reuniones;if(!m.capturas)$('cp').hidden=true;$('kac').hidden=!m.capturas||m.alcopiar===undefined;$('pe').classList.toggle('fuera',!!m.solapas);$('ram').hidden=!m.ram;$('kc').hidden=!VC;clima()}
document.querySelectorAll('#vc .pal[data-k]').forEach(c=>c.onchange=()=>manda({op:'gen',k:c.dataset.k}));
// modo juego
const NI={claude:'Claude',codex:'ChatGPT (Codex)',antigravity:'Antigravity','chatgpt-web':'ChatGPT web','claude-web':'Claude web','gemini-web':'Gemini web',perplexity:'Perplexity web'},MOD={haiku:['Haiku',_('rápido, gasta poco')],sonnet:['Sonnet',_('más preciso')],opus:['Opus',_('el más capaz, tarda y gasta más')]},enWeb=x=>/-web$|^perplexity$/.test(x);let JO=false,JT=null;
// texto simple con negritas, listas y enlaces; nada de lo que llega se interpreta como HTML
function texto(d,t){d.replaceChildren();for(const l of t.split('\n')){if(!l.trim())continue;const p=document.createElement('p'),m=/^\s*(?:[-*•]|\d+[.)])\s+(.*)/.exec(l),h=/^#+\s+(.*)/.exec(l);if(m)p.className='it';if(h)p.className='ti';
  let r=m?m[1]:h?h[1]:l;const x=/\*\*(.+?)\*\*|\[([^\]]+)\]\((https:[^\s)]+)\)|(https:\/\/[^\s)]+)/g;let i=0,k;while(k=x.exec(r)){p.append(r.slice(i,k.index));i=x.lastIndex;if(k[1]){const b=document.createElement('b');b.textContent=k[1];p.append(b)}else{const u=k[3]||k[4],a=document.createElement('button');a.className='en';let n=k[2];try{n=n||new URL(u).hostname.replace('www.','')}catch{n=n||u}a.textContent=n;a.title=u;a.onclick=()=>manda({op:'jlink',url:u});p.append(a)}}p.append(r.slice(i));d.append(p)}}
const baja=()=>$('jc').scrollTop=$('jc').scrollHeight;
function turno(p,r,f){const a=document.createElement('div'),b=document.createElement('div');a.className='yo';if(f){const i=document.createElement('img');i.src=f;i.alt=_('Captura enviada, tocá para agrandar');i.onclick=()=>manda({op:'jver',i:''+[...$('jc').querySelectorAll('.yo')].indexOf(a)});a.append(i)}if(p){const s=document.createElement('span');s.textContent=p;a.append(s)}b.className='el';if(r)texto(b,r);else{TX2='';TV=0;TF=null;clearTimeout(TT);TT=0;b.innerHTML='<span class="pensa">Pensando…</span>'}$('jc').append(a,b);baja();return b}
function ocupa(v){JO=v;$('je').innerHTML='<svg viewBox="0 0 24 24">'+(v?'<rect x="7" y="7" width="10" height="10" rx="1.500"/>':'<path d="M12 19V5M6 11l6-6 6 6"/>')+'</svg>';$('je').title=v?_('Cortar'):_('Preguntar');$('je').setAttribute('aria-label',$('je').title)}
function alto(){const t=$('ji');t.style.height='auto';t.style.height=Math.min(t.scrollHeight,110)+'px'}
let FO='';
function foto(f){FO=f||'';$('jw').hidden=!FO;$('jo').hidden=!!FO||!HJ;if(FO)$('jm').src=FO}
let HJ=false;
function juego(m){$('vp').hidden=$('vc').hidden=$('vi').hidden=true;document.body.classList.remove('foto');$('vj').hidden=false;HJ=m.hay;$('jn').textContent=$('jn').title=m.hay?m.nombre:_('Preguntar');$('jk').hidden=!m.hay;if(document.activeElement!=$('jt'))$('jt').value=m.ficha;foto(m.mini);
 $('ja').textContent=(m.ia=='claude'?'Claude '+MOD[m.modelo][0]:m.ia=='codex'?'ChatGPT':NI[m.ia]||_('Elegir IA'))+' ▾';$('ja').dataset.ia=m.ia;opciones(m);
 $('jh').textContent='';leidas();
 if(!m.ocupada||!JT){$('jc').replaceChildren();JT=null;m.turnos.forEach(t=>turno(t.p,t.r,t.mini))}if(!m.ocupada)hondo([...document.querySelectorAll('#jc .el')].pop());ocupa(!!m.ocupada);baja()}
// con un juego adelante las letras llegan del programa; el cursor es un signo al final
let EA=false,ES='';const CU='\u258f',dibuja=()=>{$('ji').value=ES+(EA?CU:'');$('ji').scrollTop=9999;alto()};
function escribe(v){if(v&&!EA)ES=$('ji').value;EA=v;$('jq').classList.toggle('act',v);dibuja()}
function tecla(m){if(!EA)return;if(m.o=='enter'){if(!JO)pregunta();return}if(m.o=='borrar')ES=[...ES].slice(0,-1).join('');else if(m.o=='palabra')ES=ES.replace(/\S*\s*$/,'');else ES=(ES+m.t).slice(0,2000);dibuja()}
function pregunta(){if(JO)return manda({op:'jcortar'});const t=(EA?ES:$('ji').value).trim(),f=FO;if(!t&&!f)return EA?0:$('ji').focus();ES='';EA=false;$('jq').classList.remove('act');const px=$('ja').dataset.ia;manda({op:'jpregunta',texto:t,foto:!!f,con:con()});$('ji').value='';alto();foto('');$('ji').placeholder=_('Escribí y Enter');if(!px||enWeb(px))return;JT=turno(t,'',f);ocupa(true)}
// las que contestan acá y las que se abren en el navegador
function opciones(m){const d=$('jmenu'),bt=(t,s,on,f)=>{const b=document.createElement('button');b.type='button';b.textContent=t;if(s){const x=document.createElement('small');x.textContent=s;b.append(x)}b.className=on?'on':'';b.onclick=()=>{d.hidden=true;f();manda({op:'jescribir'})};return b},grupo=(t,l)=>{if(!l.length)return[];const h=document.createElement('p');h.textContent=t;return[h,...l]},aca=m.ias.filter(x=>!enWeb(x)),falta=['codex','claude'].filter(x=>!aca.includes(x));
 d.replaceChildren(...grupo(_('Contesta acá, con tu cuenta'),aca.flatMap(x=>x=='claude'?Object.keys(MOD).map(k=>bt('Claude '+MOD[k][0],MOD[k][1],m.ia=='claude'&&m.modelo==k,()=>manda({op:'jmodelo',m:k}))):[bt(NI[x],'',x==m.ia,()=>manda({op:'jia',ia:x}))])),
  ...grupo(aca.length?_('Sumar otra cuenta'):_('Usar tu cuenta acá mismo'),falta.map(x=>bt(x=='codex'?_('Tengo ChatGPT'):_('Tengo Claude'),x=='codex'?_('instala Codex, de OpenAI, y entrás con tu cuenta'):_('instala Claude Code y entrás con tu cuenta'),false,()=>manda({op:'jinstala',ia:x})))),...grupo(_('Se abre en el navegador'),m.ias.filter(enWeb).map(x=>bt(NI[x],'',x==m.ia,()=>manda({op:'jia',ia:x})))));
 if(!m.ia)d.hidden=false;$('ja').onclick=()=>{d.hidden=!d.hidden;if(!d.hidden)manda({op:'jbusca'})}}
// el texto se va escribiendo a ritmo parejo, llegue como llegue
let TX2='',TV=0,TT=0,TF=null;
function escribiendo(){TT=0;if(!JT)return;const f=TX2.length-TV;if(f>0){TV+=Math.max(2,Math.ceil(f/14));const c=$('jc'),ab=c.scrollHeight-c.scrollTop-c.clientHeight<60;texto(JT,TX2.slice(0,TV));if(ab)baja()}if(TV<TX2.length)TT=setTimeout(escribiendo,28);else if(TF){const m=TF;TF=null;cierra(m)}}
function llega(t){t=t.replace(/\n\W*(F|FI|FIC|FICH|FICHA|FICHA:[\s\S]*)$/,'');if(!JT||!t.trim())return;if(!t.startsWith(TX2.slice(0,TV)))TV=0;TX2=t;if(!TT)escribiendo()}
function estado(t){if(JT&&!TX2){const s=document.createElement('span');s.className='pensa';s.textContent=t+'…';JT.replaceChildren(s);baja()}}
function hondo(b){document.querySelectorAll('.ho').forEach(x=>x.remove());if($('ja').dataset.ia!='claude'||!b)return;const h=document.createElement('button');h.className='ho';h.type='button';h.textContent=_('Buscar a fondo');h.title=_('Repite la pregunta con un modelo más grande. Tarda y gasta más');h.onclick=()=>{if(JO)return;TX2='';TV=0;JT=b;b.innerHTML='<span class="pensa">'+_('Buscando a fondo…')+'</span>';ocupa(true);manda({op:'jhondo',con:con()})};b.append(h)}
function jfin(m){if(JT&&m.texto&&!m.texto.startsWith(_('No pude'))){TF=m;llega(m.texto);if(TF&&!TT)escribiendo();return}cierra(m)}
function cierra(m){clearTimeout(TT);TT=0;TX2='';TV=0;TF=null;if(JT){if(m.texto){texto(JT,m.texto);hondo(JT)}else JT.textContent=_('Cortada.')}JT=null;if(document.activeElement!=$('jt'))$('jt').value=m.ficha;ocupa(false);baja()}
$('jq').onsubmit=e=>{e.preventDefault();pregunta()};$('ji').oninput=alto;$('ji').onkeydown=e=>{if(e.key=='Enter'&&!e.shiftKey&&!e.isComposing){e.preventDefault();if(!JO)pregunta()}};$('ji').onpointerdown=e=>{if(e.button!=2)manda({op:'jescribir'})};$('jq').oncontextmenu=e=>{e.preventDefault();manda({op:'jpegar'})};
function pega(t){if(EA){ES=(ES+t).slice(0,2000);dibuja()}else{const i=$('ji');i.setRangeText(t,i.selectionStart,i.selectionEnd,'end');i.value=i.value.slice(0,2000);alto();i.focus()}}
$('jg').onpointerdown=e=>{if(e.button==0&&!e.target.closest('button'))manda({op:'jmover'})};$('jx').onclick=()=>manda({op:'jcerrar'});$('jl').onclick=()=>{JT=null;manda({op:'jnueva'})};$('jo').onclick=()=>manda({op:'jfoto'});$('jz').onclick=()=>{foto('');manda({op:'jquitar'});manda({op:'jescribir'})};$('jk').onclick=()=>{$('jd').hidden=!$('jd').hidden};$('jt').onchange=()=>manda({op:'jficha',texto:$('jt').value});$('ga').onclick=()=>manda({op:'jabrir'});
// el panel mide lo que mide su contenido
const mide=()=>{if(!$('vi').hidden)manda({op:'jalto',h:$('ig').naturalHeight/$('ig').naturalWidth*1280,a:'1280'});else if(!$('vj').hidden)manda({op:'jalto',h:$('vj').offsetHeight+28,a:'360'})};
new ResizeObserver(mide).observe($('vj'));
// la captura en grande, con la misma transparencia
$('jm').onclick=()=>manda({op:'jver',i:''});
function grande(m){$('ig').onload=()=>{$('vj').hidden=true;$('vi').hidden=false;document.body.classList.add('foto');mide()};$('ig').src=m.src}
function chica(){if($('vi').hidden)return;$('vi').hidden=true;document.body.classList.remove('foto');$('vj').hidden=false;mide();baja()}
$('vi').onclick=chica;
document.addEventListener('keydown',e=>{if(e.key=='Escape'&&!$('vi').hidden)chica();else if(e.key=='Escape'&&!$('vj').hidden)manda({op:'jcerrar'})});ocupa(false);
// clima: dibujo, temperatura y mínima y máxima del día
let VC=true,CI='',KM=null;
const NU='<path d="M7 18a4 4 0 010-8 5.500 5.500 0 0110.500 1.500A3.300 3.300 0 0117 18z" stroke="var(--nu)"/>',SO='<g stroke="#e0a63a"><circle cx="12" cy="12" r="4"/><path d="M12 3v2M12 19v2M3 12h2M19 12h2M5.600 5.600L7 7M17 17l1.400 1.400M5.600 18.400L7 17M17 7l1.400-1.400"/></g>',LU='<path d="M19 14.500A7.500 7.500 0 119.500 5a6 6 0 009.500 9.500z" stroke="#a9a3e0"/>',
 NA='<path d="M7 14.500a3.700 3.700 0 010-7.400 5 5 0 019.600 1.300 3.100 3.100 0 01-.500 6.100z" stroke="var(--nu)"/>',go=(d,c)=>NA+'<path d="'+d+'" stroke="'+c+'"/>';
function cielo(k,dia){if(k<=0)return dia?[_('Despejado'),SO]:[_('Despejado'),LU];if(k<=2)return[k==1?_('Mayormente despejado'):_('Parcialmente nublado'),(dia?'<g stroke="#e0a63a"><path d="M8.500 9.500a3.500 3.500 0 016-3M11.500 1.800v1.400M5.800 4l1 1M17.500 4l-1 1M4 9.200h1.400"/></g>':'<path d="M13.500 5.500A4.500 4.500 0 008.300 2.800a4 4 0 00-1 5" stroke="#a9a3e0"/>')+'<path d="M7.500 20a3.700 3.700 0 010-7.400 5 5 0 019.600 1.300 3.100 3.100 0 01-.500 6.100z" stroke="var(--nu)"/>'];
 if(k==3)return[_('Nublado'),NU];if(k<50)return[_('Niebla'),go('M5 18h14M7 21h10','var(--nu)')];if(k<60)return[_('Llovizna'),go('M9 18v1.500M14 18v1.500','#5b9bd5')];if(k<70||k>=80&&k<85)return[_('Lluvia'),go('M8 17.500l-1 3.500M12.500 17.500l-1 3.500M17 17.500l-1 3.500','#5b9bd5')];if(k<80||k<90)return[_('Nieve'),go('M8 18.500h.1M12 20.500h.1M16 18.500h.1','#8fc1e8')];return[_('Tormenta'),go('M13 16l-3 3.500h3.500L11 23','#e0a63a')]}
function clima(m){if(m){KM=m;if(IDI.c=='en-US')for(const k of['t','min','max','st'])m[k]=Math.round(m[k]*9/5+32)}const b=$('cl');b.hidden=!VC;$('cx').textContent='';if(!VC)return;if(!CI||!KM){b.textContent=CI?'':_('Ver el clima');b.className='sin';b.title=CI?_('Buscando el clima'):_('Elegí tu ciudad');return}
 const [n,d]=cielo(KM.cod,KM.dia),x=document.createElement('span');x.textContent=KM.t+'°';b.className='';b.innerHTML='<svg viewBox="0 0 24 24" aria-hidden="true">'+d+'</svg>';b.append(x);$('cx').textContent=KM.min+'° / '+KM.max+'°';b.title=$('cx').title=n+_(' en ')+KM.ciudad+_('. Mínima ')+KM.min+_('°, máxima ')+KM.max+_('°. Sensación ')+KM.st+'°'+(KM.lluvia>=0?_('. Lluvia ')+KM.lluvia+' %':'');b.setAttribute('aria-label',KM.t+_(' grados. ')+b.title)}
$('cl').onclick=()=>{if(CI)manda({op:'pronostico'});else{vista(true,1);pideCiudad(true)}};
function pideCiudad(v){$('kf').hidden=!v;$('kl').replaceChildren();if(v){$('kq').value='';$('kq').focus()}}
$('kb').onclick=()=>pideCiudad($('kf').hidden);$('kf').onsubmit=e=>{e.preventDefault();const q=$('kq').value.trim();if(q.length>1){$('kl').textContent=_('Buscando…');manda({op:'ciudad',q:q,zona:Intl.DateTimeFormat().resolvedOptions().timeZone||''})}};
function ciudades(m){if(m.error){$('kl').textContent=m.error;return}$('kl').replaceChildren(...m.lista.map(c=>{const b=document.createElement('button'),s=document.createElement('small');b.type='button';b.textContent=c.nombre;s.textContent=c.donde;b.append(s);b.onclick=()=>{manda({op:'ciudadok',nombre:c.nombre,lat:c.lat,lon:c.lon});pideCiudad(false)};return b}))}
function mods(l){$('mo').replaceChildren(...l.map(m=>{const d=document.createElement('div'),b=document.createElement('button'),s=document.createElement('small'),x=document.createElement('button');d.className='mo';b.textContent=m.nombre;s.textContent=[m.juego,m.autor&&_('Guía de ')+m.autor].filter(Boolean).join(' · ');b.append(s);b.onclick=()=>manda({op:'modabre',f:m.archivo});x.textContent=_('Borrar');x.className='bo';x.onclick=()=>{if(x.dataset.s)manda({op:'modborra',f:m.archivo});else{x.dataset.s=1;x.textContent=_('¿Seguro?');setTimeout(()=>{delete x.dataset.s;x.textContent=_('Borrar')},4000)}};d.append(b,x);return d}))}
$('mc').onclick=()=>{$('mv').textContent='';manda({op:'modcargar'})};$('mf').onclick=()=>manda({op:'modcarpeta'});
$('arw').onchange=()=>manda({op:'arranque',v:$('arw').checked});
$('kw').onclick=e=>{e.preventDefault();manda({op:'widgets'})};
// lo que está fijado en pantalla: un clic lo trae, la x lo cierra
// en el panel del juego: cuáles de esas ventanas lee la IA. Las minimizadas no; las de mensajes, solo si se marcan
let FJ=[];const AP=new Set(),laIA=f=>AP.has(f.id)==f.reservada,con=()=>FJ.filter(f=>!f.min&&laIA(f)).map(f=>f.id).join(',');
function iconoDe(f){if(f.icono){const i=document.createElement('img');i.src=f.icono;i.alt='';i.className=f.tipo;return i}return f.nombre[0].toUpperCase()}
function leidas(){const l=FJ.filter(f=>!f.min);$('jy').hidden=!l.length||!$('ja').dataset.ia||enWeb($('ja').dataset.ia);$('ju').replaceChildren(...l.map(f=>{const b=document.createElement('button'),s=laIA(f);b.type='button';b.className=s?'':'no';b.title=f.nombre+(s?_(': la IA la lee. Tocá para que no'):_(': la IA no la lee. Tocá para que sí'));b.setAttribute('aria-label',f.nombre);b.setAttribute('aria-pressed',s);b.append(iconoDe(f));b.onclick=()=>{AP.has(f.id)?AP.delete(f.id):AP.add(f.id);leidas();manda({op:'jescribir'})};return b}))}
function fijas(l){FJ=l;leidas();$('fj').hidden=!l.length;$('fl').replaceChildren(...l.map(f=>{const d=document.createElement('div'),b=document.createElement('button'),x=document.createElement('button');d.className='fo'+(f.min?' mi':'');b.type=x.type='button';b.title=f.nombre+(f.min?_(' (minimizada)\nClic: la abre donde estaba'):_('\nClic: la trae al centro de la pantalla'));b.setAttribute('aria-label',_('Mostrar ')+f.nombre);b.append(iconoDe(f));b.onclick=()=>manda({op:'fijaabre',id:f.id});b.onauxclick=e=>{if(e.button==1)manda({op:'fijacierra',id:f.id})};x.className='fx';x.textContent='×';x.setAttribute('aria-label',_('Cerrar ')+f.nombre);x.onclick=()=>manda({op:'fijacierra',id:f.id});d.append(b,x);return d}))}
// calculadora
function cuenta(){const v=$('cu').value.replace(/×/g,'*').replace(/÷/g,'/').replace(/,/g,'.');if(!v.trim())return;try{const x=suma(v.replace(/\s/g,''));if(!isFinite(x))throw 0;$('cu').value=String(+x.toPrecision(12)).replace('.',IDI.l=='en'?'.':',')}catch{$('cu').value='';$('cu').placeholder=_('No entendí la cuenta')}}
function suma(s){let i=0;const num=()=>{if(s[i]=='-'){i++;return-num()}if(s[i]=='+'){i++;return num()}let x;if(s[i]=='('){i++;x=mm();if(s[i++]!=')')throw 0}else{const m=/^(\d+\.?\d*|\.\d+)/.exec(s.slice(i));if(!m)throw 0;i+=m[0].length;x=+m[0]}while(s[i]=='%'){i++;x/=100}return x},
 pd=()=>{let x=num();while(s[i]=='*'||s[i]=='/'){const o=s[i++],y=num();x=o=='*'?x*y:x/y}return x},mm=()=>{let x=pd();while(s[i]=='+'||s[i]=='-'){const o=s[i++],y=pd();x=o=='+'?x+y:x-y}return x};const r=mm();if(i<s.length)throw 0;return r}
$('cu').onkeydown=e=>{if(e.key=='Enter')cuenta()};
for(const t of ['C','(',')','÷','7','8','9','×','4','5','6','-','1','2','3','+','0',',','%','=']){const b=document.createElement('button');b.textContent=t;if(t=='=')b.className='ig';b.onclick=()=>{if(t=='=')cuenta();else if(t=='C'){$('cu').value='';$('cu').placeholder='0'}else $('cu').value+=t};$('tec').append(b)}
// accesos
const IC={ytmusic:'<circle cx="12" cy="12" r="8.500"/><path d="M10.500 9l4.500 3-4.500 3z"/>',spotify:'<circle cx="12" cy="12" r="8.500"/><path d="M7.500 9.700c3-1 6.500-.700 9.300.800M8 12.600c2.600-.800 5.500-.500 7.800.800M8.600 15.300c2.100-.600 4.300-.400 6.200.700"/>',web:'<circle cx="12" cy="12" r="8.500"/><path d="M3.500 12h17M12 3.500c5 5 5 12 0 17M12 3.500c-5 5-5 12 0 17"/>',calc:'<rect x="5" y="3" width="14" height="18" rx="2"/><path d="M8 7h8M8 12h.1M12 12h.1M16 12h.1M8 16h.1M12 16h.1M16 16h.1"/>',captura:'<path d="M4 8V4h4M16 4h4v4M20 16v4h-4M8 20H4v-4"/>',carpetas:'<path d="M3 7a2 2 0 012-2h4l2 3h8a2 2 0 012 2v7a2 2 0 01-2 2H5a2 2 0 01-2-2z"/>',tareas:'<path d="M3 12h4l3-7 4 14 3-7h4"/>',ajustes:'<path d="M4 7h10M18 7h2M4 17h2M10 17h10"/><circle cx="16" cy="7" r="2"/><circle cx="8" cy="17" r="2"/>',bloc:'<rect x="5" y="3" width="14" height="18" rx="2"/><path d="M8.500 8h7M8.500 12h7M8.500 16h4"/>',balance:'<path d="M5 20v-7M12 20V5M19 20v-10"/>',gmail:'<rect x="3" y="5" width="18" height="14" rx="2"/><path d="M3 7l9 7 9-7"/>',gcal:'<rect x="4" y="5" width="16" height="15" rx="2"/><path d="M4 10h16M8 3v4M16 3v4"/>',drive:'<path d="M9 4h6l6 11-3 5H6l-3-5zM9 4l6 11M3 15h18"/>',github:'<path d="M8 8l-4 4 4 4M16 8l4 4-4 4M13 6l-2 12"/>',claude:'<path d="M12 4v16M4 12h16M6.500 6.500l11 11M17.500 6.500l-11 11"/>',whatsapp:'<path d="M4 20l1.500-4A8 8 0 118 18.500z"/>',youtube:'<rect x="3" y="6" width="18" height="12" rx="3"/><path d="M10 9.500l5 2.500-5 2.500z"/>'},
 EX={reunion:DIB.v,mapa:DIB.m,gente:'<circle cx="9" cy="8" r="3.500"/><path d="M3 20c0-7 12-7 12 0M16 5a3.500 3.500 0 010 6.500M17.500 14c2.500.7 3.500 3 3.500 6"/>',chat:'<path d="M4 5h16v11H11l-4 4v-4H4z"/>',mic:'<rect x="9" y="3" width="6" height="11" rx="3"/><path d="M5 11a7 7 0 0014 0M12 18v3"/>',tel:'<path d="M5 4h4l2 5-2.500 1.500a11 11 0 005 5L15 13l5 2v4a1 1 0 01-1 1C11 20 4 13 4 5a1 1 0 011-1z"/>',dinero:'<circle cx="12" cy="12" r="8.500"/><path d="M15 9c-1-2-6-1.500-6 .500 0 3 6 1.500 6 4.500 0 2-5 2.500-6 .500M12 6v12"/>',carro:'<path d="M3 5h3l2.500 10h9L20 8H7"/><circle cx="10" cy="19" r="1.200"/><circle cx="16" cy="19" r="1.200"/>',juego:'<rect x="3" y="8" width="18" height="10" rx="5"/><path d="M8 11v4M6 13h4M16 12v.1M18 14v.1"/>',musica:'<path d="M9 18V6l10-2v12"/><circle cx="6.500" cy="18" r="2.500"/><circle cx="16.500" cy="16" r="2.500"/>',foto:'<rect x="4" y="5" width="16" height="14" rx="2"/><circle cx="9" cy="10" r="1.500"/><path d="M4 17l5-4 3 2 4-4 4 4"/>',libro:'<path d="M12 6c-2-2-5-2-8-1.500V18c3-.500 6-.500 8 1.500 2-2 5-2 8-1.500V4.500C17 4 14 4 12 6zM12 6v13"/>',trabajo:'<rect x="4" y="8" width="16" height="11" rx="2"/><path d="M9 8V5h6v3M4 13h16"/>',casa:'<path d="M4 11l8-7 8 7M6 10v10h12V10M10 20v-6h4v6"/>',estrella:'<path d="M12 4l2.500 5.200 5.500.800-4 4 1 5.700-5-2.700-5 2.700 1-5.700-4-4 5.500-.800z"/>',corazon:'<path d="M12 20C5 15 4 11.500 4 9a4 4 0 018-1.500A4 4 0 0120 9c0 2.500-1 6-8 11z"/>',nube:'<path d="M7 18a4 4 0 010-8 5.500 5.500 0 0110.500 1.500A3.300 3.300 0 0117 18z"/>',rayo:'<path d="M13 3L5 13h6l-1 8 8-10h-6z"/>',consola:'<rect x="3" y="5" width="18" height="14" rx="2"/><path d="M7 10l2.500 2L7 14M12 15h4"/>',cohete:'<path d="M12 3c4 3 5 7 4 12H8C7 10 8 6 12 3zM8 12l-3 4 3 .500M16 12l3 4-3 .500M12 18v3"/><circle cx="12" cy="9" r="1.500"/>'},
 SET=['web','reunion','gente','chat','mic','tel','gmail','gcal','carpetas','bloc','foto','libro','musica','youtube','juego','carro','dinero','balance','trabajo','casa','mapa','estrella','corazon','nube','rayo','consola','github','cohete'],
 CO=['#8f7fe0','#d98a5f','#d9b45f','#6fae6f','#5b9bd5','#d5738f','#4db6ac'];
function dib(a){const k=[...(a.dibujo||a.id)].reduce((x,y)=>x+y.charCodeAt(0),0)%7;const dj=a.dibujo&&(EX[a.dibujo]||IC[a.dibujo])||IC[a.id];let e;if(a.icono&&!a.dibujo){e=document.createElement('img');e.src=a.icono;e.alt=''}else{e=document.createElement('span');e.style.setProperty('--c',a.id=='calc'?CO[0]:a.id=='captura'?CO[1]:CO[k]);if(dj){e.style.display='flex';e.innerHTML='<svg viewBox="0 0 24 24">'+dj+'</svg>'}else{e.className='letra';e.textContent=(a.nombre[0]||'?').toUpperCase()}}return e}
function calc(v){$('calc').hidden=!v;if(v)$('cu').focus()}
function accesos(l){l.forEach(a=>{if(!a.propio)a.nombre=_(a.nombre)});const on=l.filter(a=>a.activo>=0).sort((a,b)=>a.activo-b.activo),n=on.length;$('ac').hidden=!n;$('ac').style.gridTemplateColumns='repeat('+Math.min(n||1,n>5?Math.ceil(n/Math.ceil(n/6)):5)+',minmax(0,1fr))';
 $('ac').replaceChildren(...on.map(a=>{const b=document.createElement('button');b.title=a.nombre;b.setAttribute('aria-label',a.nombre);b.append(dib(a));if(n<3)b.append(a.nombre);b.onclick=()=>a.id=='calc'?calc($('calc').hidden):manda({op:'acc',id:a.id});return b}));if(!on.some(a=>a.id=='calc'))$('calc').hidden=true;
 const filaA=a=>{const d=document.createElement('div'),b=document.createElement('label'),s=document.createElement('span'),c=document.createElement('input');d.className='pr';s.textContent=a.nombre;if(a.app){const y=document.createElement('small');y.textContent=_('Abre la app instalada');s.append(y)}c.type='checkbox';c.className='pal';c.checked=a.activo>=0;c.setAttribute('aria-label',_('Mostrar ')+a.nombre);c.onchange=()=>manda({op:'accver',id:a.id});const q=document.createElement('span');q.className='caj';q.append(dib(a));b.append(q,s);d.append(b);
  if(a.propio)for(const [t,ic,f] of [[_('Editar'),'<path d="M4 20l1-4L16 5l3 3L8 19zM14 7l3 3"/>',()=>formu(a)],[_('Eliminar'),'<path d="M7 7l10 10M17 7L7 17"/>',()=>manda({op:'accborrar',id:a.id})]]){const x=document.createElement('button');x.innerHTML='<svg viewBox="0 0 24 24">'+ic+'</svg>';x.title=t;x.setAttribute('aria-label',t+' '+a.nombre);x.onclick=f;d.append(x)}
  b.onclick=e=>{e.preventDefault();c.click()};d.append(c);return d};const W=['calc','captura','carpetas','bloc','tareas','ajustes'],g=[[],[],[]];l.forEach(a=>g[a.propio?2:W.includes(a.id)?0:1].push(filaA(a)));g.forEach((x,n)=>$('as'+n).replaceChildren(...x))}
// formulario de página nueva (sin a) o de edición (con a)
let FA=null;
function formu(a){FA={id:a?a.id:'',dibujo:a?a.dibujo:'web'};$('fw').hidden=false;$('wn').value=a?a.nombre:'';$('wu').value='';$('wu').hidden=!!a;$('ae').textContent='';
 const op=a&&a.icono?['',...SET.slice(0,-1)]:SET;$('wi').replaceChildren(...op.map(k=>{const b=document.createElement('button');b.type='button';b.append(dib({id:k||'original',nombre:'',icono:k?'':a.icono,dibujo:k}));b.title=k||_('Ícono original');b.setAttribute('aria-label',b.title);b.className=k==FA.dibujo?'on':'';b.onclick=()=>{FA.dibujo=k;[...$('wi').children].forEach(x=>x.classList.toggle('on',x==b))};return b}));
 $('fw').scrollIntoView({block:'nearest'});$('wn').focus()}
const web=v=>{if(v)formu();else{$('fw').hidden=true;FA=null}};
const elige=v=>{$('aq').hidden=!v;$('am').setAttribute('aria-expanded',v)};$('am').onclick=()=>{const v=$('aq').hidden;web(false);$('ae').textContent='';elige(v)};
$('aw').onclick=()=>{elige(false);web(true)};$('wc').onclick=()=>web(false);$('ap').onclick=()=>{elige(false);manda({op:'accprog'})};
$('fw').onsubmit=e=>{e.preventDefault();manda(FA.id?{op:'acceditar',id:FA.id,nombre:$('wn').value.trim(),dibujo:FA.dibujo}:{op:'accweb',nombre:$('wn').value.trim(),url:$('wu').value.trim(),dibujo:FA.dibujo})};
// mensajes del programa
function recibe(m){if(m.op=='solapa')return pest(m.n);if(m.op=='notas'){try{L=JSON.parse(m.texto)}catch{L=[]}PA=JSON.stringify(L);AT=[];AD=[];pinta()}else if(m.op=='reloj'){try{const x=JSON.parse(m.texto);if(x.c&&x.t)R=x}catch{}tic()}else if(m.op=='red')red(m);else if(m.op=='fin')vista(false);else if(m.op=='musica')musica(m);else if(m.op=='juego')juego(m);else if(m.op=='jtexto'){llega(m.texto)}else if(m.op=='jfin')jfin(m);else if(m.op=='jgrande')grande(m);else if(m.op=='jchica')chica();else if(m.op=='jescribe')escribe(m.v);else if(m.op=='jtecla')tecla(m);else if(m.op=='jpega')pega(m.t);else if(m.op=='jestado')estado(m.t);else if(m.op=='jelegir')$('jmenu').hidden=false;else if(m.op=='mods')mods(m.lista);else if(m.op=='modaviso')$('mv').textContent=m.texto;else if(m.op=='jescribir'){escribe(false);$('ji').focus()}else if(m.op=='javiso'){const p=document.createElement('p');p.className='er';p.textContent=m.texto;setTimeout(()=>{$('jc').append(p);baja()},50)}else if(m.op=='jcerrar'){if(!$('vj').hidden||!$('vi').hidden){$('vi').hidden=true;document.body.classList.remove('foto');$('vj').hidden=true;$('vp').hidden=false}}else if(m.op=='clima')clima(m);else if(m.op=='ciudad'){if(CI!=m.nombre)KM=null;CI=m.nombre;$('kn').textContent=CI||_('Elegir');clima()}else if(m.op=='ciudades')ciudades(m);else if(m.op=='widgets')$('kw').checked=m.oculto;else if(m.op=='ram'){const b=$('ram'),f=x=>x.toFixed(1).replace('.',IDI.l=='en'?'.':',');b.className=m.uso>92?'mal':m.uso>82?'medio':'';b.textContent='RAM '+f(m.usada)+' / '+Math.round(m.total)+' GB';b.title=m.uso+_(' % en uso. Tocá para ver qué la ocupa')}else if(m.op=='version'){$('ve').textContent=m.nueva?_('Bajar la versión ')+m.nueva:'Solapita '+m.esta;$('ve').className=m.nueva?'nv':'';$('ve').disabled=!m.nueva;$('cf').classList.toggle('nv',!!m.nueva)}else if(m.op=='captura'||m.op=='pagina'){const g=m.op=='pagina';$('cg').src=g?'data:image/svg+xml,'+encodeURIComponent('<svg xmlns="http://www.w3.org/2000/svg" viewBox="-13 -5 50 34" fill="none" stroke="#5b9bd5" stroke-width="1.7" stroke-linecap="round">'+IC.web+'</svg>'):m.mini;$('cn2').textContent=g?_('Página'):_('Captura');$('cd').textContent=$('cd').title=g?m.sitio:m.ancho+' × '+m.alto;const c=$('cp');c.hidden=false;c.classList.remove('llega');void c.offsetWidth;c.classList.add('llega')}else if(m.op=='sesiones'){$('gz').disabled=false;$('gz').textContent=m.bien?_('Listo'):_('Probá de nuevo');setTimeout(()=>$('gz').textContent=_('Cerrar todas'),3000)}else if(m.op=='fijas')fijas(m.lista);else if(m.op=='gen')general(m);else if(m.op=='pref'){try{buscadores(JSON.parse(m.texto))}catch{}}else if(m.op=='foco')$('q').focus();else if(m.op=='cals')cals(m.lista);else if(m.op=='error')$('ce').textContent=m.texto;else if(m.op=='guardado')F=null;else if(m.op=='ajustes')iconos(m);else if(m.op=='accesos'){accesos(m.lista);$('ae').textContent=''}else if(m.op=='accok')web(false);else if(m.op=='accerror')$('ae').textContent=m.texto;
 else if(m.op=='ics'){if(m.hora)HS=m.hora;sinc();K=m.datos.map(c=>{try{return{color:c.color,ev:lee(c)}}catch(x){console.warn(x);return{color:c.color,ev:[]}}});age();proximos();vigila()}}
if(W){W.addEventListener('message',e=>recibe(e.data));manda({op:'listo'})}
$('ram').onclick=()=>manda({op:'acc',id:'tareas'});$('ve').onclick=()=>manda({op:'verversion'});
$('ci').onclick=$('cb2').onclick=()=>{manda({op:'fijaimg'});$('cb2').classList.add('va');setTimeout(()=>$('cb2').classList.remove('va'),500)};$('cq').onclick=()=>{$('cp').hidden=true;manda({op:'sincaptura'})};
$('gz').onclick=()=>{const b=$('gz');if(b.dataset.s){delete b.dataset.s;b.disabled=true;b.textContent=_('Cerrando…');manda({op:'cierrasesiones'})}else{b.dataset.s=1;b.textContent=_('¿Seguro?');setTimeout(()=>{if(b.dataset.s){delete b.dataset.s;b.textContent=_('Cerrar todas')}},4000)}};
// idioma: al elegirlo se vuelve a cargar la barra y se queda en Configuración
marca('idi',['es','en','pt'].indexOf(IDI.l));hijos('idi',n=>{const v=['es','en','pt'][n];if(v!=IDI.l){localStorage.volver=1;manda({op:'idioma',v})}});if(localStorage.volver){delete localStorage.volver;vista(true,0)}
