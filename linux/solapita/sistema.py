"""Ops generales, arranque con la sesión, atajos de GNOME, avisos, reloj y versión nueva.

Arriba no se importa gi: lo puro se prueba en cualquier máquina.
"""
import datetime
import json
import os
import re
import shutil
import subprocess
import time
import urllib.request
import uuid
from pathlib import Path
from urllib.parse import quote, urlsplit

from solapita import idiomas, servicios_comun
from solapita.idiomas import T

PAGINA = 'https://github.com/MR-Axel/solapita/releases/latest'
OPINAR = 'https://axelrosso.com/solapita/opinar/'
API = 'https://api.github.com/repos/MR-Axel/solapita/releases/latest'
GENERAL = {'hora': True, 'temporizador': True, 'red': True, 'musica': True, 'juego': False,
           'clima': True, 'ram': True, 'cpu': True, 'bateria': True, 'reuniones': True, 'capturas': True, 'alcopiar': False, 'anuncios': True, 'pista': True, 'fijas': True, 'corte': True, 'auto': False, 'borde': True, 'luz': True, 'botonia': True}
BUSCADORES = {
    'google': 'https://www.google.com/search?q=', 'perplexity': 'https://www.perplexity.ai/search?q=',
    'chatgpt': 'https://chatgpt.com/?q=', 'claude': 'https://claude.ai/new?q=',
    'youtube': 'https://www.youtube.com/results?search_query=', 'maps': 'https://www.google.com/maps/search/?api=1&query=',
    'wikipedia': 'https://es.wikipedia.org/w/index.php?search=', 'github': 'https://github.com/search?q='}
VIDEO = re.compile(r'(meet\.google\.com|([\w-]+\.)*zoom\.us|teams\.(microsoft|live)\.com|([\w-]+\.)*webex\.com|whereby\.com)', re.I)
EVENTO = re.compile(r'[0-9]{8}T[0-9]{6}/[0-9]{8}T[0-9]{6}')

BASE_ATAJOS = '/org/gnome/settings-daemon/plugins/media-keys/custom-keybindings/'
ESQUEMA_MEDIOS = 'org.gnome.settings-daemon.plugins.media-keys'
ESQUEMA_ATAJO = ESQUEMA_MEDIOS + '.custom-keybinding'
# clave: (nombre, combinación, cómo se lee, opción)
ATAJOS = {'frente': ('Solapita: traer al frente', '<Control><Alt>b', 'Ctrl+Alt+B', '--frente'),
          'recorte': ('Solapita: recortar la pantalla', '<Control><Alt>s', 'Ctrl+Alt+S', '--recorte'),
          'juego': ('Solapita: modo juego', '<Control><Alt>j', 'Ctrl+Alt+J', '--juego')}
# uno por cada cosa fijada, mientras esté fijada
ATAJOS.update({'fija%d' % k: ('Solapita: lo fijado ', '<Control><Alt>%d' % k, 'Ctrl+Alt+%d' % k, '--fija %d' % k) for k in range(1, 10)})

# las preguntas guardadas, solo con un juego abierto. Sin F4: Alt+F4 cierra el juego
ATAJOS.update({'macro%d' % k: ('Solapita: pregunta guardada F', '<Control><Shift>F%d' % k, 'Ctrl+Shift+F%d' % k, '--macro %d' % k)
               for k in (1, 2, 3, 5, 6, 7, 8, 9)})


# ---- puro
def version_de(texto):
    m = re.search(r'AssemblyVersion\("([0-9.]+)"\)', texto)
    return m.group(1) if m else ''


def version():
    aqui = Path(__file__).resolve()
    try:  # instalada
        return (aqui.parents[1] / 'VERSION').read_text(encoding='utf-8').strip()
    except OSError:  # desde el repositorio
        try:
            return version_de((aqui.parents[2] / 'Solapita.cs').read_text(encoding='utf-8-sig')) or '0.0'
        except OSError:
            return '0.0'


def corta(v):
    return '.'.join(v.split('.')[:2])


def version_nueva(etiqueta, actual):
    """La versión publicada, si es más nueva que esta; si no, ''."""
    def partes(v):
        m = re.fullmatch(r'v?(\d+)\.(\d+)(\.\d+){0,2}', str(v).strip())
        return (int(m.group(1)), int(m.group(2))) if m else None
    nueva, esta = partes(etiqueta), partes(actual)
    return str(etiqueta).strip().lstrip('v') if nueva and esta and nueva > esta else ''


def carpeta_web():
    aqui = Path(__file__).resolve()
    instalada = aqui.parents[1] / 'web'
    return instalada if instalada.is_dir() else aqui.parents[2] / 'web'


def claras(texto):
    """transparencia.txt: 'barra,panel' en porciento."""
    try:
        a, b = texto.split(',')[:2]
        return max(0, min(40, int(a))), max(0, min(40, int(b)))
    except ValueError:
        return 5, 10


def ancho_de(v):
    """En % del original."""
    try:
        return max(90, min(150, int(str(v).strip() or 100)))
    except ValueError:
        return 100


def punto_panel(texto, defecto):
    try:
        x, y = texto.split(',')[:2]
        return int(x), int(y)
    except ValueError:
        return defecto


def mezclar_general(guardado):
    g = dict(GENERAL)
    if isinstance(guardado, dict):
        g.update({k: v for k, v in guardado.items() if k in g and isinstance(v, bool)})
        for nueva, vieja in servicios_comun.ANTES.items():
            if nueva not in guardado:
                g[nueva] = g[vieja]
    return g


def es_video(url):
    try:
        u = urlsplit(url)
        return u.scheme == 'https' and bool(VIDEO.fullmatch(u.hostname or ''))
    except ValueError:
        return False


def url_buscar(motor, q):
    return BUSCADORES[motor] + quote(q, safe='') if motor in BUSCADORES else ''


def fin_de_reloj(texto):
    try:
        return float(json.loads(texto).get('fin') or 0)
    except (ValueError, TypeError, AttributeError):
        return 0.0


def normalizar_atajo(a):
    mods = {{'primary': 'control', 'ctrl': 'control', 'ctl': 'control', 'mod1': 'alt'}.get(m, m)
            for m in re.findall(r'<([^>]+)>', a.lower())}
    return frozenset(mods), re.sub(r'<[^>]+>', '', a).lower()


def atajo_ocupado(combinacion, usados):
    pedido = normalizar_atajo(combinacion)
    return any(a and normalizar_atajo(a) == pedido for a in usados)


def archivo_autostart():
    base = os.environ.get('XDG_CONFIG_HOME') or str(Path.home() / '.config')
    return Path(base) / 'autostart' / 'solapita.desktop'


def texto_autostart(activo):
    return ('[Desktop Entry]\nType=Application\nName=Solapita\nComment=Barra lateral de escritorio\n'
            'Exec=/usr/bin/solapita\nTryExec=/usr/bin/solapita\nIcon=io.github.mr_axel.Solapita\nTerminal=false\n'
            'X-GNOME-Autostart-enabled=%s\n' % ('true' if activo else 'false'))


def autostart_activo(texto):
    """Lo apagamos nosotros o lo apaga GNOME: cualquiera de las dos marcas vale."""
    lineas = {l.replace(' ', '').lower() for l in texto.splitlines()}
    return bool(texto) and 'hidden=true' not in lineas and 'x-gnome-autostart-enabled=false' not in lineas


# ---- arranque con la sesión
def _archivo_arranque(n):
    return n.datos / 'autostart.desktop' if n.prueba else archivo_autostart()


def arranca(n):
    try:
        return autostart_activo(_archivo_arranque(n).read_text(encoding='utf-8'))
    except (OSError, UnicodeDecodeError):
        return False


def arrancar(n, si):
    f = _archivo_arranque(n)
    f.parent.mkdir(parents=True, exist_ok=True)
    f.write_text(texto_autostart(si), encoding='utf-8', newline='\n')
    n.escribir_texto('arranque.txt', 'si' if si else 'no')


# ---- atajos globales: atajos propios de GNOME, sin tocar los del usuario
def _esquema(nombre):
    from gi.repository import Gio
    fuente = Gio.SettingsSchemaSource.get_default()
    return fuente.lookup(nombre, True) if fuente else None


def _usados():
    """Todas las combinaciones que ya tiene GNOME, menos las nuestras."""
    from gi.repository import Gio
    r = []
    for nombre in ('org.gnome.desktop.wm.keybindings', 'org.gnome.shell.keybindings', 'org.gnome.mutter.keybindings',
                   'org.gnome.mutter.wayland.keybindings', ESQUEMA_MEDIOS):
        esquema = _esquema(nombre)
        if not esquema:
            continue
        s = Gio.Settings.new(nombre)
        for k in esquema.list_keys():
            v = s.get_value(k)
            if v.get_type_string() == 'as':
                r += v.unpack()
            elif v.get_type_string() == 's':
                r.append(v.unpack())
    nuestras = {BASE_ATAJOS + 'solapita-%s/' % c for c in ATAJOS}
    for ruta in Gio.Settings.new(ESQUEMA_MEDIOS).get_strv('custom-keybindings'):
        if ruta not in nuestras:
            r.append(Gio.Settings.new_with_path(ESQUEMA_ATAJO, ruta).get_string('binding'))
    return r


def poner_atajos(quiero):
    """Deja los atajos de `quiero` y saca el resto. Devuelve las claves que no se pudieron poner."""
    from gi.repository import Gio
    if not _esquema(ESQUEMA_MEDIOS):
        return []
    medios = Gio.Settings.new(ESQUEMA_MEDIOS)
    lista = medios.get_strv('custom-keybindings')
    antes, ocupados, usados = list(lista), [], _usados()
    for clave, (nombre, combinacion, _lee, opcion) in ATAJOS.items():
        ruta = BASE_ATAJOS + 'solapita-%s/' % clave
        s = Gio.Settings.new_with_path(ESQUEMA_ATAJO, ruta)
        if clave not in quiero:
            if ruta in lista:
                lista.remove(ruta)
                for k in ('name', 'command', 'binding'):
                    s.reset(k)
            continue
        if ruta not in lista:
            if atajo_ocupado(combinacion, usados):
                ocupados.append(clave)
                continue
            s.set_string('binding', combinacion)
            lista.append(ruta)
        # si ya estaba, la combinación queda como la haya dejado el usuario
        s.set_string('name', T(nombre) + (clave[4:] if clave.startswith('fija') else clave[5:] if clave.startswith('macro') else ''))
        s.set_string('command', '/usr/bin/solapita ' + opcion)
    if lista != antes:
        medios.set_strv('custom-keybindings', lista)
    Gio.Settings.sync()
    return ocupados


def limpiar(datos=None):
    """Al desinstalar: saca atajos y arranque de este usuario. Las notas quedan."""
    if datos:
        return
    poner_atajos(())
    base = os.environ.get('XDG_DATA_HOME') or str(Path.home() / '.local' / 'share')
    for f in (archivo_autostart(), Path(base) / 'solapita' / 'arranque.txt', Path(base) / 'solapita' / 'atajos.json'):
        try:
            f.unlink()
        except FileNotFoundError:
            pass


# ---- lo que se registra en la app
def iniciar(n):
    from gi.repository import Gio, GLib

    general = mezclar_general(n.leer('general.json'))
    n.compartido['general'] = general
    estado = {'fin': fin_de_reloj(n.leer_texto('reloj.json', '{}')), 'nueva': '', 'mirando': False,
              'proxima': time.time() + 60, 'numeros': set(), 'teclas': set(), 'cerrando': False}
    avisos = {}

    # notificaciones, con su botón
    app = n.compartido.get('app')

    def tocado(_a, parametro):
        f = avisos.pop(parametro.get_string(), None)
        if f:
            n.en_ui(f)

    if app:
        accion = Gio.SimpleAction.new('aviso', GLib.VariantType.new('s'))
        accion.connect('activate', tocado)
        app.add_action(accion)

    def notificar(titulo, texto, boton=None, accion=None, urgente=False, clave=None):
        if n.prueba or not app:
            return n.registro('aviso: %s' % titulo)
        clave = clave or uuid.uuid4().hex  # con la misma clave, el nuevo reemplaza al anterior
        aviso = Gio.Notification.new(titulo)
        aviso.set_body(texto)
        aviso.set_icon(Gio.ThemedIcon.new('io.github.mr_axel.Solapita'))
        if urgente:  # GNOME solo muestra estos encima de un juego a pantalla completa, y quedan hasta cerrarlos
            aviso.set_priority(Gio.NotificationPriority.URGENT)
        if accion:
            avisos[clave] = accion
            while len(avisos) > 30:
                avisos.pop(next(iter(avisos)))
            destino = GLib.Variant('s', clave)
            aviso.set_default_action_and_target('app.aviso', destino)
            if boton:
                aviso.add_button_with_target(boton, 'app.aviso', destino)
        app.send_notification(clave, aviso)

    n.compartido['notificar'] = notificar

    def sonar():
        if not n.prueba and shutil.which('canberra-gtk-play'):
            subprocess.Popen(['canberra-gtk-play', '-i', 'alarm-clock-elapsed'], stdout=subprocess.DEVNULL,
                             stderr=subprocess.DEVNULL, start_new_session=True)

    n.compartido['sonar'] = sonar

    def atajos():
        from solapita import fijadas
        numeros = {k for k in range(1, 10) if general['fijas'] and not estado['cerrando'] and fijadas.con_numero(k)}
        if n.prueba:
            fijadas.ANDAN.clear()
            fijadas.ANDAN.update(numeros)
            return
        quiero = [c for c in ('frente', 'recorte', 'juego') if c != 'juego' or general['juego']] + ['fija%d' % k for k in numeros]
        teclas = set() if estado['cerrando'] else n.compartido.get('teclas_macro', set)()
        quiero += ['macro%d' % k for k in sorted(teclas)]
        ocupados = poner_atajos(quiero)
        estado['numeros'], estado['teclas'] = numeros, teclas
        fijadas.ANDAN.clear()
        fijadas.ANDAN.update(k for k in numeros if 'fija%d' % k not in ocupados)
        # con Ctrl+Alt+F Linux cambia de consola: por eso acá van con Ctrl+Shift. Si alguno está ocupado no se toca, quedan los botones del chat
        sin = ', '.join(ATAJOS[c][2] for c in ocupados if c.startswith('macro'))
        if sin:
            n.registro('atajo ocupado, no se toca: ' + sin)
        ocupados = [c for c in ocupados if not c.startswith(('fija', 'macro'))]
        avisados = n.leer('atajos.json', [])
        nuevos = [c for c in ocupados if c not in avisados]
        if nuevos:
            lee = ', '.join(ATAJOS[c][2] for c in nuevos)
            n.registro('atajo ocupado, no se toca: ' + lee)
            notificar(T('Solapita no puso ') + lee, T('Ya se usa para otra cosa. Podés elegir otra combinación en Ajustes, Teclado.'))
        if ocupados != avisados:
            n.escribir('atajos.json', ocupados)

    def atajos_fijas():
        from solapita import fijadas
        if n.prueba or estado['numeros'] != {k for k in range(1, 10) if general['fijas'] and fijadas.con_numero(k)}:
            atajos()

    n.compartido['atajos_fijas'] = atajos_fijas
    n.compartido['atajos_macro'] = atajos

    def al_cerrar():
        # sin Solapita abierta, esos atajos no sirven
        estado['cerrando'] = True
        if estado['numeros'] or estado['teclas']:
            atajos()

    n.al('cerrar', al_cerrar)

    def avisar_general():
        claraBarra, claraPanel = claras(n.leer_texto('transparencia.txt'))
        ias = n.compartido.get('ias')
        # once=False: la interfaz esconde lo que es de Windows 11
        n.mandar(dict(general, op='gen', once=False, h12=idiomas.h12(), arranque=arranca(n), combo='Ctrl+Alt+', ancho=ancho_de(n.leer_texto('ancho.txt')), claraBarra=claraBarra,
                      claraPanel=claraPanel, ias=list(ias()) if ias else []))

    n.compartido['avisar_general'] = avisar_general
    if idiomas.reloj():
        idiomas.reloj().connect('changed::clock-format', lambda *_: avisar_general())

    def avisar_version():
        n.mandar({'op': 'version', 'esta': corta(version()), 'nueva': estado['nueva']})

    def listo(_m):
        n.mandar({'op': 'notas', 'texto': n.leer_texto('notas.json', '[]')})
        n.mandar({'op': 'reloj', 'texto': n.leer_texto('reloj.json', '{}')})
        avisar_general()
        avisar_version()
        pref = n.leer_texto('buscador.json')
        if pref:
            n.mandar({'op': 'pref', 'texto': pref})
        v = n.compartido.get('ventana')
        if v:
            v.avisar_ajustes()
        n.avisar('listo')

    def ventana(f):
        v = n.compartido.get('ventana')
        if v:
            f(v)

    def notas(m):
        antes = n.leer_texto('notas.json')
        if antes:
            n.escribir_texto('notas.json.ant', antes)
        n.escribir_texto('notas.json', str(m.get('texto', '')))

    def gen(m):
        k = m.get('k')
        if k in general:
            general[k] = not general[k]
            n.escribir('general.json', general)
            avisar_general()
            if k == 'juego':
                atajos()
            if k == 'fijas':
                from solapita import fijadas
                atajos()
                fijadas.avisar(n)
            if k in ('auto', 'borde'):
                ventana(lambda v: (v.acomodar(), v._bordes()))
            n.avisar('general')

    def buscar(m):
        u = url_buscar(m.get('m'), str(m.get('q', '')))
        if u:
            n.abrir(u)

    def evento(m):
        if EVENTO.fullmatch(str(m.get('f', ''))):
            n.abrir('https://calendar.google.com/calendar/render?action=TEMPLATE&dates=' + m['f'])
            apurar = n.compartido.get('apurar_calendarios')  # mira más seguido un rato
            if apurar:
                apurar()

    def mapa(q):
        n.abrir(url_buscar('maps', q))

    def avisa(m):
        video, lugar = str(m.get('v', '')), str(m.get('m', ''))
        if es_video(video):
            boton, accion = T('Entrar'), lambda: n.abrir(video)
        elif lugar:
            boton, accion = T('Mapa'), lambda: mapa(lugar)
        else:
            boton, accion = None, None
        notificar(str(m.get('t', '')), str(m.get('d', '')), boton, accion, urgente=True)
        sonar()

    def idioma(m):
        if idiomas.poner(str(m.get('v', ''))):
            n.escribir_texto('idioma.txt', idiomas.codigo())
            atajos()
            ventana(lambda v: v.cambiar_idioma())

    def ancho(m):
        ventana(lambda v: v.ensanchar(m.get('v')))
        avisar_general()

    def opinar(m):
        n.abrir('%s?i=%s&v=%s%s' % (OPINAR, idiomas.codigo(), corta(version()), '&m=sin-ia' if m.get('m') == 'sin-ia' else ''))

    def reloj(m):
        n.escribir_texto('reloj.json', str(m.get('texto', '{}')))

    def timer(m):
        try:
            estado['fin'] = float(m.get('fin') or 0)
        except (TypeError, ValueError):
            estado['fin'] = 0
        reloj(m)

    def terminar():
        if general['temporizador']:
            def traer(v):
                v.mostrar()
                v.por_borde = False
                v.nivel(True)
            ventana(traer)
            n.mandar({'op': 'fin'})
        notificar(T('Terminó el temporizador'), T('Son las ') + idiomas.hora(datetime.datetime.now()) + '.', urgente=True)
        sonar()

    # versión nueva: se consulta una vez por día y solo se muestra el cartel que abre la página
    def consultar():
        pedido = urllib.request.Request(API, headers={'User-Agent': 'Solapita'})
        try:
            with urllib.request.urlopen(pedido, timeout=20) as r:
                return str(json.load(r).get('tag_name', ''))
        except (OSError, ValueError, AttributeError):
            return None

    def mirada(etiqueta):
        estado['mirando'] = False
        if etiqueta is None:
            return
        nueva = version_nueva(etiqueta, version())
        guardado = n.leer('version.json') or {}
        avisada = guardado.get('avisada', '')
        n.escribir('version.json', {'cuando': time.time(), 'nueva': nueva, 'avisada': nueva or avisada})
        if nueva:
            estado['nueva'] = corta(nueva)
            avisar_version()
            if nueva != avisada:
                notificar(T('Solapita {0} está lista').format(estado['nueva']), T('Bajala e instalala encima, no perdés nada'),
                          T('Bajar'), lambda: n.abrir(PAGINA))

    guardado = n.leer('version.json')
    if isinstance(guardado, dict):
        estado['nueva'] = corta(version_nueva(guardado.get('nueva', ''), version()))

    def segundo():
        if estado['fin'] > 0 and time.time() * 1000 >= estado['fin']:
            estado['fin'] = 0
            terminar()
        ahora = time.time()
        if n.prueba or estado['mirando'] or ahora < estado['proxima']:
            return
        estado['proxima'] = ahora + 3600  # sin red se reintenta en una hora
        previo = n.leer('version.json')
        if isinstance(previo, dict) and 0 <= ahora - float(previo.get('cuando') or 0) < 86400:
            return
        estado['mirando'] = True
        n.hilo(consultar, luego=mirada)

    n.ops.update({
        'listo': listo,
        'fijar': lambda m: ventana(lambda v: v.ajustar(not v.fijada, False)),
        'esconder': lambda m: ventana(lambda v: v.ajustar(False, True)),
        'notas': notas, 'gen': gen, 'buscar': buscar, 'evento': evento, 'avisa': avisa,
        'pref': lambda m: n.escribir_texto('buscador.json', str(m.get('texto', ''))),
        'verversion': lambda m: n.abrir(PAGINA),
        'arranque': lambda m: (arrancar(n, str(m.get('v')).lower() == 'true'), avisar_general()),
        'widgets': lambda m: None,  # el clima de Windows no existe acá
        'reloj': reloj, 'timer': timer, 'idioma': idioma, 'ancho': ancho, 'opinar': opinar,
        'solapas': lambda m: ventana(lambda v: v.al_configurar(bool(m.get('v')))),  # en Windows además van por fuera de la barra
        'google': lambda m: n.abrir('https://calendar.google.com/calendar/r/settings'),
        'reunion': lambda m: es_video(str(m.get('url', ''))) and n.abrir(m['url']),
        'mapa': lambda m: m.get('q') and mapa(str(m['q'])),
    })
    n.al('segundo', segundo)

    # prendido de entrada, como en Windows; después manda lo que elija la persona
    if not n.prueba and not n.leer_texto('arranque.txt'):
        arrancar(n, True)
    atajos()
