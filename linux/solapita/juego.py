"""Modo juego: qué juego está abierto, la ficha de cada uno y el chat (como Juego.cs). No lee ni toca el juego.

La detección es pura (recibe la carpeta /proc y los datos de la ventana activa); gi y Xlib se importan recién al usarlos.
"""
import base64
import json
import os
import re
import time
from pathlib import Path

from . import acciones, fotos, ia, sigue
from solapita.idiomas import T

NO_JUEGOS = {'chrome', 'google-chrome', 'chromium', 'chromium-browser', 'firefox', 'firefox-esr', 'msedge', 'microsoft-edge', 'brave',
             'brave-browser', 'opera', 'vivaldi', 'epiphany', 'nautilus', 'gnome-shell', 'plasmashell', 'vlc', 'mpv', 'totem', 'celluloid',
             'evince', 'eog', 'loupe', 'libreoffice', 'soffice', 'soffice.bin', 'powerpnt', 'spotify', 'netflix', 'teams', 'zoom',
             'obs', 'code', 'remmina', 'discord', 'steam', 'steamwebhelper', 'gameoverlayui', 'lutris', 'heroic', 'explorer',
             'gnome-screenshot', 'flameshot', 'bottles', 'itch', 'minigalaxy', 'legendary', 'epicgameslauncher', 'galaxyclient', 'eadesktop',
             'ubisoftconnect', 'upc', 'battle.net', 'whatsapp', 'gnome-terminal-server', 'solapita', 'python3'}
# el cliente de Steam, su superposición, SteamVR y Wallpaper Engine no son un juego
NO_APPID = {'0', '7', '769', '250820', '431960'}


# ---- procesos ----
def _bytes(f):
    try:
        with open(f, 'rb') as a:
            return a.read()
    except OSError:
        return b''


def estado_proceso(proc, pid):
    """(estado, inicio en ticks) o None si no existe."""
    s = _bytes(os.path.join(proc, str(pid), 'stat')).decode('utf-8', 'replace')
    campos = s[s.rfind(')') + 1:].split()
    try:
        return campos[0], int(campos[19])
    except (IndexError, ValueError):
        return None


def vive(pid, inicio, proc='/proc'):
    e = estado_proceso(proc, pid)
    return bool(e) and e[0] not in ('Z', 'X') and (not inicio or e[1] == inicio)


def entorno_de(proc, pid):
    r = {}
    for par in _bytes(os.path.join(proc, str(pid), 'environ')).split(b'\0'):
        k, s, v = par.partition(b'=')
        if s:
            r[k.decode('utf-8', 'replace')] = v.decode('utf-8', 'replace')
    return r


def programa(proc, pid):
    """Nombre del ejecutable; con Wine la ruta viene con barras de Windows."""
    a = _bytes(os.path.join(proc, str(pid), 'cmdline')).split(b'\0')[0].decode('utf-8', 'replace')
    a = a.replace('\\', '/').rstrip('/').rsplit('/', 1)[-1] or _bytes(os.path.join(proc, str(pid), 'comm')).decode('utf-8', 'replace').strip()
    return a[:-4] if a.lower().endswith('.exe') else a


def clave_de(t):
    return re.sub(r'[^a-z0-9_-]', '', t.lower())[:60] or 'juego'


def identidad(env):
    """(clave, nombre si se sabe, appid de Steam) del juego al que pertenece un proceso, o None."""
    h = env.get('HEROIC_APP_NAME')
    if h:
        return 'heroic-' + clave_de(h), '', ''
    if env.get('LUTRIS_GAME_UUID') and env.get('GAME_NAME'):
        return 'lutris-' + clave_de(env['GAME_NAME'].replace(' ', '-')), env['GAME_NAME'].strip()[:120], ''
    for k in ('SteamAppId', 'SteamGameId'):
        v = env.get(k, '')
        if v.isdigit() and v not in NO_APPID:
            return 'steam-' + v, '', v
    return None


def juegos_por_proceso(proc='/proc', uid=None):
    r = {}
    try:
        pids = [int(d) for d in os.listdir(proc) if d.isdigit()]
    except OSError:
        return r
    for pid in pids:
        try:
            if uid is not None and os.stat(os.path.join(proc, str(pid))).st_uid != uid:
                continue
        except OSError:
            continue
        i = identidad(entorno_de(proc, pid))
        e = i and estado_proceso(proc, pid)
        if not e or e[0] in ('Z', 'X') or programa(proc, pid).lower() in ('steam', 'steamwebhelper', 'gameoverlayui'):
            continue
        g = r.setdefault(i[0], {'clave': i[0], 'nombre': i[1], 'appid': i[2], 'pid': pid, 'inicio': e[1], 'pids': set()})
        g['pids'].add(pid)
        g['nombre'] = g['nombre'] or i[1]
        if (e[1], pid) < (g['inicio'], g['pid']):  # el primero en arrancar dura lo que dura el juego
            g['pid'], g['inicio'] = pid, e[1]
    return r


# ---- Steam ----
def raices_steam(casa=None):
    c = Path(casa or Path.home())
    return [c / p for p in ('.steam/steam', '.local/share/Steam', '.var/app/com.valvesoftware.Steam/.local/share/Steam',
                            'snap/steam/common/.local/share/Steam')]


def bibliotecas(raices):
    r = []
    for raiz in raices:
        raiz = Path(raiz)
        r.append(raiz / 'steamapps')
        try:
            t = (raiz / 'steamapps' / 'libraryfolders.vdf').read_text(encoding='utf-8', errors='replace')
        except OSError:
            continue
        r += [Path(p.replace('\\\\', '\\')) / 'steamapps' for p in re.findall(r'"path"\s+"((?:[^"\\]|\\.)*)"', t)]
    return list(dict.fromkeys(r))


def nombre_steam(appid, carpetas):
    if not str(appid).isdigit():
        return ''
    for d in carpetas:
        try:
            t = (Path(d) / ('appmanifest_%s.acf' % appid)).read_text(encoding='utf-8', errors='replace')
        except OSError:
            continue
        m = re.search(r'"name"\s+"((?:[^"\\]|\\.)*)"', t)
        if m:
            return re.sub(r'\\(.)', r'\1', m.group(1)).strip()[:120]
    return ''


def es_ventana_del_juego(activa, d):
    if not activa or not d:
        return False
    if activa.get('pid') in d['pids'] or activa.get('ventana') == d.get('ventana'):
        return True
    return bool(d.get('appid')) and activa.get('clase', '').lower() == 'steam_app_' + d['appid']


def detectar(proc='/proc', uid=None, activa=None, carpetas=(), yo=None):
    """El juego abierto: por procesos de Steam, Lutris o Heroic y, si no, la ventana activa a pantalla completa."""
    grupos = juegos_por_proceso(proc, uid)
    propia = None
    for g in grupos.values():
        if es_ventana_del_juego(activa, g):
            propia = g
    if not propia and activa and activa.get('completa') and activa.get('pid') and activa['pid'] != yo:
        pid = activa['pid']
        exe, e = programa(proc, pid), estado_proceso(proc, pid)
        if e and exe and not {exe.lower(), activa.get('clase', '').lower()} & NO_JUEGOS:
            propia = {'clave': clave_de(exe), 'nombre': activa.get('titulo', '').strip()[:120] or exe, 'appid': '',
                      'pid': pid, 'inicio': e[1], 'pids': {pid}}
    if not propia and grupos:
        propia = max(grupos.values(), key=lambda g: g['inicio'])
    if not propia:
        return None
    propia['ventana'] = activa['ventana'] if es_ventana_del_juego(activa, dict(propia, ventana=None)) else None
    if not propia['nombre']:
        titulo = activa.get('titulo', '').strip()[:120] if propia['ventana'] else ''
        propia['nombre'] = nombre_steam(propia['appid'], carpetas) or titulo or programa(proc, propia['pid']) or propia['clave']
    return propia


# ---- ventanas (XWayland o X11). Sin python3-xlib se sigue sin esto ----
_x = [None]


def _pantalla():
    if _x[0] is None:
        try:
            from Xlib import display
            _x[0] = display.Display()
        except Exception:  # no está instalado o no hay DISPLAY
            _x[0] = False
    return _x[0]


def hay_xlib():
    return bool(_pantalla())


def _propiedad(w, nombre):
    d = _pantalla()
    p = w.get_full_property(d.intern_atom(nombre), 0)
    return p.value if p else None


def ventana_activa(monitores=()):
    """None si no hay ventana X al frente (en Wayland pasa con las ventanas nativas)."""
    d = _pantalla()
    if not d:
        return None
    try:
        raiz = d.screen().root
        v = _propiedad(raiz, '_NET_ACTIVE_WINDOW')
        if v is None or not len(v) or not v[0]:
            return None
        w = d.create_resource_object('window', v[0])
        pid = _propiedad(w, '_NET_WM_PID')
        titulo = _propiedad(w, '_NET_WM_NAME') or w.get_wm_name() or ''
        clase = w.get_wm_class()
        estados = _propiedad(w, '_NET_WM_STATE')
        completa = estados is not None and d.intern_atom('_NET_WM_STATE_FULLSCREEN') in estados
        maximizada = estados is not None and d.intern_atom('_NET_WM_STATE_MAXIMIZED_VERT') in estados
        g = w.get_geometry()
        p = raiz.translate_coords(w, 0, 0)
        geo = (p.x, p.y, g.width, g.height)
        if not completa and not maximizada:
            completa = any(geo[0] <= x and geo[1] <= y and geo[0] + geo[2] >= x + a and geo[1] + geo[3] >= y + h
                           for x, y, a, h in monitores)
        return {'ventana': v[0], 'pid': int(pid[0]) if pid is not None and len(pid) else 0,
                'titulo': titulo.decode('utf-8', 'replace') if isinstance(titulo, bytes) else str(titulo),
                'clase': clase[1] if clase else '', 'completa': bool(completa), 'geo': geo}
    except Exception:  # la ventana se cerró mientras la mirábamos
        return None


def estado_ventana(ventana, escala=1):
    """Dónde está la ventana del juego y si se ve. None si no se sabe: ahí no se oculta nada."""
    d = _pantalla()
    if not d or not ventana:
        return None
    try:
        raiz, hoy = d.screen().root, d.intern_atom

        def ver(v):
            w = d.create_resource_object('window', v)
            estados = list(_propiedad(w, '_NET_WM_STATE') or ())
            g, p = w.get_geometry(), raiz.translate_coords(w, 0, 0)
            return w, estados, (p.x, p.y, g.width, g.height)

        w, estados, geo = ver(ventana)
        oculta = hoy('_NET_WM_STATE_HIDDEN') in estados or w.get_attributes().map_state != 2  # 2: a la vista
        activa = _propiedad(raiz, '_NET_ACTIVE_WINDOW')
        activa = activa[0] if activa is not None and len(activa) else 0
        r = {'geo': tuple(x // escala for x in geo), 'oculta': bool(oculta), 'tapada': False}
        if oculta or activa == ventana:
            return r
        pila = list(_propiedad(raiz, '_NET_CLIENT_LIST_STACKING') or ())
        suyo = _propiedad(w, '_NET_WM_PID')
        for v in pila[pila.index(ventana) + 1:] if ventana in pila else ():
            try:
                o, e, g = ver(v)
                pid = _propiedad(o, '_NET_WM_PID')
            except Exception:  # se cerró recién
                continue
            pid = pid[0] if pid is not None and len(pid) else 0
            # las capas siempre encima y las del mismo juego no cuentan
            if pid in (os.getpid(), suyo[0] if suyo is not None and len(suyo) else -1) or hoy('_NET_WM_STATE_HIDDEN') in e or hoy('_NET_WM_STATE_ABOVE') in e:
                continue
            if sigue.tapa(g, geo):
                r['tapada'] = True
                break
        return r
    except Exception:  # la ventana se cerró mientras la mirábamos
        return None


def ventana_de(datos):
    """La ventana de un juego que se conoce por sus procesos, aunque no esté adelante."""
    d = _pantalla()
    if not d or not datos:
        return None
    try:
        raiz = d.screen().root
        for v in reversed(list(_propiedad(raiz, '_NET_CLIENT_LIST_STACKING') or ())):
            try:
                w = d.create_resource_object('window', v)
                pid, clase, g = _propiedad(w, '_NET_WM_PID'), w.get_wm_class(), w.get_geometry()
            except Exception:  # se cerró recién
                continue
            quien = {'pid': int(pid[0]) if pid is not None and len(pid) else 0, 'ventana': v, 'clase': clase[1] if clase else ''}
            if g.width >= 400 and g.height >= 300 and es_ventana_del_juego(quien, dict(datos, ventana=None)):
                return v
    except Exception:
        pass
    return None


def activar(ventana):
    d = _pantalla()
    if not d or not ventana:
        return False
    try:
        from Xlib import X, protocol
        raiz = d.screen().root
        w = d.create_resource_object('window', ventana)
        e = protocol.event.ClientMessage(window=w, client_type=d.intern_atom('_NET_ACTIVE_WINDOW'), data=(32, [2, X.CurrentTime, 0, 0, 0]))
        raiz.send_event(e, event_mask=X.SubstructureRedirectMask | X.SubstructureNotifyMask)
        d.flush()
        return True
    except Exception:
        return False


# ---- la partida, la ficha y la charla ----
class Partida:
    def __init__(self, clave='general', nombre='Sin juego abierto'):
        self.clave, self.nombre, self.ficha, self.avisos = clave, nombre, '', 0
        self.pid, self.inicio, self.ventana, self.datos = 0, 0, None, None
        self.turnos, self.captura, self.mini = [], None, ''


def leer_ficha(n, j):
    g = n.leer('juegos/%s.json' % j.clave)
    if isinstance(g, dict):
        j.ficha = str(g.get('ficha') or '')
        a = g.get('avisos')
        j.avisos = a if isinstance(a, int) else 0


def guardar_partida(n, j):
    if j.pid:
        n.escribir('juegos/%s.json' % j.clave, {'nombre': j.nombre, 'ficha': j.ficha, 'avisos': j.avisos})


def guardar_ficha(n, j, t):
    j.ficha = ia.corto(re.sub(r'\s+', ' ', t).strip(), 700)
    guardar_partida(n, j)


def guardar_sesion(n, j):
    """La charla sobrevive a un reinicio de Solapita mientras el juego siga abierto; sin capturas."""
    if j.pid:
        n.escribir('juegos/%s.sesion.json' % j.clave, {'pid': j.pid, 'inicio': j.inicio, 'turnos': [[t[0], t[1], '', ''] for t in j.turnos[-6:]]})


def borrar_sesion(n, clave):
    try:
        (n.datos / 'juegos' / (clave + '.sesion.json')).unlink()
    except OSError:
        pass


def leer_sesion(n, j):
    s = n.leer('juegos/%s.sesion.json' % j.clave)
    if not isinstance(s, dict) or j.turnos:
        return
    if s.get('pid') == j.pid and j.inicio and s.get('inicio') == j.inicio:
        j.turnos = [[str(x) for x in t[:4]] for t in s.get('turnos', []) if isinstance(t, list) and len(t) >= 4]
    else:
        borrar_sesion(n, j.clave)


def contexto(j, pregunta):
    """El contexto no crece: ficha corta y las últimas cuatro preguntas recortadas; las capturas viejas no se reenvían."""
    b = ['Juego: ' + j.nombre if j.pid else 'No hay un juego detectado.']
    if j.ficha:
        b.append('Ficha de la partida: ' + j.ficha)
    if j.turnos:
        b.append('Lo último que hablamos:')
    for t in j.turnos[-4:]:
        b.append('- Pregunta: ' + (ia.corto(t[0], 300) if t[0] else '(solo una captura)'))
        b.append('  Respuesta: ' + ia.corto(t[1], 600))
    return '\n'.join(b) + '\n\nPregunta: ' + pregunta


def abiertas(lecturas):
    """Lo fijado al lado del juego, marcado como contenido."""
    if not lecturas:
        return ''
    b = ['Abierto al lado del juego:']
    for i, r in enumerate(lecturas, 1):
        que = r.get('que') or ('Imagen fijada' if not r.get('url') else 'Página: %s (%s)' % (ia.corto(r.get('nombre', ''), 120), r['url']))
        b.append('[%d] %s%s' % (i, que, ', va como imagen %d' % i if r.get('foto') else ''))
        if r.get('texto'):
            b.append('<<<\n%s\n>>>' % ia.corto(r['texto'], 8500))
    return '\n'.join(b) + '\n\n'


class Modo:
    def __init__(self, n):
        self.n = n
        self.partidas, self.actual = {}, Partida()
        self.chat, self.ancho, self.alto = False, 360, 122
        self.ia, self.leyendo, self.cortes = None, False, 0
        self.elegida = self.modelo = None
        self.ultima_adelante, self.segundos, self.mirando, self.movido = None, 0, False, False
        self.boton, self.sitio_boton = None, None
        self.claras = [5, 10]
        try:
            p = n.leer_texto('transparencia.txt').split(',')
            self.claras = [self.tope(p[0]), self.tope(p[1])]
        except (ValueError, IndexError):
            pass

    # ---- ayudas
    def general(self, k):
        g = self.n.leer('general.json', {})
        return bool((g if isinstance(g, dict) else {}).get(k, k != 'juego'))

    def c(self, nombre, *a):
        """Lo que ofrece otro módulo, si está."""
        f = self.n.compartido.get(nombre)
        return self.n._proteger(f, *a) if f else None

    def gtk(self):
        v = self.n.compartido.get('ventana')
        return getattr(v, 'gtk', None)

    def despues(self, ms, f):
        from gi.repository import GLib
        GLib.timeout_add(ms, lambda: (self.n._proteger(f), False)[1])

    def monitores(self):
        try:
            from gi.repository import Gdk
            d = Gdk.Display.get_default()
            r = []
            for i in range(d.get_n_monitors()):
                m = d.get_monitor(i)
                g, e = m.get_geometry(), m.get_scale_factor()
                r.append((g.x * e, g.y * e, g.width * e, g.height * e))
            return r
        except Exception:
            return []

    def mirar_ventana(self):
        a = ventana_activa(self.monitores())
        if a and a['pid'] != os.getpid():
            self.ultima_adelante = a
        return a

    def buscar(self, activa):
        try:
            return detectar('/proc', os.getuid() if hasattr(os, 'getuid') else None, activa, bibliotecas(raices_steam()), os.getpid())
        except Exception as x:  # que un proceso raro no deje la detección trabada ni el panel sin abrir
            self.n.registro('detectar: %r' % x)

    # ---- qué juego hay
    def adoptar(self, d):
        """Convierte lo detectado en la partida de ese juego (y avisa la primera vez)."""
        if not d:
            return None
        j = self.partidas.get(d['clave'])
        nueva = j is None
        if nueva:
            j = self.partidas[d['clave']] = Partida(d['clave'], d['nombre'])
            leer_ficha(self.n, j)
        if nueva or not vive(j.pid, j.inicio):
            j.pid, j.inicio = d['pid'], d['inicio']
        if d['ventana']:
            j.ventana = d['ventana']
        j.datos = d
        if nueva:
            leer_sesion(self.n, j)
            if not self.actual.pid:
                self.actual = j
            self.n.avisar('partida_abre', j)
            self.n.avisar('juego', {'clave': j.clave, 'nombre': j.nombre, 'pid': j.pid})
            self.despues(12000, lambda pid=j.pid: self.presentar(j, pid))
        return j

    def cerrados(self):
        for j in list(self.partidas.values()):
            if vive(j.pid, j.inicio):
                continue
            del self.partidas[j.clave]
            self.n.avisar('partida_cierra', j)
            borrar_sesion(self.n, j.clave)  # al cerrar el juego se borra la charla y la captura; queda solo la ficha
            j.pid, j.ventana = 0, None
            j.turnos, j.captura, j.mini = [], None, ''
            if self.actual is j:
                self.cortar()
                self.actual = next(iter(self.partidas.values()), None) or Partida()
                if self.chat:
                    self.mandar_juego()
            if not self.partidas:
                self.n.avisar('juego', None)

    def segundo(self, *_):
        if not self.general('juego'):
            return
        a = self.mirar_ventana()
        self.segundos += 1
        self.boton_ia()
        if self.chat and self.gtk() and self.gtk().get_window():
            self.gtk().get_window().raise_()  # el chat, siempre delante de lo fijado
        if self.segundos % 3 or self.mirando:
            return
        self.cerrados()
        self.mirando = True

        def visto(d):
            self.mirando = False
            j = self.adoptar(d)
            if j and not self.chat and j is not self.actual:
                self.actual = j

        self.n.hilo(self.buscar, a, luego=visto)

    def presentar(self, j, pid):
        """Al abrir un juego, las primeras veces, recuerda cómo se llama al chat."""
        a = self.mirar_ventana()
        if j.avisos >= 3 or j.pid != pid or self.chat or not self.general('juego') or not self.general('pista'):
            return
        if hay_xlib() and not (a and a['completa'] and es_ventana_del_juego(a, j.datos)):
            return
        j.avisos += 1
        guardar_partida(self.n, j)
        self.c('notificar', T('Ctrl+Alt+J: preguntale a tu IA'), T('Modo juego activo. Ctrl+Alt+S recorta la pantalla'))

    # ---- el foco y el panel
    def es_nuestra(self, a):
        return bool(a) and a['pid'] == os.getpid()

    def juego_adelante(self):
        """El juego está a la vista aunque un clic en el panel haya tomado el foco."""
        if not self.actual.pid:
            return False
        if not hay_xlib():
            return True
        a = self.mirar_ventana()
        if self.es_nuestra(a):
            a = self.ultima_adelante
        return es_ventana_del_juego(a, self.actual.datos)

    def devolver(self):
        activar((self.actual.pid and self.actual.ventana) or (self.ultima_adelante or {}).get('ventana'))

    def panel_activo(self):
        g = self.gtk()
        return bool(g and g.is_active())

    def aclarar(self, v=None):
        if v is None:
            barra, panel = self.claras
            v = barra if not self.chat else min(panel, 3) if self.ancho > 360 else panel  # la foto en grande, casi opaca
        if self.gtk():
            self.gtk().set_opacity((100 - v) / 100)

    def abrir_chat(self):
        if not self.chat:
            self.chat, self.ancho, self.alto = True, 360, 122
        self.c('panel_juego', self.alto, self.ancho)
        self.aclarar()
        self.mandar_juego()
        self.n.avisar('chat_abre')
        self.esperar()

    def esperar(self):
        """El panel toma el foco normal, con el cursor en la pregunta."""
        if self.gtk():
            self.n.compartido['ventana'].enfocar()
        self.n.mandar({'op': 'jescribir'})

    def cerrar_chat(self, volver):
        if not self.chat:
            return
        if self.movido and self.gtk():
            (x, y), (a, h) = self.gtk().get_position(), self.gtk().get_size()
            self.n.escribir_texto('panel.txt', '%d,%d' % (x + a, y + h))  # la esquina de abajo a la derecha, como en Windows
        foco = self.panel_activo()
        self.chat, self.ancho = False, 360
        self.n.mandar({'op': 'jcerrar'})
        self.c('cerrar_panel')
        self.aclarar()
        if volver and foco:
            self.devolver()

    def atajo(self):
        """El atajo nunca cierra el panel."""
        if not self.general('juego'):
            return
        if self.chat and self.panel_activo():
            self.devolver()
            return self.despues(200, self._atajo)
        self._atajo()

    def _atajo(self):
        a = self.mirar_ventana()

        def visto(d):
            j = self.adoptar(d)
            if j:
                if j is not self.actual:
                    self.cortar()
                    self.actual = j
                # solo se captura el juego, nunca otra ventana
                if not self.ia and (not hay_xlib() or es_ventana_del_juego(a, d)):
                    return self.capturar(self.abrir_chat)
            self.abrir_chat()

        self.n.hilo(self.buscar, a, luego=visto)

    def propias(self):
        try:
            from gi.repository import Gtk
        except (ImportError, ValueError):
            return []
        return [(w, w.get_opacity()) for w in Gtk.Window.list_toplevels() if w.get_visible() and (w.get_title() or '').startswith('Solapita')]

    def boton_ia(self):
        """El chat también se abre y se esconde con un botón, para no soltar el mouse en el juego."""
        va = self.general('juego') and self.general('botonia') and bool(self.actual.pid)
        if not va:
            if self.boton:
                self.boton.win.hide()
            return
        if not self.boton:
            from . import fijadas
            try:
                x, y = (int(v) for v in self.n.leer_texto('botonia.txt').split(','))
            except ValueError:
                ax, ay, aa, ah = fijadas.area_de_trabajo()
                x, y = ax + aa - 60, ay + ah // 3
            self.boton = fijadas.Ficho(0, 'IA', None, x, y, self.toca_boton, self.sacar_boton)
            self.boton.win.set_accept_focus(False)
            self.boton.caja.set_tooltip_text(T('Chat con tu IA (Ctrl+Alt+J)\nClic con la rueda para sacar este botón'))
            self.sitio_boton = (x, y)
        if not self.boton.win.get_visible():
            self.boton.win.show()
            self.boton.win.move(*self.sitio_boton)
        elif self.boton.posicion() != self.sitio_boton and not self.boton.desde:
            self.sitio_boton = self.boton.posicion()
            self.n.escribir_texto('botonia.txt', '%d,%d' % self.sitio_boton)
        if self.boton.abierto != self.chat:
            self.boton.marcar(self.chat)
            self.boton.caja.set_tooltip_text(T('Chat con tu IA (Ctrl+Alt+J)\nClic con la rueda para sacar este botón'))

    def toca_boton(self):
        if self.chat:
            self.cerrar_chat(True)
        else:
            self.atajo()

    def sacar_boton(self):
        self.n.ops['gen']({'k': 'botonia'})
        self.boton_ia()

    def sacar(self, zona, listo):
        """listo(pixbuf o None, motivo). Con zona, solo esa parte."""
        from . import captura
        # nada de Solapita sale en lo que se le manda a la IA: ni el chat, ni los botones, ni lo fijado
        ocultas = self.propias()
        for w, _claro in ocultas:
            w.set_opacity(0)

        def lista(pb, motivo):
            for w, claro in ocultas:
                w.set_opacity(claro)
            if self.chat:
                self.aclarar()
            if pb is not None and captura.negra(pb):
                self.n.mandar({'op': 'javiso', 'texto': T('La captura salió negra. Poné el juego en "ventana sin bordes".')})
                motivo = T('La captura salió negra. Poné el juego en "ventana sin bordes".')
                pb = None
            if pb is not None and zona:
                a, h = pb.get_width(), pb.get_height()
                x, y = int(zona[0] * a), int(zona[1] * h)
                pb = pb.new_subpixbuf(x, y, max(1, min(int(zona[2] * a), a - x)), max(1, min(int(zona[3] * h), h - y))).copy()
            listo(pb, motivo)

        ventana = self.actual.ventana
        self.despues(120 if ocultas else 0, lambda: captura.capturar(self.n, lista, ventana))

    def capturar(self, luego, zona=None):
        from . import captura
        j = self.actual

        def lista(pb, motivo):
            j.captura, j.mini = None, ''
            if pb is not None:
                j.captura = captura.jpg(pb, 1568, 82)
                j.mini = captura.data_uri(captura.jpg(pb, 300, 75))
            luego()
            if motivo:
                self.n.mandar({'op': 'javiso', 'texto': motivo})

        self.sacar(zona, lista)

    def otra_captura(self):
        aviso = {'op': 'javiso', 'texto': T('Volvé al juego y tocá Ctrl+Alt+J para sacar otra captura.')}
        if not self.juego_adelante():
            return self.n.mandar(aviso)
        if hay_xlib():
            self.devolver()

        def sacar():
            if hay_xlib() and not es_ventana_del_juego(self.mirar_ventana(), self.actual.datos):
                return self.n.mandar(aviso)

            def lista():
                self.mandar_juego()
                self.esperar()

            self.capturar(lista)

        self.despues(250, sacar)

    def preguntar_recorte(self, pb):
        """La parte recortada va al chat como la captura de la próxima pregunta."""
        from . import captura

        def visto(d):
            j = self.adoptar(d)
            if j:
                self.actual = j
            if not self.ia:
                self.actual.captura = captura.jpg(pb, 1568, 88)
                self.actual.mini = captura.data_uri(captura.jpg(pb, 300, 78))
            self.abrir_chat()

        self.n.hilo(self.buscar, self.mirar_ventana(), luego=visto)

    def pegar(self, t):
        if not self.general('juego'):
            return
        if not self.chat:
            self.abrir_chat()
        else:
            self.esperar()
        t = t.replace('\r\n', '\n').strip()
        self.n.mandar({'op': 'jpega', 't': t[:2000]} if t else {'op': 'javiso', 'texto': T('No hay texto copiado.')})

    # ---- el chat
    def modelo_claude(self):
        if self.modelo is None:
            self.modelo = self.n.leer_texto('modelo.txt').strip()
        return self.modelo if self.modelo in ia.MODELOS else 'haiku'

    def motor(self):
        if self.elegida is None:
            self.elegida = self.n.leer_texto('ia.txt').strip()
        return ia.motor(self.elegida, ia.instaladas())

    def mandar_juego(self):
        j = self.actual
        self.n.mandar({'op': 'juego', 'nombre': T(j.nombre), 'ficha': j.ficha, 'mini': j.mini,
                       'turnos': [{'p': t[0], 'r': t[1], 'mini': t[2], 'fotos': t[4] if len(t) > 4 else [],
                                   'acciones': acciones.para_la_web(t[5]) if len(t) > 5 else []} for t in j.turnos], 'hay': bool(j.pid),
                       'ias': list(ia.instaladas()) + list(ia.WEBS), 'ia': self.motor(), 'modelo': self.modelo_claude(),
                       'ocupada': self.ia is not None})

    def cortar(self):
        self.cortes += 1
        c, self.ia = self.ia, None
        if c:
            c.cortar()

    def preguntar(self, pregunta, con_captura, con, hondo=False, titulo=None, sola=False):
        """titulo: lo que se ve en lugar de la pregunta (un atajo). sola: lo que deje hecho se hace sin clic."""
        m = self.motor()
        if self.ia or self.leyendo or (not pregunta and not con_captura and not hondo):
            return
        if not m:
            return self.n.mandar({'op': 'jelegir'})
        j = self.actual
        if m in ia.WEBS:
            return self.por_web(m, pregunta, j.captura if con_captura else None)
        exe = ia.instaladas().get(m)
        if not exe or (hondo and (m != 'claude' or not j.turnos)):
            return
        corte = self.cortes
        self.leyendo = True

        def seguir(lecturas):
            self.leyendo = False
            if corte != self.cortes:
                if self.actual is j:
                    self.n.mandar({'op': 'jfin', 'texto': '', 'ficha': j.ficha})
                return
            self._correr(m, exe, j, pregunta, con_captura, lecturas, hondo, titulo, sola)

        leer = self.n.compartido.get('leer_fijadas')
        if leer:
            try:
                return leer(con, seguir)
            except Exception as x:
                self.n.registro('leer lo fijado: %r' % x)
        seguir([])

    def _correr(self, m, exe, j, pregunta, con_captura, lecturas, hondo, titulo=None, sola=False):
        previa, mini = None, j.mini if con_captura else ''
        foto = j.captura if con_captura else None
        if hondo:
            if not j.turnos:
                return
            previa = j.turnos.pop()
            pregunta, mini = previa[0], previa[2]
            guardada = self.n.compartido.get('macro_por_nombre', lambda _n: None)(previa[0])
            if guardada:
                titulo, pregunta = guardada['nombre'], guardada['pregunta']
            _, coma, b64 = previa[3].partition(',')
            foto = base64.b64decode(b64) if coma else None
        pregunta = ia.corto(pregunta, 2000)
        texto = abiertas(lecturas) + contexto(j, pregunta or 'Mirá la captura y decime qué es lo importante acá y qué me conviene hacer.')
        if hondo:
            texto += ('\n\nYa respondiste esto y no alcanzó:\n' + ia.corto(previa[1], 900)
                      + '\n\nBuscá más a fondo, abrí las páginas que hagan falta y corregí lo que esté mal.')
        grande = 'data:image/jpeg;base64,' + base64.b64encode(foto).decode() if foto else ''
        j.captura, j.mini = None, ''
        carpeta = self.n.datos / 'juegos' / 'temporal'
        modelo = self.modelo_claude()
        corrida = self.ia = ia.Corrida()

        def vigente():
            return self.ia is corrida and self.actual is j

        def pedir():
            flujo, hechos, errores, ultimo = ia.Flujo(m), [], '', [0.0]

            def linea(s):
                estado = flujo.linea(s)
                if estado and vigente():
                    self.n.mandar({'op': 'jestado', 't': estado})
                if flujo.todo and time.monotonic() - ultimo[0] > .09 and vigente():
                    ultimo[0] = time.monotonic()
                    self.n.mandar({'op': 'jtexto', 'texto': flujo.todo})

            try:
                carpeta.mkdir(parents=True, exist_ok=True)
                argv, entrada, hechos = ia.comando(m, exe, modelo, hondo, texto, carpeta, foto, lecturas)
                errores = corrida.correr(argv, entrada, carpeta, 170 if hondo else 100, linea)
            except Exception as x:
                self.n.registro('pregunta a %s: %r' % (m, x))
                flujo.error = str(x)
            finally:
                for f in hechos:
                    try:
                        f.unlink()
                    except OSError:
                        pass
            return flujo, errores

        def listo(par):
            flujo, errores = par
            cortada = self.ia is not corrida
            if not cortada:
                self.ia = None
            r, ficha, error = ia.respuesta(flujo, errores, corrida.tarde)
            hace = []
            separar = self.n.compartido.get('separar_acciones')
            if separar:
                r, hace = separar(r)
            if hace and not r:
                r = T('Listo:')
            r, pedidas = fotos.separar(r)
            if pedidas and not r:
                r = T('Acá está:')
            nuevo = None
            entra = m if not r and not cortada and not corrida.tarde and m in ('claude', 'codex') and ia.sin_sesion(error) else ''
            if ficha and j.pid:
                guardar_ficha(self.n, j, ficha)
            if previa and (cortada or not r):
                j.turnos.append(previa)
            if cortada:
                r = ''
            elif not r:
                r = T('Tardó demasiado y la corté. Probá de nuevo.') if corrida.tarde else ia.falla(m, error)
            else:
                nuevo = [titulo or pregunta, r, mini, grande] + ([[], hace] if hace else [])
                j.turnos.append(nuevo)
                guardar_sesion(self.n, j)
                if len(j.turnos) > 4:
                    j.turnos[-5][3] = ''
                del j.turnos[:-20]
            if previa and j.turnos and j.turnos[-1] is previa:
                r = previa[1]
            if self.actual is j:
                self.n.mandar({'op': 'jfin', 'texto': r, 'ficha': j.ficha, 'entra': entra,
                               'acciones': acciones.para_la_web(hace) if hace and not cortada and nuevo else None})
            if sola and not cortada:
                for h in hace:
                    self.c('hacer_accion', h, True)
            if nuevo and pedidas:
                self.traer_fotos(j, nuevo, pedidas)

        self.n.hilo(pedir, luego=listo)

    def traer_fotos(self, j, turno, pedidas):
        """Quedan junto a su respuesta mientras el juego siga abierto; no se guardan en el disco."""
        def avisar(l, trae):
            i = next((k for k, t in enumerate(j.turnos) if t is turno), -1)
            if self.actual is j and i >= 0:
                self.n.mandar({'op': 'jfotos', 'i': i, 'trae': trae, 'fotos': l, 'juego': j.nombre if j.pid else ''})

        def listas(l):
            turno[4:5] = [l]
            avisar(l, False)

        avisar([], True)
        self.n.hilo(fotos.traer_todas, pedidas, luego=listas)

    def por_web(self, id_, t, foto):
        """Las que no tienen un programa: se abre su página y la persona pega y envía."""
        j = self.actual
        j.captura, j.mini = None, ''
        q = (j.nombre + ': ' if j.pid else '') + (t or T('¿qué es lo importante de esta captura y qué me conviene hacer?'))
        q += T('\n\nBuscá en la web antes de contestar, sobre todo zonas, actos y objetos, y no respondas de memoria. Si no lo encontrás, decilo.')
        if j.ficha:
            q += T(' Mi partida, por si sirve (la zona puede estar vieja): ') + j.ficha
        con, sola = ia.url_web(id_, q)
        from . import captura
        self.cerrar_chat(False)
        if not foto and con:
            return self.n.abrir(con)
        if foto:
            captura.copiar_imagen(self.n, captura.de_bytes(foto))
            aviso = T('Pegá la captura con Ctrl+V. Después tocá "Copiar la pregunta" y pegala también.')
            self.c('notificar', T('Captura copiada'), aviso, T('Copiar la pregunta'), lambda *_: captura.copiar_texto(self.n, q))
        else:
            captura.copiar_texto(self.n, q)
            self.c('notificar', T('Pregunta copiada'), T('Pegala con Ctrl+V y enviala.'))
        self.n.abrir(sola)

    # ---- mensajes de la interfaz
    def alto_panel(self, m):
        self.ancho = 1280 if str(m.get('a')) == '1280' else 360
        if self.chat:
            self.alto = int(float(m.get('h')))
            self.aclarar()
            self.c('panel_juego', self.alto, self.ancho)

    @staticmethod
    def tope(v):
        return max(0, min(40, int(float(v))))

    def clara(self, m):
        v = self.tope(m.get('v'))
        self.claras[1 if m.get('k') == 'panel' else 0] = v
        self.aclarar(v)
        if m.get('fin'):
            self.aclarar()
            self.n.escribir_texto('transparencia.txt', '%d,%d' % tuple(self.claras))

    def ver(self, m):
        i, g = str(m.get('i', '')), ''
        j = self.actual
        if i == '':
            if j.captura:
                g = 'data:image/jpeg;base64,' + base64.b64encode(j.captura).decode()
        elif i.isdigit() and int(i) < len(j.turnos):
            g = j.turnos[int(i)][3]
        if g:
            self.n.mandar({'op': 'jgrande', 'src': g})

    def mover(self, m):
        g = self.gtk()
        if not g:
            return
        from gi.repository import Gdk, Gtk
        _, x, y = Gdk.Display.get_default().get_default_seat().get_pointer().get_position()
        self.movido = self.n.compartido['ventana'].arrastrada = True
        g.begin_move_drag(1, x, y, Gtk.get_current_event_time())

    def pegar_portapapeles(self, m):
        if not self.chat:
            return
        from gi.repository import Gdk, Gtk
        Gtk.Clipboard.get(Gdk.SELECTION_CLIPBOARD).request_text(lambda _c, t, *_: self.pegar(t or ''))

    def elegir(self, m):
        if m.get('ia') in ia.WEBS or m.get('ia') in ia.instaladas():
            self.elegida = m['ia']
            self.n.escribir_texto('ia.txt', self.elegida)
        self.mandar_juego()

    def elegir_modelo(self, m):
        if m.get('m') in ia.MODELOS:
            self.modelo, self.elegida = m['m'], 'claude'
            self.n.escribir_texto('modelo.txt', self.modelo)
            self.n.escribir_texto('ia.txt', self.elegida)
        self.mandar_juego()

    def nueva(self, m):
        self.cortar()
        self.actual.turnos.clear()
        guardar_sesion(self.n, self.actual)
        self.mandar_juego()

    def refrescar(self, m):
        ia.olvidar()
        self.mandar_juego()

    def quitar(self, m):
        self.actual.captura, self.actual.mini = None, ''

    def link(self, m):
        u = str(m.get('url', ''))
        if u.startswith('https://'):
            self.n.abrir(u)

    def cambio_general(self, *_):
        if not self.general('juego'):
            self.cortar()
            self.cerrar_chat(False)
        self.boton_ia()


def iniciar(n):
    s = Modo(n)
    (n.datos / 'juegos').mkdir(parents=True, exist_ok=True)

    def si_juega(f):
        return lambda m: f(m) if s.general('juego') else None

    for op, f in {
        'jpregunta': lambda m: s.preguntar(str(m.get('texto', '')).strip(), bool(m.get('foto')), str(m.get('con', ''))),
        'jhondo': lambda m: s.preguntar('', True, str(m.get('con', '')), True),
        'jabrir': lambda m: s.atajo(), 'jcerrar': lambda m: s.cerrar_chat(True), 'jcortar': lambda m: s.cortar(),
        'jfoto': lambda m: s.otra_captura(), 'jquitar': s.quitar, 'jver': s.ver, 'jalto': s.alto_panel,
        'jescribir': lambda m: s.esperar() if s.chat else None, 'jpegar': s.pegar_portapapeles, 'jmover': s.mover,
        'jnueva': s.nueva, 'jficha': lambda m: guardar_ficha(n, s.actual, str(m.get('texto', ''))),
        'jia': s.elegir, 'jmodelo': s.elegir_modelo, 'jbusca': s.refrescar, 'jlink': s.link,
        'jpagina': lambda m: s.c('fijar_direccion', str(m.get('url', ''))), 'jfijafoto': lambda m: s.c('fijar_foto', str(m.get('src', ''))),
    }.items():
        n.ops[op] = si_juega(f)
    n.ops['jclara'] = s.clara  # la transparencia de la barra vale aunque el modo juego esté apagado

    n.compartido.update({
        'atajo_juego': s.atajo, 'pegar_en_chat': s.pegar, 'preguntar_recorte': s.preguntar_recorte,
        'claras': lambda: tuple(s.claras),
        'juego_clave': lambda: s.actual.clave if s.actual.pid and s.general('juego') else '',
        'juego_nombre': lambda: s.actual.nombre if s.actual.pid else '',
        'partidas': lambda: list(s.partidas.values()),
        'modo': s, 'motor_ia': s.motor, 'modelo_ia': s.modelo_claude,
        'juego_abierto': lambda: (s.actual.clave, s.actual.nombre) if s.actual.pid else ('', ''),
    })
    n.al('segundo', s.segundo)
    n.al('general', s.cambio_general)
    n.al('listo', lambda *_: s.aclarar())
    n.al('cerrar', lambda *_: s.cortar())
    return s
