"""Memoria y procesador en uso, y los programas que más ocupan. Todo sale de /proc y queda en esta PC."""
import os
import time

from .idiomas import T
from .servicios_comun import Estado

VISORES = ('WebKitWebProcess', 'WebKitNetworkProcess', 'WebKitGPUProcess', 'bwrap', 'xdg-dbus-proxy')
DEL_SISTEMA = ('systemd', 'gnome-shell', 'Xorg', 'Xwayland', 'pipewire', 'wireplumber', 'pipewire-pulse', 'dbus-daemon', 'dbus-broker')


def mensaje(meminfo):
    """El mensaje `ram` (GB y porcentaje), o None si no se entiende."""
    v = {}
    for renglon in meminfo.splitlines():
        clave, _, resto = renglon.partition(':')
        partes = resto.split()
        if partes and partes[0].isdigit():
            v[clave] = int(partes[0])
    total, libre = v.get('MemTotal'), v.get('MemAvailable')
    if not total or libre is None:
        return None
    return {'op': 'ram', 'usada': (total - libre) / 1048576, 'total': total / 1048576, 'uso': int((total - libre) * 100 / total)}


def bateria(raiz='/sys/class/power_supply'):
    """(porcentaje, cargando, segundos que quedan o -1) de la primera batería de la PC; None si no tiene."""
    try:
        nombres = sorted(os.listdir(raiz))
    except OSError:
        return None
    for d in nombres:
        v = {}
        for k in ('type', 'scope', 'capacity', 'status', 'energy_now', 'power_now', 'charge_now', 'current_now'):
            try:
                with open(os.path.join(raiz, d, k)) as f:
                    v[k] = f.read().strip()
            except OSError:
                pass
        if v.get('type') != 'Battery' or v.get('scope') == 'Device' or not v.get('capacity', '').isdigit():
            continue  # la de un mouse o unos auriculares no cuenta
        carga, faltan = v.get('status') in ('Charging', 'Full', 'Not charging'), -1
        for hay, gasta in (('energy_now', 'power_now'), ('charge_now', 'current_now')):
            if not carga and v.get(hay, '').isdigit() and v.get(gasta, '').isdigit() and int(v[gasta]) > 0:
                faltan = int(v[hay]) * 3600 // int(v[gasta])
                break
        return min(100, int(v['capacity'])), carga, faltan
    return None


def mensaje_bateria(b):
    n, carga, faltan = b
    d = '%s: %d %%' % (T('Batería'), n)
    if carga:
        d += ', ' + T('cargada' if n >= 99 else 'cargando')
    elif faltan > 0:
        d += ', ' + T('quedan {0} h {1} min').format(faltan // 3600, faltan // 60 % 60)
    return {'op': 'bateria', 'n': n, 'carga': carga, 'dice': d}


def tiempos(stat):
    """(quieto, todo) del procesador, del primer renglón de /proc/stat."""
    v = [int(x) for x in stat.split('\n', 1)[0].split()[1:9]]
    return v[3] + v[4], sum(v)


def cpu(antes, ahora):
    """Porcentaje entre dos momentos, o -1 si falta el anterior."""
    if not antes or ahora[1] <= antes[1]:
        return -1
    todo, quieto = ahora[1] - antes[1], ahora[0] - antes[0]
    return round(max(0, min(100, 100 * (todo - quieto) / todo)))


def _leer(ruta):
    with open(ruta, encoding='utf-8', errors='replace') as f:
        return f.read()


def lista(raiz='/proc'):
    """{pid: (padre, creado, cpu en tics, bytes, programa)}"""
    r, pagina, yo = {}, os.sysconf('SC_PAGE_SIZE'), os.getpid()
    for d in os.listdir(raiz):
        if not d.isdigit():
            continue
        base = raiz + '/' + d
        try:
            nombre, _, resto = _leer(base + '/stat').partition('(')[2].rpartition(')')
            c, m = resto.split(), _leer(base + '/statm').split()
            bytes_ = max(0, int(m[1]) - int(m[2])) * pagina
            if int(d) == yo:
                nombre = 'Solapita'
            elif os.stat(base).st_uid < 1000:
                nombre = ''
            else:
                try:
                    nombre = os.path.basename(os.readlink(base + '/exe')).replace(' (deleted)', '') or nombre
                except OSError:
                    pass
            r[int(d)] = (int(c[1]), int(c[19]), int(c[11]) + int(c[12]), bytes_, nombre)
        except (OSError, ValueError, IndexError):  # se cerró mientras se miraba
            continue
    return r


def duenio(pid, todos):
    """El visor web cuenta como parte del programa que lo abrió."""
    for _ in range(8):
        p = todos[pid]
        if p[4] not in VISORES or p[0] not in todos or p[0] == pid:
            break
        pid = p[0]
    n = todos[pid][4]
    return '' if n in DEL_SISTEMA or n.startswith('systemd') else n


def sumar(antes, ahora, tics, cuantos, nombre):
    """Dos listas: los que más memoria usan y los que más procesador. `tics` es cuánto pudo trabajar el procesador entero entre las dos listas."""
    suma = {}
    for pid, p in ahora.items():
        u = suma.setdefault(duenio(pid, ahora), [0, 0])
        u[0] += p[3] / 1048576
        v = antes.get(pid)
        if v and v[1] == p[1] and tics > 0:
            u[1] += 100 * max(0, p[2] - v[2]) / tics

    def primeros(orden):
        return [{'n': nombre(k), 'mb': mb, 'cpu': min(100, c)} for k, (mb, c) in sorted(suma.items(), key=orden)[:cuantos]]
    return primeros(lambda x: -x[1][0]), primeros(lambda x: (-x[1][1], -x[1][0]))


def iniciar(n):
    estado, proxima, antes = Estado(n), [0.0], [None, 0.0]
    usos = {'mirando': False, 'lista': None, 'todo': 0, 'cuando': 0.0}
    nombres = {}

    pila = {'dicha': None, 'proxima': 0.0}

    def listo(*a):
        proxima[0] = 0
        pila.update(dicha=None, proxima=0.0)

    def energia(ahora):
        if estado.cerrado or ahora < pila['proxima'] or not estado.visible():
            return
        pila['proxima'] = ahora + 5
        b = bateria()
        m = mensaje_bateria(b) if b else None
        if m and m != pila['dicha']:
            pila['dicha'] = m
            n.mandar(m)

    def pulso(*a):
        ahora = time.monotonic()
        energia(ahora)
        if estado.cerrado or estado.jugando or ahora < proxima[0] or not estado.visible() or not (estado.activo('ram') or estado.activo('cpu')):
            return
        m = mensaje(_leer('/proc/meminfo'))
        if not m:
            proxima[0] = ahora + 2.8
            return
        t = tiempos(_leer('/proc/stat'))
        m['cpu'] = cpu(antes[0] if ahora - antes[1] < 10 else None, t)
        m['monitor'] = T('Abrir el Monitor del sistema')
        antes[:] = [t, ahora]
        proxima[0] = ahora + (2.8 if m['cpu'] >= 0 else .8)  # cada 3 segundos, con margen para el pulso de 1
        n.mandar(m)

    def aprender():
        from gi.repository import Gio
        for a in Gio.AppInfo.get_all():
            e = os.path.basename(a.get_executable() or '')
            if a.should_show() and e not in ('', 'env', 'sh', 'bash', 'flatpak', 'snap', 'python3'):
                nombres.setdefault(os.path.basename(os.path.realpath('/usr/bin/' + e)), a.get_name())
                nombres.setdefault(e, a.get_name())
        nombres.setdefault('Solapita', 'Solapita')

    def mirar():
        if not nombres:
            aprender()
        if not usos['lista'] or time.monotonic() - usos['cuando'] > 10:
            usos['lista'], usos['todo'] = lista(), tiempos(_leer('/proc/stat'))[1]
            time.sleep(.6)
        l, todo = lista(), tiempos(_leer('/proc/stat'))[1]
        r = sumar(usos['lista'], l, todo - usos['todo'], 5, lambda e: nombres.get(e, e) if e else T('Sistema'))
        usos.update(lista=l, todo=todo, cuando=time.monotonic())
        return r

    def mirar_seguro():
        try:
            return mirar()
        finally:
            usos['mirando'] = False

    def pedir(m):  # solo con el desplegable abierto
        if not usos['mirando']:
            usos['mirando'] = True
            n.hilo(mirar_seguro, luego=lambda r: n.mandar({'op': 'usos', 'mem': r[0], 'cpu': r[1]}))

    n.ops['usos'] = pedir
    n.al('listo', listo)
    n.al('segundo', pulso)
