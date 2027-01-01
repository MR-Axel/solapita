"""Español, inglés y portugués, con el mismo diccionario que Windows. La clave es el texto en español."""
import json
import os
from pathlib import Path

CODIGOS = ('es', 'en', 'pt')
_estado = {'codigo': 'es', 'textos': None}


def codigo():
    return _estado['codigo']


def textos():
    if _estado['textos'] is None:
        aqui = Path(__file__).resolve()
        comun = aqui.parents[1] / 'idiomas.json'  # instalada
        if not comun.is_file():
            comun = aqui.parents[2] / 'idiomas.json'  # desde el repositorio
        t = json.loads(comun.read_text(encoding='utf-8-sig'))
        t.update(json.loads(aqui.with_name('textos.json').read_text(encoding='utf-8-sig')))
        _estado['textos'] = t
    return _estado['textos']


def T(s):
    c = _estado['codigo']
    if c == 'es' or not s:
        return s
    t = textos().get(s)
    return t[CODIGOS.index(c) - 1] if t else s


def del_sistema(env=None):
    env = os.environ if env is None else env
    for k in ('LANGUAGE', 'LC_ALL', 'LC_MESSAGES', 'LANG'):
        v = (env.get(k) or '').split(':')[0]
        if v and v not in ('C', 'POSIX') and not v.startswith('C.'):
            c = v[:2].lower()
            return c if c in CODIGOS else 'en'
    return 'en'


def elegir(n, env=None):
    """La primera vez, el del sistema. Quien ya la usaba, de cuando estaba solo en español, sigue en español."""
    if n.prueba:
        poner((os.environ if env is None else env).get('SOLAPITA_IDIOMA', 'es'))
        return
    guardado = n.leer_texto('idioma.txt').strip()
    if guardado in CODIGOS:
        poner(guardado)
        return
    poner('es' if (n.datos / 'notas.json').exists() else del_sistema(env))
    n.escribir_texto('idioma.txt', codigo())


def poner(c):
    if c not in CODIGOS or c == codigo():
        return False
    _estado['codigo'] = c
    return True


def cultura(env=None):
    env = os.environ if env is None else env
    region = (env.get('LC_ALL') or env.get('LC_TIME') or env.get('LANG') or '').split('.')[0]
    if codigo() == 'es':
        return 'es-AR'
    if codigo() == 'pt':
        return 'pt-PT' if region == 'pt_PT' else 'pt-BR'
    return 'en-US' if region.endswith('_US') else 'en-GB'


def guion():
    """Lo que la interfaz necesita antes de cargar."""
    t = {} if codigo() == 'es' else {k: T(k) for k in textos()}
    return 'window.IDI=' + json.dumps({'l': codigo(), 'c': cultura(), 'h12': h12(), 't': t}, ensure_ascii=False)


_reloj = []


def reloj():
    """Los ajustes de GNOME donde está el formato de la hora, o None."""
    if not _reloj:
        try:
            from gi.repository import Gio
            fuente = Gio.SettingsSchemaSource.get_default()
            e = fuente and fuente.lookup('org.gnome.desktop.interface', True)
            _reloj.append(Gio.Settings.new('org.gnome.desktop.interface') if e and e.has_key('clock-format') else None)
        except (ImportError, ValueError):
            _reloj.append(None)
    return _reloj[0]


def h12():
    """La hora, de 24 horas o con am y pm, como esté en GNOME."""
    return bool(reloj()) and reloj().get_string('clock-format') == '12h'


def hora(d, doce=None):
    if h12() if doce is None else doce:
        return '%d:%02d %s' % (d.hour % 12 or 12, d.minute, 'am' if d.hour < 12 else 'pm')
    return '%02d:%02d' % (d.hour, d.minute)


def orden(s):
    """Las instrucciones para la IA quedan en español; cambia el idioma en que contesta."""
    if codigo() == 'es':
        return s
    i = 'inglés' if codigo() == 'en' else 'portugués de Brasil'
    s = s.replace('Contestá en español', 'Contestá en ' + i)
    s = s.replace('Escribí en español rioplatense, tratando de vos (usá, poné, sacá), y con tus palabras', 'Escribí en ' + i + ', con tus palabras')
    return s + ('\n\nThe person reads English: write everything they will see in English, including the FICHA line content.' if codigo() == 'en'
                else '\n\nA pessoa lê português do Brasil: escreva tudo o que ela vai ver em português, inclusive o conteúdo da linha FICHA.')
