"""El clima de la ciudad que elige la persona, por Open-Meteo. No usa la ubicación de la PC."""
import json
import math
import re
import time
import traceback
import unicodedata
from urllib.parse import quote

from .servicios_comun import Estado, pedir, texto
from solapita.idiomas import T

PRONOSTICO = ('https://api.open-meteo.com/v1/forecast?latitude=%s&longitude=%s'
              '&current=temperature_2m,apparent_temperature,weather_code,is_day'
              '&daily=temperature_2m_max,temperature_2m_min,precipitation_probability_max&timezone=auto&forecast_days=1')
LUGARES = 'https://geocoding-api.open-meteo.com/v1/search?count=50&language=es&name='


def punto(v):
    return ('%.2f' % v).rstrip('0').rstrip('.')


def numero(d, clave):
    v = d.get(clave)
    if isinstance(v, list):
        v = v[0] if v else None
    return math.nan if v is None else float(v)


def llano(t):
    return ''.join(c if c.isalnum() else ' ' for c in unicodedata.normalize('NFD', t.lower()) if unicodedata.category(c) != 'Mn')


def mensaje(nombre, r):
    a, d = r['current'], r['daily']
    ll = numero(d, 'precipitation_probability_max')
    return {'op': 'clima', 'ciudad': nombre, 't': round(numero(a, 'temperature_2m')), 'st': round(numero(a, 'apparent_temperature')),
            'cod': int(numero(a, 'weather_code')), 'dia': numero(a, 'is_day') == 1,
            'min': round(numero(d, 'temperature_2m_min')), 'max': round(numero(d, 'temperature_2m_max')),
            'lluvia': -1 if math.isnan(ll) else int(ll)}


def lugares(nombre):
    return json.loads(pedir(LUGARES + quote(nombre, safe=''))).get('results') or []


def buscar(q, zona, consultar=lugares):
    """Entiende "barrio, ciudad" con o sin coma: el servicio busca un solo nombre y el resto sirve para ordenar."""
    nombre, _, resto = q.partition(',') if q.find(',') > 0 else (q, '', '')
    nombre = nombre.strip()
    r = consultar(nombre)
    for _k in range(5):
        if r or nombre.find(' ') <= 0:
            break
        e = nombre.rfind(' ')
        resto, nombre = nombre[e:] + ' ' + resto, nombre[:e].strip()
        r = consultar(nombre)
    zona = zona[zona.rfind('/') + 1:]  # Buenos_Aires figura con dos nombres según el sistema
    pide = re.sub(r'\bcaba\b', 'autonoma buenos aires', llano(resto)).split()
    orden = []
    for i, d in enumerate(r):
        donde = ' ' + llano(' '.join(texto(d, k) for k in ('admin1', 'admin2', 'admin3', 'country'))) + ' '
        p = -i / 100 + sum(10 for w in pide if ' ' + w in donde)
        if zona and texto(d, 'timezone').endswith(zona):
            p += 5
        if llano(texto(d, 'name')).strip() == llano(nombre).strip():
            p += 1
        orden.append((p, d))
    orden.sort(key=lambda x: x[0], reverse=True)
    return [{'nombre': texto(d, 'name'),
             'donde': (texto(d, 'admin1') + ', ' if texto(d, 'admin1') else '') + texto(d, 'country'),
             'lat': punto(numero(d, 'latitude')), 'lon': punto(numero(d, 'longitude'))} for _p, d in orden[:6]]


def elegida(nombre, lat, lon):
    """La ciudad que manda la interfaz, ya revisada, o None."""
    try:
        a, o = float(lat), float(lon)
    except (TypeError, ValueError):
        return None
    if not nombre or not (math.isfinite(a) and math.isfinite(o)) or abs(a) > 90 or abs(o) > 180:
        return None
    return {'nombre': nombre[:60], 'lat': a, 'lon': o}


class Clima:
    def __init__(self, n):
        self.n, self.estado = n, Estado(n)
        g = n.leer('clima.json')
        self.ciudad = elegida(g.get('nombre'), g.get('lat'), g.get('lon')) if isinstance(g, dict) else None
        self.proximo, self.mirando = 0.0, False

    def avisar(self):
        self.n.mandar({'op': 'ciudad', 'nombre': self.ciudad['nombre'] if self.ciudad else ''})

    def listo(self, *a):
        self.avisar()
        self.proximo = 0

    def pulso(self, *a):
        e = self.estado
        if (self.ciudad and not (self.mirando or e.cerrado or e.jugando) and time.monotonic() >= self.proximo
                and e.visible() and e.activo('clima')):
            self.mirando, self.proximo = True, time.monotonic() + 1200
            self.n.hilo(self.consultar, self.ciudad, luego=self.llego)

    def consultar(self, c):
        try:
            return c, mensaje(c['nombre'], json.loads(pedir(PRONOSTICO % (punto(c['lat']), punto(c['lon'])))))
        except OSError:  # sin conexión: no es un error nuestro
            return c, None
        except Exception:
            self.n.registro(traceback.format_exc())
            return c, None

    def llego(self, r):
        c, m = r
        self.mirando = False
        if c is not self.ciudad:  # cambió mientras llegaba
            self.proximo = 0
        elif m:
            self.n.mandar(m)
        else:
            self.proximo = time.monotonic() + 120

    def op_ciudad(self, m):
        q = texto(m, 'q').strip()[:80]
        if len(q) >= 2:
            self.n.hilo(self.buscar_y_mandar, q, texto(m, 'zona'))

    def buscar_y_mandar(self, q, zona):
        lista, error = [], ''
        try:
            lista = buscar(q, zona)
            if not lista:
                error = T('No encontré ese lugar. Probá con la ciudad más cercana.')
        except Exception as x:
            error = T('No pude buscar. Revisá la conexión.')
            if not isinstance(x, OSError):
                self.n.registro(traceback.format_exc())
        self.n.mandar({'op': 'ciudades', 'lista': lista, 'error': error})

    def op_ciudadok(self, m):
        c = elegida(texto(m, 'nombre'), texto(m, 'lat'), texto(m, 'lon'))
        if c:
            self.ciudad, self.proximo = c, 0
            self.n.escribir('clima.json', c)
            getattr(self.n, 'avisar', lambda _s: None)('ciudad')
            self.avisar()

    def op_pronostico(self, m):
        if self.ciudad:
            self.n.abrir('https://www.google.com/search?q=' + quote('clima ' + self.ciudad['nombre'], safe=''))


def iniciar(n):
    c = Clima(n)
    n.ops.update(ciudad=c.op_ciudad, ciudadok=c.op_ciudadok, pronostico=c.op_pronostico)
    n.al('listo', c.listo)
    n.al('segundo', c.pulso)
    return c
