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
for t in ("El de la **izquierda**.\\n\\n", "- Suma vida a los esbirros.\\n", "- El otro da daño propio."):
    print(json.dumps({"type": "stream_event", "event": {"type": "content_block_delta", "delta": {"type": "text_delta", "text": t}}}), flush=True)
    time.sleep(.3)
print(json.dumps({"type": "result", "subtype": "success", "is_error": False, "result": "El de la **izquierda**.\\n\\n- Suma vida a los esbirros.\\n- El otro da daño propio."}), flush=True)
''' % str(D / 'pedido.json'))
(BIN / 'claude').chmod(0o755)
os.environ['SOLAPITA_PRUEBA_COPIADO'] = '1'
os.environ['PATH'] = '%s:%s' % (BIN, os.environ['PATH'])
datos = D / 'datos'
datos.mkdir()
(datos / 'general.json').write_text('{"juego": true}')
juego = subprocess.Popen([sys.executable, '-c', '''
import gi; gi.require_version("Gtk","3.0")
from gi.repository import Gtk
w=Gtk.Window(title="Juego inventado"); w.fullscreen(); l=Gtk.Label(); l.set_markup("<span size='40000'>Juego inventado</span>"); w.add(l); w.show_all(); Gtk.main()'''],
                         env=dict(os.environ, SteamAppId='999999', SteamGameId='999999', GDK_BACKEND='x11'))  # como Proton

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
            js("document.querySelector('#cf').click()")

        def general():
            js("[...document.querySelectorAll('button')].filter(b=>b.textContent.trim()==='General').forEach(b=>b.click())")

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
            (px, py), (pa, ph) = v.gtk.get_position(), v.gtk.get_size()
            ve(px + pa > 1560 and py + ph > 860, 'el panel queda abajo a la derecha: %s' % ((px, py, pa, ph),))
            p = D / 'pedido.json'
            if p.exists():
                a = json.loads(p.read_text())['argv']
                ve('WebSearch,WebFetch' in a and '--strict-mcp-config' in a, 'la IA arranca sin herramientas de más')
            foto('5-chat')
            n.recibir({'op': 'jcerrar'})
            juego.kill()

        def fin():
            ve(not v.panel, 'cierra el panel')
            foto('6-final')
            t = n.leer_texto('errores.txt')
            ve('Traceback' not in t and 'ERROR' not in t, 'sin errores en el registro')
            (SALIDA / 'recorrido-errores.txt').write_text(t)
            v.app.activate_action('salir', None)

        t = 5000
        for f, espera in ((barra, 2000), (config, 1500), (general, 1500), (copiar, 2000), (fijar, 2000), (pagina, 5000), (mod, 2500), (fijas, 3500),
                          (chat, 5000), (contesta, 4000), (fin, 1000)):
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
