"""Memoria en uso, de /proc/meminfo."""
import time

from .servicios_comun import Estado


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


def iniciar(n):
    estado, proxima = Estado(n), [0.0]

    def listo(*a):
        proxima[0] = 0

    def pulso(*a):
        ahora = time.monotonic()
        if estado.cerrado or estado.jugando or ahora < proxima[0] or not estado.visible() or not estado.activo('ram'):
            return
        proxima[0] = ahora + 2.8  # cada 3 segundos, con margen para el pulso de 1
        with open('/proc/meminfo', encoding='ascii') as f:
            m = mensaje(f.read())
        if m:
            n.mandar(m)

    n.al('listo', listo)
    n.al('segundo', pulso)
