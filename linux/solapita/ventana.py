"""La ventana: barra sin bordes a la derecha, la vista web, el puente y los estados."""
import json
import math
import os
from pathlib import Path
from urllib.parse import unquote, urlparse

import cairo
import gi

gi.require_version('Soup', '3.0')
from gi.repository import Gdk, GdkX11, Gio, GLib, Gtk, Soup, WebKit2

from solapita import idiomas, memoria, sistema
from solapita.idiomas import T

ANCHO, MARGEN = 332, 12
ORIGEN = 'solapita://app/'
CSP = ("default-src 'self'; img-src 'self' data:; style-src 'self' 'unsafe-inline'; connect-src 'none'; "
       "object-src 'none'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'")
TIPOS = {'.html': 'text/html', '.css': 'text/css', '.js': 'text/javascript', '.svg': 'image/svg+xml', '.png': 'image/png'}
# window.chrome.webview, como en WebView2: la interfaz no sabe que está en otro motor
PUENTE = """(()=>{const oyentes=[];window.chrome=window.chrome||{};
window.chrome.webview={postMessage:o=>webkit.messageHandlers.solapita.postMessage(JSON.stringify(o)),
addEventListener:(t,f)=>{if(t==='message')oyentes.push(f)},
removeEventListener:(t,f)=>{const i=oyentes.indexOf(f);if(t==='message'&&i>=0)oyentes.splice(i,1)}};
window.__solapita=s=>{const data=JSON.parse(s);oyentes.forEach(f=>{try{f({data})}catch(e){console.error(e)}})}})();"""
# esquinas redondeadas: el fondo lo pinta un bloque propio y la ventana queda transparente
ESTILO = """html{background:rgba(0,0,0,.004)!important}body{background:transparent!important;font-family:"Ubuntu Sans","Ubuntu",sans-serif}
body::before{content:"";position:fixed;inset:0;background:var(--f);border-radius:12px;z-index:-1}"""


def _sin_adornos(w):
    w.set_decorated(False)
    w.set_skip_taskbar_hint(True)
    w.set_skip_pager_hint(True)
    w.stick()
    visual = w.get_screen().get_rgba_visual()
    if visual:
        w.set_visual(visual)
    w.set_app_paintable(True)


def _limpiar_fondo(_w, cr):
    cr.set_operator(cairo.OPERATOR_SOURCE)
    cr.set_source_rgba(0, 0, 0, 0)
    cr.paint()
    cr.set_operator(cairo.OPERATOR_OVER)
    return False


TIRA = 34, 88  # la solapita del borde


def suave(x):
    x = 1 - max(0, min(1, x))
    return 1 - x ** 3


class Fluidez:
    """Cuándo conviene animar: se decide solo, según la PC y cómo viene andando."""
    lentas = 0

    @classmethod
    def hay(cls):
        g = Gtk.Settings.get_default()
        return cls.lentas < 2 and bool(g and g.get_property('gtk-enable-animations')) and cls.alcanza(memoria.mensaje(memoria._leer('/proc/meminfo')), os.cpu_count() or 1)

    @staticmethod
    def alcanza(m, nucleos):
        return bool(m) and nucleos >= 4 and m['total'] >= 5.5 and m['uso'] < 92

    @classmethod
    def anotar(cls, cuadros, ms):
        """Si salió a los saltos dos veces, no se anima más hasta reiniciar."""
        mala = ms > 300 if cuadros < 3 else ms / cuadros > 45
        cls.lentas = cls.lentas + 1 if mala else max(0, cls.lentas - 1)


def animar(ms, paso, fin=None):
    """Llama a paso(0..1) hasta terminar. Devuelve cómo cortarla."""
    t0, cuenta, viva = GLib.get_monotonic_time(), [0], [True]

    def tic():
        if not viva[0]:
            return False
        cuenta[0] += 1
        pasaron = (GLib.get_monotonic_time() - t0) / 1000
        paso(suave(pasaron / ms))
        if pasaron < ms:
            return True
        viva[0] = False
        Fluidez.anotar(cuenta[0], pasaron)
        if fin:
            fin()
        return False
    GLib.timeout_add(15, tic)
    return lambda: viva.__setitem__(0, False)


class Borde(Gtk.Window):
    """Ventanita pegada al borde. Sin consultar el mouse: en Wayland solo llegan los eventos propios."""

    def __init__(self, titulo, entra, sale, clic=None, dibujo=None):
        super().__init__(title=titulo)
        _sin_adornos(self)
        self.set_type_hint(Gdk.WindowTypeHint.DOCK)
        self.set_accept_focus(False)
        self.set_keep_above(True)
        self.encima, self.dibujo, self.abierta, self._corta = False, dibujo, 0, None
        self.add_events(Gdk.EventMask.ENTER_NOTIFY_MASK | Gdk.EventMask.LEAVE_NOTIFY_MASK | Gdk.EventMask.BUTTON_PRESS_MASK)
        self.connect('draw', self._pintar)
        self.connect('enter-notify-event', lambda w, e: self._cambia(True, entra, e))
        self.connect('leave-notify-event', lambda w, e: self._cambia(False, sale, e))
        if clic:
            self.connect('button-press-event', lambda *_: (clic(), True)[1])
            self.connect('realize', lambda w: w.get_window().set_cursor(Gdk.Cursor.new_from_name(w.get_display(), 'pointer')))

    def _cambia(self, encima, f, e):
        self.encima = encima
        if self.dibujo:
            self._abrir(1 if encima else 0)
        f(e)
        return False

    def _abrir(self, a):
        if self._corta:
            self._corta()
        de = self.abierta

        def paso(x):
            self.abierta = de + (a - de) * x
            self.queue_draw()
        self._corta = animar(160, paso) if Fluidez.hay() else paso(1)

    def _pintar(self, w, cr):
        _limpiar_fondo(w, cr)
        # una zona casi invisible: sin ella no habría dónde acertarle
        cr.set_source_rgba(0, 0, 0, 0.004)
        cr.paint()
        if self.dibujo:
            self.dibujo(self, cr)
        return True

    def poner(self, x, y, ancho, alto):
        self.set_size_request(ancho, alto)
        self.resize(ancho, alto)
        self.move(x, y)


class Ventana:
    def __init__(self, n, app, corrida=0):
        self.n, self.app, self.corrida = n, app, corrida
        self.por_ciento = sistema.ancho_de(n.leer_texto('ancho.txt'))
        self.dentro = False
        t = n.leer_texto('ajustes.txt').strip()
        self.fijada, self.escondida = t == 'fijada', t == 'escondida'
        self.arriba = self.por_borde = self.panel = self.lista = self.dialogo = False
        self._entrada = self._salida_borde = 0
        self.arrastrada, self._esquina, self._lugar = False, (0, 0), None
        self._area = self._indicador = self._item_visible = None
        self.velo, self._claro, self._corta, self._yendose, self.configurando = 1, 1, None, False, False

        w = self.gtk = Gtk.Window(title='Solapita')
        _sin_adornos(w)
        w.set_focus_on_map(False)
        w.add_events(Gdk.EventMask.PROPERTY_CHANGE_MASK | Gdk.EventMask.ENTER_NOTIFY_MASK | Gdk.EventMask.LEAVE_NOTIFY_MASK)
        w.connect('draw', _limpiar_fondo)
        w.connect('delete-event', lambda *_: (self.ajustar(False, True), True)[1])
        w.connect('focus-in-event', self._con_foco)
        w.connect('focus-out-event', self._sin_foco)
        w.connect('enter-notify-event', self._entra)
        w.connect('leave-notify-event', self._sale)
        self._armar_web()

        self.tira = Borde('Solapita, pestaña', lambda e: None, lambda e: None,
                          clic=lambda: self.ajustar(False, False), dibujo=self._pestana)
        self.tira.set_tooltip_text(T('Mostrar la barra'))
        self.franja = Borde('Solapita, borde', self._toca_borde, self._deja_borde)

        pantalla, display = w.get_screen(), w.get_display()
        for objeto, senales in ((pantalla, ('monitors-changed', 'size-changed')), (display, ('monitor-added', 'monitor-removed'))):
            for s in senales:
                objeto.connect(s, lambda *_: n.en_ui(self.ubicar))
        self._tema()

        n.compartido.update(ventana=self, panel_juego=self.panel_juego, cerrar_panel=self.cerrar_panel)
        n.conectar_salida(self._mandar)
        n.al('segundo', self._vigilar_area)

    # ---- la vista web
    def _armar_web(self):
        base = self.n.datos / 'web'
        datos = WebKit2.WebsiteDataManager(base_data_directory=str(base), base_cache_directory=str(base / 'cache'))
        contexto = WebKit2.WebContext.new_with_website_data_manager(datos)
        contexto.register_uri_scheme('solapita', self._servir)
        contexto.get_security_manager().register_uri_scheme_as_secure('solapita')
        self.raiz = sistema.carpeta_web()
        ucm = self.ucm = WebKit2.UserContentManager()
        ucm.connect('script-message-received::solapita', self._llego)
        ucm.register_script_message_handler('solapita')
        arriba = WebKit2.UserContentInjectedFrames.TOP_FRAME
        self._guiones()
        ucm.add_style_sheet(WebKit2.UserStyleSheet(ESTILO, arriba, WebKit2.UserStyleLevel.USER, None, None))
        self.web = WebKit2.WebView(web_context=contexto, user_content_manager=ucm)
        a = self.web.get_settings()
        a.set_enable_developer_extras(False)
        a.set_allow_file_access_from_file_urls(False)
        a.set_allow_universal_access_from_file_urls(False)
        a.set_javascript_can_open_windows_automatically(False)
        self.web.set_background_color(Gdk.RGBA(0, 0, 0, 0))
        self.web.connect('decide-policy', self._navega)
        self.web.connect('context-menu', lambda *_: True)
        self.web.connect('load-changed', self._cargando)
        self.web.connect('web-process-terminated', self._se_cayo)
        self.web.show()
        self.gtk.add(self.web)

    def _guiones(self):
        arriba, cuando = WebKit2.UserContentInjectedFrames.TOP_FRAME, WebKit2.UserScriptInjectionTime
        self.ucm.remove_all_scripts()
        for texto, t in ((PUENTE, cuando.START), (idiomas.guion(), cuando.START),
                         (Path(__file__).with_name('adaptar.js').read_text(encoding='utf-8'), cuando.END)):
            self.ucm.add_script(WebKit2.UserScript(texto, arriba, t, None, None))

    def cambiar_idioma(self):
        self._guiones()
        self.tira.set_tooltip_text(T('Mostrar la barra'))
        if self._indicador:
            self._indicador.set_menu(self._menu())
        self.web.reload()

    def _servir(self, pedido):
        u = urlparse(pedido.get_uri())
        f = (self.raiz / unquote(u.path).lstrip('/')).resolve()
        if u.netloc != 'app' or not f.is_relative_to(self.raiz.resolve()) or not f.is_file() or f.suffix not in TIPOS:
            return pedido.finish_error(GLib.Error.new_literal(Gio.io_error_quark(), 'no está', Gio.IOErrorEnum.NOT_FOUND))
        datos = f.read_bytes()
        r = WebKit2.URISchemeResponse.new(Gio.MemoryInputStream.new_from_bytes(GLib.Bytes.new(datos)), len(datos))
        r.set_content_type(TIPOS[f.suffix] + '; charset=utf-8')
        cabeceras = Soup.MessageHeaders.new(Soup.MessageHeadersType.RESPONSE)
        cabeceras.append('Content-Security-Policy', CSP)
        r.set_http_headers(cabeceras)
        pedido.finish_with_response(r)

    def _llego(self, _ucm, resultado):
        if not (self.web.get_uri() or '').startswith(ORIGEN):
            return
        try:
            m = json.loads(resultado.get_js_value().to_string())
        except ValueError:
            return self.n.registro('mensaje ilegible')
        if isinstance(m, dict):
            if m.get('op') == 'listo':
                self.lista = True
            self.n.recibir(m)

    def _mandar(self, texto):
        if self.lista:
            js = 'window.__solapita&&window.__solapita(%s)' % json.dumps(texto)
            if hasattr(self.web, 'evaluate_javascript'):
                self.web.evaluate_javascript(js, -1, None, None, None, None)
            else:
                self.web.run_javascript(js, None, None)

    def _navega(self, _web, decision, tipo):
        if tipo == WebKit2.PolicyDecisionType.RESPONSE:
            return False
        accion = decision.get_navigation_action()
        uri = accion.get_request().get_uri()
        if uri.startswith(ORIGEN) and tipo == WebKit2.PolicyDecisionType.NAVIGATION_ACTION:
            return False
        decision.ignore()
        if accion.is_user_gesture() and urlparse(uri).scheme in ('http', 'https'):
            self.n.abrir(uri)
        return True

    def _cargando(self, _web, evento):
        if evento == WebKit2.LoadEvent.STARTED:
            self.lista = False

    def _se_cayo(self, _web, motivo):
        self.n.registro('Falló la vista web: %s' % motivo.value_nick)
        GLib.timeout_add_seconds(2, lambda: (self.web.reload(), False)[1])

    # ---- arranque
    def iniciar(self):
        self.web.load_uri(ORIGEN + 'index.html')
        self._bandeja()
        self.aclarar(sistema.claras(self.n.leer_texto('transparencia.txt'))[0])
        self.ubicar()
        self.acomodar()

    # ---- posición
    def _monitor(self):
        d = self.gtk.get_display()
        return d.get_primary_monitor() or d.get_monitor(0)

    def _medidas(self):
        a = self._monitor().get_workarea()
        return a.x, a.y, a.width, a.height

    def ubicar(self):
        x, y, an, al = self._area = self._medidas()
        if not self.panel:
            alto, ancho = max(200, al - 2 * MARGEN), ANCHO * self.por_ciento // 100
            self.gtk.set_size_request(ancho, alto)
            self.gtk.resize(ancho, alto)
            self.gtk.move(x + an - ancho - MARGEN + self.corrida, y + MARGEN)
        self.tira.poner(x + an - TIRA[0] + self.corrida, y + 40, *TIRA)
        self._ubicar_franja()

    @property
    def sola(self):
        """Se esconde sola: sin solapita, aparece al llevar el mouse al borde. Fijada manda, y se queda."""
        return bool(self.n.compartido.get('general', {}).get('auto')) and not self.fijada

    @property
    def oculta(self):
        # con Configuración abierta espera: si no, se iría en medio de un cambio
        return (self.escondida or self.sola) and not (self.configurando and self.gtk.get_visible() and not self._yendose)

    def al_configurar(self, abierta):
        antes, self.configurando = self.configurando, abierta
        if antes and not abierta and self.gtk.get_visible() and self.oculta and not self.por_borde:
            self.acomodar()

    def _ubicar_franja(self):
        x, y, an, al = self._area
        # escondida: la mitad central de la última columna. Asomada: todo el margen, para que no se vaya
        ancho, y0, alto = (MARGEN, y, al) if self.por_borde else (1, y + al // 4, al // 2)
        if self.sola and not self.por_borde and self.n.compartido.get('general', {}).get('borde', True):
            y0, alto = y + 48, al - 98  # en las puntas están la X de las ventanas maximizadas y otros botones
        self.franja.poner(x + an - ancho + self.corrida, y0, ancho, alto)

    def _vigilar_area(self):
        if self._medidas() != self._area:
            self.ubicar()

    # ---- estados
    def nivel(self, sube):
        self.arriba = sube
        if sube:
            self.gtk.set_keep_below(False)
            self.gtk.set_keep_above(True)
            if self.gtk.get_window():
                self.gtk.get_window().raise_()
        else:
            self.gtk.set_keep_above(False)
            self.gtk.set_keep_below(True)
        self._bordes()

    def _bordes(self):
        escondida = self.escondida and not self.sola and (not self.gtk.get_visible() or self._yendose) and not self.panel
        if not escondida:
            self.tira.abierta = 0
        self.tira.set_visible(escondida)
        self.franja.set_visible(not self.panel and (self.por_borde or not self.arriba or self._yendose or not self.gtk.get_visible()))
        if self._area:
            self._ubicar_franja()

    def mostrar(self):
        if self.gtk.get_visible() and not self._yendose:
            return
        self._cortar()
        if not self.gtk.get_visible():
            self._velar(0 if self._anima() else 1)
            self.gtk.show()
            self.ubicar()
        self._pasar(1, 190)
        self._bordes()

    def _ocultar(self):
        self.arriba = self.por_borde = False
        if not self.gtk.get_visible() or self._yendose:
            return self._bordes()
        self._cortar()
        self._yendose = True
        self._pasar(0, 140, self._ya_oculta)
        self._bordes()

    def _ya_oculta(self):
        self._yendose = False
        self.gtk.hide()
        self._velar(1)
        self._bordes()

    # ---- transición al aparecer y al irse
    def _anima(self):
        return not self.panel and (not self.n.prueba or 'SOLAPITA_FLUIDA' in os.environ) and Fluidez.hay()

    def _cortar(self):
        if self._corta:
            self._corta()
        self._corta, self._yendose = None, False

    def _velar(self, v):
        self.velo = v
        self.gtk.set_opacity(self._claro * v)

    def _pasar(self, a, ms, fin=None):
        de = self.velo
        if de == a or not self._anima():
            self._velar(a)
            return fin() if fin else None
        self._corta = animar(ms, lambda x: self._velar(de + (a - de) * x), fin)

    def acomodar(self):
        foco = self.gtk.has_toplevel_focus()
        if self.panel:
            self.mostrar()
            return self.nivel(True)
        if self.oculta and not foco:
            return self._ocultar()
        self.mostrar()
        # detrás de las ventanas salvo fijada; una pantalla completa igual la tapa (lo hace GNOME)
        self.nivel(self.fijada or foco)

    def al_frente(self, foco=True, alternar=True):
        # el mismo atajo la devuelve a su lugar
        if foco and alternar and not self.panel and self.arriba and self.gtk.has_toplevel_focus():
            self.por_borde = False
            if self.oculta:
                return self._ocultar()
            return self.nivel(self.fijada)
        self.por_borde = not foco
        self.mostrar()
        self.nivel(True)
        if foco:
            self.enfocar()
            self.n.mandar({'op': 'foco'})

    def ensanchar(self, v):
        self.por_ciento = sistema.ancho_de(v)
        self.n.escribir_texto('ancho.txt', str(self.por_ciento))
        self.ubicar()

    def asomar_un_rato(self):
        """Aparece sin tomar el teclado. Se va al sacarle el mouse o, si nadie la toca, a los 8 segundos."""
        if self.panel or self.gtk.has_toplevel_focus():
            return
        self.al_frente(foco=False)
        GLib.timeout_add_seconds(8, lambda: (None if self.dentro else self._irse_pronto(), False)[1])

    def enfocar(self):
        v = self.gtk.get_window()
        # sin la hora del servidor, GNOME ignora el pedido de foco que llega por D-Bus
        hora = GdkX11.x11_get_server_time(v) if isinstance(v, GdkX11.X11Window) else Gtk.get_current_event_time()
        self.gtk.present_with_time(hora)
        self.web.grab_focus()

    def ajustar(self, fijada, escondida):
        self.fijada, self.escondida, self.por_borde = fijada, escondida, False
        self.n.escribir_texto('ajustes.txt', 'fijada' if fijada else 'escondida' if escondida else 'escritorio')
        if self._item_visible and self._item_visible.get_active() == escondida:
            self._item_visible.set_active(not escondida)
        self.avisar_ajustes()
        if escondida and not self.panel:
            self._ocultar()
        else:
            self.acomodar()

    def avisar_ajustes(self):
        self.n.mandar({'op': 'ajustes', 'fijada': self.fijada, 'escondida': self.escondida})

    def aclarar(self, porciento):
        """Transparencia de toda la ventana, 0 a 40 %."""
        self._claro = 1 - max(0, min(40, porciento)) / 100
        self.gtk.set_opacity(self._claro * self.velo)

    def _con_foco(self, *_):
        self._cancelar('_salida_borde')
        if not self.panel:
            self.nivel(True)
        return False

    def _sin_foco(self, *_):
        def revisar():
            if not self.gtk.has_toplevel_focus() and not self.dialogo and not self.panel and self.gtk.get_visible():
                self.por_borde = False
                self.acomodar()
            return False
        GLib.timeout_add(150, revisar)
        return False

    # ---- borde de la pantalla
    def _cancelar(self, cual):
        if getattr(self, cual):
            GLib.source_remove(getattr(self, cual))
            setattr(self, cual, 0)

    def _toca_borde(self, e):
        self._cancelar('_salida_borde')
        apretado = e.state & (Gdk.ModifierType.BUTTON1_MASK | Gdk.ModifierType.BUTTON3_MASK)
        if not self.por_borde and not apretado:
            def asoma():
                self._entrada = 0
                self.al_frente(foco=False)
                return False
            self._cancelar('_entrada')
            self._entrada = GLib.timeout_add(150 if self.sola else 400, asoma)

    def _deja_borde(self, _e):
        self._cancelar('_entrada')
        self._irse_pronto()

    def _irse_pronto(self):
        def irse():
            self._salida_borde = 0
            if self.por_borde and not self.gtk.has_toplevel_focus():
                self.por_borde = False
                self.acomodar()
            return False
        self._cancelar('_salida_borde')
        if self.por_borde:
            self._salida_borde = GLib.timeout_add(500, irse)

    def _entra(self, _w, e):
        self.dentro = True
        self._cancelar('_salida_borde')
        return False

    def _sale(self, _w, e):
        if e.detail != Gdk.NotifyType.INFERIOR:
            self.dentro = False
            self._irse_pronto()
        return False

    def _pestana(self, w, cr):
        """Quieta es una rayita separada del borde; con el mouse encima se abre en un botón."""
        k = w.abierta
        oscuro = Gtk.Settings.get_default().get_property('gtk-application-prefer-dark-theme')
        acento = (102, 194, 187) if oscuro else (15, 116, 109)
        quieto = (236, 241, 243, 165) if oscuro else (40, 52, 60, 150)
        abierto = (36, 44, 50, 244) if oscuro else (255, 255, 255, 250)

        def pone(a, b):
            cr.set_source_rgba(*[(p + (q - p) * k) / 255 for p, q in zip(a, b)])
        ancho, alto = 5 + 21 * k, 50 + 18 * k
        x, y, r = TIRA[0] - 4 - ancho, (TIRA[1] - alto) / 2, min(ancho / 2, 9)
        cr.new_sub_path()
        cr.arc(x + r, y + r, r, math.pi, 1.5 * math.pi)
        cr.arc(x + ancho - r, y + r, r, 1.5 * math.pi, 2 * math.pi)
        cr.arc(x + ancho - r, y + alto - r, r, 0, 0.5 * math.pi)
        cr.arc(x + r, y + alto - r, r, 0.5 * math.pi, math.pi)
        cr.close_path()
        pone(quieto, abierto)
        cr.fill_preserve()
        # un filo del tono contrario: se distingue sobre fondos claros y oscuros
        pone((0, 0, 0, 90) if oscuro else (255, 255, 255, 120), acento + (110,))
        cr.set_line_width(1)
        cr.stroke()
        a = max(0, k * 1.6 - .6)
        if a:
            cx, cy, d = x + ancho / 2, TIRA[1] / 2, 4
            cr.set_source_rgba(*[c / 255 for c in acento], a)
            cr.set_line_width(2)
            cr.set_line_cap(cairo.LINE_CAP_ROUND)
            cr.set_line_join(cairo.LINE_JOIN_ROUND)
            cr.move_to(cx + d / 2, cy - 1.5 * d)
            cr.line_to(cx - d / 2, cy)
            cr.line_to(cx + d / 2, cy + 1.5 * d)
            cr.stroke()

    # ---- panel del modo juego
    def panel_juego(self, alto, ancho=360):
        x, y, an, al = self._medidas()
        g = self._monitor().get_geometry()  # sobre un juego vale la pantalla entera
        ancho, alto = min(int(ancho), g.width - 24), min(int(alto), g.height - 2 * MARGEN)
        if self.panel and not self.arrastrada:
            px, py = self._esquina
        elif self.panel:  # la movieron: crece desde donde la dejaron
            self.arrastrada = False
            (vx, vy), (va, vh) = self.gtk.get_position(), self.gtk.get_size()
            px, py = vx + va - self.corrida, vy + vh
        else:
            px, py = sistema.punto_panel(self.n.leer_texto('panel.txt'), (g.x + g.width - MARGEN, g.y + g.height - MARGEN))
        # el punto guardado es la esquina de abajo a la derecha: el panel crece hacia arriba
        izq = max(g.x, min(px - ancho, g.x + g.width - ancho))
        arriba = max(g.y, min(py - alto, g.y + g.height - alto))
        recien, self.panel, self.por_borde = not self.panel, True, False
        self._cortar()
        self._velar(1)
        if recien:
            self.arrastrada = False
        self._esquina = px, py
        self.gtk.set_size_request(ancho, alto)
        self.gtk.resize(ancho, alto)
        lugar = self._lugar = izq + self.corrida, arriba
        self.gtk.move(*lugar)

        # GNOME corrige la posición con el tamaño anterior, así que se repite cuando ya tomó el nuevo
        def otra_vez():
            if self.panel and not self.arrastrada and self._lugar == lugar:
                self.gtk.move(*lugar)
            return False
        for ms in (60, 200, 500):
            GLib.timeout_add(ms, otra_vez)
        self.mostrar()
        self.nivel(True)
        if recien:
            self.enfocar()

    def cerrar_panel(self):
        if not self.panel:
            return
        self.panel = False
        self.aclarar(sistema.claras(self.n.leer_texto('transparencia.txt'))[0])
        self.ubicar()
        if self.oculta:
            return self._ocultar()
        self.nivel(self.fijada)

    # ---- tema claro u oscuro, el de GNOME
    def _tema(self):
        fuente = Gio.SettingsSchemaSource.get_default()
        esquema = fuente and fuente.lookup('org.gnome.desktop.interface', True)
        if not esquema or not esquema.has_key('color-scheme'):
            return
        self._gnome = Gio.Settings.new('org.gnome.desktop.interface')

        def poner(*_):
            oscuro = self._gnome.get_string('color-scheme') == 'prefer-dark'
            Gtk.Settings.get_default().set_property('gtk-application-prefer-dark-theme', oscuro)
            if getattr(self, 'tira', None):
                self.tira.queue_draw()
        self._gnome.connect('changed::color-scheme', poner)
        poner()

    # ---- ícono de arriba, si está el paquete
    def _bandeja(self):
        try:
            gi.require_version('AyatanaAppIndicator3', '0.1')
            from gi.repository import AyatanaAppIndicator3 as Indicador
        except (ValueError, ImportError):
            return
        self._indicador = Indicador.Indicator.new('solapita', 'io.github.mr_axel.Solapita', Indicador.IndicatorCategory.APPLICATION_STATUS)
        self._indicador.set_status(Indicador.IndicatorStatus.ACTIVE)
        self._indicador.set_title('Solapita')
        self._indicador.set_menu(self._menu())

    def _menu(self):
        menu = Gtk.Menu()

        def item(texto, f, marcado=None):
            i = Gtk.MenuItem(label=texto) if marcado is None else Gtk.CheckMenuItem(label=texto)
            if marcado is None:
                i.connect('activate', lambda *_: f())
            else:
                i.set_active(marcado)
                i.connect('toggled', lambda w: f(w.get_active()))
            menu.append(i)
            return i

        def visible(si):
            if si == self.escondida:
                self.ajustar(False, not si)

        item(T('Traer al frente (Ctrl+Alt+B)'), lambda: self.al_frente(alternar=False))
        self._item_visible = item(T('Visible en el escritorio'), visible, not self.escondida)
        arranque = item(T('Abrir al iniciar sesión'), lambda si: self.n.recibir({'op': 'arranque', 'v': si}), sistema.arranca(self.n))
        menu.connect('show', lambda *_: arranque.set_active(sistema.arranca(self.n)))
        item(T('Salir'), lambda: self.app.activate_action('salir', None))
        menu.show_all()
        return menu
