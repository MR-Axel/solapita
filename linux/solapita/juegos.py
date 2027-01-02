"""Mis juegos: cada juego con sus atajos y sus mods (como Juegos.cs). Todo puro, sin gi."""
import json
import re
import unicodedata
import uuid
from pathlib import Path

from solapita.idiomas import T

TECLAS = (1, 2, 3, 5, 6, 7, 8, 9)  # sin F4: si se escapa el Ctrl, Alt+F4 cierra el juego


def texto(v):
    return '' if v is None or isinstance(v, (dict, list)) else str(v)


def cortar(s, n):
    return s if len(s) <= n else s[:n] + '…'


def llana(s):
    return ''.join(c for c in unicodedata.normalize('NFD', texto(s)) if unicodedata.category(c) != 'Mn').lower()


def liso(s):
    return re.sub(r'[^a-z0-9]', '', llana(s))


def coincide(clave, t):
    """La clave empieza con el pedazo; las de Steam van enteras (steam-400 no es steam-4000)."""
    return clave == t if re.fullmatch(r'steam-\d+', t) else clave.startswith(t)


# los atajos guardan pedazos de nombre separados por coma; se buscan en el programa y en el nombre del juego
def es(g, t):
    return t != '' and (g['clave'] != '' and coincide(g['clave'], t) or t in liso(g['nombre']))


def de(g, juego):
    return any(es(g, t) for t in texto(juego).split(','))


def del_mod(g, juego):
    a, b = liso(juego), liso(g['nombre'])
    return len(a) > 2 and len(b) > 2 and (a in b or b in a)


def abierto(g, clave, nombre):
    """clave y nombre del juego abierto; clave '' si no hay ninguno."""
    return bool(clave) and (g['clave'] == clave or del_mod(g, nombre))


def propio(g):
    return g['clave'] or liso(g['nombre'])


def tecla_libre(macros, g):
    for k in (5, 6, 7, 8, 9):
        if not any(m['tecla'] == k and (m['juego'] == '' or de(g, m['juego'])) for m in macros):
            return k
    return 0


def apartar(macros, m, g):
    """Un atajo que sirve para varios juegos pierde solo este: los demás no se enteran."""
    q = [t for t in m['juego'].split(',') if t and not es(g, t)]
    if q:
        m['juego'] = ','.join(q)
    elif m in macros:
        macros.remove(m)


def sumar(mios, nombre, clave):
    nombre = cortar(re.sub(r'\s+', ' ', texto(nombre)).strip(), 60)
    if not liso(nombre):
        return None
    g = next((x for x in mios if clave and x['clave'] == clave or liso(x['nombre']) == liso(nombre)), None)
    if g:
        g['clave'] = g['clave'] or clave
        return g
    if len(mios) >= 200:
        return None
    g = {'id': uuid.uuid4().hex, 'nombre': nombre, 'clave': clave}
    mios.append(g)
    return g


def leer_mios(guardado):
    """La lista guardada ya limpia, o None si nunca se guardó."""
    if not isinstance(guardado, list):
        return None
    return [{'id': g['id'], 'nombre': texto(g['nombre']), 'clave': texto(g.get('clave'))} for g in guardado
            if isinstance(g, dict) and texto(g.get('nombre')) and re.fullmatch(r'[a-z0-9]{1,40}', texto(g.get('id')))]


def fichas(carpeta):
    """(nombre, clave) de los juegos que ya tienen una ficha."""
    r = []
    for f in sorted(Path(carpeta).glob('*.json')):
        try:
            x = json.loads(f.read_text(encoding='utf-8-sig'))
        except (OSError, ValueError):
            continue
        if isinstance(x, dict) and len(texto(x.get('ficha'))) > 20:
            r.append((texto(x.get('nombre')), f.stem))
    return r


def migrar(con_ficha, de_mods, macros):
    """La primera vez: los que ya tenían una ficha, un mod o un atajo propio."""
    mios = []
    for nombre, clave in con_ficha:
        sumar(mios, nombre, clave)
    for j in de_mods:
        if j and not any(del_mod(g, j) for g in mios):
            sumar(mios, j, '')
    for m in macros:
        if m['juego'] and ',' not in m['juego'] and len(m['id']) == 32 and not any(de(g, m['juego']) for g in mios):
            sumar(mios, m['juego'], m['juego'])
    return mios


def de_steam(casa=None):
    """Los nombres de lo instalado en Steam, para completar al escribir. Solo los appmanifest: nada más del disco."""
    casa = Path(casa or Path.home())
    r = {}
    for raiz in ('.steam/steam', '.local/share/Steam'):
        for f in (casa / raiz / 'steamapps').glob('*.acf'):
            try:
                m = re.search(r'"name"\s+"((?:[^"\\]|\\.)*)"', f.read_text(encoding='utf-8', errors='replace'))
            except OSError:
                continue
            n = re.sub(r'\\(.)', r'\1', m.group(1)).strip()[:120] if m else ''
            if n and not re.search('Redistributable|Steamworks|Proton|Runtime', n):
                r.setdefault(n.casefold(), n)
    return [r[k] for k in sorted(r)]
