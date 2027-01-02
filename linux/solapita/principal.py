"""Punto de entrada: instancia única, opciones y carga de los módulos."""
import argparse
import gc
import importlib
import os
import sys
import traceback
from pathlib import Path

if __package__ in (None, ''):  # python3 linux/solapita/principal.py
    aqui = Path(__file__).resolve().parent
    sys.path = [p for p in sys.path if Path(p or '.').resolve() != aqui]
    sys.path.insert(0, str(aqui.parent))

from solapita import idiomas, sistema

APP_ID = 'io.github.mr_axel.Solapita'
MODULOS = ('sistema', 'accesos', 'clima', 'luz', 'red', 'musica', 'calendarios', 'memoria',
           'captura', 'fijadas', 'mesas', 'mods', 'ia', 'juego', 'acciones', 'macros', 'sigue')


def opciones(args):
    p = argparse.ArgumentParser(prog='solapita', allow_abbrev=False)
    p.add_argument('--frente', action='store_true', help='trae la barra al frente')
    p.add_argument('--juego', action='store_true', help='abre el panel del modo juego')
    p.add_argument('--recorte', action='store_true', help='recorta la pantalla')
    p.add_argument('--fija', type=int, metavar='N', help='abre o minimiza lo fijado con ese número')
    p.add_argument('--macro', type=int, metavar='N', help='corre la pregunta guardada en la tecla N')
    p.add_argument('--datos', metavar='DIR', help='carpeta de datos de prueba')
    p.add_argument('--visible', action='store_true', help='en prueba: dibujar en pantalla')
    p.add_argument('--salir', action='store_true', help='cierra la que está abierta')
    p.add_argument('--limpiar', action='store_true', help='quita los atajos y el arranque de tu sesión')
    p.add_argument('--version', action='store_true')
    return p.parse_args(args)


def main(argv=None):
    argv = list(sys.argv[1:] if argv is None else argv)
    o = opciones(argv)
    if o.version:
        print(sistema.version())
        return 0

    # GTK lee GDK_BACKEND una sola vez, al importarse. Después se repone para que
    # los programas que abramos no queden forzados a XWayland.
    antes = os.environ.get('GDK_BACKEND')
    os.environ['GDK_BACKEND'] = 'x11'
    import gi
    gi.require_version('Gtk', '3.0')
    gi.require_version('Gdk', '3.0')
    gi.require_version('GdkX11', '3.0')
    gi.require_version('WebKit2', '4.1')
    from gi.repository import Gio, GLib

    if o.salir or o.limpiar:
        app = Gio.Application(application_id=APP_ID)
        app.register(None)
        if app.get_is_remote():
            app.activate_action('salir', None)
            app.get_dbus_connection().flush_sync(None)
        if o.limpiar:
            sistema.limpiar(o.datos)
        return 0

    # la limpieza de memoria va siempre en el hilo principal: si corre en otro y le toca una página web ya cerrada,
    # WebKit corta el programa entero
    gc.disable()
    GLib.timeout_add_seconds(20, lambda: (gc.collect(), True)[1])
    GLib.set_prgname(APP_ID)
    GLib.set_application_name('Solapita')
    from gi.repository import Gtk
    if antes is None:
        del os.environ['GDK_BACKEND']
    else:
        os.environ['GDK_BACKEND'] = antes
    if not Gtk.init_check(sys.argv)[0]:
        print('Solapita necesita una pantalla X11 o XWayland.', file=sys.stderr)
        return 1

    from solapita.nucleo import Nucleo
    from solapita.ventana import Ventana

    banderas = Gio.ApplicationFlags.HANDLES_COMMAND_LINE
    if o.datos:
        banderas |= Gio.ApplicationFlags.NON_UNIQUE
    app = Gio.Application(application_id=APP_ID, flags=banderas)
    estado = {}

    def arrancar(o):
        n = Nucleo(str(Path(o.datos).resolve()) if o.datos else None)
        sys.excepthook = lambda t, v, tb: n.registro(''.join(traceback.format_exception(t, v, tb)))
        n.compartido['app'] = app
        idiomas.elegir(n)
        v = Ventana(n, app, corrida=6000 if o.datos and not o.visible else 0)
        estado.update(n=n, v=v)
        for nombre in MODULOS:
            try:
                importlib.import_module('solapita.' + nombre).iniciar(n)
            except Exception:
                n.registro('módulo %s:\n%s' % (nombre, traceback.format_exc()))
        GLib.timeout_add_seconds(1, lambda: (n.avisar('segundo'), True)[1])
        app.hold()
        v.iniciar()

    def linea(app, cl):
        try:
            o = opciones(cl.get_arguments()[1:])
        except SystemExit:
            return 2
        nueva = not estado
        if nueva:
            try:
                arrancar(o)
            except Exception:
                traceback.print_exc()
                app.quit()
                return 1
        n, v = estado['n'], estado['v']
        for pedido, clave in ((o.juego, 'atajo_juego'), (o.recorte, 'atajo_recorte')):
            if pedido:
                f = n.compartido.get(clave)
                if f:
                    n.en_ui(f)
                else:
                    n.registro('sin %s: el módulo no cargó' % clave)
        if o.fija and not nueva:
            n.en_ui(n.compartido.get('atajo_fija', lambda k: None), o.fija)
        if o.macro and not nueva:
            n.en_ui(n.compartido.get('atajo_macro', lambda k: None), o.macro)
        if o.frente:
            v.al_frente()
        elif not nueva and not (o.juego or o.recorte or o.fija or o.macro):
            v.al_frente(alternar=False)  # abrirla de nuevo desde el menú la trae
        return 0

    def salir(*_):
        if estado:
            estado['n'].avisar('cerrar')
        app.quit()

    accion = Gio.SimpleAction.new('salir', None)
    accion.connect('activate', salir)
    app.add_action(accion)
    app.connect('command-line', linea)
    for senal in (2, 15):  # Ctrl+C y cierre de sesión
        GLib.unix_signal_add(GLib.PRIORITY_DEFAULT, senal, lambda: (salir(), False)[1])
    return app.run([sys.argv[0]] + argv)


if __name__ == '__main__':
    sys.exit(main())
