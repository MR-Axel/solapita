"""Lo común a todos los módulos: mensajes, sucesos, datos en disco e hilos."""
import json
import os
import subprocess
import sys
import tempfile
import threading
import traceback
from pathlib import Path
from urllib.parse import urlparse

from gi.repository import GLib


class Nucleo:
    def __init__(self, datos=None):
        self.prueba = datos is not None
        base = os.environ.get('XDG_DATA_HOME') or str(Path.home() / '.local' / 'share')
        self.datos = Path(datos) if datos else Path(base) / 'solapita'
        self.datos.mkdir(parents=True, exist_ok=True)
        os.chmod(self.datos, 0o700)
        self.ops, self.compartido = {}, {}
        self._sucesos, self._salida = {}, None

    # ---- mensajes con la interfaz
    def recibir(self, m):
        f = self.ops.get(m.get('op'))
        if not f:
            return self.registro('mensaje sin dueño: %s' % m.get('op'))
        self._proteger(f, m)

    def conectar_salida(self, f):
        self._salida = f

    def mandar(self, o):
        """Se puede llamar desde cualquier hilo."""
        GLib.idle_add(lambda: (self._salida and self._salida(json.dumps(o, ensure_ascii=False)), False)[1])

    # ---- sucesos entre módulos
    def al(self, suceso, f):
        self._sucesos.setdefault(suceso, []).append(f)

    def avisar(self, suceso, *a):
        for f in list(self._sucesos.get(suceso, [])):
            self._proteger(f, *a)

    # ---- disco: se escribe aparte y se renombra, así un corte no deja un archivo a medias
    def leer_texto(self, nombre, defecto=''):
        try:
            return (self.datos / nombre).read_text(encoding='utf-8')
        except (OSError, UnicodeDecodeError):
            return defecto

    def escribir_texto(self, nombre, texto):
        destino = self.datos / nombre
        destino.parent.mkdir(parents=True, exist_ok=True)
        fd, tmp = tempfile.mkstemp(dir=destino.parent)
        with os.fdopen(fd, 'w', encoding='utf-8') as f:
            f.write(texto)
        os.replace(tmp, destino)

    def leer(self, nombre, defecto=None):
        try:
            return json.loads(self.leer_texto(nombre))
        except ValueError:
            return defecto

    def escribir(self, nombre, o):
        self.escribir_texto(nombre, json.dumps(o, ensure_ascii=False))

    # ---- hilos
    def hilo(self, f, *a, luego=None):
        def corre():
            try:
                r = f(*a)
            except Exception:
                return self.registro(traceback.format_exc())
            if luego:
                self.en_ui(luego, r)
        threading.Thread(target=corre, daemon=True).start()

    def en_ui(self, f, *a):
        GLib.idle_add(lambda: (self._proteger(f, *a), False)[1])

    def _proteger(self, f, *a):
        try:
            return f(*a)
        except Exception:
            self.registro(traceback.format_exc())

    # ---- afuera
    def abrir(self, destino):
        d = str(destino)
        propia = Path(d).is_dir() and Path(d).resolve().is_relative_to(self.datos.resolve())
        if urlparse(d).scheme not in ('http', 'https') and not propia:
            return self.registro('no abro: %s' % d[:80])
        if self.prueba:
            return self.registro('abriría: %s' % d[:200])
        subprocess.Popen(['xdg-open', d], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, start_new_session=True)

    def registro(self, texto):
        print(texto, file=sys.stderr, flush=True)
        try:
            r = self.datos / 'errores.txt'
            if r.exists() and r.stat().st_size > 200_000:
                r.unlink()
            with open(r, 'a', encoding='utf-8') as f:
                f.write(texto.rstrip() + '\n')
        except OSError:
            pass
