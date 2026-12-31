"""Lo fijado de un juego acompaña a su ventana (como en Mesas.cs): se oculta si el juego se minimiza o queda tapado, y se mueve con él.

En Wayland solo se ven las ventanas de XWayland: una ventana nativa encima del juego no se nota.
"""
import time

LENTO, RAPIDO = 250, 30


# ---- cuentas: los rectángulos son (x, y, ancho, alto)
def sirve(r):
    """Al minimizar y volver, algunos juegos pasan un instante por medidas que no son."""
    return bool(r) and r[0] > -30000 and r[1] > -30000 and r[2] >= 400 and r[3] >= 300


def _eje(d, antes, ahora):
    return 0 if antes <= 0 or ahora <= 0 else round(d / antes * ahora)


def paso(r, a, b):
    """Adónde va algo que estaba en `r` cuando la ventana del juego pasa de `a` a `b`."""
    if not (a[0] <= r[0] + r[2] // 2 < a[0] + a[2] and a[1] <= r[1] + r[3] // 2 < a[1] + a[3]):
        return r[0], r[1]
    if a[2:] == b[2:]:
        return r[0] + b[0] - a[0], r[1] + b[1] - a[1]
    return (_eje(r[0] - a[0], a[2] - r[2], b[2] - r[2]) + b[0], _eje(r[1] - a[1], a[3] - r[3], b[3] - r[3]) + b[1])


def tapa(r, g):
    """Si `r` cubre casi todo `g`."""
    w, h = min(g[0] + g[2], r[0] + r[2]) - max(g[0], r[0]), min(g[1] + g[3], r[1] + r[3]) - max(g[1], r[1])
    return w > 0 and h > 0 and w * h >= g[2] * g[3] * .9


class Memoria:
    """Se calcula siempre desde donde lo dejó la persona, así al volver al tamaño de antes queda exacto."""

    def __init__(self):
        self.lugares = {}

    def mover(self, clave, r, a, b):
        l = self.lugares.get(clave)
        if not l or l['puesto'][2:] != r[2:] or abs(l['puesto'][0] - r[0]) > 2 or abs(l['puesto'][1] - r[1]) > 2:
            l = self.lugares[clave] = {'de': r, 'marco': a}
        x, y = paso(l['de'], l['marco'], b)
        l['puesto'] = (x, y, r[2], r[3])
        return x, y


class Marco:
    """El rectángulo del juego. Mover se sigue al instante; un tamaño nuevo, recién cuando queda quieto."""

    def __init__(self):
        self.r, self.otro, self.desde, self.tapada = None, None, 0, 0

    def cambia(self, b, ahora):
        """(antes, después) si hay que acompañar; si no, None."""
        a = self.r
        if not sirve(b) or a == b:
            return None
        if a is None:
            self.r = b
            return None
        if a[2:] != b[2:]:
            if self.otro != b:
                self.otro, self.desde = b, ahora
            if ahora - self.desde < .35:
                return None
        self.r = b
        return a, b

    def a_la_vista(self, estado):
        """Un instante tapado, como al cambiar de ventana, no cuenta."""
        if estado is None or not (estado['oculta'] or estado['tapada']):
            self.tapada = 0
            return True
        self.tapada += 1
        return not estado['oculta'] and self.tapada < 2


# ---- con ventanas
def iniciar(n):
    from gi.repository import GLib
    from . import fijadas, juego
    marcos, memoria = {}, Memoria()
    est = {'reloj': 0, 'movida': 0}

    def partidas():
        return n.compartido.get('partidas', list)()

    def tick():
        est['reloj'] = 0
        if not any(f.juego for f in fijadas.TODAS):
            return False
        ahora = time.monotonic()
        for j in partidas():
            m = marcos.setdefault(j.clave, Marco())
            if not j.ventana:
                j.ventana = juego.ventana_de(j.datos)
            e = juego.estado_ventana(j.ventana, fijadas.escala_de_pantalla())
            visible = m.a_la_vista(e)
            suyas = [f for f in fijadas.TODAS if f.juego == j.clave]
            if e and not e['oculta']:
                c = m.cambia(e['geo'], ahora)
                if c:
                    est['movida'] = ahora
                    for f in suyas:
                        f.llevar(lambda parte, r, f=f: memoria.mover((f.id, parte), r, *c))
            for f in suyas:
                if visible:
                    f.suelta = False
                    f.reaparecer()
                elif not f.suelta:
                    f.ocultar()
        vivas = {f.id for f in fijadas.TODAS}
        for k in [k for k in memoria.lugares if k[0] not in vivas]:
            del memoria.lugares[k]
        arrancar(RAPIDO if ahora - est['movida'] < .7 else LENTO)
        return False

    def arrancar(ms=LENTO):
        if not est['reloj']:
            est['reloj'] = GLib.timeout_add(ms, lambda: (n._proteger(tick), False)[1])

    def cierra(j):
        marcos.pop(j.clave, None)

    n.al('segundo', lambda *_: arrancar() if any(f.juego for f in fijadas.TODAS) else None)
    n.al('partida_cierra', cierra)
    n.compartido['marco_del_juego'] = lambda clave: marcos[clave].r if clave in marcos else None
