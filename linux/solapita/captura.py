"""Captura por el portal de escritorio (o directa en X11), achicado y recorte (como Juego.cs y Recorte.cs).

gi se importa adentro de las funciones: lo de arriba se puede probar sin GTK.
"""
import base64
import os
import secrets
import stat
import time
from urllib.parse import unquote, urlparse

from solapita.idiomas import T

PORTAL = 'org.freedesktop.portal.Desktop'


# ---- lógica pura ----
def medidas(ancho, alto, maximo):
    e = min(1, maximo / ancho)
    return max(1, int(ancho * e)), max(1, int(alto * e))


def es_negra(pixeles, ancho, alto, paso_fila, canales):
    luz = 0
    for i in range(1, 12):
        for k in range(1, 12):
            p = (alto * k // 12) * paso_fila + (ancho * i // 12) * canales
            luz = max(luz, sum(pixeles[p:p + 3]))
    return luz < 12


def camino_pedido(nombre_unico, token):
    """El objeto Request del portal se puede saber de antemano: así se escucha antes de llamar."""
    return '/org/freedesktop/portal/desktop/request/%s/%s' % (nombre_unico.lstrip(':').replace('.', '_'), token)


def es_nuestro(ruta, desde):
    """Solo se borra un archivo común, nuestro y escrito después de pedir la captura."""
    try:
        s = os.lstat(ruta)
    except OSError:
        return False
    mio = not hasattr(os, 'getuid') or s.st_uid == os.getuid()
    return stat.S_ISREG(s.st_mode) and mio and s.st_mtime >= desde - 1 and ruta.lower().endswith(('.png', '.jpg', '.jpeg'))


def recorte_principal(ancho, alto, monitores, principal):
    """La parte de la imagen que es la pantalla principal; None si no hace falta recortar."""
    if len(monitores) < 2:
        return None
    x0, y0 = min(m[0] for m in monitores), min(m[1] for m in monitores)
    total_a = max(m[0] + m[2] for m in monitores) - x0
    total_h = max(m[1] + m[3] for m in monitores) - y0
    ex, ey = ancho / total_a, alto / total_h
    if abs(ex - ey) > .02 * ex:  # no coincide con lo que sabemos de las pantallas: se deja entera
        return None
    x, y, a, h = monitores[principal]
    return int((x - x0) * ex), int((y - y0) * ey), int(a * ex), int(h * ey)


# ---- imágenes ----
def jpg(pb, maximo, calidad):
    from gi.repository import GdkPixbuf
    a, h = medidas(pb.get_width(), pb.get_height(), maximo)
    if a != pb.get_width():
        pb = pb.scale_simple(a, h, GdkPixbuf.InterpType.HYPER)
    bien, b = pb.save_to_bufferv('jpeg', ['quality'], [str(calidad)])
    return bytes(b) if bien else None


def png(pb):
    bien, b = pb.save_to_bufferv('png', [], [])
    return bytes(b) if bien else None


def de_bytes(b):
    from gi.repository import GdkPixbuf
    cargador = GdkPixbuf.PixbufLoader()
    cargador.write(b)
    cargador.close()
    return cargador.get_pixbuf()


def data_uri(b, tipo='jpeg'):
    return 'data:image/%s;base64,%s' % (tipo, base64.b64encode(b).decode())


def negra(pb):
    return es_negra(pb.get_pixels(), pb.get_width(), pb.get_height(), pb.get_rowstride(), pb.get_n_channels())


def _portapapeles(n):
    from gi.repository import Gdk, Gtk
    n.compartido['copia_propia'] = time.time() + 2
    return Gtk.Clipboard.get(Gdk.SELECTION_CLIPBOARD)


def copiar_imagen(n, pb):
    _portapapeles(n).set_image(pb)


def copiar_texto(n, t):
    _portapapeles(n).set_text(t, -1)


# ---- sacar la captura ----
def portal(n, listo, interactiva=False):
    """listo(pixbuf o None, respuesta del portal: 0 bien, 1 cancelada, 2 falló)."""
    from gi.repository import GdkPixbuf, Gio, GLib
    bus = Gio.bus_get_sync(Gio.BusType.SESSION, None)
    token = 'solapita_' + secrets.token_hex(8)
    desde = time.time()
    estado = {'subs': [], 'reloj': 0, 'hecho': False}

    def terminar(pb, codigo):
        if estado['hecho']:
            return
        estado['hecho'] = True
        for s in estado['subs']:
            bus.signal_unsubscribe(s)
        if estado['reloj']:
            GLib.source_remove(estado['reloj'])
        n._proteger(listo, pb, codigo)

    def respondio(_con, _quien, _camino, _interfaz, _senal, params, *_):
        codigo, res = params.unpack()
        pb = None
        if codigo == 0:
            u = urlparse(res.get('uri', ''))
            if u.scheme == 'file':
                ruta = unquote(u.path)
                try:
                    pb = GdkPixbuf.Pixbuf.new_from_file(ruta)
                except GLib.Error as x:
                    n.registro('captura: %s' % x.message)
                if es_nuestro(ruta, desde):
                    try:
                        os.unlink(ruta)
                    except OSError:
                        pass
        terminar(pb, codigo if codigo else (0 if pb else 2))

    def escuchar(camino):
        estado['subs'].append(bus.signal_subscribe(PORTAL, 'org.freedesktop.portal.Request', 'Response', camino, None,
                                                   Gio.DBusSignalFlags.NONE, respondio))

    esperado = camino_pedido(bus.get_unique_name(), token)
    escuchar(esperado)  # antes de llamar, para no perder la respuesta

    def llamada(_b, res, *_):
        try:
            camino = bus.call_finish(res).unpack()[0]
        except GLib.Error as x:
            n.registro('captura: %s' % x.message)
            return terminar(None, 2)
        if camino != esperado and not estado['hecho']:  # portales viejos devuelven otro
            escuchar(camino)

    def vencio():
        estado['reloj'] = 0
        terminar(None, 2)
        return False

    estado['reloj'] = GLib.timeout_add_seconds(120 if interactiva else 20, vencio)
    opciones = {'handle_token': GLib.Variant('s', token), 'interactive': GLib.Variant('b', interactiva),
                'modal': GLib.Variant('b', interactiva)}
    bus.call(PORTAL, '/org/freedesktop/portal/desktop', 'org.freedesktop.portal.Screenshot', 'Screenshot',
             GLib.Variant('(sa{sv})', ('', opciones)), GLib.VariantType('(o)'), Gio.DBusCallFlags.NONE, -1, None, llamada)


def _monitores():
    from gi.repository import Gdk
    d = Gdk.Display.get_default()
    l, principal = [], 0
    for i in range(d.get_n_monitors()):
        m = d.get_monitor(i)
        g = m.get_geometry()
        l.append((g.x, g.y, g.width, g.height))
        if m.is_primary():
            principal = i
    return l, principal


def _x11(ventana):
    """En una sesión X11 se puede mirar directo la zona de la ventana del juego (o la pantalla principal)."""
    from gi.repository import Gdk
    raiz = Gdk.get_default_root_window()
    geo = None
    if ventana:
        from . import juego
        a = juego.ventana_activa()
        if a and a['ventana'] == ventana:
            e = raiz.get_scale_factor()
            geo = tuple(v // e for v in a['geo'])
    if not geo:
        l, p = _monitores()
        geo = l[p]
    x, y = max(0, geo[0]), max(0, geo[1])
    a = min(geo[2], raiz.get_width() - x)
    h = min(geo[3], raiz.get_height() - y)
    return Gdk.pixbuf_get_from_window(raiz, x, y, a, h) if a > 0 and h > 0 else None


def capturar(n, listo, ventana=None):
    """listo(pixbuf o None, motivo para mostrar o '')."""
    if n.prueba:
        return listo(None, '')
    if os.environ.get('XDG_SESSION_TYPE') == 'x11':
        try:
            pb = _x11(ventana)
        except Exception as x:  # sigue por el portal
            n.registro('captura directa: %r' % x)
            pb = None
        if pb is not None:
            return listo(pb, '')

    def llego(pb, codigo, interactiva=False):
        if pb is None and codigo == 2 and not interactiva:  # algunos escritorios solo dejan elegir a mano
            return portal(n, lambda p, c: llego(p, c, True), True)
        if pb is None:
            return listo(None, T('No diste permiso para capturar.') if codigo == 1 else T('No pude sacar la captura.'))
        l, p = _monitores()
        r = None if interactiva else recorte_principal(pb.get_width(), pb.get_height(), l, p)
        listo(pb.new_subpixbuf(*r).copy() if r else pb, '')

    try:
        portal(n, llego)
    except Exception as x:  # sin bus de sesión o sin portal: el chat se abre igual, sin captura
        n.registro('captura: %r' % x)
        listo(None, T('No pude sacar la captura.'))


# ---- recorte ----
class Recorte:
    """La pantalla congelada: se elige una parte con el mouse y qué hacer con ella."""

    def __init__(self, n, foto, con_ia, listo, al_cerrar, zona=None):
        from gi.repository import Gdk, GLib, Gtk
        self.foto, self.listo, self.al_cerrar = foto, listo, al_cerrar
        self.solo_zona = zona  # solo se quiere saber dónde: zona(x, y, ancho, alto) en proporción
        self.desde = None
        self.zona = None
        self.win = Gtk.Window(title='Solapita, recorte')
        self.win.set_decorated(False)
        self.win.set_keep_above(True)
        self.win.set_skip_taskbar_hint(True)
        capa = Gtk.Overlay()
        self.lienzo = Gtk.DrawingArea()
        self.lienzo.add_events(Gdk.EventMask.BUTTON_PRESS_MASK | Gdk.EventMask.BUTTON_RELEASE_MASK | Gdk.EventMask.POINTER_MOTION_MASK)
        capa.add(self.lienzo)
        self.pista = Gtk.Label(label=T('Elegí una parte con el mouse. Clic derecho o Esc para salir'))
        self.pista.set_halign(Gtk.Align.CENTER)
        self.pista.set_valign(Gtk.Align.START)
        self.pista.set_margin_top(26)
        self.pista.get_style_context().add_class('solapita-fija')
        capa.add_overlay(self.pista)
        self.botones = Gtk.Box(spacing=2)
        self.botones.set_halign(Gtk.Align.START)
        self.botones.set_valign(Gtk.Align.START)
        self.botones.get_style_context().add_class('solapita-fija')
        for que in ('Fijar', 'Copiar', 'Preguntar', '×') if con_ia else ('Fijar', 'Copiar', '×'):
            b = Gtk.Button(label=T(que))
            b.connect('clicked', self._elegido, que)
            self.botones.pack_start(b, False, False, 0)
        self.botones.show_all()
        self.botones.set_no_show_all(True)
        self.botones.hide()
        capa.add_overlay(self.botones)
        self.win.add(capa)
        self.lienzo.connect('draw', self._dibujar)
        self.lienzo.connect('button-press-event', self._apreta)
        self.lienzo.connect('motion-notify-event', self._arrastra)
        self.lienzo.connect('button-release-event', self._suelta)
        self.win.connect('key-press-event', lambda _w, e: e.keyval == Gdk.KEY_Escape and self.cerrar())
        self.win.connect('destroy', self._destruido)
        self.reloj = GLib.timeout_add_seconds(60, self._vence)
        self.win.fullscreen()
        self.win.show_all()
        self.win.present()

    def _vence(self):
        self.reloj = 0
        self.cerrar()
        return False

    def _destruido(self, *_):
        from gi.repository import GLib
        if self.reloj:
            GLib.source_remove(self.reloj)
        self.al_cerrar()

    def cerrar(self):
        self.win.destroy()
        return True

    def _escala(self):
        r = self.lienzo.get_allocation()
        return r.width / self.foto.get_width(), r.height / self.foto.get_height()

    def _dibujar(self, _w, cr):
        from gi.repository import Gdk

        def pintar():
            cr.save()
            cr.scale(*self._escala())
            Gdk.cairo_set_source_pixbuf(cr, self.foto, 0, 0)
            cr.paint()
            cr.restore()

        pintar()
        cr.set_source_rgba(0, 0, 0, .47)
        cr.paint()
        if self.zona and self.zona[2] > 1 and self.zona[3] > 1:
            cr.save()
            cr.rectangle(*self.zona)
            cr.clip()
            pintar()
            cr.restore()
            cr.set_source_rgb(.4, .76, .73)
            cr.set_line_width(2)
            cr.rectangle(*self.zona)
            cr.stroke()

    def _apreta(self, _w, e):
        if e.button == 3:
            return self.cerrar()
        if e.button == 1:
            self.desde, self.zona = (e.x, e.y), None
            self.botones.hide()
            self.pista.hide()

    def _arrastra(self, _w, e):
        if self.desde:
            r = self.lienzo.get_allocation()
            x, y = max(0, min(e.x, r.width)), max(0, min(e.y, r.height))
            self.zona = (min(x, self.desde[0]), min(y, self.desde[1]), abs(x - self.desde[0]), abs(y - self.desde[1]))
            self.lienzo.queue_draw()

    def _suelta(self, _w, e):
        if not self.desde:
            return
        self.desde = None
        if not self.zona or self.zona[2] <= 20 or self.zona[3] <= 20:
            self.zona = None
        elif self.solo_zona:
            r = self.lienzo.get_allocation()
            x, y, a, h = self.zona
            self.solo_zona((x / r.width, y / r.height, a / r.width, h / r.height))
            return self.cerrar()
        else:
            # debajo de lo elegido, o adentro si no entran
            r = self.lienzo.get_allocation()
            x, y, a, h = self.zona
            ancho, alto = self.botones.get_preferred_size()[1].width, 40
            abajo = y + h + 8
            self.botones.set_margin_start(int(max(4, min(x + a - ancho, r.width - ancho - 4))))
            self.botones.set_margin_top(int(abajo if abajo + alto < r.height - 4 else y + h - alto - 8))
            self.botones.show()
        self.lienzo.queue_draw()

    def _elegido(self, _b, que):
        if que != '×' and self.zona:
            ex, ey = self._escala()
            x, y = int(self.zona[0] / ex), int(self.zona[1] / ey)
            a = min(int(self.zona[2] / ex), self.foto.get_width() - x)
            h = min(int(self.zona[3] / ey), self.foto.get_height() - y)
            if a > 0 and h > 0:
                corte = self.foto.new_subpixbuf(x, y, a, h).copy()
                self.win.hide()
                self.listo(que, corte)
        self.cerrar()


def iniciar(n):
    abierto = {'r': None, 'pidiendo': False}

    def recortado(que, pb):
        recibir = n.compartido.get('recibir_captura')
        if recibir:
            recibir(pb)
        if que == 'Fijar':
            n.compartido.get('fijar', lambda: None)()
        elif que == 'Copiar':
            copiar_imagen(n, pb)
        elif 'preguntar_recorte' in n.compartido:
            n.compartido['preguntar_recorte'](pb)

    def recorte():
        if abierto['r']:
            return abierto['r'].cerrar()
        if abierto['pidiendo']:
            return

        def lista(pb, motivo):
            abierto['pidiendo'] = False
            if pb is None:
                f = n.compartido.get('notificar')
                if f and motivo:
                    f(T('Recorte'), motivo)
                return
            g = n.leer('general.json', {})
            abierto['r'] = Recorte(n, pb, bool(g.get('juego') if isinstance(g, dict) else False), recortado,
                                   lambda: abierto.update(r=None))

        abierto['pidiendo'] = True
        try:
            capturar(n, lista)
        except Exception:
            abierto['pidiendo'] = False
            raise

    def elegir_zona(pb, lista):
        if not abierto['r']:
            abierto['r'] = Recorte(n, pb, False, None, lambda: abierto.update(r=None), lista)

    def cerrar_zona():
        """True si había un recorte abierto: el segundo pedido lo cierra."""
        if not abierto['r']:
            return False
        abierto['r'].cerrar()
        return True

    n.compartido.update(atajo_recorte=recorte, elegir_zona=elegir_zona, cerrar_zona=cerrar_zona)
