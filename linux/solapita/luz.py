"""Luz nocturna: maneja la que ya trae GNOME. Solapita solo decide cuándo y cuánto."""
import datetime
import math
import subprocess
import time

from . import idiomas
from .servicios_comun import Estado, texto

FABRICA = {'on': False, 'modo': 'auto', 'duerme': '00:30', 'despierta': '08:00', 'desde': '21:00', 'hasta': '07:00', 'tono': 55,
           'juegos': True, 'videos': True, 'antes': None}
ESQUEMA = 'org.gnome.settings-daemon.plugins.color'
CLAVES = ('night-light-enabled', 'night-light-temperature', 'night-light-schedule-automatic', 'night-light-schedule-from', 'night-light-schedule-to')


def minutos(h):
    try:
        a, b = str(h).split(':')
        a, b = int(a), int(b)
        return a * 60 + b if 0 <= a < 24 and 0 <= b < 60 else -1
    except ValueError:
        return -1


def sube(x, a, b):
    x = max(0, min(1, (x - a) / (b - a)))
    return x * x * (3 - 2 * x)


def del_mediodia(m):
    """De mediodía a mediodía: la noche queda de corrido."""
    return (m - 720) % 1440


def cuanto(z, m, salida, puesta):
    """0 es el color normal y 1 el tono más cálido. Un poco al atardecer, y del todo antes de dormir."""
    if z['modo'] == 'siempre':
        return 1
    if z['modo'] == 'horario':
        a = minutos(z['desde'])
        largo, x = (minutos(z['hasta']) - a) % 1440, (m - a) % 1440
        r = min(30, max(1, largo / 4))
        return 0 if x > largo else min(sube(x, 0, r), 1 - sube(x, largo - r, largo) if largo else 1)
    u, d, w = del_mediodia(m), del_mediodia(minutos(z['duerme'])), del_mediodia(minutos(z['despierta']))
    if w <= d:
        w += 1440
    p, s = del_mediodia(puesta), del_mediodia(salida)
    tarde = .45 * sube(u, p - 30, p + 60) * (1 - sube(u, s - 30, s + 30))

    def cama(x):
        return sube(x, d - 120, d - 30) * (1 - sube(x, w - 30, w + 30))
    return max(tarde, cama(u), cama(u + 1440))


def grados(z, f):
    return round(6500 - f * (6500 - (5000 - 32 * z['tono'])))


def sol(dia, lat, lon, huso):
    """Salida y puesta en minutos del día local."""
    g = 2 * math.pi / 365 * (dia - 1)
    ec = 229.18 * (.000075 + .001868 * math.cos(g) - .032077 * math.sin(g) - .014615 * math.cos(2 * g) - .040849 * math.sin(2 * g))
    de = (.006918 - .399912 * math.cos(g) + .070257 * math.sin(g) - .006758 * math.cos(2 * g) + .000907 * math.sin(2 * g)
          - .002697 * math.cos(3 * g) + .00148 * math.sin(3 * g))
    la = math.radians(lat)
    c = math.cos(math.radians(90.833)) / (math.cos(la) * math.cos(de)) - math.tan(la) * math.tan(de)
    if not -1 <= c <= 1:  # cerca de los polos hay días sin salida ni puesta
        return 420, 1260
    h, medio = math.degrees(math.acos(c)), 720 - 4 * lon - ec + huso
    return (medio - 4 * h) % 1440, (medio + 4 * h) % 1440


def leida(g):
    z = dict(FABRICA)
    if isinstance(g, dict):
        z.update({k: v for k, v in g.items() if k in z and (isinstance(v, type(z[k])) or k == 'antes')})
    if z['modo'] not in ('auto', 'horario', 'siempre') or min(minutos(z[k]) for k in ('duerme', 'despierta', 'desde', 'hasta')) < 0:
        z = dict(FABRICA, on=z['on'], antes=z['antes'])
    z['tono'] = max(0, min(100, z['tono']))
    return z


class Gnome:
    def __init__(self):
        self.g = None
        try:
            from gi.repository import Gio
            e = Gio.SettingsSchemaSource.get_default()
            e = e and e.lookup(ESQUEMA, True)
            if e and all(e.has_key(k) for k in CLAVES):
                self.g = Gio.Settings.new(ESQUEMA)
        except (ImportError, ValueError):
            pass

    def puede(self):
        return self.g is not None

    def ajustes(self):
        return [self.g.get_value(k).unpack() for k in CLAVES] if self.g else None

    def devolver(self, v):
        from gi.repository import GLib
        for k, t, x in zip(CLAVES, 'bubdd', v):
            self.g.set_value(k, GLib.Variant(t, x))

    def poner(self, si, k):
        if si:
            # GNOME suaviza la última hora del horario: se le da uno de doce horas con el momento actual en el medio
            a = datetime.datetime.now()
            h = a.hour + a.minute / 60
            if self.g.get_boolean(CLAVES[2]):
                self.g.set_boolean(CLAVES[2], False)
            if abs((h - self.g.get_double(CLAVES[3])) % 24 - 6) > 2 or abs((self.g.get_double(CLAVES[4]) - h) % 24 - 6) > 2:
                self.g.set_double(CLAVES[3], (h - 6) % 24)
                self.g.set_double(CLAVES[4], (h + 6) % 24)
            self.g.set_uint(CLAVES[1], k)
        if self.g.get_boolean(CLAVES[0]) != si:
            self.g.set_boolean(CLAVES[0], si)

    def prendida(self):
        return self.g.get_boolean(CLAVES[0])


class Luz:
    def __init__(self, n, pantalla=None):
        self.n, self.estado, self.z = n, Estado(n), leida(n.leer('luz.json'))
        self.p = pantalla or Gnome()
        self.pausa = self.muestra = self.cambio = 0
        self.puesta, self.ahora, self.por, self.dicha = None, 0, '', None

    def sol(self):
        c = self.n.leer('clima.json') or {}
        try:
            a = datetime.datetime.now().astimezone()
            return sol(a.timetuple().tm_yday, float(c['lat']), float(c['lon']), a.utcoffset().total_seconds() / 60) + (True,)
        except (KeyError, TypeError, ValueError):
            return 390, 1170, False

    def porque(self):
        if time.time() < self.pausa:
            return 'hora'
        return 'juego' if self.estado.jugando and self.z['juegos'] else ''

    def pulso(self, *_):
        if not self.z['on'] or not self.p.puede() or self.estado.cerrado:
            return
        t, a = time.time(), datetime.datetime.now()
        salida, puesta, _ciudad = self.sol()
        self.por, self.ahora = self.porque(), cuanto(self.z, a.hour * 60 + a.minute, salida, puesta)
        f = 1 if t < self.muestra else 0 if self.por else self.ahora
        k = None if f < .02 else grados(self.z, f)
        if self.puesta and not self.p.prendida() and t - self.cambio > 6:  # la apagaron desde GNOME: se respeta
            self.z['on'], self.puesta = False, None
            self.guardar()
            return self.avisar(True)
        if k != self.puesta and not (k and self.puesta and abs(k - self.puesta) < 20) or t - self.cambio > 1800:
            self.p.poner(k is not None, k or 6500)
            self.puesta, self.cambio = k, t
        self.avisar(False)

    def guardar(self):
        self.n.escribir('luz.json', self.z)

    def avisar(self, siempre):
        z, pausa = self.z, self.pausa > time.time()
        d = z['on'], self.por, int(self.ahora * 100), pausa
        if not siempre and d == self.dicha:
            return
        self.dicha = d
        salida, puesta, ciudad = self.sol()
        self.n.mandar({'op': 'luz', 'puede': self.p.puede(), **{k: v for k, v in z.items() if k != 'antes'}, 'por': self.por if z['on'] else '',
                       'hastaPausa': idiomas.hora(datetime.datetime.fromtimestamp(self.pausa)) if pausa else '', 'ahora': self.ahora,
                       'curva': [round(cuanto(z, (720 + i * 15) % 1440, salida, puesta), 3) for i in range(97)], 'puesta': int(puesta),
                       'ciudad': ciudad, 'flux': False, 'sinvideos': True})

    def op(self, m):
        k, v, z = texto(m, 'k'), m.get('v'), self.z
        if k == 'ajustes' or not self.p.puede():
            if not self.n.prueba:
                subprocess.Popen(['gnome-control-center', 'display'], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, start_new_session=True)
            return
        if k == 'on' and bool(v) != z['on']:
            z['on'], self.pausa = bool(v), 0
            if v:
                z['antes'] = z['antes'] or self.p.ajustes()
                self.puesta, self.muestra = None, time.time() + 2
            else:
                self.p.poner(False, 0)
                self.puesta = None
        elif k == 'modo' and v in ('auto', 'horario', 'siempre'):
            z['modo'] = v
        elif k == 'tono' and isinstance(v, (int, float)):
            z['tono'], self.muestra = max(0, min(100, int(v))), time.time() + 2.5
        elif k in ('duerme', 'despierta', 'desde', 'hasta') and minutos(v) >= 0:
            z[k] = v
        elif k in ('juegos', 'videos'):
            z[k] = bool(v)
        elif k == 'pausa':
            self.pausa, self.muestra = (0 if self.pausa > time.time() else time.time() + 3600), 0
        self.guardar()
        self.pulso()
        self.avisar(True)

    def cerrar(self, *_):
        """Al cerrar Solapita, GNOME recupera lo que tenía."""
        if self.z['on'] and self.z['antes'] and self.p.puede():
            self.p.devolver(self.z['antes'])


def iniciar(n):
    s = Luz(n)
    n.ops['luz'] = s.op
    n.al('segundo', s.pulso)
    n.al('listo', lambda *_: s.avisar(True))
    n.al('ciudad', lambda *_: s.avisar(True))
    n.al('cerrar', s.cerrar)
    return s
