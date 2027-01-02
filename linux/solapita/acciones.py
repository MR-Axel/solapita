"""Lo que la IA puede dejar hecho además de contestar (como Acciones.cs): lista, texto copiado, nota, aviso, guía o archivo.

Son pocas y cerradas: nada se ejecuta, nada toca el juego, y los archivos los guarda la persona donde quiera.
"""
import json
import re
import time
from pathlib import Path
from urllib.parse import urlsplit

from solapita.idiomas import T

SISTEMA_ACCIONES = (
    "Además de contestar podés dejar algo hecho. Si te piden algo para usar, seguir o guardar, o si es claramente útil, agregá antes de la ficha una línea por acción, hasta tres, cada una en un solo renglón, con esta forma exacta: ACCION: y un objeto JSON. Los únicos tipos son:\n"
    "{\"tipo\":\"lista\",\"nombre\":\"...\",\"secciones\":[{\"titulo\":\"...\",\"tildes\":true,\"items\":[{\"t\":\"...\",\"d\":\"...\"}]}]} deja una lista fijada sobre el juego, para tildar o, con tildes en false, para consultar.\n"
    "{\"tipo\":\"copiar\",\"titulo\":\"...\",\"texto\":\"...\"} para textos que se pegan en el juego: una búsqueda, un código de build, un macro que el juego permita.\n{\"tipo\":\"nota\",\"texto\":\"...\"} guarda una nota.\n{\"tipo\":\"aviso\",\"minutos\":5,\"texto\":\"...\"} avisa dentro de esos minutos.\n{\"tipo\":\"pagina\",\"titulo\":\"...\",\"url\":\"https://...\"} fija una guía que hayas visto en tu búsqueda.\n{\"tipo\":\"archivo\",\"nombre\":\"algo.filter\",\"texto\":\"...\"} ofrece guardar un archivo de texto que el juego acepte, como un filtro de botín.\n"
    "No expliques el formato ni repitas en la respuesta lo que va en la acción. Si no hace falta ninguna, no pongas esas líneas.\n\n")

TIPOS = ('.txt', '.filter', '.json', '.csv', '.cfg', '.ini', '.md')  # ninguno se ejecuta
PROHIBIDOS = re.compile(r'[<>:"/\\|?*\x00-\x1f]')
ESPERAN_CLIC = ('pagina', 'archivo')


def _c(v, n):
    return '' if v is None or isinstance(v, (dict, list, bool)) else str(v).strip()[:n]


def extension(nombre):
    p = nombre.rfind('.')
    return '' if p < 0 or PROHIBIDOS.search(nombre) else nombre[p:].lower()


def sirve(a):
    """La acción recortada, o None si no es una de las permitidas o le falta algo."""
    if not isinstance(a, dict):
        return None
    r = {'tipo': _c(a.get('tipo'), 12).lower(), 'titulo': re.sub(r'\s+', ' ', _c(a.get('titulo'), 50)), 'nombre': _c(a.get('nombre'), 60),
         'texto': _c(a.get('texto'), 60000), 'url': _c(a.get('url'), 1500), 'minutos': 0, 'secciones': []}
    try:
        r['minutos'] = int(a.get('minutos') or 0)
    except (TypeError, ValueError, OverflowError):
        return None
    t = r['tipo']
    if t == 'lista':
        s = a.get('secciones')
        bien = isinstance(s, list) and any(isinstance(x, dict) and isinstance(x.get('items'), list) and x['items'] for x in s)
        r['secciones'] = s if bien else []
    elif t in ('copiar', 'nota'):
        bien = r['texto'] != ''
    elif t == 'aviso':
        bien = 1 <= r['minutos'] <= 240 and r['texto'] != ''
    elif t == 'pagina':
        try:
            u = urlsplit(r['url'])
            bien = u.scheme.lower() == 'https' and bool(u.hostname) and not any(c.isspace() for c in r['url'])
        except ValueError:
            bien = False
    elif t == 'archivo':
        bien = r['texto'] != '' and extension(r['nombre']) in TIPOS
    else:
        bien = False
    return r if bien else None


def rotulo(a):
    t = ': ' + a['titulo'] if a['titulo'] else ''
    tipo = a['tipo']
    if tipo == 'lista':
        return T('Fijar la lista')
    if tipo == 'copiar':
        return T('Copiar') + t
    if tipo == 'nota':
        return T('Guardar en notas')
    if tipo == 'aviso':
        return T('Avisarme en {0} min').format(a['minutos'])
    if tipo == 'pagina':
        return T('Fijar la guía') + t
    return T('Guardar ') + a['nombre']


class Registro:
    """Las acciones ofrecidas, por número, para cuando llega el clic."""

    def __init__(self):
        self.todas, self.ultima = {}, 0

    def separar(self, r):
        """Saca las líneas ACCION de la respuesta. Devuelve (texto, acciones válidas, hasta tres)."""
        l = []

        def una(m):
            t = m.group(1)
            a, b = t.find('{'), t.rfind('}')
            if a >= 0 and b > a and len(l) < 3:
                try:
                    x = sirve(json.loads(t[a:b + 1]))
                except (ValueError, RecursionError):
                    x = None
                if x:
                    self.ultima += 1
                    x['id'] = self.ultima
                    self.todas[x['id']] = x
                    l.append(x)
            return ''

        r = re.sub(r'(?m)^[^\w\r\n]*ACCI[OÓ]N:\s*(.*)$', una, r)
        return re.sub(r'\n{3,}', '\n\n', r).strip(), l


def para_la_web(l):
    return [{'id': a['id'], 'tipo': a['tipo'], 't': rotulo(a)} for a in l]


def destino_de(elegido, nombre):
    """Donde se guarda el archivo: siempre con la extensión ofrecida. None si eso pisaría otro sin preguntar."""
    e = extension(nombre)
    if e not in TIPOS:
        return None
    f = Path(elegido)
    if f.suffix.lower() == e:
        return f
    f = f.with_name(f.name + e)
    return None if f.exists() else f


def iniciar(n):
    registro = Registro()
    avisos = []
    dialogo = []

    def dice(a, t):
        n.mandar({'op': 'jhecho', 'id': a['id'], 't': t})

    def guardar_archivo(a):
        from gi.repository import Gtk
        if dialogo:
            return
        d = Gtk.FileChooserNative.new(T('Guardar ') + a['nombre'], None, Gtk.FileChooserAction.SAVE, None, None)
        d.set_current_name(a['nombre'])
        d.set_do_overwrite_confirmation(True)

        def responde(dlg, r):
            dialogo.clear()
            f = dlg.get_filename() if r == Gtk.ResponseType.ACCEPT else None
            dlg.destroy()
            if not f:
                return
            try:
                destino = destino_de(f, a['nombre'])
                if destino is None:
                    raise OSError('ya existe: %s' % f)
                destino.write_text(a['texto'], encoding='utf-8')
                dice(a, T('Archivo guardado'))
            except OSError as x:
                n.registro('guardar archivo: %s' % x)
                dice(a, T('No se pudo hacer. Probá de nuevo'))

        d.connect('response', responde)
        dialogo.append(d)
        d.show()

    def hacer(a, sola=False):
        """sola es cuando la hace un macro: una guía o un archivo siempre esperan el clic de la persona."""
        if sola and a['tipo'] in ESPERAN_CLIC:
            return
        try:
            t = a['tipo']
            if t == 'lista':
                from solapita import mods
                nombre = a['nombre'] or a['titulo'] or T('Lista')
                juego = n.compartido.get('juego_nombre', lambda: '')()
                m = mods.leer(json.dumps({'nombre': nombre, 'juego': juego, 'secciones': a['secciones']}))
                n.compartido['fijar_mod'](m)
                dice(a, T('Lista fijada'))
            elif t == 'copiar':
                from solapita import captura
                captura.copiar_texto(n, a['texto'])
                dice(a, T('Copiado: pegalo con Ctrl+V'))
            elif t == 'nota':
                n.mandar({'op': 'jnota', 't': a['texto'][:2000]})
                dice(a, T('Guardado en tus notas'))
            elif t == 'aviso':
                avisos.append((time.time() + a['minutos'] * 60, a['texto']))
                dice(a, T('Te aviso en {0} min').format(a['minutos']))
            elif t == 'pagina':
                n.compartido['fijar_direccion'](a['url'])
            elif t == 'archivo':
                guardar_archivo(a)
        except Exception as x:
            n.registro('acción %s: %r' % (a['tipo'], x))
            dice(a, T('No se pudo hacer. Probá de nuevo'))

    def pedida(m):
        try:
            a = registro.todas.get(int(m.get('id')))
        except (TypeError, ValueError):
            return
        if a:
            hacer(a)

    def pulso(*_):
        for x in [x for x in avisos if time.time() >= x[0]]:
            avisos.remove(x)
            f = n.compartido.get('notificar')
            if f:
                f(T('Me pediste que te avise'), x[1], urgente=True)
            f = n.compartido.get('sonar')
            if f:
                f()

    n.ops['jaccion'] = pedida
    n.al('segundo', pulso)
    n.compartido.update(separar_acciones=registro.separar, hacer_accion=hacer)
