"""Lo que comparten los servicios: cuándo vale la pena consultar algo y cómo pedir por https."""
import urllib.request

AGENTE = 'Solapita'
# opciones que se separaron de otra: hasta que la persona las toque, valen lo que valía la vieja
ANTES = {'cpu': 'ram', 'corte': 'red'}


def texto(m, clave):
    v = m.get(clave)
    return '' if v is None else str(v)


class Estado:
    """Mientras se juega no se consulta nada, y lo que solo se ve en la barra espera a que esté a la vista."""

    def __init__(self, n):
        self.n, self.jugando, self.cerrado = n, False, False
        n.al('juego', self._juego)
        n.al('cerrar', self._cerrar)

    def _juego(self, j=None):
        self.jugando = bool(j)

    def _cerrar(self, *a):
        self.cerrado = True

    def activo(self, clave):
        g = self.n.leer('general.json', {})
        return bool(g.get(clave, g.get(ANTES.get(clave), True))) if isinstance(g, dict) else True

    def visible(self):
        ver = getattr(getattr(self.n.compartido.get('ventana'), 'gtk', None), 'get_visible', None)
        return bool(ver()) if ver else True


def pedir(url, espera=15, limite=8_000_000, abridor=None):
    q = urllib.request.Request(url, headers={'User-Agent': AGENTE})
    with (abridor.open if abridor else urllib.request.urlopen)(q, timeout=espera) as r:
        b = r.read(limite + 1)
    if len(b) > limite:
        raise ValueError('respuesta demasiado grande')
    return b
