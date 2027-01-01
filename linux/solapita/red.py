"""La red: uso actual, respuesta cada 10 segundos, velocidad cada 6 horas y lo que es normal acá."""
import datetime
import os
import re
import shutil
import socket
import subprocess
import threading
import time
import traceback
import urllib.request

from .idiomas import T, hora
from .servicios_comun import AGENTE, Estado, texto

DESTINOS = ('1.1.1.1', '8.8.8.8')
CLOUDFLARE = 'https://speed.cloudflare.com/'


# ---- cuentas
def mediana(l):
    return sorted(l)[len(l) // 2] if l else 0


def normal(l):
    return sorted(l)[int((len(l) - 1) * .7)] if l else 0


def buenas(m, cuantas):
    return [x for x in m if x >= 0][-cuantas:]


def actual(m):
    return mediana(buenas(m, 5))


def ruido(m):
    b = buenas(m, 12)
    return 0 if len(b) < 2 else sum(abs(x - y) for x, y in zip(b[1:], b)) // (len(b) - 1)


def perdida(m):
    return sum(1 for x in m if x < 0) * 100 // len(m) if m else 0


def evaluar(m, bl, br, ocupada, ult, nb):
    if len(m) >= 12 and perdida(m) >= 10:
        return 'cortes'
    # si la conexión está en uso es normal que responda más lento
    if not ocupada and len(m) >= 6:
        a, r = actual(m), ruido(m)
        if a > max(bl * 2.5, bl + 40) if bl > 0 else a > 200:
            return 'lenta'
        if r > max(br * 3, 30):
            return 'ruido'
    if nb > 0 and ult < nb * .5:
        return 'baja'
    return 'bien'


# ---- placas y contadores
def con_salida(ruta4, ruta6):
    """Las interfaces que tienen ruta por defecto, según /proc/net/route e ipv6_route."""
    s = set()
    for r in ruta4.splitlines()[1:]:
        c = r.split()
        if len(c) > 7 and c[1] == '00000000' and c[7] == '00000000' and int(c[3], 16) & 1:
            s.add(c[0])
    for r in ruta6.splitlines():
        c = r.split()
        if len(c) > 9 and c[0] == '0' * 32 and c[1] == '00' and c[9] != 'lo' and int(c[8], 16) & 0x201 == 1:
            s.add(c[9])
    return s


def contadores(dev, placas):
    """Bytes recibidos y enviados por las placas, según /proc/net/dev."""
    b = u = 0
    for r in dev.splitlines():
        nombre, dos, resto = r.partition(':')
        c = resto.split()
        if dos and nombre.strip() in placas and len(c) > 8:
            b, u = b + int(c[0]), u + int(c[8])
    return b, u


def _leer(ruta):
    try:
        with open(ruta, encoding='ascii') as f:
            return f.read()
    except (OSError, UnicodeDecodeError):
        return ''


def mirar_placas():
    """(placas, megas del enlace, hay alguna por cable)."""
    placas, enlace, fijo = set(), 0, False
    for i in con_salida(_leer('/proc/net/route'), _leer('/proc/net/ipv6_route')):
        base = '/sys/class/net/' + i
        if _leer(base + '/type').strip() == '65534' or _leer(base + '/operstate').strip() == 'down':  # túneles
            continue
        placas.add(i)
        v = _leer(base + '/speed').strip()  # el wifi no lo informa
        enlace = max(enlace, int(v) if v.isdigit() else 0)
        fijo = fijo or not (os.path.exists(base + '/wireless') or os.path.exists(base + '/phy80211'))
    return placas, enlace, fijo


def nombre_wifi():
    """La red wifi conectada, según NetworkManager. Vacío si no se sabe."""
    try:
        from gi.repository import Gio, GLib
        b = Gio.bus_get_sync(Gio.BusType.SYSTEM, None)
        nm = 'org.freedesktop.NetworkManager'

        def propiedad(ruta, interfaz, cual):
            r = b.call_sync(nm, ruta, 'org.freedesktop.DBus.Properties', 'Get', GLib.Variant('(ss)', (interfaz, cual)),
                            None, Gio.DBusCallFlags.NONE, 2000, None)
            return r.unpack()[0]

        for c in propiedad('/org/freedesktop/NetworkManager', nm, 'ActiveConnections'):
            if propiedad(c, nm + '.Connection.Active', 'Type') == '802-11-wireless':
                punto = propiedad(c, nm + '.Connection.Active', 'SpecificObject')
                if punto and punto != '/':
                    return bytes(propiedad(punto, nm + '.AccessPoint', 'Ssid')).decode('utf-8', 'replace')
    except Exception:  # sin NetworkManager no hay nombre, y la barra sigue igual
        pass
    return ''


# ---- respuesta
def tiempo_de_ping(salida):
    m = re.search(r'time[=<]([\d.]+) ms', salida)
    return round(float(m.group(1))) if m else -1


def ping(ip):
    """Milisegundos, -1 si no contesta, None si no hay `ping` en el sistema."""
    try:
        r = subprocess.run(['ping', '-n', '-c', '1', '-W', '2', ip], capture_output=True, text=True, timeout=4,
                           env=dict(os.environ, LC_ALL='C'))
    except FileNotFoundError:
        return None
    except subprocess.TimeoutExpired:
        return -1
    return tiempo_de_ping(r.stdout) if r.returncode == 0 else -1


def tcp(ip):
    t0 = time.monotonic()
    try:
        with socket.create_connection((ip, 443), timeout=2.5):
            return round((time.monotonic() - t0) * 1000)
    except OSError:
        return -1


def probar():
    """(hay respuesta, muestra a anotar). Solo se anota la latencia contra 1.1.1.1, como en Windows."""
    for ip in DESTINOS:
        t = ping(ip)
        if t is None:
            t = tcp(DESTINOS[0])
            return t >= 0, t
        if t >= 0:
            return True, t if ip == DESTINOS[0] else -1
    return tcp(DESTINOS[0]) >= 0, -1


def resuelve():
    ok = []

    def corre():
        try:
            socket.getaddrinfo('www.google.com', 443)
            ok.append(1)
        except OSError:
            pass
    h = threading.Thread(target=corre, daemon=True)
    h.start()
    h.join(6)
    return bool(ok)


# ---- velocidad
def caudal(subir):
    """Megas por segundo contra el medidor público de Cloudflare: 4 conexiones, 4 segundos, el primero no cuenta."""
    total, mal, fin, candado, bulto = [0], [0], threading.Event(), threading.Lock(), bytes(250000)

    def sumar(cuenta, n):
        with candado:
            cuenta[0] += n

    def conexion():
        while not fin.is_set() and mal[0] < 4:
            try:
                q = urllib.request.Request(CLOUDFLARE + ('__up' if subir else '__down?bytes=25000000'),
                                           data=bulto if subir else None, headers={'User-Agent': AGENTE})
                with urllib.request.urlopen(q, timeout=4) as r:
                    if subir:
                        r.read()
                        sumar(total, len(bulto))
                    else:
                        while not fin.is_set():
                            z = r.read1(65536)
                            if not z:
                                break
                            sumar(total, len(z))
            except Exception:
                sumar(mal, 1)

    hilos = [threading.Thread(target=conexion, daemon=True) for _ in range(4)]
    for h in hilos:
        h.start()
    time.sleep(1)
    desde, t0 = total[0], time.monotonic()
    time.sleep(2.9)
    hasta, t1 = total[0], time.monotonic()
    fin.set()
    limite = time.monotonic() + 2
    for h in hilos:
        h.join(max(0, limite - time.monotonic()))
    return 0 if mal[0] >= 4 else (hasta - desde) * 8 / 1e6 / (t1 - t0)


def recordada(g):
    """Lo que la barra aprendió de esta conexión."""
    m = {'ms': [], 'ruido': [], 'baja': [], 'sube': [], 'enlace': 0, 'cuando': '', 'ultima': 0}
    if isinstance(g, dict):
        m.update({k: v for k, v in g.items() if k in m and isinstance(v, type(m[k]) if k not in ('enlace', 'ultima') else (int, float))})
    return m


REPASOS = 600, 3600, 10800


class Red:
    def __init__(self, n):
        self.n, self.estado = n, Estado(n)
        self.memoria = recordada(n.leer('red.json'))
        self.muestras, self.limpias, self.fallas, self.repite = [], 0, 0, 0
        self.bajo = self.subio = 0
        self.medida = None
        self.uso_b = self.uso_s = 0.0
        self.probando = self.midiendo = self.dns_mal = False
        self.proxima_red = self.proximo_dns = self.proximas_placas = 0.0
        self.placas, self.enlace, self.fijo, self.nombre = set(), 0, False, ''
        self.inicio = time.time()
        self.hubo_red = self.corte_avisado = False
        self.corte_desde = self.corte_gracia = 0.0
        # reiniciar el programa no adelanta la próxima medición de velocidad
        u = self.memoria['ultima']
        self.no_midio = False
        self.proxima_medida = u + (3600 if self.floja() else 21600) if u > 0 else self.inicio + 21600 if self.memoria['baja'] else self.inicio

    def pulso(self, *a):
        e = self.estado
        if e.cerrado or e.jugando or not (e.activo('red') or e.activo('corte')):
            return
        ahora = time.time()
        s = ahora - self.medida if self.medida else 0
        if self.medida and 0 <= s < 1.8:
            return
        if ahora >= self.proximas_placas:
            self.proximas_placas = ahora + 10
            self.placas, self.enlace, self.fijo = mirar_placas()
            if self.placas and not self.fijo:
                self.n.hilo(nombre_wifi, luego=self.con_nombre)
        b, u = contadores(_leer('/proc/net/dev'), self.placas)
        sirve = 0 < s < 20 and b >= self.bajo and u >= self.subio
        vb, vu = ((b - self.bajo) / s, (u - self.subio) / s) if sirve else (0, 0)
        self.bajo, self.subio, self.medida = b, u, ahora
        self.uso_b, self.uso_s = vb, vu
        if self.fijo and self.enlace > self.memoria['enlace']:
            self.memoria['enlace'] = self.enlace
        hay = bool(self.placas)
        if not hay and self.fallas < 2:  # al volver el cable o el wifi, primero se confirma que haya internet
            self.fallas, self.proxima_red = 2, ahora
        if hay and ahora >= self.proxima_red and not self.midiendo:
            self.midiendo = True
            self.n.hilo(self.probar_en_hilo, ahora >= self.proximo_dns, luego=self.probado)
        # una medición corta cada 6 horas, solo si nadie está usando la conexión
        if (e.activo('red') and hay and self.fallas == 0 and not self.probando and ahora >= self.proxima_medida and ahora - self.inicio > 180
                and vb < 300000 and vu < 300000):
            self.medir()
        m = self.mensaje(vb, vu, hay)
        self.mirar_corte(m['estado'], ahora, s)
        if e.visible():
            self.n.mandar(m)

    def mirar_corte(self, estado, ahora, paso):
        """Un aviso cuando se corta y otro al volver. No cuenta el arranque ni el despertar, que tardan en conectarse."""
        cable = estado == 'cable'
        if paso > 20:
            self.corte_gracia = ahora + 30
            if not self.corte_avisado:
                self.corte_desde = 0.0
        if not cable and estado != 'internet':
            self.hubo_red, desde, avisado = True, self.corte_desde, self.corte_avisado
            self.corte_desde, self.corte_avisado = 0.0, False
            if desde and self.floja():  # volvió la conexión, quizás reiniciaron el módem: se mide de nuevo
                self.proxima_medida, self.repite = ahora + 120, 0
            if avisado:
                m = round((ahora - desde) / 60)
                self.avisar_corte(T('Volvió internet'), T('Fue menos de un minuto') if m < 1 else
                                  T('Estuviste 1 minuto sin conexión') if m == 1 else
                                  T('Estuviste {0} minutos sin conexión').format(m))
            return
        if not self.hubo_red or ahora < self.corte_gracia or self.corte_avisado:
            return
        self.corte_desde = self.corte_desde or ahora
        if cable and ahora - self.corte_desde < 6:
            return
        self.corte_avisado = True
        self.avisar_corte(T('Te quedaste sin conexión') if cable else T('Te quedaste sin internet'),
                          T('Revisá el cable o el wifi') if cable else T('Hay red, pero internet no responde'),
                          T('Ver red'), lambda *_: self.op_red({}))

    def avisar_corte(self, titulo, detalle, boton=None, accion=None):
        f = self.n.compartido.get('notificar')
        if f and self.estado.activo('corte'):
            f(titulo, detalle, boton, accion, clave='corte')

    def floja(self):
        return any(len(v) >= 3 and v[-1] < normal(v) * .5 for v in (self.memoria['baja'], self.memoria['sube']))

    def con_nombre(self, s):
        self.nombre = s

    def mensaje(self, vb, vu, hay):
        m, muestras = self.memoria, self.muestras
        bl, br = mediana(m['ms']), mediana(m['ruido'])
        nb, ult = normal(m['baja']), m['baja'][-1] if m['baja'] else 0
        ocupada = self.probando or vb * 8 / 1e6 > max(5, nb * .3) or vu * 8 / 1e6 > max(3, normal(m['sube']) * .3)
        base = 0 if len(m['ms']) < 6 else bl
        wifi = hay and not self.fijo
        e = ('cable' if not hay else 'internet' if self.fallas > 1 else 'dns' if self.dns_mal
             else 'cablelento' if self.fijo and 0 < self.enlace < m['enlace'] * .5
             else evaluar(muestras, base, br, ocupada, ult, 0 if len(m['baja']) < 3 else nb))
        return {'op': 'red', 'estado': e, 'baja': vb, 'sube': vu, 'ms': actual(muestras), 'base': base,
                'ruido': ruido(muestras), 'ruidoBase': br, 'perdida': perdida(muestras), 'vd': ult,
                'vu': m['sube'][-1] if m['sube'] else 0, 'vb': 0 if len(m['baja']) < 2 else nb,
                'vbs': 0 if len(m['sube']) < 2 else normal(m['sube']), 'wifi': wifi, 'nombre': self.nombre if wifi else '',
                'enlace': self.enlace, 'probando': self.probando, 'fallo': self.no_midio, 'cuando': m['cuando']}

    def probar_en_hilo(self, con_dns):
        try:
            hay, t = probar()
            return hay, t, resuelve() if con_dns and hay else None
        except Exception:
            self.n.registro(traceback.format_exc())
            return None

    def probado(self, r):
        self.midiendo = False
        if r:
            hay, t, dns = r
            self.fallas = 0 if hay else self.fallas + 1
            self.anotar(t)
            if dns is not None:
                self.dns_mal = not dns
                self.proximo_dns = time.time() + (10 if self.dns_mal else 45)
        self.proxima_red = time.time() + (3 if self.fallas else 10)

    def anotar(self, t):
        if self.probando:  # la propia medición altera la respuesta
            return
        self.muestras.append(t)
        del self.muestras[:-30]
        uso = self.uso_b > 600000 or self.uso_s > 300000
        self.limpias = 0 if t < 0 or uso else self.limpias + 1
        if self.limpias < 30:
            return
        self.limpias = 0
        for clave, v in (('ms', mediana(buenas(self.muestras, 30))), ('ruido', ruido(self.muestras))):
            self.memoria[clave].append(v)
            del self.memoria[clave][:-288]
        self.n.escribir('red.json', self.memoria)

    def medir(self):
        if self.probando or self.n.prueba or not self.estado.activo('red'):
            return
        self.probando = True
        self.n.hilo(self.medir_en_hilo, luego=self.medido)

    def medir_en_hilo(self):
        try:
            b = caudal(False)
            return b, caudal(True) if b > 0 else 0
        except Exception:
            self.n.registro(traceback.format_exc())
            return 0, 0

    def medido(self, r):
        b, s = r
        self.probando = False
        ahora, m = time.time(), self.memoria
        if b > 0:
            m['baja'].append(round(b, 1))
            if s > 0:
                m['sube'].append(round(s, 1))
            del m['baja'][:-40]
            del m['sube'][:-40]
            d = datetime.datetime.now()
            m['cuando'], m['ultima'] = '%d/%d %s' % (d.day, d.month, hora(d)), ahora
            self.n.escribir('red.json', m)
        # si salió baja se confirma a los 10 minutos, y después cada vez más espaciado: así se nota cuando se arregla
        self.no_midio = b <= 0
        espera = 3600
        if b > 0:
            espera = 21600
            if not self.floja():
                self.repite = 0
            elif self.repite < len(REPASOS):
                espera = REPASOS[self.repite]
                self.repite += 1
        self.proxima_medida = ahora + espera

    def op_red(self, m):
        if texto(m, 'm') == 'medir':
            return self.medir()
        if not shutil.which('gnome-control-center'):
            return self.n.registro('no está gnome-control-center')
        if self.n.prueba:
            return self.n.registro('abriría los ajustes de red')
        # los ajustes del sistema no tienen que heredar el X11 forzado de la barra
        env = {k: v for k, v in os.environ.items() if k != 'GDK_BACKEND'}
        subprocess.Popen(['gnome-control-center', 'network'], env=env, stdout=subprocess.DEVNULL,
                         stderr=subprocess.DEVNULL, start_new_session=True)


def iniciar(n):
    r = Red(n)
    n.ops['red'] = r.op_red
    n.al('segundo', r.pulso)
    return r
