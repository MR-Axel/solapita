"""Fotos en el chat (como Fotos.cs): la IA dice en qué página está la imagen y Solapita la trae, solo si la persona pidió verla."""
import base64
import html
import ipaddress
import re
import socket
import urllib.error
import urllib.request
from concurrent.futures import ThreadPoolExecutor
from urllib.parse import urljoin, urlsplit

TOPE = 4_000_000
CABECERAS = {'User-Agent': 'Mozilla/5.0 (X11; Linux x86_64) Solapita', 'Accept': 'text/html,image/webp,image/png,image/jpeg,*/*;q=0.8'}


def separar(r):
    """Saca de la respuesta las líneas FOTO: dirección | qué es. Devuelve (texto, [(dirección, qué es)])."""
    l = []

    def una(m):
        x, (_, _, que) = re.search(r'https://[^\s|<>"\)\]]+', m.group(0)), m.group(0).partition('|')
        if x and len(l) < 3 and x.group(0) not in [u for u, _ in l]:
            l.append((x.group(0), que.strip(' *|\r')))
        return ''

    return re.sub(r'(?:^|\n)[^\w\n]*FOTO:[^\n]*', una, r).strip(), l


def publica(url):
    """La dirección la propone una IA que leyó páginas ajenas: nunca a la red de la casa ni sin cifrar."""
    try:
        u = urlsplit(url)
        h = u.hostname or ''
        if u.scheme != 'https' or u.port not in (None, 443) or u.username is not None or '.' not in h:
            return False
        try:
            ipaddress.ip_address(h)
            return False
        except ValueError:
            pass
        return all(ipaddress.ip_address(d[4][0].split('%')[0]).is_global for d in socket.getaddrinfo(h, 443, type=socket.SOCK_STREAM))
    except (ValueError, OSError):
        return False


class _SinSaltos(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *a):
        return None


def bajar(url):
    abre = urllib.request.build_opener(_SinSaltos)
    for _ in range(5):
        if not publica(url):
            return None
        try:
            with abre.open(urllib.request.Request(url, headers=CABECERAS), timeout=14) as r:
                b = r.read(TOPE + 1)
            return (url, b) if len(b) <= TOPE else None
        except urllib.error.HTTPError as x:
            if x.code not in (301, 302, 303, 307, 308) or not x.headers.get('Location'):
                return None
            url = urljoin(url, x.headers['Location'])
    return None


def tipo(b):
    """Por el contenido y no por lo que diga el sitio."""
    if len(b) < 64:
        return ''
    if b.startswith(b'\x89PNG'):
        return 'image/png'
    if b.startswith(b'\xff\xd8\xff'):
        return 'image/jpeg'
    if b.startswith(b'GIF8'):
        return 'image/gif'
    return 'image/webp' if b[:4] == b'RIFF' and b[8:12] == b'WEBP' else ''


def principal(pagina):
    """La imagen con la que la página se presenta al compartirla."""
    for m in re.finditer(r'<(?:meta|link)\b[^>]{0,2000}>', pagina, re.I):
        if re.search(r'["\'](og:image|og:image:url|og:image:secure_url|twitter:image|twitter:image:src|image_src)["\']', m.group(0), re.I):
            c = re.search(r'\b(?:content|href)\s*=\s*(?:"([^"]+)"|\'([^\']+)\')', m.group(0), re.I)
            if c:
                return html.unescape(c.group(1) or c.group(2)).strip()
    return ''


def traer(url):
    """La imagen lista para mostrar, o '' si la página no la deja sacar."""
    try:
        r = bajar(url)
        t = tipo(r[1]) if r else ''
        if r and not t:
            p = principal(r[1].decode('utf-8', 'replace'))
            r = bajar(re.sub(r'^http:', 'https:', urljoin(r[0], p))) if p else None
            t = tipo(r[1]) if r else ''
        return 'data:%s;base64,%s' % (t, base64.b64encode(r[1]).decode()) if t else ''
    except Exception:  # un sitio raro no deja al chat sin respuesta
        return ''


def traer_todas(pedidas):
    with ThreadPoolExecutor(3) as e:
        fotos = list(e.map(traer, [u for u, _ in pedidas]))
    return [{'src': s, 't': t[:120], 'url': u, 'sitio': (urlsplit(u).hostname or '').removeprefix('www.')} for s, (u, t) in zip(fotos, pedidas)]
