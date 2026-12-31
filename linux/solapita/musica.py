"""Lo que se está reproduciendo, de cualquier programa, por MPRIS. Las señales avisan; no hay sondeo pesado."""
import base64
import os
import stat
import time
import traceback
import urllib.request
from urllib.parse import unquote, urlparse

from .servicios_comun import Estado, pedir, texto

PREFIJO = 'org.mpris.MediaPlayer2.'
RUTA = '/org/mpris/MediaPlayer2'
PLAYER = PREFIJO + 'Player'
PROPIEDADES = 'org.freedesktop.DBus.Properties'


# ---- lógica
def elegir(sonaron, jugadores):
    """Se muestra lo que suena, o lo último que sonó y quedó en pausa. Actualiza `sonaron`."""
    for nombre, p in jugadores.items():
        if p.get('PlaybackStatus') == 'Playing':
            if nombre in sonaron:
                sonaron.remove(nombre)
            sonaron.append(nombre)
    sonaron[:] = [i for i in sonaron if i in jugadores]
    return sonaron[-1] if sonaron else None


def datos(p):
    """De las propiedades MPRIS a lo que interesa. Los tiempos van en segundos."""
    md = p.get('Metadata') or {}
    artista = md.get('xesam:artist') or ''
    return {'titulo': str(md.get('xesam:title') or ''),
            'artista': artista if isinstance(artista, str) else ', '.join(map(str, artista)),
            'arte': str(md.get('mpris:artUrl') or ''),
            'suena': p.get('PlaybackStatus') == 'Playing',
            'sig': bool(p.get('CanGoNext')), 'ant': bool(p.get('CanGoPrevious')),
            'dura': max(0, md.get('mpris:length') or 0) / 1e6, 'pos': max(0, p.get('Position') or 0) / 1e6}


def mensaje(d, tapa, cuando):
    return {'op': 'musica', 'titulo': d['titulo'], 'artista': d['artista'], 'suena': d['suena'], 'sig': d['sig'],
            'ant': d['ant'], 'tapa': tapa, 'dura': d['dura'], 'pos': d['pos'], 'cuando': cuando}


# ---- tapa: la política de la página solo deja imágenes data:, así que se achica acá
class _SoloHttps(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        if urlparse(newurl).scheme != 'https':
            return None
        return super().redirect_request(req, fp, code, msg, headers, newurl)


def bytes_de_arte(url):
    u = urlparse(url)
    if u.scheme == 'https':
        return pedir(url, espera=5, abridor=urllib.request.build_opener(_SoloHttps))
    if u.scheme == 'file' and u.netloc in ('', 'localhost'):
        ruta = unquote(u.path)
        s = os.stat(ruta)
        if stat.S_ISREG(s.st_mode) and 0 < s.st_size <= 8_000_000:
            with open(ruta, 'rb') as f:
                return f.read(8_000_000)
    return b''


def achicar(b):
    """PNG de 80x80, recortado al centro, como data URI."""
    import gi
    gi.require_version('GdkPixbuf', '2.0')
    from gi.repository import GdkPixbuf
    carga = GdkPixbuf.PixbufLoader()
    carga.write(b)
    carga.close()
    i = carga.get_pixbuf()
    n = min(i.get_width(), i.get_height())
    c = i.new_subpixbuf((i.get_width() - n) // 2, (i.get_height() - n) // 2, n, n)
    png = c.scale_simple(80, 80, GdkPixbuf.InterpType.BILINEAR).save_to_bufferv('png', [], [])[1]
    return 'data:image/png;base64,' + base64.b64encode(png).decode('ascii')


# ---- D-Bus
class Bus:
    def __init__(self, al_cambiar):
        from gi.repository import Gio, GLib
        self.Gio, self.GLib = Gio, GLib
        self.bus = Gio.bus_get_sync(Gio.BusType.SESSION, None)
        senal = lambda *a: al_cambiar(a[4] == 'Seeked')
        nada = Gio.DBusSignalFlags.NONE
        self.bus.signal_subscribe(None, PROPIEDADES, 'PropertiesChanged', RUTA, None, nada, senal)
        self.bus.signal_subscribe(None, PLAYER, 'Seeked', RUTA, None, nada, senal)
        self.bus.signal_subscribe('org.freedesktop.DBus', 'org.freedesktop.DBus', 'NameOwnerChanged', '/org/freedesktop/DBus',
                                  PREFIJO[:-1], Gio.DBusSignalFlags.MATCH_ARG0_NAMESPACE, senal)

    def llamar(self, destino, ruta, interfaz, metodo, parametros=None):
        r = self.bus.call_sync(destino, ruta, interfaz, metodo, parametros, None,
                               self.Gio.DBusCallFlags.NO_AUTO_START, 1000, None)
        return r.unpack() if r else ()

    def jugadores(self):
        r = {}
        nombres = self.llamar('org.freedesktop.DBus', '/org/freedesktop/DBus', 'org.freedesktop.DBus', 'ListNames')[0]
        for i in sorted(nombres):
            if i.startswith(PREFIJO) and i != PREFIJO + 'playerctld':  # playerctld repite a los otros
                try:
                    r[i] = self.llamar(i, RUTA, PROPIEDADES, 'GetAll', self.GLib.Variant('(s)', (PLAYER,)))[0]
                except self.GLib.Error:  # se cerró o no contesta
                    pass
        return r

    def mover(self, jugador, metodo):
        self.llamar(jugador, RUTA, PLAYER, metodo)


class Musica:
    def __init__(self, n, bus=None):
        self.n, self.estado, self.bus = n, Estado(n), bus
        self.sonaron, self.sesion, self.sonaba = [], None, None
        self.tapa_de, self.tapa = None, ''
        self.ultimo = None  # (datos, cuando) de lo último mandado
        self.mirando = self.pendiente = False
        self.proxima = 0.0

    def refrescar(self, salto=False):
        if salto:
            self.sonaba = None
        e = self.estado
        if not self.bus or e.cerrado or e.jugando or not e.activo('musica'):
            return
        if self.mirando:
            self.pendiente = True
            return
        self.mirando, self.proxima = True, time.monotonic() + 5
        self.n.hilo(self.mirar, luego=self.listo_de_mirar)

    def mirar(self):
        try:
            jugadores = self.bus.jugadores()
            self.sesion = elegir(self.sonaron, jugadores)
            if not self.sesion:
                return None, ''
            d = datos(jugadores[self.sesion])
            cancion = (self.sesion, d['titulo'], d['artista'], d['arte'])
            if cancion != self.tapa_de:
                self.tapa_de, self.tapa = cancion, ''
                try:
                    b = bytes_de_arte(d['arte'])
                    self.tapa = achicar(b) if b else ''
                except Exception:  # la tapa es un adorno: si no se puede leer, va sin tapa
                    self.tapa_de = None
            return d, self.tapa
        except Exception:
            self.n.registro(traceback.format_exc())
            return False, ''

    def listo_de_mirar(self, r):
        self.mirando = False
        d, tapa = r
        if d is not False:
            self.publicar(d, tapa, int(time.time() * 1000))
        if self.pendiente:
            self.pendiente = False
            self.refrescar()

    def publicar(self, d, tapa, cuando):
        if d is None:
            if self.sonaba != 'nada':
                self.sonaba, self.ultimo = 'nada', None
                self.n.mandar({'op': 'musica'})
            return
        firma = tuple(d[k] for k in ('titulo', 'artista', 'suena', 'sig', 'ant')) + (int(d['dura']), self.sesion, len(tapa))
        if firma == self.sonaba and self.ultimo:
            antes, desde = self.ultimo
            esperada = antes['pos'] + ((cuando - desde) / 1000 if antes['suena'] else 0)
            if abs(d['pos'] - esperada) <= 2:  # la interfaz ya adelanta sola la barra
                return
        self.sonaba, self.ultimo = firma, (d, cuando)
        self.n.mandar(mensaje(d, tapa, cuando))

    def listo(self, *a):
        self.sonaba = None
        self.refrescar()

    def pulso(self, *a):
        # repaso liviano por los programas que no avisan cuando saltan de lugar
        if time.monotonic() >= self.proxima and self.estado.visible():
            self.refrescar()

    def op_musica(self, m):
        que = texto(m, 'm')
        if self.bus and self.sesion:
            metodo = 'Next' if que == 'sig' else 'Previous' if que == 'ant' else 'PlayPause'
            self.n.hilo(self.mover, self.sesion, metodo, luego=lambda _: self.refrescar())

    def mover(self, jugador, metodo):
        try:
            self.bus.mover(jugador, metodo)
        except Exception:
            self.n.registro(traceback.format_exc())


def iniciar(n):
    s = Musica(n)
    try:
        s.bus = Bus(lambda salto: s.refrescar(salto))
    except Exception:
        n.registro('sin D-Bus de sesión, no hay controles de música\n' + traceback.format_exc())
    n.ops['musica'] = s.op_musica
    n.al('listo', s.listo)
    n.al('segundo', s.pulso)
    return s
