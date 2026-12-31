"""Los accesos: programas del sistema, páginas y los que agregue la persona.

Arriba no se importa gi: lo puro se prueba en cualquier máquina.
"""
import base64
import uuid
from urllib.parse import urlsplit, urlunsplit

from solapita.idiomas import T

# id, nombre, destino (web) o lista de .desktop candidatos, dibujo
BASE = (
    ('calc', 'Calculadora', ('org.gnome.Calculator.desktop', 'gnome-calculator_gnome-calculator.desktop'), ''),
    ('captura', 'Captura', (), ''),
    ('carpetas', 'Archivos', ('org.gnome.Nautilus.desktop',), ''),
    ('terminal', 'Terminal', ('org.gnome.Terminal.desktop', 'org.gnome.Ptyxis.desktop', 'org.gnome.Console.desktop'), 'consola'),
    ('bloc', 'Editor de texto', ('org.gnome.TextEditor.desktop', 'org.gnome.gedit.desktop'), ''),
    ('tareas', 'Monitor del sistema', ('org.gnome.SystemMonitor.desktop', 'gnome-system-monitor.desktop'), ''),
    ('ajustes', 'Ajustes', ('org.gnome.Settings.desktop', 'gnome-control-center.desktop'), ''),
    ('gmail', 'Gmail', 'https://mail.google.com', ''),
    ('gcal', 'Google Calendar', 'https://calendar.google.com', ''),
    ('drive', 'Google Drive', 'https://drive.google.com', ''),
    ('github', 'GitHub', 'https://github.com', ''),
    ('claude', 'Claude', 'https://claude.ai', ''),
    ('whatsapp', 'WhatsApp', 'https://web.whatsapp.com', ''),
    ('youtube', 'YouTube', 'https://www.youtube.com', ''),
    ('ytmusic', 'YouTube Music', 'https://music.youtube.com', ''),
    ('spotify', 'Spotify', 'https://open.spotify.com', ''),
)
# si está instalada la app se abre esa; si no, la web
APPS = {'claude': ('claude.desktop', 'claude-desktop.desktop'),
        'spotify': ('spotify_spotify.desktop', 'com.spotify.Client.desktop', 'spotify.desktop')}
# páginas instaladas como app desde Chrome, Chromium, Edge o Brave
INSTALABLES = ('youtube', 'ytmusic', 'gmail', 'gcal', 'whatsapp')
NAVEGADORES = ('chrome-', 'chromium-', 'msedge-', 'brave-')


# ---- puro
def leer_estado(guardado):
    if not isinstance(guardado, dict):
        return {'activos': ['calc', 'captura'], 'propios': []}
    propios = [{k: str(a.get(k, '')) for k in ('id', 'nombre', 'destino', 'icono', 'dibujo')}
               for a in guardado.get('propios') or [] if isinstance(a, dict) and a.get('id')]
    return {'activos': [str(i) for i in guardado.get('activos') or []], 'propios': propios}


def web_valida(url):
    """La dirección completa, o '' si no sirve."""
    url = url.strip()
    if url and '://' not in url:
        url = 'https://' + url
    try:
        u = urlsplit(url)
        u.port  # un puerto que no es número revienta acá
    except ValueError:
        return ''
    if u.scheme.lower() not in ('http', 'https') or not u.hostname or any(c.isspace() for c in url):
        return ''
    return urlunsplit((u.scheme.lower(), u.netloc, u.path or '/', u.query, u.fragment))


def nombre_de(url):
    return (urlsplit(url).hostname or '').replace('www.', '')


def propio(nombre, destino, icono='', dibujo=''):
    return {'id': uuid.uuid4().hex, 'nombre': nombre[:40], 'destino': destino, 'icono': icono, 'dibujo': dibujo}


def lista_mensaje(estado, hay_app):
    """El mensaje 'accesos', con los mismos campos que en Windows. Limpia los activos que ya no existen."""
    todos = [{'id': i, 'nombre': T(nombre), 'icono': '', 'dibujo': dibujo, 'propio': False} for i, nombre, _d, dibujo in BASE]
    todos += [{'id': a['id'], 'nombre': a['nombre'], 'icono': a['icono'], 'dibujo': a['dibujo'], 'propio': True}
              for a in estado['propios']]
    hay = {a['id'] for a in todos}
    activos = estado['activos'] = [i for i in estado['activos'] if i in hay]
    for a in todos:
        a['app'] = bool(hay_app(a['id']))
        a['activo'] = activos.index(a['id']) if a['id'] in activos else -1
    return {'op': 'accesos', 'lista': todos}


# ---- con pantalla
def iniciar(n):
    from gi.repository import Gdk, Gio, GLib, Gtk

    estado = {'activos': [], 'propios': []}
    dialogo = []

    def info(*ids):
        for i in ids:
            try:
                return Gio.DesktopAppInfo.new(i)
            except TypeError:  # no existe
                continue
        return None

    instaladas = {}

    def buscar_instaladas():
        instaladas.clear()
        nombres = {nombre.casefold(): i for i, nombre, _d, _x in BASE if i in INSTALABLES}
        for a in Gio.AppInfo.get_all():
            i = nombres.get(a.get_name().casefold())
            if i and (a.get_id() or '').startswith(NAVEGADORES):
                instaladas[i] = a

    def app_de(i):
        return instaladas.get(i) or (info(*APPS[i]) if i in APPS else None)

    def avisar():
        n.mandar(lista_mensaje(estado, app_de))

    def guardar():
        avisar()  # primero: deja la lista de activos sin sobrantes
        n.escribir('accesos.json', estado)

    def listo():
        estado.update(leer_estado(n.leer('accesos.json')))
        buscar_instaladas()
        avisar()

    def lanzar(a, nombre):
        try:
            contexto = Gdk.Display.get_default().get_app_launch_context()
            if a and (n.prueba or a.launch([], contexto)):
                return n.prueba and n.registro('abriría: %s' % a.get_id())
        except GLib.Error as x:
            n.registro('%s: %s' % (nombre, x.message))
        notificar = n.compartido.get('notificar')
        if notificar:
            notificar(T('No pude abrir ') + nombre, T('Puede que se haya movido o desinstalado.'))

    def capturar():
        v = n.compartido.get('ventana')
        if v:  # se corre para no salir en la foto
            v.ajustar(False, True) if v.escondida else v.nivel(False)

        def ya():
            f = n.compartido.get('atajo_recorte')
            if f:
                n.en_ui(f)
            else:
                lanzar(info('org.gnome.Screenshot.desktop'), 'la captura')
            return False
        GLib.timeout_add(250, ya)

    def abrir(m):
        i = m.get('id')
        if i == 'captura':
            return capturar()
        for ident, nombre, destino, _dibujo in BASE:
            if ident == i:
                if isinstance(destino, tuple):
                    return lanzar(info(*destino), T(nombre))
                a = app_de(i)
                return lanzar(a, T(nombre)) if a else n.abrir(destino)
        for a in estado['propios']:
            if a['id'] == i:
                if a['destino'].startswith(('http://', 'https://')):
                    return n.abrir(a['destino'])
                return lanzar(info(a['destino']), a['nombre'])

    def ver(m):
        i = str(m.get('id', ''))
        if i in estado['activos']:
            estado['activos'].remove(i)
        else:
            estado['activos'].append(i)
        guardar()

    def borrar(m):
        i = m.get('id')
        estado['activos'] = [a for a in estado['activos'] if a != i]
        estado['propios'] = [a for a in estado['propios'] if a['id'] != i]
        guardar()

    def sumar(a):
        estado['propios'].append(a)
        estado['activos'].append(a['id'])
        guardar()

    def web(m):
        u = web_valida(str(m.get('url', '')))
        if not u:
            return n.mandar({'op': 'accerror', 'texto': T('Esa dirección no parece válida. Ejemplo: wikipedia.org')})
        sumar(propio(str(m.get('nombre', '')) or nombre_de(u), u, dibujo=str(m.get('dibujo', ''))))
        n.mandar({'op': 'accok'})

    def editar(m):
        for a in estado['propios']:
            if a['id'] == m.get('id'):
                a['nombre'] = str(m.get('nombre', ''))[:40] or a['nombre']
                a['dibujo'] = str(m.get('dibujo', ''))
                guardar()
                return n.mandar({'op': 'accok'})

    def icono_de(a):
        try:
            gicon = a.get_icon()
            datos = gicon and Gtk.IconTheme.get_default().lookup_by_gicon(gicon, 32, Gtk.IconLookupFlags.FORCE_SIZE)
            if datos:
                ok, png = datos.load_icon().save_to_bufferv('png', [], [])
                if ok:
                    return 'data:image/png;base64,' + base64.b64encode(png).decode('ascii')
        except GLib.Error as x:
            n.registro('ícono: ' + x.message)
        return ''

    def programa(_m):
        if dialogo:
            return dialogo[0].present()
        v = n.compartido.get('ventana')
        d = Gtk.Dialog(title=T('Elegí un programa'), modal=True)
        dialogo.append(d)
        d.set_default_size(360, 480)
        d.set_position(Gtk.WindowPosition.CENTER)
        d.set_keep_above(True)
        d.add_button(T('Cancelar'), Gtk.ResponseType.CANCEL)
        d.add_button(T('Agregar'), Gtk.ResponseType.OK)
        d.set_default_response(Gtk.ResponseType.OK)
        busca, lista, rollo = Gtk.SearchEntry(), Gtk.ListBox(), Gtk.ScrolledWindow()
        apps = sorted((a for a in Gio.AppInfo.get_all() if a.should_show() and a.get_id()),
                      key=lambda a: a.get_display_name().casefold())
        for a in apps:
            fila, caja = Gtk.ListBoxRow(), Gtk.Box(spacing=10, margin=6)
            fila.app = a
            gicon = a.get_icon()
            imagen = Gtk.Image.new_from_gicon(gicon, Gtk.IconSize.DND) if gicon else Gtk.Image()
            imagen.set_pixel_size(32)
            caja.pack_start(imagen, False, False, 0)
            caja.pack_start(Gtk.Label(label=a.get_display_name(), xalign=0), True, True, 0)
            fila.add(caja)
            lista.add(fila)
        lista.set_filter_func(lambda f: busca.get_text().casefold() in f.app.get_display_name().casefold())
        busca.connect('search-changed', lambda *_: lista.invalidate_filter())
        busca.set_activates_default(True)
        lista.connect('row-activated', lambda *_: d.response(Gtk.ResponseType.OK))
        rollo.add(lista)
        d.get_content_area().pack_start(busca, False, False, 6)
        d.get_content_area().pack_start(rollo, True, True, 0)

        def respuesta(_d, r):
            fila = lista.get_selected_row()
            d.destroy()
            dialogo.clear()
            if v:
                v.dialogo = False
                v.enfocar()
            if r == Gtk.ResponseType.OK and fila:
                sumar(propio(fila.app.get_display_name(), fila.app.get_id(), icono_de(fila.app)))

        d.connect('response', respuesta)
        if v:
            v.dialogo = True
            d.set_transient_for(v.gtk)
        d.show_all()
        busca.grab_focus()

    n.al('listo', listo)
    n.ops.update({'acc': abrir, 'accver': ver, 'accborrar': borrar, 'accweb': web,
                  'acceditar': editar, 'accprog': programa})
