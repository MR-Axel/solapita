"""Imágenes y páginas fijadas en ventanas propias siempre encima (como Fijadas.cs y Pagina.cs).

gi se importa en _cargar(): las reglas de arriba se pueden probar sin GTK.
"""
import base64
import json
import os
import re
import shutil
import time
from urllib.parse import urlsplit, urlunsplit

from solapita.idiomas import T

PISO, NORMAL = 60, 92
# correo y mensajes no se le pasan a la IA salvo que la persona los marque
PRIVADAS = ('whatsapp.com', 'telegram.org', 'mail.google.com', 'messages.google.com', 'outlook.com', 'outlook.live.com',
            'outlook.office.com', 'messenger.com', 'instagram.com', 'facebook.com', 'discord.com', 'slack.com',
            'teams.microsoft.com', 'mercadopago.com.ar')
BIENVENIDOS = ('youtube.com', 'youtube-nocookie.com', 'player.vimeo.com', 'player.twitch.tv', 'challenges.cloudflare.com',
               'hcaptcha.com', 'recaptcha.net')
AVISOS = ('doubleclick.net', 'googlesyndication.com', 'googletagservices.com', 'googletagmanager.com', 'google-analytics.com',
          'googleadservices.com', 'adservice.google.com', 'amazon-adsystem.com', 'adnxs.com', 'pubmatic.com', 'rubiconproject.com',
          'criteo.com', 'criteo.net', 'openx.net', 'casalemedia.com', 'indexww.com', 'taboola.com', 'outbrain.com', 'adthrive.com',
          'raptive.com', 'cafemedia.com', 'mediavine.com', 'nitropay.com', 'playwire.com', 'intergi.com', 'venatusmedia.com',
          'vntsm.com', 'snigelweb.com', 'ezoic.net', 'ezojs.com', 'teads.tv', 'sharethrough.com', '33across.com',
          'smartadserver.com', 'bidswitch.net', 'id5-sync.com', 'scorecardresearch.com', 'quantserve.com', 'moatads.com',
          'adsafeprotected.com', 'doubleverify.com', 'connatix.com', 'primis.tech', 'ex.co', 'btloader.com', 'blockthrough.com',
          'hotjar.com', 'clarity.ms', 'facebook.net')
# huecos que dejan los avisos que no se cargaron
HUECOS = ('ins.adsbygoogle,[id^="google_ads"],[id^="div-gpt-ad"],[id^="ad-slot"],[class^="ad-slot"],[class*=" ad-slot"],'
          '[id^="nitro"],[class*="nitro-ad"],[id^="nn_"],[class*="advert-"],[class~="advertisement"],[class~="adthrive-ad"],'
          '[id^="AdThrive"],.adthrive,.mv-ad-box,.pgPrimis,[id^="primis"],[id^="pg-ad"],[class*="pgAd"],[data-ad-slot],'
          '[data-google-query-id],[id^="taboola-"],.OUTBRAIN,[aria-label="Advertisement"]')
REUNION = re.compile(r'^(meet\.google\.com|([\w-]+\.)*zoom\.us|teams\.(microsoft|live)\.com|([\w-]+\.)*webex\.com|whereby\.com)$', re.I)
LECTOR = r"""(()=>{const q=s=>(s||'').replace(/[ \t\u00a0]+/g,' ').replace(/\s*\n\s*/g,'\n').trim(),c=document.body;if(!c)return'';const z=document.querySelector('main,[role=main],article')||c;let t=q(z.innerText);if(t.length<200)t=q(c.innerText);const s=q(String(getSelection())),r=s?'Texto marcado por la persona: '+s.slice(0,1500)+'\n':'';if(t.length<=6000)return r+t;const v=[],a=innerHeight,w=document.createTreeWalker(z,4);let n=0;while(n<4200&&w.nextNode()){const x=w.currentNode.data.trim(),p=w.currentNode.parentElement;if(!x||!p||/^(SCRIPT|STYLE|NOSCRIPT)$/.test(p.tagName))continue;const b=p.getBoundingClientRect();if(!b.width||!b.height||b.bottom<-a/2||b.top>a*1.5)continue;v.push(x);n+=x.length+1}const h=[...z.querySelectorAll('h1,h2,h3')].map(e=>q(e.innerText)).filter(Boolean).join(' | ').slice(0,900);return r+'Lo que se ve ahora en la ventana:\n'+q(v.join('\n')).slice(0,4200)+'\nSecciones de la página: '+h+'\nComienzo de la página:\n'+t.slice(0,1500)})()"""
# todo el texto, también el de las pestañas que no se están viendo
ENTERO = r"""(()=>{const q=s=>(s||'').replace(/[ \t\u00a0]+/g,' ').replace(/\s*\n\s*/g,'\n').trim(),z=document.querySelector('main,[role=main],article')||document.body;let r=q(z.innerText);const o=[...document.querySelectorAll('[role=tabpanel],[hidden]')].filter(e=>!e.offsetHeight&&e.textContent.trim().length>80).map(e=>q(e.textContent).slice(0,6000));return document.title+'\n'+(r.slice(0,45000)+(o.length?'\n\nOtras pestañas de la página:\n'+o.join('\n---\n'):'')).slice(0,60000)})()"""


# ---- reglas puras ----
def sirve(t):
    try:
        u = urlsplit(t or '')
        h = u.hostname or ''
    except ValueError:
        return False
    return u.scheme == 'https' and '.' in h and u.username is None and u.password is None and not re.search(r'[\s\\]', t)


def anfitrion(url):
    try:
        return urlsplit(url or '').hostname or ''
    except ValueError:
        return ''


def es_de(h, lista):
    return any(h == d or h.endswith('.' + d) for d in lista)


def es_privada(url):
    return es_de(anfitrion(url).rstrip('.'), PRIVADAS)


def sin_consulta(url):
    u = urlsplit(url)
    return urlunsplit((u.scheme, u.netloc, u.path, '', '')) if u.scheme else ''


def direccion_ofrecible(t):
    """Una dirección copiada que se puede ofrecer para fijar. Las secretas de calendario y las reuniones no."""
    t = (t or '').strip()
    if len(t) > 2000 or re.search(r'\s', t) or not sirve(t):
        return None
    u = urlsplit(t)
    if u.path.startswith('/calendar/ical/') or REUNION.match(u.hostname):
        return None
    return t


def reglas_contenido():
    """Sin recuadros de otros sitios (salvo videos y verificaciones) ni redes de avisos, en el formato de WebKit."""
    def dominio(d):
        return r'^https?://([^/]+\.)?' + d.replace('.', r'\.') + '[:/]'

    r = [{'trigger': {'url-filter': '.*', 'resource-type': ['document'], 'load-type': ['third-party']}, 'action': {'type': 'block'}}]
    r += [{'trigger': {'url-filter': dominio(d), 'resource-type': ['document']}, 'action': {'type': 'ignore-previous-rules'}}
          for d in BIENVENIDOS]
    r += [{'trigger': {'url-filter': dominio(d), 'resource-type': ['script', 'document']}, 'action': {'type': 'block'}} for d in AVISOS]
    r.append({'trigger': {'url-filter': '.*', 'unless-domain': ['*youtube.com']},
              'action': {'type': 'css-display-none', 'selector': HUECOS}})
    return r


def nivel(v):
    try:
        v = int(v)
    except (TypeError, ValueError):
        v = NORMAL
    return max(PISO, min(100, v))


def medida(ancho, ancho_img, alto_img, ancho_pantalla, alto_pantalla):
    p = alto_img / ancho_img
    a = max(150, min(ancho, ancho_pantalla * .95))
    if a * p > alto_pantalla * .95:
        a = alto_pantalla * .95 / p
    if a * p < 60:
        a = 60 / p
    return int(a), max(1, int(a * p))


def numeros(t, cuantos):
    try:
        v = [int(x) for x in t.split(',')]
    except ValueError:
        return None
    return v if len(v) == cuantos else None


# ---- ventanas ----
Gtk = Gdk = GLib = Gio = GdkPixbuf = WebKit2 = None
TODAS = []
_ultimo = [0]
_movio = []


def _cargar():
    global Gtk, Gdk, GLib, Gio, GdkPixbuf
    if Gtk:
        return
    import gi
    gi.require_version('Gtk', '3.0')
    gi.require_version('Gdk', '3.0')
    from gi.repository import Gdk as d, GdkPixbuf as p, Gio as io, GLib as l, Gtk as g
    Gtk, Gdk, GLib, Gio, GdkPixbuf = g, d, l, io, p
    css = Gtk.CssProvider()
    css.load_from_data(b'window.solapita-apretado, window.solapita-apretado eventbox { background: #327671; box-shadow: inset 0 0 0 2px #96e0d9; } .solapita-fija, .solapita-fija label { background: #181d21; color: #e9edef; }'
                       b'.solapita-fija button { background: #36424a; color: #fff; border: 0; box-shadow: none; padding: 2px 8px; min-height: 22px; min-width: 22px; }'
                       b'.solapita-fija button label { background: transparent; }'
                       b'.solapita-fija button.fuerte { background: #66c2bb; color: #10201f; }'
                       b'.solapita-fija label.solapita-numero { background: #66c2bb; color: #10201f; border-radius: 9px; font-size: 11px; font-weight: bold; padding: 0 5px; min-width: 6px; min-height: 16px; }')
    pantalla = Gdk.Screen.get_default()
    if pantalla:
        Gtk.StyleContext.add_provider_for_screen(pantalla, css, Gtk.STYLE_PROVIDER_PRIORITY_APPLICATION)


def numero():
    _ultimo[0] += 1
    return _ultimo[0]


# cada ventana fijada tiene un número del 1 al 9, el más bajo libre, y lo conserva hasta que se cierra
_numeros, ANDAN, COMBO = {}, set(), 'Ctrl+Alt+'


def numerar():
    vivas = {f.id for f in TODAS}
    for k in [k for k in _numeros if k not in vivas]:
        del _numeros[k]
    for f in TODAS:
        if f.id not in _numeros:
            _numeros[f.id] = next(i for i in range(1, len(TODAS) + 2) if i not in _numeros.values())


def con_numero(k):
    return next((f for f in TODAS if _numeros.get(f.id) == k), None)


def tecla(id_):
    """0 si no tiene atajo: apagado en Configuración, más de nueve ventanas, o lo usa otro programa."""
    k = _numeros.get(id_, 0)
    return k if k in ANDAN else 0


def atajo(id_):
    return COMBO + str(tecla(id_)) if tecla(id_) else ''


def chapa():
    l = Gtk.Label()
    l.get_style_context().add_class('solapita-numero')
    l.set_no_show_all(True)
    l.set_halign(Gtk.Align.END)
    l.set_valign(Gtk.Align.END)
    return l


def poner_chapa(l, id_):
    k = tecla(id_)
    l.set_text(str(k) if k else '')
    l.set_visible(bool(k))


def escala_de_pantalla():
    d = Gdk.Display.get_default()
    m = d.get_primary_monitor() or d.get_monitor(0)
    return max(1, m.get_scale_factor())


def al_mover(f):
    _movio.append(f)


def tocar():
    for f in _movio:
        f()


def area_de_trabajo():
    d = Gdk.Display.get_default()
    m = d.get_primary_monitor() or d.get_monitor(0)
    r = m.get_workarea()
    return r.x, r.y, r.width, r.height


def mouse():
    _, x, y = Gdk.Display.get_default().get_default_seat().get_pointer().get_position()
    return x, y


def avisar(n):
    numerar()
    f = n.compartido.get('atajos_fijas')
    if f:
        n._proteger(f)
    for f in TODAS:
        f.refrescar()
    l = []
    for f in TODAS:
        icono = ''
        try:
            if f.mini:
                bien, b = f.mini.scale_simple(48, 48, GdkPixbuf.InterpType.BILINEAR).save_to_bufferv('png', [], [])
                icono = 'data:image/png;base64,' + base64.b64encode(bytes(b)).decode() if bien else ''
        except GLib.Error as x:
            n.registro('icono: %s' % x.message)
        l.append({'id': f.id, 'nombre': f.nombre, 'tipo': f.tipo, 'min': f.ficho is not None, 'reservada': f.reservada, 'atajo': atajo(f.id), 'icono': icono})
    n.mandar({'op': 'fijas', 'lista': l})


def ventana(titulo, clase='solapita-fija'):
    w = Gtk.Window(title=titulo)
    w.set_decorated(False)
    w.set_keep_above(True)
    w.set_skip_taskbar_hint(True)
    w.set_skip_pager_hint(True)
    w.set_type_hint(Gdk.WindowTypeHint.UTILITY)
    w.set_focus_on_map(False)
    w.get_style_context().add_class(clase)
    return w


def boton(texto, ayuda, f):
    b = Gtk.Button(label=texto)
    b.set_tooltip_text(ayuda)
    b.set_can_focus(False)
    b.connect('clicked', lambda *_: f())
    return b


class Ficho:
    """Botón flotante de algo minimizado: un clic lo devuelve, arrastrando se mueve y con la rueda se cierra."""

    def __init__(self, id_, nombre, imagen, x, y, abrir, cerrar):
        self.id, self.nombre = id_, nombre
        self.abrir, self.cerrar, self.desde, self.movio, self.abierto = abrir, cerrar, None, False, False
        self.win = ventana('Solapita, minimizada')
        caja = self.caja = Gtk.EventBox()
        caja.set_size_request(46, 46)
        if imagen:
            m = 26 / max(imagen.get_width(), imagen.get_height())
            caja.add(Gtk.Image.new_from_pixbuf(imagen.scale_simple(max(1, int(imagen.get_width() * m)), max(1, int(imagen.get_height() * m)),
                                                                   GdkPixbuf.InterpType.BILINEAR)))
        else:
            caja.add(Gtk.Label(label=(nombre[:1] or '?').upper()))
        caja.add_events(Gdk.EventMask.POINTER_MOTION_MASK)
        caja.connect('button-press-event', self._apreta)
        caja.connect('motion-notify-event', self._mueve)
        caja.connect('button-release-event', self._suelta)
        encima = Gtk.Overlay()
        encima.add(caja)
        self.chapa = chapa()
        encima.add_overlay(self.chapa)
        encima.set_overlay_pass_through(self.chapa, True)
        self.win.add(encima)
        self.win.move(max(0, x), max(0, y))
        self.win.set_opacity(.9)
        self.win.show_all()
        self.refrescar()

    def marcar(self, abierto):
        """Con la ventana a la vista queda como un botón apretado, y otro clic la minimiza."""
        self.abierto = abierto
        c = self.win.get_style_context()
        (c.add_class if abierto else c.remove_class)('solapita-apretado')
        self.win.set_opacity(1 if abierto else .9)
        self.refrescar()

    def refrescar(self):
        t = atajo(self.id)
        self.caja.set_tooltip_text(self.nombre + ('\n' + t if t else '') + (T('\nClic para minimizar, con la rueda se cierra') if self.abierto
                                                                             else T('\nClic para abrir, con la rueda se cierra')))
        poner_chapa(self.chapa, self.id)

    def _apreta(self, _w, e):
        if e.button == 2:
            self.cerrar()
        elif e.button == 1:
            self.desde, self.movio = (e.x_root, e.y_root, *self.win.get_position()), False
        return True

    def _mueve(self, _w, e):
        if not self.desde:
            return
        dx, dy = e.x_root - self.desde[0], e.y_root - self.desde[1]
        if self.movio or abs(dx) + abs(dy) >= 6:
            self.movio = True
            self.win.move(int(self.desde[2] + dx), int(self.desde[3] + dy))

    def _suelta(self, _w, _e):
        if not self.desde:
            return
        self.desde = None
        if self.movio:
            tocar()
        else:
            self.abrir()

    def posicion(self):
        return self.win.get_position()


class Flotante:
    """Lo común de lo fijado: ventana siempre encima, transparencia, minimizar y recordar dónde está."""
    tipo, reservada, mini, zona = '', False, None, 0  # zona: con el mouse en qué alto de arriba salen los controles; 0, en toda la ventana
    oculta, suelta, encima = False, True, False  # suelta: la pidieron o la fijaron con el juego fuera de la vista

    def __init__(self, n, titulo):
        self.n, self.id, self.nombre = n, numero(), titulo
        self.juego, self.nacio = n.compartido.get('juego_clave', lambda: '')(), time.time()
        self.opaca, self.ficho, self.queda, self.sitio, self.cerrada = NORMAL, None, None, None, False
        self.win = ventana('Solapita, %s fijada' % titulo)
        self.capa = Gtk.Overlay()
        self.win.add(self.capa)
        self.win.add_events(Gdk.EventMask.ENTER_NOTIFY_MASK | Gdk.EventMask.LEAVE_NOTIFY_MASK)
        self._meta = {}
        self.win.connect('enter-notify-event', self._sobre)
        self.win.connect('leave-notify-event', lambda _w, e: e.detail != Gdk.NotifyType.INFERIOR and self._controles(False))
        self.win.connect('configure-event', self._configurada)
        self.win.connect('destroy', self._destruida)
        self.barra = Gtk.Box(spacing=3)
        self.barra.set_valign(Gtk.Align.START)
        self.barra.get_style_context().add_class('solapita-fija')

    def armar_barra(self, extras=()):
        self.chapa = chapa()
        self.chapa.set_valign(Gtk.Align.CENTER)
        self.barra.pack_start(self.chapa, False, False, 4)
        asa = Gtk.EventBox()
        self.etiqueta = Gtk.Label(label=self.nombre, xalign=0)
        self.etiqueta.set_ellipsize(3)  # Pango.EllipsizeMode.END
        self.etiqueta.set_width_chars(1)
        asa.add(self.etiqueta)
        asa.connect('button-press-event', self._arrastrar)
        self.barra.pack_start(asa, True, True, 6)
        for texto, ayuda, f in extras:
            self.barra.pack_start(boton(texto, ayuda, f), False, False, 0)
        self.escala = Gtk.Scale.new_with_range(Gtk.Orientation.HORIZONTAL, PISO, 100, 1)
        self.escala.set_draw_value(False)
        self.escala.set_size_request(70, -1)
        self.escala.set_value(self.opaca)
        self.escala.set_tooltip_text(T('Transparencia'))
        self.escala.connect('value-changed', lambda s: self.aclarar(s.get_value()))
        self.barra.pack_start(self.escala, False, False, 0)
        self.b_min = boton('—', T('Minimizar a un botón'), self.minimizar)
        self.barra.pack_start(self.b_min, False, False, 0)
        self.barra.pack_start(boton('×', T('Cerrar'), self.cerrar), False, False, 0)
        self.barra.show_all()
        self.barra.set_no_show_all(True)
        self.barra.hide()
        self.capa.add_overlay(self.barra)

    def refrescar(self):
        t = atajo(self.id)
        self.b_min.set_tooltip_text(T('Minimizar a un botón') + ('\n' + t if t else ''))
        poner_chapa(self.chapa, self.id)
        if self.ficho or self.queda:
            (self.ficho or self.queda).refrescar()

    def presentar(self):
        TODAS.append(self)
        self.win.set_opacity(self.opaca / 100)
        avisar(self.n)
        tocar()

    def _controles(self, ver):
        self.encima = ver
        self.barra.set_visible(ver)
        return False

    def _sobre(self, _w, e):
        """En páginas y listas salen solo al acercar el mouse arriba, para no tapar lo que se está leyendo."""
        y = e.y_root - self.win.get_position()[1]
        self.encima = True
        self.barra.set_visible(not self.zona or y < (self.zona if self.barra.get_visible() else 26))
        return False

    # ---- acompañar al juego
    def _donde(self, parte, w):
        """Recién movida, la posición que informa el sistema todavía es la vieja."""
        cuando, x, y = self._meta.get(parte, (0, 0, 0))
        return (x, y) if time.monotonic() - cuando < .6 else w.get_position()

    def _a(self, parte, w, x, y):
        self._meta[parte] = (time.monotonic(), x, y)
        w.move(x, y)

    def llevar(self, f):
        partes = [('ventana', self.win, self.win.get_size())] + ([('boton', (self.ficho or self.queda).win, (46, 46))] if self.ficho or self.queda else [])
        for parte, w, t in partes:
            x, y = self._donde(parte, w)
            nx, ny = f(parte, (x, y, *t))
            if (nx, ny) != (x, y):
                self._a(parte, w, nx, ny)
        if not self.ficho and not self.queda and self.sitio is not None:
            self.sitio = f('boton', (*self.sitio, 46, 46))
        tocar()

    def _cara(self):
        return ('boton', self.ficho.win) if self.ficho else ('ventana', self.win)

    def ocultar(self):
        parte, w = self._cara()
        if not self.oculta and w.get_visible():
            self.oculta, self._antes = True, self._donde(parte, w)
            w.hide()
            if self.queda:
                self.sitio = self.queda.posicion()
                self.queda.win.hide()

    def reaparecer(self):
        if not self.oculta:
            return
        self.oculta = False
        parte, w = self._cara()
        x, y = self._antes if time.monotonic() - self._meta.get(parte, (0,))[0] >= .6 else self._meta[parte][1:]
        w.show()
        if self.queda:
            self.queda.win.show()
            self.queda.win.move(*self.sitio)
        self._a(parte, w, x, y)  # al volver, el escritorio puede ponerla en otro lado
        GLib.timeout_add(80, lambda: (not self.cerrada and self._a(parte, w, x, y) if self._cara()[1] is w and not self.oculta else None, False)[1])

    def soltar(self):
        """La piden con el juego fuera de la vista: queda hasta que el juego vuelva. False si no estaba oculta."""
        if not self.oculta:
            return False
        self.suelta = True
        self.reaparecer()
        return True

    def _arrastrar(self, _w, e):
        if e.button == 1:
            self.win.begin_move_drag(1, int(e.x_root), int(e.y_root), e.time)
        return True

    def aclarar(self, v):
        self.opaca = nivel(v)
        self.win.set_opacity(self.opaca / 100)
        self.recordar()

    def _configurada(self, *_):
        if self.win.get_visible():
            self.recordar()
        return False

    def recordar(self):
        tocar()

    def _destruida(self, *_):
        self.cerrada = True
        if self.ficho:
            self.ficho.win.destroy()
            self.ficho = None
        if self.queda:
            self.queda.win.destroy()
            self.queda = None
        if self in TODAS:
            TODAS.remove(self)
        self.al_cerrar()
        avisar(self.n)
        tocar()

    def al_cerrar(self):
        pass

    def estado(self):
        (x, y), (a, h) = self.win.get_position(), self.win.get_size()
        if self.queda and not self.oculta:
            self.sitio = self.queda.posicion()
        bx, by = self.ficho.posicion() if self.ficho else self.sitio or (0, 0)
        return {'tipo': self.tipo, 'url': '', 'titulo': '', 'icono': '', 'archivo': '', 'opaca': self.opaca, 'zoom': 100,
                'x': x, 'y': y, 'ancho': a, 'alto': h, 'bx': bx, 'by': by, 'ox': 0, 'oy': 0,
                'min': self.ficho is not None, 'lugar': self.ficho is not None or self.sitio is not None}

    def ubicar(self, p):
        """Vuelve como estaba. Minimizada vuelve como botón."""
        self.opaca = nivel(p.get('opaca'))
        self.win.set_opacity(self.opaca / 100)
        self.escala.set_value(self.opaca)
        self.win.resize(max(1, int(p.get('ancho') or 1)), max(1, int(p.get('alto') or 1)))
        self.win.move(int(p.get('x') or 0), int(p.get('y') or 0))
        self.a_la_vista(int(p.get('x') or 0), int(p.get('y') or 0))
        if p.get('min') or p.get('lugar'):
            self.sitio = (int(p.get('bx') or 0), int(p.get('by') or 0))
        if p.get('min'):
            self.minimizar()
        else:
            self.mostrar()
            if self.sitio is not None:
                self.queda = self._boton(self.sitio)
                self.queda.marcar(True)

    def a_la_vista(self, x, y):
        ax, ay, aa, ah = area_de_trabajo()
        if Gdk.Display.get_default().get_n_monitors() < 2 and not (ax - 40 <= x < ax + aa - 80 and ay - 20 <= y < ay + ah - 60):
            self.centrar()

    def mostrar(self):
        self.win.show_all()

    def esconder(self):
        self.minimizar()

    def _boton(self, donde):
        return Ficho(self.id, self.nombre, self.mini, donde[0], donde[1], self.alternar, self.cerrar)

    def _al_costado(self):
        """La primera vez, al lado de la ventana: el botón se queda y no tiene que taparla."""
        (x, y), (a, _h) = self.win.get_position(), self.win.get_size()
        ax, _ay, aa, _ah = area_de_trabajo()
        for px in (x + a + 8, x - 54):
            if ax <= px and px + 46 <= ax + aa:
                return px, y
        return x + a - 46, y

    def alternar(self):
        if self.ficho:
            self.volver()
        else:
            self.esconder()

    def minimizar(self):
        if self.ficho:
            return
        if self.queda:
            self.ficho, self.queda = self.queda, None
            self.ficho.marcar(False)
        else:
            self.ficho = self._boton(self.sitio or self._al_costado())
        self.win.hide()
        avisar(self.n)
        tocar()

    def volver(self):
        if not self.ficho:
            return
        self.sitio = self.ficho.posicion()
        self.queda, self.ficho = self.ficho, None
        self.queda.marcar(True)
        self.mostrar()
        avisar(self.n)
        tocar()

    def abrir(self):
        self.volver()
        self.mostrar()
        self.win.set_keep_above(True)
        self.win.present()

    def cerrar(self):
        if not self.cerrada:
            self.win.destroy()

    def centrar(self):
        ax, ay, aa, ah = area_de_trabajo()
        a, h = self.win.get_size()
        self.win.move(ax + max(0, (aa - a) // 2), ay + max(0, (ah - h) // 2))
        tocar()

    def leer(self, listo):
        listo(None)


class Imagen(Flotante):
    """La rueda acerca, la esquina cambia el tamaño; con zoom, arrastrar recorre la imagen."""
    tipo = 'imagen'

    def __init__(self, n, pb, puesto=None):
        super().__init__(n, T('Imagen ') + '%d × %d' % (pb.get_width(), pb.get_height()))
        self.pb, self.zoom, self.origen, self.gesto = pb, 1.0, (0.0, 0.0), None
        import secrets
        self.archivo = (puesto or {}).get('archivo') or 'img-%s.png' % secrets.token_hex(16)
        lado = min(pb.get_width(), pb.get_height())
        self.mini = pb.new_subpixbuf((pb.get_width() - lado) // 2, (pb.get_height() - lado) // 2, lado, lado).scale_simple(64, 64, GdkPixbuf.InterpType.BILINEAR)
        self.lienzo = Gtk.DrawingArea()
        self.lienzo.add_events(Gdk.EventMask.BUTTON_PRESS_MASK | Gdk.EventMask.BUTTON_RELEASE_MASK
                               | Gdk.EventMask.POINTER_MOTION_MASK | Gdk.EventMask.SCROLL_MASK)
        self.lienzo.connect('draw', self._dibujar)
        self.lienzo.connect('button-press-event', self._apreta)
        self.lienzo.connect('motion-notify-event', self._mueve)
        self.lienzo.connect('button-release-event', self._suelta)
        self.lienzo.connect('scroll-event', self._rueda)
        self.capa.add(self.lienzo)
        self.armar_barra()
        ax, ay, aa, ah = area_de_trabajo()
        k = min(1, aa * .34 / pb.get_width(), ah * .5 / pb.get_height())
        t = self._medida(pb.get_width() * k)
        corre = sum(1 for f in TODAS if f.tipo == 'imagen') % 6 * 28
        x, y = ax + 24, ay + int(ah * .16)
        r = numeros(n.leer_texto('fijada.txt'), 4)  # la próxima sale como quedó la última
        if r:
            self.opaca, t, x, y = nivel(r[0]), self._medida((r[1] * pb.get_width() / pb.get_height()) ** .5), r[2], r[3]
            self.escala.set_value(self.opaca)
        self.win.resize(*t)
        self.win.move(x + corre, y + corre)
        self.listo_para_recordar = False
        self.presentar()

    def _medida(self, ancho):
        _, _, aa, ah = area_de_trabajo()
        return medida(ancho, self.pb.get_width(), self.pb.get_height(), aa, ah)

    def recordar(self):
        if getattr(self, 'listo_para_recordar', False):
            (x, y), (a, h) = self.win.get_position(), self.win.get_size()
            self.n.escribir_texto('fijada.txt', '%d,%d,%d,%d' % (self.opaca, a * h, x, y))
        tocar()

    def mostrar(self):
        super().mostrar()
        self.listo_para_recordar = True

    def _vista(self):
        return self.origen[0], self.origen[1], self.pb.get_width() / self.zoom, self.pb.get_height() / self.zoom

    def _dibujar(self, _w, cr):
        r = self.lienzo.get_allocation()
        x, y, a, h = self._vista()
        cr.scale(r.width / a, r.height / h)
        Gdk.cairo_set_source_pixbuf(cr, self.pb, -x, -y)
        cr.paint()

    def _ubicar_origen(self, x, y):
        self.origen = (max(0, min(x, self.pb.get_width() * (1 - 1 / self.zoom))), max(0, min(y, self.pb.get_height() * (1 - 1 / self.zoom))))
        self.lienzo.queue_draw()
        tocar()

    def _apreta(self, _w, e):
        if e.button == 2:
            self.cerrar()
            return True
        if e.button != 1:
            return False
        r = self.lienzo.get_allocation()
        if e.type == Gdk.EventType._2BUTTON_PRESS:
            self.zoom, self.gesto = 1.0, None
            self._ubicar_origen(0, 0)
        elif e.x > r.width - 24 and e.y > r.height - 24:
            self.gesto = ('tamaño', e.x_root, e.y_root, r.width, r.height)
        elif self.zoom > 1 and e.y > 36:
            self.gesto = ('recorrer', e.x_root, e.y_root, *self.origen)
        else:
            self.win.begin_move_drag(1, int(e.x_root), int(e.y_root), e.time)
        return True

    def _mueve(self, _w, e):
        if not self.gesto:
            return
        que, x0, y0, a, b = self.gesto
        dx, dy = e.x_root - x0, e.y_root - y0
        if que == 'tamaño':
            self.win.resize(*self._medida(max(a + dx, (b + dy) * self.pb.get_width() / self.pb.get_height())))
        else:
            r = self.lienzo.get_allocation()
            self._ubicar_origen(a - dx * self.pb.get_width() / self.zoom / r.width, b - dy * self.pb.get_height() / self.zoom / r.height)

    def _suelta(self, *_):
        self.gesto = None

    def _rueda(self, _w, e):
        if e.direction not in (Gdk.ScrollDirection.UP, Gdk.ScrollDirection.DOWN, Gdk.ScrollDirection.SMOOTH):
            return False
        sube = e.direction == Gdk.ScrollDirection.UP or (e.direction == Gdk.ScrollDirection.SMOOTH and e.delta_y < 0)
        z = self.zoom * (1.2 if sube else 1 / 1.2)
        z = 1.0 if z < 1.05 else min(12.0, z)
        r = self.lienzo.get_allocation()
        x, y, a, h = self._vista()
        ix, iy = x + e.x / r.width * a, y + e.y / r.height * h
        self.zoom = z
        self._ubicar_origen(ix - e.x / r.width * self.pb.get_width() / z, iy - e.y / r.height * self.pb.get_height() / z)
        return True

    def estado(self):
        p = super().estado()
        p.update(archivo=self.archivo, zoom=round(self.zoom * 100), ox=int(self.origen[0]), oy=int(self.origen[1]))
        return p

    def ubicar(self, p):
        self.zoom = max(1.0, min(12.0, (p.get('zoom') or 100) / 100))
        self._ubicar_origen(p.get('ox') or 0, p.get('oy') or 0)
        super().ubicar(p)

    def leer(self, listo):
        """Con zoom, la IA recibe la parte que se está mirando."""
        if self.ficho:
            return listo(None)
        from . import captura
        x, y, a, h = self._vista()
        parte = self.pb.new_subpixbuf(int(x), int(y), max(1, int(a)), max(1, int(h)))
        listo({'nombre': self.nombre, 'url': '', 'texto': '', 'que': '', 'foto': captura.jpg(parte, 1400, 82)})


# ---- páginas ----
_web = {'contexto': None, 'datos': None, 'filtro': None, 'esperando': None, 'permisos': set()}


def _webkit():
    global WebKit2
    if not WebKit2:
        import gi
        gi.require_version('WebKit2', '4.1')
        from gi.repository import WebKit2 as w
        WebKit2 = w


def _contexto(n):
    """Aparte del resto y con su propia carpeta: cookies y sesiones de las páginas fijadas."""
    if _web['contexto']:
        return _web['contexto']
    d = n.datos / 'pagina'
    (d / 'cache').mkdir(parents=True, exist_ok=True)
    datos = WebKit2.WebsiteDataManager(base_data_directory=str(d), base_cache_directory=str(d / 'cache'))
    if hasattr(datos, 'set_itp_enabled'):
        datos.set_itp_enabled(True)  # sin rastreadores de terceros
    c = WebKit2.WebContext.new_with_website_data_manager(datos)
    c.get_cookie_manager().set_persistent_storage(str(d / 'cookies.sqlite'), WebKit2.CookiePersistentStorage.SQLITE)
    c.set_cache_model(WebKit2.CacheModel.DOCUMENT_VIEWER)
    c.set_favicon_database_directory(str(d / 'iconos'))
    c.connect('download-started', lambda _c, descarga: _descarga(n, descarga))
    _web.update(contexto=c, datos=datos)
    return c


def _descargan(n):
    return set(filter(None, n.leer_texto('descargas.txt').split('\n')))


def _descarga(n, descarga):
    v = descarga.get_web_view()
    if not v or anfitrion(v.get_uri()) not in _descargan(n):
        descarga.cancel()


def _con_filtro(n, f):
    """Compila una vez las reglas sin publicidad y recién entonces sigue."""
    if _web['filtro'] is not None:
        return f(_web['filtro'])
    if _web['esperando'] is not None:
        return _web['esperando'].append(f)
    _web['esperando'] = [f]
    (n.datos / 'filtros').mkdir(exist_ok=True)
    almacen = WebKit2.UserContentFilterStore.new(str(n.datos / 'filtros'))

    def guardado(_a, res, *_):
        try:
            _web['filtro'] = almacen.save_finish(res)
        except GLib.Error as x:
            n.registro('reglas sin publicidad: %s' % x.message)
        esperando, _web['esperando'] = _web['esperando'], None
        for g in esperando:
            n._proteger(g, _web['filtro'])

    almacen.save('sin-avisos', GLib.Bytes.new(json.dumps(reglas_contenido()).encode()), None, guardado)


class Pagina(Flotante):
    tipo = 'pagina'

    def __init__(self, n, url, puesto=None):
        _webkit()
        puesto = puesto or {}
        super().__init__(n, anfitrion(url))
        self.destino, self.cargada, self.titulo, self.zoom = url, '', puesto.get('titulo') or '', 1.0
        self.marcado, self.ya_copiado, self.pregunta, self.listo_para_recordar, self.cargando = '', '', None, False, False
        if puesto.get('icono'):
            from . import captura
            try:
                self.mini = captura.de_bytes(base64.b64decode(puesto['icono']))
            except (ValueError, GLib.Error):
                pass
        self.nombre = self.titulo or anfitrion(url)
        self.gestor = WebKit2.UserContentManager()
        v = self.web = WebKit2.WebView(web_context=_contexto(n), user_content_manager=self.gestor)
        s = v.get_settings()
        s.set_enable_developer_extras(False)
        s.set_javascript_can_open_windows_automatically(False)
        s.set_allow_file_access_from_file_urls(False)
        s.set_allow_universal_access_from_file_urls(False)
        s.set_enable_media_stream(True)
        v.connect('decide-policy', self._politica)
        v.connect('create', self._nueva)
        v.connect('permission-request', self._permiso)
        v.connect('notify::title', self._titulo)
        v.connect('notify::uri', self._direccion)
        v.connect('notify::favicon', self._icono)
        v.connect('scroll-event', self._rueda)
        v.connect('motion-notify-event', self._sobre)
        self.zona = 44
        self.capa.add(v)
        self.armar_barra([('Mod', T('Convierte la guía en una lista para tildar, sin navegador'), self._mod),
                          ('−', T('Alejar'), lambda: self.acercar(self.zoom / 1.15)), ('+', T('Acercar'), lambda: self.acercar(self.zoom * 1.15))])
        self._abajo()
        esquina = Gtk.EventBox()
        esquina.add(Gtk.Label(label='◢'))
        esquina.set_halign(Gtk.Align.END)
        esquina.set_valign(Gtk.Align.END)
        esquina.connect('button-press-event', lambda _w, e: self.win.begin_resize_drag(Gdk.WindowEdge.SOUTH_EAST, e.button, int(e.x_root), int(e.y_root), e.time) or True)
        self.capa.add_overlay(esquina)
        self.win.set_size_request(220, 220)
        self.win.set_focus_on_map(True)
        ax, ay, aa, ah = area_de_trabajo()
        x, y, a, h = ax + 24, ay + int(ah * .14), int(aa * .34), int(ah * .56)
        r = numeros(n.leer_texto('pagina.txt'), 6)
        if r:
            self.opaca, self.zoom = nivel(r[0]), max(25, min(400, r[1])) / 100
            x, y, a, h = r[2], r[3], max(220, min(r[4], aa)), max(220, min(r[5], ah))
            self.escala.set_value(self.opaca)
        corre = sum(1 for f in TODAS if f.tipo == 'pagina') % 6 * 30
        self.win.resize(a, h)
        self.win.move(x + corre, y + corre)
        v.set_zoom_level(self.zoom)
        self.reloj = GLib.timeout_add(400, self._mirar_marcado)
        self.presentar()

    @property
    def reservada(self):
        return es_privada(self.direccion)

    @property
    def direccion(self):
        return self.cargada if sirve(self.cargada) else self.destino

    def cargar(self):
        if self.cargando:
            return
        self.cargando = True
        g = self.n.leer('general.json', {})
        if not (g.get('anuncios', True) if isinstance(g, dict) else True):
            return self.web.load_uri(self.destino)

        def seguir(filtro):
            if self.cerrada:
                return
            if filtro:
                self.gestor.add_filter(filtro)
            self.web.load_uri(self.destino)

        _con_filtro(self.n, seguir)

    def mostrar(self):
        super().mostrar()
        self.listo_para_recordar = True
        self.cargar()  # minimizada no carga: la página se abre recién al tocarla

    def al_cerrar(self):
        GLib.source_remove(self.reloj)
        if self.pregunta:
            self._responder(False)
        self.web.destroy()

    def recordar(self):
        if getattr(self, 'listo_para_recordar', False):
            (x, y), (a, h) = self.win.get_position(), self.win.get_size()
            self.n.escribir_texto('pagina.txt', '%d,%d,%d,%d,%d,%d' % (self.opaca, round(self.zoom * 100), x, y, a, h))
        tocar()

    def acercar(self, z):
        self.zoom = max(.25, min(4, z))
        self.web.set_zoom_level(self.zoom)
        self.recordar()

    def _rueda(self, _w, e):
        if not e.state & Gdk.ModifierType.CONTROL_MASK:
            return False
        sube = e.direction == Gdk.ScrollDirection.UP or (e.direction == Gdk.ScrollDirection.SMOOTH and e.delta_y < 0)
        self.acercar(self.zoom * (1.15 if sube else 1 / 1.15))
        return True

    def _titulo(self, *_):
        self.titulo = self.web.get_title() or ''
        self.nombre = self.titulo or anfitrion(self.destino)
        self.etiqueta.set_text(self.nombre)
        avisar(self.n)

    def _direccion(self, *_):
        antes = self.reservada
        self.cargada = self.web.get_uri() or ''
        if antes != self.reservada:
            avisar(self.n)
        tocar()

    def _icono(self, *_):
        s = self.web.get_favicon()
        if s:
            pb = Gdk.pixbuf_get_from_surface(s, 0, 0, s.get_width(), s.get_height())
            if pb:
                self.mini = pb
                avisar(self.n)

    # ---- permisos, ventanas nuevas y descargas
    def _politica(self, _v, decision, tipo):
        if tipo == WebKit2.PolicyDecisionType.NAVIGATION_ACTION:
            u = decision.get_navigation_action().get_request().get_uri() or ''
            if not (sirve(u) or u.split(':', 1)[0] in ('about', 'blob', 'data')):
                decision.ignore()
                return True
        elif tipo == WebKit2.PolicyDecisionType.NEW_WINDOW_ACTION:
            a = decision.get_navigation_action()
            u = a.get_request().get_uri() or ''
            if a.is_user_gesture() and sirve(u):
                self.web.load_uri(u)
            decision.ignore()
            return True
        elif tipo == WebKit2.PolicyDecisionType.RESPONSE and not decision.is_mime_type_supported():
            sitio = anfitrion(self.web.get_uri())
            if not sitio:
                decision.ignore()
            elif sitio in _descargan(self.n):
                decision.download()
            else:
                def responde(si):
                    if si:
                        self.n.escribir_texto('descargas.txt', '\n'.join(sorted(_descargan(self.n) | {sitio})))
                        decision.download()
                    else:
                        decision.ignore()
                self.preguntar(T('¿Permitir descargas de ') + sitio.removeprefix('www.') + '?', responde)
            return True
        return False

    def _nueva(self, _v, accion):
        u = accion.get_request().get_uri() or ''
        if accion.is_user_gesture() and sirve(u):
            self.web.load_uri(u)
        return None

    def _permiso(self, _v, pedido):
        # micrófono y cámara se preguntan y se recuerdan por sitio mientras dura la app; el resto, no
        if not isinstance(pedido, WebKit2.UserMediaPermissionRequest):
            pedido.deny()
            return True
        sitio = anfitrion(self.web.get_uri())
        if sitio in _web['permisos']:
            pedido.allow()
            return True

        def responde(si):
            if si:
                _web['permisos'].add(sitio)
                pedido.allow()
            else:
                pedido.deny()

        self.preguntar(T('¿Permitir micrófono o cámara a ') + sitio.removeprefix('www.') + '?', responde)
        return True

    # ---- la franja de abajo: preguntas, avisos y lo marcado
    def _abajo(self):
        self.abajo = Gtk.Box(spacing=4)
        self.abajo.set_valign(Gtk.Align.END)
        self.abajo.get_style_context().add_class('solapita-fija')
        self.dice = Gtk.Label(xalign=0)
        self.dice.set_ellipsize(3)
        self.dice.set_width_chars(1)
        self.abajo.pack_start(self.dice, True, True, 8)
        self.b_si = boton(T('Permitir'), T('Permitir'), lambda: self._responder(True))
        self.b_no = boton('No', T('No permitir'), lambda: self._responder(False))
        self.b_copiar = boton(T('Copiar'), T('Copiar lo marcado'), self._copiar)
        self.b_chat = boton(T('Al chat'), T('Pegar lo marcado en la pregunta'), self._al_chat)
        for b in (self.b_copiar, self.b_chat, self.b_no, self.b_si):
            self.abajo.pack_start(b, False, False, 0)
        self.b_chat.get_style_context().add_class('fuerte')
        self.abajo.show_all()
        self.abajo.set_no_show_all(True)
        self.abajo.hide()
        self.capa.add_overlay(self.abajo)
        self.calla = None

    def _franja(self, texto, *botones):
        if self.calla:
            self.calla = None
        self.dice.set_text(texto)
        for b in (self.b_si, self.b_no, self.b_copiar, self.b_chat):
            b.set_visible(b in botones)
        self.abajo.show()

    def preguntar(self, texto, responde):
        if self.pregunta:
            return responde(False)
        self.pregunta = responde
        self._franja(texto, self.b_si, self.b_no)

    def _responder(self, si):
        r, self.pregunta = self.pregunta, None
        self.abajo.hide()
        if r:
            r(si)

    def decir(self, texto, queda=False):
        if self.cerrada or self.pregunta:
            return
        self._franja(texto)
        if queda:
            self.calla = None
            return
        marca = self.calla = object()

        def callar():
            if not self.cerrada and self.calla is marca:
                self.calla = None
                self.abajo.hide()
            return False

        GLib.timeout_add_seconds(7, callar)

    def _mirar_marcado(self):
        if not self.ficho and self.encima and not self.pregunta and not self.calla:  # con el mouse encima
            self._js('String(getSelection()).slice(0,20000)', self._marcar)
        return True

    def _marcar(self, t):
        t = (t or '').strip()
        if self.cerrada or self.pregunta or self.calla:
            return
        if not t:
            self.ya_copiado = ''
        self.marcado = t
        if t and t != self.ya_copiado:
            self._franja(t.replace('\n', ' ')[:200], self.b_copiar, self.b_chat)
        else:
            self.abajo.hide()

    def _copiar(self):
        from . import captura
        captura.copiar_texto(self.n, self.marcado)
        self.ya_copiado = self.marcado
        self.decir(T('Copiado'))

    def _al_chat(self):
        self.ya_copiado = self.marcado
        self.abajo.hide()
        f = self.n.compartido.get('pegar_en_chat')
        if f:
            f(self.marcado)

    def _mod(self):
        f = self.n.compartido.get('hacer_mod')
        if f:
            f(self)

    # ---- lectura
    def _js(self, script, listo):
        def llego(v, res, *_):
            try:
                if hasattr(v, 'evaluate_javascript'):
                    r = v.evaluate_javascript_finish(res).to_string()
                else:
                    r = v.run_javascript_finish(res).get_js_value().to_string()
            except GLib.Error:
                r = ''
            self.n._proteger(listo, r)

        if hasattr(self.web, 'evaluate_javascript'):
            self.web.evaluate_javascript(script, -1, None, None, None, llego)
        else:
            self.web.run_javascript(script, None, llego)

    def _una_vez(self, ms, listo):
        """Devuelve una función que solo responde la primera vez, o cuando vence el plazo."""
        hecho = []

        def responde(r):
            if not hecho:
                hecho.append(1)
                listo(r)

        GLib.timeout_add(ms, lambda: (responde(None), False)[1])
        return responde

    def leer(self, listo):
        """Primero el texto; si la página no lo deja leer o casi no tiene, una imagen de la ventana."""
        if self.ficho or not self.cargando:
            return listo(None)
        r = {'nombre': self.nombre, 'url': sin_consulta(self.cargada), 'texto': '', 'que': '', 'foto': None}

        def con_texto(t):
            r['texto'] = t or ''
            if len(r['texto']) >= 120 or self.cerrada:
                return listo(r)
            foto = self._una_vez(3000, lambda f: (r.update(foto=f), listo(r)))

            def sacada(v, res, *_):
                from . import captura
                try:
                    s = v.get_snapshot_finish(res)
                    pb = Gdk.pixbuf_get_from_surface(s, 0, 0, s.get_width(), s.get_height())
                    foto(captura.jpg(pb, 1400, 82) if pb else None)
                except GLib.Error as x:
                    self.n.registro('foto de la página: %s' % x.message)
                    foto(None)

            self.web.get_snapshot(WebKit2.SnapshotRegion.VISIBLE, WebKit2.SnapshotOptions.NONE, None, sacada)

        self._js(LECTOR, self._una_vez(2500, con_texto))

    def texto_entero(self, listo):
        if not self.cargando:
            return listo('')
        self._js(ENTERO, self._una_vez(6000, lambda t: listo(t or '')))

    def estado(self):
        p = super().estado()
        icono = ''
        if self.mini:
            bien, b = self.mini.save_to_bufferv('png', [], [])
            icono = base64.b64encode(bytes(b)).decode() if bien else ''
        p.update(url=self.direccion, titulo=self.titulo, icono=icono, zoom=round(self.zoom * 100))
        return p

    def ubicar(self, p):
        self.zoom = max(25, min(400, p.get('zoom') or 100)) / 100
        self.web.set_zoom_level(self.zoom)
        super().ubicar(p)


def leer_abiertas(ids, listo):
    """Cuáles se pasan lo decide la persona en el panel; las minimizadas no se leen. Como mucho 4, y 3 imágenes."""
    quiere = set(ids.split(','))
    cola = [f for f in TODAS if str(f.id) in quiere]
    l, fotos = [], [0]

    def sigue():
        if not cola or len(l) >= 4:
            return listo(l)

        def llego(r):
            if r and (r.get('texto') or r.get('foto')):
                if r.get('foto'):
                    fotos[0] += 1
                    if fotos[0] > 3:
                        r['foto'] = None
                if r.get('texto') or r.get('foto'):
                    l.append(r)
            sigue()

        f = cola.pop(0)
        try:
            f.leer(llego)
        except Exception as x:
            f.n.registro('leer %s: %r' % (f.tipo, x))
            sigue()

    sigue()


def iniciar(n):
    _cargar()
    ofrece = {'captura': None, 'direccion': '', 'pendiente': False}

    def general(k):
        g = n.leer('general.json', {})
        return bool((g if isinstance(g, dict) else {}).get(k, True))

    def asomar():
        """Al copiar algo, si la persona lo eligió, la barra se muestra sin tomar el teclado."""
        g = n.leer('general.json', {})
        v = n.compartido.get('ventana')
        if v and isinstance(g, dict) and g.get('alcopiar') and not n.compartido.get('juego_clave', str)():
            v.asomar_un_rato()

    def recibir(pb):
        ofrece.update(captura=pb.copy(), direccion='')
        from . import captura
        n.mandar({'op': 'captura', 'mini': captura.data_uri(captura.jpg(pb, 200, 82)), 'ancho': pb.get_width(), 'alto': pb.get_height()})
        asomar()

    def direccion(t):
        d = direccion_ofrecible(t)
        if d:
            ofrece.update(direccion=d, captura=None)
            n.mandar({'op': 'pagina', 'sitio': anfitrion(d).removeprefix('www.')})
            asomar()

    def fijar_pagina(url):
        for f in TODAS:
            if f.tipo == 'pagina' and f.destino == url:
                f.soltar()
                return f.abrir()
        Pagina(n, url).mostrar()

    def fijar():
        if ofrece['captura'] is not None:
            Imagen(n, ofrece['captura']).mostrar()
        elif ofrece['direccion']:
            fijar_pagina(ofrece['direccion'])

    def fijar_direccion(url):
        if sirve(url):
            fijar_pagina(url)

    def fijar_foto(src):
        cabeza = 'data:image/png;base64,'
        if src.startswith(cabeza):
            from . import captura
            Imagen(n, captura.de_bytes(base64.b64decode(src[len(cabeza):]))).mostrar()

    def descartar(m=None):
        ofrece.update(captura=None, direccion='')

    # cuando se copia una imagen o una dirección se ofrece fijarla. Queda en memoria, no se guarda en disco
    def copiaron(portapapeles):
        ofrece['pendiente'] = False

        def con_imagen(c, pb, *_):
            if pb is None:
                return c.request_text(lambda _c, t, *_: direccion(t or ''))
            if pb.get_width() >= 24 and pb.get_height() >= 24:
                recibir(pb)

        portapapeles.request_image(con_imagen)
        return False

    def cambio(portapapeles, *_):
        if ofrece['pendiente'] or not general('capturas') or time.time() < n.compartido.get('copia_propia', 0):
            return
        ofrece['pendiente'] = True
        GLib.timeout_add(250, lambda: (n._proteger(copiaron, portapapeles), False)[1])

    if not n.prueba or os.environ.get('SOLAPITA_PRUEBA_COPIADO'):
        p = Gtk.Clipboard.get(Gdk.SELECTION_CLIPBOARD)
        p.connect('owner-change', cambio)

    def con_fija(m, cierra):
        f = next((f for f in TODAS if str(f.id) == str(m.get('id'))), None)
        if not f:
            return
        if cierra:
            return f.cerrar()
        estaba = f.ficho is not None
        if f.soltar() and not estaba:
            return
        f.abrir()
        if not estaba:
            f.centrar()

    def alternar(k):
        """Ctrl+Alt+número: abre lo minimizado y minimiza lo abierto."""
        f = con_numero(k)
        if not f:
            return
        if f.soltar() and not f.ficho:
            return
        if f.ficho:
            f.volver()
        else:
            f.esconder()

    def cerrar_sesiones(m=None):
        """Borra sesiones, permisos y todo lo que las páginas guardaron."""
        f = n.compartido.get('olvidar_paginas_pendientes')
        if f:
            f()
        for v in [v for v in TODAS if v.tipo == 'pagina']:
            v.cerrar()
        _web['permisos'].clear()
        datos = _web['datos']
        _web.update(contexto=None, datos=None)

        def borrar(intento=0):
            d = n.datos / 'pagina'
            shutil.rmtree(d, ignore_errors=True)
            if d.exists() and intento < 12:
                GLib.timeout_add(700, lambda: (borrar(intento + 1), False)[1])
                return
            try:
                (n.datos / 'descargas.txt').unlink()
            except OSError:
                pass
            n.mandar({'op': 'sesiones', 'bien': not d.exists()})

        if datos:
            def limpio(o, res, *_):
                try:
                    o.clear_finish(res)
                except GLib.Error as x:
                    n.registro('borrar sesiones: %s' % x.message)
                borrar()
            datos.clear(WebKit2.WebsiteDataTypes.ALL, 0, None, limpio)
        else:
            borrar()

    n.ops['fijaabre'] = lambda m: con_fija(m, False)
    n.ops['fijacierra'] = lambda m: con_fija(m, True)
    n.ops['fijaimg'] = lambda m: fijar()
    n.ops['sincaptura'] = descartar
    n.ops['cierrasesiones'] = cerrar_sesiones
    n.compartido.update(atajo_fija=alternar, fijar_direccion=fijar_direccion, fijar_foto=fijar_foto, recibir_captura=recibir, fijar=fijar, leer_fijadas=leer_abiertas)
    n.al('listo', lambda *_: avisar(n))
