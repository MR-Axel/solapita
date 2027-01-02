"""Usa la app de verdad en una pantalla virtual: notas, configuración, algo fijado, un mod y el chat con
una IA de mentira. Deja capturas en linux/salida y falla si algo no responde. Datos inventados."""
import json
import os
import subprocess
import sys
import tempfile
import time
from pathlib import Path

AQUI = Path(__file__).resolve().parent
SALIDA = AQUI.parent / 'salida'
SALIDA.mkdir(exist_ok=True)
sys.path.insert(0, '/usr/lib/solapita')
D = Path(tempfile.mkdtemp())
BIN = D / 'bin'
BIN.mkdir()
(BIN / 'claude').write_text('''#!/usr/bin/env python3
import json, sys, time
open(%r, "w").write(json.dumps({"argv": sys.argv[1:], "entrada": sys.stdin.readline()[:3000]}))
for t in ("El de la **izquierda**.\\n\\n", "- Suma vida a los esbirros.\\n", "- El otro da daño propio.\\n\\n| Anillo | Vida |\\n|---|---|\\n| Izquierdo | 40 |\\nFOTO: https://example.com/anillo | El anillo"):
    print(json.dumps({"type": "stream_event", "event": {"type": "content_block_delta", "delta": {"type": "text_delta", "text": t}}}), flush=True)
    time.sleep(.3)
print(json.dumps({"type": "result", "subtype": "success", "is_error": False, "result": "El de la **izquierda**.\\n\\n- Suma vida a los esbirros.\\n- El otro da daño propio.\\n\\n| Anillo | Vida |\\n|---|---|\\n| Izquierdo | 40 |\\nFOTO: https://example.com/anillo | El anillo"}), flush=True)
''' % str(D / 'pedido.json'))
(BIN / 'claude').chmod(0o755)
os.environ['SOLAPITA_PRUEBA_COPIADO'] = '1'
os.environ['SOLAPITA_FLUIDA'] = '1'
os.environ['PATH'] = '%s:%s' % (BIN, os.environ['PATH'])
datos = D / 'datos'
datos.mkdir()
(datos / 'general.json').write_text('{"juego": true}')
juego = subprocess.Popen([sys.executable, '-c', '''
import gi; gi.require_version("Gtk","3.0")
from gi.repository import Gtk
from gi.repository import GLib
import sys
w=Gtk.Window(title="Juego inventado"); w.fullscreen()
def orden(c, _):
    o=sys.stdin.readline().split()
    if not o: return False
    if o[0]=="min": w.iconify()
    if o[0]=="ver": w.deiconify(); w.present()
    if o[0]=="ventana": w.unfullscreen(); w.set_size_request(1000,600); w.resize(1000,600); w.move(int(o[1]),int(o[2]))
    if o[0]=="mover": w.move(int(o[1]),int(o[2]))
    return True
GLib.io_add_watch(sys.stdin, GLib.IO_IN, orden)
l=Gtk.Label(); l.set_markup("<span size='40000'>Juego inventado</span>"); w.add(l); w.show_all(); Gtk.main()'''],
                         env=dict(os.environ, SteamAppId='999999', SteamGameId='999999', GDK_BACKEND='x11'), stdin=subprocess.PIPE, text=True)  # como Proton

from solapita import principal  # noqa: E402

fallas, pasos = [], []


def main():
    import gi
    gi.require_version('Gtk', '3.0')
    gi.require_version('Gdk', '3.0')
    os.environ['GDK_BACKEND'] = 'x11'
    from gi.repository import Gdk, GdkPixbuf, GLib, Gtk
    gi.require_version('WebKit2', '4.1')
    from solapita import ventana
    original = ventana.Ventana.iniciar
    mandados = []

    def foto(nombre):
        destino = str(SALIDA / (nombre + '.png'))
        if os.environ.get('SOLAPITA_FOTO') == 'gnome-shell':
            subprocess.run(['gdbus', 'call', '--session', '--dest', 'org.gnome.Shell.Screenshot', '--object-path', '/org/gnome/Shell/Screenshot',
                            '--method', 'org.gnome.Shell.Screenshot.Screenshot', 'false', 'false', destino], check=False, timeout=10)
        else:
            subprocess.run(['import', '-window', 'root', destino], check=False)

    def ve(cond, que):
        print(('bien  ' if cond else 'MAL   ') + que, flush=True)
        if not cond:
            fallas.append(que)

    def iniciar(v):
        original(v)
        n = v.n
        mandar = n.mandar
        n.mandar = lambda o: (mandados.append(o), mandar(o))[1]
        ops = lambda op: [m for m in mandados if m.get('op') == op]

        def js(t):
            v.web.run_javascript(t, None, None)

        def barra():
            ve(v.lista, 'la interfaz cargó')
            js("document.querySelector('#t').value='Comprar café mañana 18:30';document.querySelector('#t').dispatchEvent(new KeyboardEvent('keydown',{key:'Enter',bubbles:true}));"
               "document.querySelector('#t').form&&document.querySelector('#t').form.requestSubmit()")

        def config():
            foto('1-barra')
            m = ops('ram')
            ve(bool(m) and 0 <= m[-1].get('cpu', -1) <= 100, 'memoria y procesador en uso: %s' % (m[-1:],))
            ve(not ops('usos'), 'la lista de programas no se pide sola')
            js("document.querySelector('#r2').click()")

        def equipo():
            m = ops('usos')
            ve(bool(m) and len(m[-1]['mem']) >= 2 and len(m[-1]['cpu']) >= 2 and all(x['n'] for x in m[-1]['mem'] + m[-1]['cpu']), 'los programas que más usan: %s' % (m[-1:],))
            foto('1-equipo')
            js("document.querySelector('#cf').click()")

        def general():
            m = ops('luz')
            ve(bool(m) and len(m[-1]['curva']) == 97, 'luz nocturna: %s' % ({k: m[-1][k] for k in ('puede', 'on', 'puesta')} if m else 'nada'))
            js("[...document.querySelectorAll('button')].filter(b=>b.title==='Barra').forEach(b=>b.click())")

        def copiar():
            foto('2-configuracion')
            js("document.querySelector('#cf').click()")
            pb = GdkPixbuf.Pixbuf.new(GdkPixbuf.Colorspace.RGB, False, 8, 480, 300)
            pb.fill(0x4db6acff)
            c = Gtk.Clipboard.get(Gdk.SELECTION_CLIPBOARD)
            c.set_image(pb)
            c.store()

        def fijar():
            ve(bool(ops('captura')), 'ofrece fijar lo copiado')
            n.recibir({'op': 'fijaimg'})
            Gtk.Clipboard.get(Gdk.SELECTION_CLIPBOARD).set_text('https://example.com/', -1)

        def pagina():
            ve(bool(ops('pagina')), 'ofrece fijar una página')
            n.recibir({'op': 'fijaimg'})

        def mod():
            carpeta = n.datos / 'mods'
            carpeta.mkdir(exist_ok=True)
            (carpeta / 'prueba.json').write_text(json.dumps({
                'version': 1, 'juego': 'Juego inventado', 'nombre': 'Build <b>x</b>', 'autor': 'Alguien', 'fuente': 'https://example.com/guia',
                'secciones': [{'titulo': 'Equipo', 'tildes': True, 'items': [{'t': 'Casco con vida', 'd': 'Después, resistencias'}]}]}))
            n.recibir({'op': 'modabre', 'f': 'prueba.json'})

        def fijas():
            l = ops('fijas')
            ve(bool(l) and len(l[-1]['lista']) >= 2, 'imagen y página fijadas: %s' % (l[-1] if l else 'nada'))
            foto('3-fijadas')

        def pide(o):
            juego.stdin.write(o + '\n')
            juego.stdin.flush()

        from solapita import fijadas
        guardado = {}

        def donde():
            return {f.id: (f.ficho.win if f.ficho else f.win).get_position() for f in fijadas.TODAS}

        def cerca(a, b, dx=0, dy=0):
            return a.keys() == b.keys() and all(abs(b[k][0] - a[k][0] - dx) <= 3 and abs(b[k][1] - a[k][1] - dy) <= 3 for k in a)

        def numeros():
            ve([x.get('atajo') for x in ops('fijas')[-1]['lista']][:3] == ['Ctrl+Alt+1', 'Ctrl+Alt+2', 'Ctrl+Alt+3'], 'cada ventana fijada tiene su número')
            n.compartido['atajo_fija'](1)

        def esconde():
            ve([bool(f.ficho) for f in fijadas.TODAS] == [True, False, False], 'el atajo minimiza solo la primera')
            ve(fijadas.TODAS[0].ficho.chapa.get_text() == '1', 'el botón muestra el número')
            foto('3b-numeros')
            pide('ventana 60 50')

        def en_ventana():
            guardado['antes'] = donde()
            foto('3c-juego-en-ventana')
            pide('mover 130 90')

        def movida():
            d = donde()
            j = next(iter(n.compartido['partidas']()))
            ve(cerca(guardado['antes'], d, 70, 40), 'lo fijado se mueve con el juego: %s -> %s, juego en %s' % (guardado['antes'], d, n.compartido['marco_del_juego'](j.clave)))
            guardado['antes'] = d
            pide('min')

        def minimizado():
            ve(all(f.oculta for f in fijadas.TODAS), 'con el juego minimizado no se ve nada fijado')
            foto('3d-juego-minimizado')
            pide('ver')

        def vuelve():
            ve(not any(f.oculta for f in fijadas.TODAS), 'al volver el juego, vuelve lo fijado')
            ve(cerca(guardado['antes'], donde()), 'y en el mismo lugar: %s -> %s' % (guardado['antes'], donde()))
            foto('3e-juego-vuelve')
            n.compartido['atajo_fija'](1)
            n.recibir({'op': 'ancho', 'v': 120})
            n.recibir({'op': 'idioma', 'v': 'en'})

        def ingles():
            ve(fijadas.TODAS[0].ficho is None, 'el atajo la vuelve a abrir')
            q = fijadas.TODAS[0].queda
            ve(q and q.win.get_visible() and q.abierto, 'su botón queda, apretado')
            ve(v.gtk.get_size()[0] == 398, 'la barra se ensancha: %s' % (v.gtk.get_size(),))
            ve(v.lista, 'la interfaz carga en inglés')
            js("document.title=document.querySelector('#cf').click()||[...document.querySelectorAll('#pe span')].map(e=>e.textContent).join()+'|'+document.querySelector('#kfi').textContent")

        def espaniol():
            t = v.web.get_title() or ''
            ve('Calendars' in t and 'minimizes' in t, 'la configuración está en inglés: ' + t)
            foto('2b-ingles')
            n.recibir({'op': 'idioma', 'v': 'es'})
            n.recibir({'op': 'ancho', 'v': 100})
            n.recibir({'op': 'opinar', 'm': ''})

        def otra_vez():
            ve('opinar/?i=es&v=' in n.leer_texto('errores.txt'), 'sugerir una mejora abre la página')
            n.compartido['atajo_juego']()

        def chat():
            j = ops('juego')
            ve(bool(j) and j[-1].get('hay'), 'detecta el juego: %s' % ({k: j[-1].get(k) for k in ('nombre', 'hay', 'ia')} if j else 'nada'))
            ve(v.panel, 'abre el panel')
            foto('4-panel')
            js("document.querySelector('#ji').value='¿Cuál de los dos anillos me conviene?';pregunta()")

        def contesta():
            f = ops('jfin')
            ve(bool(f) and 'izquierda' in f[-1].get('texto', ''), 'la IA contesta')
            ve(bool(ops('jtexto')), 'se ve mientras escribe')
            fo = ops('jfotos')
            ve(bool(f) and 'FOTO' not in f[-1].get('texto', '') and bool(fo) and fo[-1]['fotos'][0]['t'] == 'El anillo', 'separa la foto y, si el sitio no la da, ofrece abrirlo')
            (px, py), (pa, ph) = v.gtk.get_position(), v.gtk.get_size()
            ve(px + pa > 1560 and py + ph > 860, 'el panel queda abajo a la derecha: %s' % ((px, py, pa, ph),))
            p = D / 'pedido.json'
            if p.exists():
                a = json.loads(p.read_text())['argv']
                ve('WebSearch,WebFetch' in a and '--strict-mcp-config' in a, 'la IA arranca sin herramientas de más')
            foto('5-chat')
            b = n.compartido['atajo_juego'].__self__.boton
            ve(b and b.win.get_visible() and b.abierto, 'el botón del chat está, apretado')
            b.abrir()
            ve(not v.panel, 'y el mismo botón lo cierra')
            n.recibir({'op': 'jcerrar'})
            juego.kill()

        velos = []

        def sola():
            velar = v._velar
            v._velar = lambda x: (velos.append(x), velar(x))[1]
            n.recibir({'op': 'gen', 'k': 'auto'})
            v._ocultar()

        def sola_borde():
            ve(v.oculta and not v.gtk.get_visible(), 'sola: se esconde')
            ve(not v.tira.get_visible() and v.franja.get_visible(), 'sola: sin solapita, queda el borde')
            _x, _y, _a, al = v._medidas()
            ve(v.franja.get_size()[1] == al - 98, 'sola: vale todo el borde: %s' % (v.franja.get_size(),))
            velos.clear()
            v.al_frente(foco=False)

        def sola_vuelve():
            ve(v.gtk.get_visible() and v.velo == 1, 'sola: aparece entera: %s' % v.velo)
            print('      transición: %s' % [round(x, 2) for x in velos], flush=True)
            v.por_borde = False
            v.al_configurar(True)
            ve(not v.oculta, 'sola: configurando no se esconde')
            v.al_configurar(False)
            ve(v.oculta or v.gtk.has_toplevel_focus(), 'sola: al salir de configuración, sí')
            v.por_borde = True
            v._irse_pronto()

        def a_mano():
            ve(not v.gtk.get_visible() or v.gtk.has_toplevel_focus(), 'sola: al sacar el mouse se va')
            n.recibir({'op': 'gen', 'k': 'auto'})
            v.ajustar(False, True)

        def solapita():
            ve(v.tira.get_visible() and not v.gtk.get_visible(), 'a mano: queda la solapita')
            v.tira._abrir(1)

        def solapita_abierta():
            ve(v.tira.abierta == 1, 'la solapita se abre: %s' % v.tira.abierta)
            foto('5-solapita')

        def traer():
            v.ajustar(False, False)

        esperas = []

        def fin():
            entera = v.gtk.get_visible() and v.velo == 1
            if not entera and len(esperas) < 8:  # en una máquina cargada la animación tarda más
                esperas.append(v.velo)
                GLib.timeout_add(500, lambda: fin() and False)
                return
            ve(entera, 'vuelve entera: a la vista %s, %s, esperas %s' % (v.gtk.get_visible(), v.velo, esperas))
            ve(not v.panel, 'cierra el panel')
            foto('6-final')
            t = n.leer_texto('errores.txt')
            ve('Traceback' not in t and 'ERROR' not in t, 'sin errores en el registro')
            (SALIDA / 'recorrido-errores.txt').write_text(t)
            v.app.activate_action('salir', None)

        t = 5000
        for f, espera in ((barra, 3500), (config, 3500), (equipo, 1500), (general, 1500), (copiar, 2000), (fijar, 2000), (pagina, 5000), (mod, 2500), (fijas, 1500), (numeros, 1500),
                          (esconde, 2500), (en_ventana, 2000), (movida, 1800), (minimizado, 5000), (vuelve, 4000), (ingles, 1500), (espaniol, 3500), (otra_vez, 3500),
                          (chat, 5000), (contesta, 4000), (sola, 1200), (sola_borde, 1200), (sola_vuelve, 1500), (a_mano, 1000), (solapita, 800),
                          (solapita_abierta, 1500), (traer, 2000), (fin, 1000)):
            def paso(f=f):
                try:
                    f()
                except Exception as x:
                    ve(False, '%s: %r' % (f.__name__, x))
                    if f is fin:
                        v.app.activate_action('salir', None)
                return False
            GLib.timeout_add(t, paso)
            t += espera

    ventana.Ventana.iniciar = iniciar
    principal.main(['--datos', str(datos), '--visible'])
    juego.kill()
    print('TODO BIEN' if not fallas else 'FALLÓ: ' + '; '.join(fallas), flush=True)
    return 1 if fallas else 0


time.sleep(1)
sys.exit(main())
