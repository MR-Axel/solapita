"""Calendarios iCal de Google. Las direcciones son secretas: viven en el llavero y no se escriben en ningún otro lado."""
import datetime
import json
import posixpath
import re
import threading
import time
import urllib.request
from urllib.parse import unquote, urlsplit

from .servicios_comun import Estado, pedir, texto
from solapita import idiomas
from solapita.idiomas import T

COLORES = ('#5b9bd5', '#8f7fe0', '#4db6ac', '#d98a5f', '#6fae6f', '#d9b45f', '#d5738f', '#7fb3c8', '#b58a6b', '#a3b45f')
NO_ES = 'Esa no es una dirección iCal de Google. Empieza con https://calendar.google.com/calendar/ical/'
SIN_LLAVERO = 'No pude usar el llavero del sistema, así que no guardé nada. Desbloquealo o instalá GNOME Keyring y probá de nuevo.'


def valida(u):
    """https, calendar.google.com y ruta /calendar/ical/, como en Windows."""
    if not isinstance(u, str) or re.search(r'[\x00-\x20\x7f\\]', u):
        return False
    try:
        r = urlsplit(u)
        r.port  # lanza si el puerto no es un número
        if r.scheme != 'https' or r.hostname != 'calendar.google.com' or '@' in r.netloc:
            return False
    except ValueError:
        return False
    # los ".." se resuelven antes de mirar el prefijo, aunque vengan escritos como %2e
    partes = ['..' if unquote(p) == '..' else p for p in r.path.split('/')]
    return (posixpath.normpath('/'.join(partes)) + '/').startswith('/calendar/ical/')


class SoloGoogle(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        r = urlsplit(newurl)
        if r.scheme != 'https' or r.hostname != 'calendar.google.com':
            return None  # queda como error HTTP
        return super().redirect_request(req, fp, code, msg, headers, newurl)


def bajar(url):
    b = pedir(url, espera=40, limite=40_000_000, abridor=urllib.request.build_opener(SoloGoogle))
    t = b.decode('utf-8-sig', errors='replace')
    if not t.startswith('BEGIN:VCALENDAR'):
        raise ValueError('respuesta inesperada')
    return t


class Llavero:
    """libsecret (Secret 1). Todo lo que falle sale como excepción."""

    def _secret(self):
        import gi
        gi.require_version('Secret', '1')
        from gi.repository import Secret
        s = Secret.Schema.new('io.github.mr_axel.Solapita.Calendarios', Secret.SchemaFlags.NONE,
                              {'uso': Secret.SchemaAttributeType.STRING})
        return Secret, s, {'uso': 'calendarios'}

    def leer(self):
        Secret, esquema, atributos = self._secret()
        return Secret.password_lookup_sync(esquema, atributos, None) or ''

    def guardar(self, t):
        Secret, esquema, atributos = self._secret()
        if not Secret.password_store_sync(esquema, atributos, Secret.COLLECTION_DEFAULT,
                                          'Solapita: direcciones de calendarios', t, None):
            raise OSError('el llavero no guardó')


class Memorioso:
    """En las pruebas no se toca el llavero de la persona."""
    t = ''

    def leer(self):
        return self.t

    def guardar(self, t):
        self.t = t


class Calendarios:
    def __init__(self, n, llavero=None):
        self.n, self.estado = n, Estado(n)
        self.llavero = llavero or (Memorioso() if n.prueba else Llavero())
        self.candado = threading.Lock()
        self.cals, self.ultimo, self.cargado = [], 0, False
        self.proxima, self.apuro, self.leyendo, self.lista = 0.0, 0.0, False, False

    # ---- guardado (siempre fuera del hilo de GTK: el llavero puede pedir la clave)
    def nuevo(self, lista, nombre):
        usados = {c['color'] for c in lista}
        color = next((x for x in COLORES if x not in usados), COLORES[len(lista) % len(COLORES)])
        self.ultimo += 1
        return {'id': self.ultimo, 'nombre': nombre, 'color': color, 'url': '', 'estado': 'sin conectar', 'texto': None}

    def cargar(self):
        """Con el candado puesto. False si el llavero no anda: así no se pisa lo que ya había."""
        if self.cargado:
            return True
        try:
            t = self.llavero.leer()
            lista = []
            for d in json.loads(t) if t else []:
                c = self.nuevo(lista, d['nombre'])
                c.update(color=d['color'], url=d['url'], estado='leyendo' if d['url'] else 'sin conectar')
                lista.append(c)
        except Exception as x:  # solo el tipo: el detalle podría traer el contenido
            self.n.registro('Llavero: ' + type(x).__name__)
            return False
        self.cals, self.cargado = lista, True
        return True

    def arrancar(self):
        with self.candado:
            ok = self.cargar()
        if not ok:
            self.error(SIN_LLAVERO)
        self.avisar()
        self.proxima = 0

    def persistir(self, lista):
        try:
            self.llavero.guardar(json.dumps([{k: c[k] for k in ('nombre', 'color', 'url')} for c in lista], ensure_ascii=False))
        except Exception as x:
            self.n.registro('Llavero: ' + type(x).__name__)
            return False
        return True

    def guardar(self, i, nombre, url):
        with self.candado:
            if not self.cargar():
                return self.error(SIN_LLAVERO)
            lista = [dict(c) for c in self.cals]
            if i == 0:
                c = self.nuevo(lista, nombre)
                lista.append(c)
            else:
                c = next((x for x in lista if x['id'] == i), None)
                if not c:
                    return
            c['nombre'] = nombre[:40]
            if url:
                c.update(url=url, texto=None, estado='leyendo')
            if not self.persistir(lista):
                return self.error(SIN_LLAVERO)
            self.cals = lista
        if url:
            self.proxima = 0
        self.guardado()

    def borrar(self, i):
        with self.candado:
            if not self.cargar():
                return self.error(SIN_LLAVERO)
            lista = [c for c in self.cals if c['id'] != i]
            if not self.persistir(lista):
                return self.error(SIN_LLAVERO)
            self.cals = lista
        self.guardado()
        self.mandar_agenda()

    # ---- mensajes
    def error(self, t):
        self.n.mandar({'op': 'error', 'texto': T(t)})

    def guardado(self):
        self.error('')
        self.n.mandar({'op': 'guardado'})
        self.avisar()

    def avisar(self):
        self.n.mandar({'op': 'cals', 'lista': [{'id': c['id'], 'nombre': c['nombre'], 'color': c['color'],
                                                 'estado': T(c['estado']), 'tiene': bool(c['url'])} for c in self.cals]})

    def mandar_agenda(self):
        self.n.mandar({'op': 'ics', 'datos': [{'color': c['color'], 'texto': c['texto']} for c in self.cals if c['texto'] is not None],
                       'hora': idiomas.hora(datetime.datetime.now())})

    # ---- lectura
    def pulso(self, *a):
        e = self.estado
        if not (self.lista and not self.leyendo and not e.cerrado and not e.jugando and time.monotonic() >= self.proxima):
            return
        # después de crear un evento se mira cada minuto, durante cinco
        self.proxima = time.monotonic() + (60 if time.monotonic() < self.apuro else 180)
        self.leyendo = True
        pedidos = [] if self.n.prueba else [(c['id'], c['url']) for c in self.cals if c['url']]
        self.n.hilo(self.leer_todos, pedidos, luego=self.leidos)

    def leer_todos(self, pedidos):
        r = [None] * len(pedidos)

        def uno(k, i, url):
            try:
                r[k] = (i, url, bajar(url), '')
            except Exception as x:  # nunca el mensaje ni el rastro: traen la dirección
                r[k] = (i, url, None, type(x).__name__)

        hilos = [threading.Thread(target=uno, args=(k,) + p, daemon=True) for k, p in enumerate(pedidos)]
        for h in hilos:
            h.start()
        for h in hilos:
            h.join()
        return r

    def leidos(self, resultados):
        self.leyendo = False
        falla = False
        # sin candado: esto corre en el hilo de GTK y el candado puede estar esperando que se abra el llavero
        for i, url, t, problema in filter(None, resultados):
            c = next((x for x in self.cals if x['id'] == i and x['url'] == url), None)
            if not c:
                continue
            if t is None:
                falla = True
                c['estado'] = 'no se pudo leer' if c['texto'] is None else 'sin actualizar'
                self.n.registro('Calendario %s: %s' % (c['nombre'], problema))
            else:
                c['texto'], c['estado'] = t, 'conectado'
        # si mientras tanto se cambió una dirección, `proxima` ya quedó en 0 y se vuelve a leer
        if falla and self.proxima:
            self.proxima = time.monotonic() + 60
        self.avisar()
        self.mandar_agenda()

    def apurar(self):
        """Para quien abre un evento nuevo (la op `evento`)."""
        self.apuro, self.proxima = time.monotonic() + 360, time.monotonic() + 60

    # ---- interfaz
    def listo(self, *a):
        self.lista = True
        self.n.hilo(self.arrancar)
        if self.cargado:
            self.mandar_agenda()

    def op_cal(self, m):
        nombre, url = texto(m, 'nombre'), texto(m, 'url')
        if not nombre:
            return self.error(T('Ponele un nombre al calendario.'))
        if url and not valida(url):
            return self.error(NO_ES)
        self.n.hilo(self.guardar, int(texto(m, 'id')), nombre, url)

    def op_calborrar(self, m):
        self.n.hilo(self.borrar, int(texto(m, 'id')))

    def op_sinc(self, m):
        self.proxima = 0


def iniciar(n):
    c = Calendarios(n)
    n.ops.update(cal=c.op_cal, calborrar=c.op_calborrar, sinc=c.op_sinc)
    n.compartido['apurar_calendarios'] = c.apurar
    n.al('listo', c.listo)
    n.al('segundo', c.pulso)
    return c
