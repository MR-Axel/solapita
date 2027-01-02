"""Preguntas guardadas (como Macros.cs): un toque o una tecla sacan la captura de una zona y se la mandan a la IA.
La respuesta va al chat, o arma una lista que queda fijada. Acá también viven los mensajes de "Mis juegos".

gi y las ventanas se importan recién al usarlos.
"""
import json
import re
import time
import uuid
from pathlib import Path

from . import ia, juegos, mods
from solapita.idiomas import T, codigo, orden

COMPARACION = "Formato: primera línea, el nombre del que conviene en negrita y el motivo en una frase. Después una tabla de dos columnas, Atributo y Cambio, con una fila por cada atributo distinto: qué gano o pierdo si paso del que tengo puesto al otro. Empezá cada cambio con + si gano o con - si pierdo, y los valores de antes y después entre paréntesis si se ven los dos. Primero lo que más pesa para mi build. Si no se ve cuál tengo puesto, aclaralo en una línea."
FORMA_LISTA = "Respondé SOLO con un objeto JSON, sin texto antes ni después, con esta forma:\n{\"consejo\":\"una o dos frases: cómo viene la partida y qué hacer ya\",\"secciones\":[{\"titulo\":\"Ahora\",\"items\":[{\"t\":\"qué hacer o comprar\",\"d\":\"por qué, corto\"}]}]}\nEntre 1 y 4 secciones y 14 renglones en total como mucho, en el orden en que conviene hacerlos. \"t\" de hasta 60 letras y \"d\" de hasta 110.\nSi viene una lista anterior, es la que la persona está siguiendo: dejá los renglones hechos tal cual, mantené el mismo texto en los que siguen valiendo, y cambiá, sacá o agregá solo lo que la partida pida ahora."
SISTEMA_IDEAS = "Preparás ayudas para un juego de PC. La persona usa un programa que, al tocar una tecla, saca una captura de la pantalla y se la manda a una IA con una pregunta ya escrita. El programa solo mira la pantalla: nunca toca el juego.\nProponé 4 preguntas útiles y propias de ESTE juego, para momentos que se repiten y donde la captura alcanza para contestar, y una guía corta para tener fijada.\nSi no conocés bien el juego o puede haber cambiado, buscalo en la web antes de contestar. No inventes nombres ni números: si no estás seguro de un dato, no lo pongas.\nRespondé SOLO con un objeto JSON, sin texto antes ni después:\n{\"atajos\":[{\"nombre\":\"hasta 30 letras\",\"pregunta\":\"lo que se le pide a la IA, en primera persona, una a tres frases, aclarando qué tiene que mirar\",\"salida\":\"chat\"}],\"guia\":{\"nombre\":\"hasta 40 letras\",\"secciones\":[{\"titulo\":\"\",\"tildes\":true,\"items\":[{\"t\":\"hasta 90 letras\",\"d\":\"por qué, hasta 140\"}]}]}}\n\"salida\" es \"chat\" para una respuesta corta o \"lista\" si conviene una lista de pasos para ir tildando. La guía lleva entre 2 y 4 secciones y 20 renglones como mucho."

SOLAS = (0, 4, 8, 15)
DE_MESA = 'terraforming,everdell,dune,wingspan,scythe,root,sagrada,munchkin,calico'
DE_GESTION = 'northgard,frostpunk,billions,tropico,civilization,anno'


# ---- los atajos ----
def _m(id_, nombre, tecla, juego, salida, pregunta):
    return {'id': id_, 'nombre': T(nombre), 'pregunta': pregunta, 'juego': juego, 'zona': [], 'minutos': 0, 'tecla': tecla,
            'salida': salida, 'lista': salida == 'lista'}


def de_fabrica():
    return [
        _m('comparar', 'Comparar objetos', 1, '', 'chat', T('Compará los objetos que se ven y decime cuál le conviene a mi personaje.') + '\n' + COMPARACION),
        _m('ahora', '¿Qué hago ahora?', 2, '', 'chat', T('Mirá la pantalla y decime qué me conviene hacer ahora, en tres pasos cortos como mucho.')),
        _m('objetivos', 'Lista de objetivos', 3, '', 'lista', T('Armá la lista de lo próximo que tengo que hacer para avanzar, en orden, según lo que se ve y mi ficha.')),
        _m('build', 'Ficha de mi build', 5, 'pathofexile', 'accion', T('Mirá mi personaje y dejame fijada una lista para consultar, sin tildes: qué atributos busco en cada parte del equipo, cuáles no me sirven y qué me falta mejorar primero.')),
        _m('buscar', 'Búsqueda para la tienda', 6, 'pathofexile', 'accion', T('Según mi build, armá un texto para el cuadro de búsqueda del juego que resalte los objetos que me sirven, en el idioma del juego que se ve, y dejámelo copiado. Explicá en una línea qué resalta.')),
        _m('items', 'Revisar mis ítems', 5, 'dota', 'chat', T('Mirá mi héroe, mis ítems y los de los enemigos que se vean. Decime si voy bien, qué cambiarías y por qué, en pocas líneas.')),
        _m('compras', 'Plan de compras', 6, 'dota', 'lista', T('Armá el orden de compra de ítems para mi héroe en esta partida, según mi equipo y los enemigos, con el motivo de cada uno. Primera sección: lo próximo. Segunda: más adelante. Tercera: si pasa tal cosa, tal ítem.')),
        _m('mano', '¿Qué mano juego?', 5, 'balatro', 'chat', T('Mirá mis cartas, mis comodines y los puntos que faltan. Decime qué cartas jugar o descartar, y cuántos puntos da aproximadamente.')),
        _m('tienda', '¿Qué compro?', 6, 'balatro', 'chat', T('Mirá la tienda, mi plata y mis comodines. Decime qué comprar, qué vender y si conviene guardar para el interés.')),
        _m('elegir', '¿Cuál elijo?', 5, 'deadcells,9kings,skul,isaac,peglin,slay,hades,vampire,keepers', 'chat', T('Mirá las opciones que me ofrecen y lo que ya tengo. Decime cuál elegir para esta partida y por qué, en dos frases.')),
        _m('jugada', 'Mejor jugada', 5, DE_MESA, 'chat', T('Mirá el tablero, mis cartas y mis recursos. Decime las dos mejores jugadas de este turno, en orden, con el motivo.')),
        _m('puntos', 'Plan de la partida', 6, DE_MESA, 'lista', T('Según el tablero y mis cartas, armá el plan para sumar más puntos: qué hacer en los próximos turnos y qué no perder de vista de los rivales.')),
        _m('economia', 'Revisar mi economía', 5, DE_GESTION, 'chat', T('Mirá mis recursos, mi gente y mis edificios. Decime qué me está frenando y qué construir o cambiar primero.')),
        _m('proximos', 'Plan de los próximos minutos', 6, DE_GESTION, 'lista', T('Armá la lista de lo que tengo que construir, investigar y preparar en los próximos minutos, en orden.')),
        _m('buceo', 'Qué pescar y mejorar', 5, 'dave', 'lista', T('Según lo que se ve, armá la lista de lo que me conviene pescar, juntar y mejorar en el próximo buceo.')),
    ]


def zona_valida(z):
    """[x, y, ancho, alto] en proporción de la pantalla, o [] para la pantalla entera."""
    if not isinstance(z, list) or len(z) != 4 or not all(isinstance(v, (int, float)) for v in z):
        return []
    x, y, a, h = z
    return z if x >= 0 and y >= 0 and a > .01 and h > .01 and x + a <= 1.001 and y + h <= 1.001 else []


def _entero(v):
    try:
        return int(v)
    except (TypeError, ValueError, OverflowError):
        return 0


def limpiar(guardado):
    """Lo que venga de macros.json, sano. None si no había una lista."""
    if not isinstance(guardado, list):
        return None
    r = []
    for m in guardado:
        if not isinstance(m, dict) or not re.fullmatch(r'[a-z0-9]{1,40}', juegos.texto(m.get('id'))):
            continue
        salida = m.get('salida') if m.get('salida') in ('lista', 'accion') else 'chat'
        tecla = _entero(m.get('tecla'))
        r.append({'id': m['id'], 'nombre': juegos.texto(m.get('nombre')), 'pregunta': juegos.texto(m.get('pregunta')),
                  'juego': juegos.texto(m.get('juego')), 'zona': zona_valida(m.get('zona')), 'minutos': max(0, _entero(m.get('minutos'))),
                  'tecla': tecla if tecla in juegos.TECLAS else 0, 'salida': salida, 'lista': salida == 'lista'})
    return r


def vale(m, clave, nombre):
    """juego puede tener varios nombres separados por coma: se buscan en el programa y en el título."""
    if not m['juego']:
        return True
    if not clave:
        return False
    n = juegos.liso(nombre)
    return any(j and (juegos.coincide(clave, j) or j in n) for j in m['juego'].split(','))


def por_tecla(macros, k, clave, nombre):
    """El propio del juego gana sobre el de cualquiera."""
    l = [m for m in macros if m['tecla'] == k and vale(m, clave, nombre)]
    return next((m for m in l if m['juego']), l[0] if l else None)


def teclas_en_uso(macros, clave, nombre):
    """Las teclas que hay que pedir: solo con un juego abierto, y solo las que se usan en ese juego."""
    return {k for k in juegos.TECLAS if clave and any(m['tecla'] == k and vale(m, clave, nombre) for m in macros)}


def guardar_atajo(macros, mios, d):
    """Aplica el formulario de un atajo. False si no había nada para guardar."""
    n, p = juegos.texto(d.get('nombre')).strip(), juegos.texto(d.get('pregunta')).strip()
    if not n or not p:
        return False
    m = next((x for x in macros if x['id'] == d.get('id')), None)
    en = next((g for g in mios if g['id'] == d.get('en')), None)
    nuevo = {'nombre': '', 'pregunta': '', 'juego': '', 'zona': [], 'minutos': 0, 'tecla': 0, 'salida': 'chat', 'lista': False}
    if m and en and ',' in m['juego']:  # compartido: se copia para este juego y los demás no se enteran
        nuevo.update(zona=m['zona'], minutos=m['minutos'])
        juegos.apartar(macros, m, en)
        m = None
    elif not m and len(macros) >= 400:
        return False
    if not m:
        m = dict(nuevo, id=uuid.uuid4().hex)
        macros.append(m)
    salida = d.get('salida') if d.get('salida') in ('lista', 'accion') else 'chat'
    m.update(nombre=juegos.cortar(n, 40), pregunta=juegos.cortar(p, 1800), salida=salida, lista=salida == 'lista')
    if en:
        if not juegos.de(en, m['juego']):
            m['juego'] = juegos.propio(en)
    elif d.get('en') == 'todos':
        m['juego'] = ''
    else:
        m['juego'] = re.sub(r'[^a-z0-9_,-]', '', juegos.texto(d.get('juego')).lower())
    k = _entero(d.get('tecla'))
    m['tecla'] = k if k in juegos.TECLAS else 0
    return True


# ---- listas e ideas: lo que contesta la IA ----
def _objeto(r, error):
    a, b = r.find('{'), r.rfind('}')
    if a < 0 or b <= a:
        raise ValueError(error)
    x = json.loads(r[a:b + 1])
    if not isinstance(x, dict):
        raise ValueError(error)
    return x


def armar_lista(r, nombre, juego):
    x = _objeto(r, 'la lista no vino en el formato pedido')
    s = x.get('secciones')
    if not isinstance(s, list) or not s:
        raise ValueError('la lista vino vacía')
    s = [dict(q, tildes=True) for q in s if isinstance(q, dict)]
    consejo = juegos.texto(x.get('consejo')).strip()
    if consejo:
        s.insert(0, {'titulo': T('Consejo'), 'tildes': False, 'items': [{'t': consejo}]})
    return mods.leer(json.dumps({'nombre': nombre, 'juego': juego, 'secciones': s}))


def leer_ideas(r, juego):
    x = _objeto(r, 'las ideas no vinieron en el formato pedido')
    l = []
    for i in x.get('atajos') if isinstance(x.get('atajos'), list) else []:
        if not isinstance(i, dict) or len(l) >= 6:
            continue
        n, p = juegos.texto(i.get('nombre')).strip(), juegos.texto(i.get('pregunta')).strip()
        if n and p:
            l.append({'nombre': juegos.cortar(n, 40), 'pregunta': juegos.cortar(p, 1800), 'salida': 'lista' if i.get('salida') == 'lista' else 'chat', 'mod': None})
    if isinstance(x.get('guia'), dict):
        try:
            m = mods.leer(json.dumps(x['guia']))
            m['juego'] = juego
            l.append({'nombre': m['nombre'], 'pregunta': '', 'salida': 'chat', 'mod': m})
        except mods.NoEsMod:
            pass
    if not l:
        raise ValueError('la IA no propuso nada')
    return l


class Atajos:
    """El estado y los mensajes. Lo de pantalla lo ponen los otros módulos (n.compartido)."""

    def __init__(self, n):
        self.n = n
        self.carpeta = n.datos / 'mods'
        self.macros = self.mios = None
        self.ideas, self.ideando, self.aviso = {}, '', ''
        self.teclas, self.para = set(), ''
        self.listando, self.eligiendo = None, False

    # ---- datos
    def leer_macros(self):
        if self.macros is None:
            self.macros = limpiar(self.n.leer('macros.json'))
            if self.macros is None:
                self.macros = de_fabrica()
        return self.macros

    def guardar_macros(self):
        self.n.escribir('macros.json', self.macros)
        self.avisar()
        self.pulso_teclas()

    def archivos_mods(self):
        return [f for f in sorted(self.carpeta.glob('*.json')) if not f.name.startswith('vivo-')]

    def juegos_de_mods(self):
        r = {}
        for f in self.archivos_mods():
            try:
                r[f.name] = mods.leer_archivo(f)['juego']
            except mods.NoEsMod:
                r[f.name] = ''
        return r

    def leer_mios(self):
        if self.mios is None:
            self.mios = juegos.leer_mios(self.n.leer('mis-juegos.json'))
            if self.mios is None:
                self.mios = juegos.migrar(juegos.fichas(self.n.datos / 'juegos'), list(self.juegos_de_mods().values()), self.leer_macros())
                self.guardar_mios()
        return self.mios

    def guardar_mios(self):
        self.n.escribir('mis-juegos.json', self.mios)

    def actual(self):
        """(clave, nombre) del juego abierto, o ('', '')."""
        clave = self.n.compartido.get('juego_abierto', lambda: ('', ''))
        return clave()

    def motor(self):
        """La IA que sirve para pedirle algo aparte del chat, o ''."""
        m = self.n.compartido.get('motor_ia', lambda: '')()
        return '' if not m or m in ia.WEBS or m not in ia.instaladas() else m

    def ideas_de(self, g):
        """Sin la IA también hay de dónde elegir: los de fábrica que sirven para casi cualquier juego."""
        if g['id'] not in self.ideas:
            l = []
            if not any(m['juego'] and juegos.de(g, m['juego']) for m in self.leer_macros()):
                l = [{'nombre': m['nombre'], 'pregunta': m['pregunta'], 'salida': m['salida'], 'mod': None}
                     for m in de_fabrica() if m['id'] in ('elegir', 'jugada', 'economia')]
            self.ideas[g['id']] = l
        return self.ideas[g['id']]

    # ---- lo que ve la interfaz
    def lista_juegos(self):
        mios, macros = self.leer_mios(), self.leer_macros()
        clave, nombre = self.actual()
        de_mods, con, r = self.juegos_de_mods(), set(), []
        for g in mios:
            suyos = [f for f, j in de_mods.items() if juegos.del_mod(g, j)]
            con.update(suyos)
            r.append({'id': g['id'], 'nombre': g['nombre'], 'abierto': juegos.abierto(g, clave, nombre),
                      'macros': [m['id'] for m in macros if m['juego'] and juegos.de(g, m['juego'])], 'mods': suyos,
                      'ideas': [{'nombre': i['nombre'], 'd': '' if i['mod'] else i['pregunta'], 'salida': 'mod' if i['mod'] else i['salida']} for i in self.ideas_de(g)],
                      'espera': self.ideando == g['id']})
        nuevo = clave and not any(juegos.abierto(g, clave, nombre) for g in mios)
        return {'lista': r, 'sueltos': [f for f in de_mods if f not in con], 'abierto': nombre if nuevo else '', 'aviso': self.aviso, 'ia': bool(self.motor())}

    def mensaje(self):
        macros = self.leer_macros()
        clave, nombre = self.actual()
        return {'op': 'macros', 'combo': 'Ctrl+Shift+F', 'clave': clave, 'juego': nombre, 'juegos': self.lista_juegos(),
                'lista': [dict(m, zona=len(m['zona']) == 4, vale=vale(m, clave, nombre)) for m in macros]}

    def avisar(self, *_):
        self.n.mandar(self.mensaje())

    # ---- mensajes
    def mis_juegos(self, d):
        """Los pedidos de "Mis juegos". False si no era uno."""
        macros, mios = self.leer_macros(), self.leer_mios()
        que = d.get('que')
        g = next((x for x in mios if x['id'] == d.get('en')), None)
        self.aviso = ''
        if que == 'nombres':
            self.n.mandar({'op': 'steam', 'lista': juegos.de_steam()})
        elif que == 'jsuma':
            escrito = juegos.texto(d.get('nombre'))
            clave, nombre = self.actual()
            if not escrito and not clave:
                return True
            g = juegos.sumar(mios, nombre, clave) if not escrito else juegos.sumar(mios, escrito, '')
            if g:
                self.guardar_mios()
                self.avisar()
                self.n.mandar({'op': 'juegomio', 'id': g['id']})
        elif not g:
            return False
        elif que == 'jquita':
            macros[:] = [m for m in macros if not (len(m['id']) == 32 and ',' not in m['juego'] and juegos.de(g, m['juego']))]
            mios.remove(g)
            self.ideas.pop(g['id'], None)
            self.guardar_mios()
            self.guardar_macros()
        elif que == 'idear':
            self.idear(g)
        elif que == 'idea':
            l, k = self.ideas_de(g), _entero(d.get('n'))
            if 0 <= k < len(l):
                i = l.pop(k)
                if i['mod']:
                    i['mod']['juego'] = g['nombre']
                    self.n.compartido['guardar_mod'](i['mod'])
                else:
                    macros.append({'id': uuid.uuid4().hex, 'nombre': i['nombre'], 'pregunta': i['pregunta'], 'juego': juegos.propio(g), 'zona': [],
                                   'minutos': 0, 'tecla': juegos.tecla_libre(macros, g), 'salida': i['salida'], 'lista': i['salida'] == 'lista'})
                self.guardar_macros()
        else:
            return False
        return True

    def pedido(self, d):
        macros = self.leer_macros()
        que = d.get('que')
        m = next((x for x in macros if x['id'] == d.get('id')), None)
        if que == 'pide':
            return self.avisar()
        if self.mis_juegos(d):
            return
        en = next((g for g in self.leer_mios() if g['id'] == d.get('en')), None)
        if que == 'corre' and m:
            self.correr_desde_el_chat(m)
        elif que == 'zona' and m:
            self.elegir_zona(m)
        elif que == 'todo' and m:
            m['zona'] = []
            self.guardar_macros()
        elif que == 'borra' and m:
            juegos.apartar(macros, m, en) if en else macros.remove(m)
            self.guardar_macros()
        elif que == 'guarda' and guardar_atajo(macros, self.mios, d):
            self.guardar_macros()

    def ajustar_mod(self, m, en):
        """Un mod cargado desde la pantalla de un juego queda en ese juego."""
        g = next((x for x in self.leer_mios() if x['id'] == en), None)
        if g and not juegos.del_mod(g, m['juego']):
            m['juego'] = g['nombre']

    def por_nombre(self, nombre):
        return next((m for m in self.leer_macros() if m['nombre'] == nombre), None)

    # ---- correr
    def volver(self, texto_):
        self.n.mandar({'op': 'javiso', 'texto': texto_})

    def al_juego(self, seguir):
        """Sigue solo con el juego adelante; si el foco lo tiene el panel, primero se lo devuelve."""
        s = self.n.compartido['modo']

        def ya():
            if s.juego_adelante():
                return seguir()
            aviso = T('Volvé al juego para usar esta pregunta.')
            self.volver(aviso)
            if not s.chat:
                s.c('notificar', aviso, '')

        if s.panel_activo():
            s.devolver()
            return s.despues(200, ya)
        ya()

    def correr_desde_el_chat(self, m):
        if self.n.compartido['modo'].general('juego'):
            self.al_juego(lambda: self.correr(m))

    def por_atajo(self, k):
        s = self.n.compartido['modo']
        clave, nombre = self.actual()
        m = por_tecla(self.leer_macros(), k, clave, nombre) if s.general('juego') else None
        if m:
            self.al_juego(lambda: self.correr(m))

    def correr(self, m):
        s = self.n.compartido['modo']
        if m['lista']:
            return self.pedir_lista(m, False)
        if s.ia or s.leyendo:
            if not s.chat:
                s.abrir_chat()
            return

        def con_captura():
            j = s.actual
            if s.chat:
                s.mandar_juego()
            else:
                s.abrir_chat()
            motor = s.motor()
            if motor and motor not in ia.WEBS:
                self.n.mandar({'op': 'jmacro', 't': m['nombre'], 'mini': j.mini})
            pregunta = m['pregunta'] + ('\nDejá hecho lo pedido con la línea ACCION que corresponda.' if m['salida'] == 'accion' else '')
            s.preguntar(pregunta, j.captura is not None, '', False, m['nombre'], m['salida'] == 'accion')

        s.capturar(con_captura, m['zona'])

    def elegir_zona(self, m):
        """La zona se guarda en proporción de la pantalla: sirve igual con otra resolución."""
        s = self.n.compartido['modo']
        elegir = self.n.compartido.get('elegir_zona')
        if not elegir or self.eligiendo:
            return
        if self.n.compartido.get('cerrar_zona', lambda: False)():
            return
        self.eligiendo = True

        def con_foto(pb, motivo):
            self.eligiendo = False
            if pb is None:
                return self.volver(motivo or T('No pude sacar la captura.'))

            def elegida(z):
                m['zona'] = zona_valida(list(z))
                self.guardar_macros()

            elegir(pb, elegida)

        s.sacar([], con_foto)

    # ---- teclas y listas que se actualizan solas
    def pulso_teclas(self):
        s = self.n.compartido.get('modo')
        clave, nombre = self.actual()
        va = bool(s and s.general('juego') and clave)
        para = clave if va else ''
        if para != self.para:
            self.para = para
            self.avisar()
        teclas = teclas_en_uso(self.leer_macros(), para, nombre)
        if teclas != self.teclas:
            self.teclas = teclas
            f = self.n.compartido.get('atajos_macro')
            if f:
                f()

    def pulso(self, *_):
        self.pulso_teclas()
        s = self.n.compartido.get('modo')
        if not self.para or self.listando or not s:
            return
        for v in self.n.compartido.get('mods_vivos', lambda: [])():
            m = next((x for x in self.leer_macros() if x['id'] == v.vivo), None)
            if not m:
                continue
            if v.minutos != m['minutos']:
                v.minutos = m['minutos']
                v.pie()
            if (m['minutos'] <= 0 or v.ficho or v.oculta or v.ocupado or time.monotonic() - v.ultima < m['minutos'] * 60
                    or not s.juego_adelante()):
                continue
            return self.pedir_lista(m, False)

    def boton_de_lista(self, v, que):
        """Los botones de abajo de una lista viva."""
        m = next((x for x in self.leer_macros() if x['id'] == v.vivo), None)
        if not m:
            return
        if que == 'sola':
            m['minutos'] = SOLAS[(SOLAS.index(m['minutos']) + 1) % len(SOLAS) if m['minutos'] in SOLAS else 0]
            v.minutos = m['minutos']
            self.guardar_macros()
            return v.pie()
        self.pedir_lista(m, que == 'nueva')

    def consultar(self, motor, sistema, pedido, foto, luego):
        """Una consulta aparte del chat, sin mostrar el avance. luego(texto, '' si falló)."""
        exe = ia.instaladas().get(motor)
        carpeta = self.n.datos / 'juegos' / 'temporal'
        modelo = self.n.compartido.get('modelo_ia', lambda: 'haiku')()
        corrida = self.listando = ia.Corrida()

        def pedir():
            try:
                carpeta.mkdir(parents=True, exist_ok=True)
                return ia.consultar(corrida, motor, exe, modelo, sistema, pedido, carpeta, foto, 120)
            except Exception as x:
                self.n.registro('consulta a %s: %r' % (motor, x))
                return ''

        def listo(r):
            self.listando = None
            luego(r)

        self.n.hilo(pedir, luego=listo)

    def pedir_lista(self, m, nueva):
        motor = self.motor()
        if not motor:
            f = self.n.compartido.get('notificar')
            if f:
                f(T('Falta una IA instalada'), T('Las listas usan Claude Code, Codex o Antigravity'))
            return
        f = 'vivo-%s.json' % m['id']
        buscar = self.n.compartido['ventana_viva']
        v = buscar(f)
        if v and v.ocupado or self.listando:
            return
        s = self.n.compartido['modo']
        self.listando = ia.Corrida()  # se reserva mientras sale la captura

        def con_foto(pb, _motivo):
            self.listando = None
            foto = None
            if pb is not None:
                from . import captura
                foto = captura.jpg(pb, 1568, 84)
            self._lista(motor, m, nueva, f, foto, s.actual)

        if s.juego_adelante():  # solo se captura el juego, nunca otra ventana
            s.sacar(m['zona'], con_foto)
        else:
            con_foto(None, '')

    def _lista(self, motor, m, nueva, f, foto, j):
        camino = self.carpeta / f
        buscar = self.n.compartido['ventana_viva']
        v = buscar(f)
        nombre = j.nombre if j.pid else ''
        if not v or nueva:
            try:
                (self.carpeta / (f[:-5] + '.hecho')).unlink()
            except OSError:
                pass
            espera = {'version': 1, 'juego': nombre, 'nombre': m['nombre'], 'autor': '', 'fuente': '', 'secciones': [
                {'titulo': T('Un momento'), 'tildes': False, 'items': [{'t': T('Estoy mirando la partida y armando la lista.'), 'd': ''}]}]}
            camino.write_text(json.dumps(espera, ensure_ascii=False), encoding='utf-8')
            if v:
                v.cambiar(espera, True)
            else:
                self.n.compartido['abrir_mod'](f)
                v = buscar(f)
                if not v:
                    return
            nueva = True
        v.ocupado, v.minutos, v.nota = True, m['minutos'], ''
        v.pie()
        antes = '' if nueva else v.texto()
        pedido = (('Juego: %s\n' % j.nombre if j.pid else '') + ('Ficha de la partida: %s\n' % j.ficha if j.ficha else '')
                  + ('Lista anterior:\n%s\n' % juegos.cortar(antes, 5000) if antes else '') + '\nPedido: ' + m['pregunta'])
        sistema = orden(ia.SISTEMA[:ia.SISTEMA.index('Terminá siempre')]) + '\n\n' + FORMA_LISTA
        if codigo() != 'es':
            sistema += '\n\nEscribí los textos en %s.' % ('inglés' if codigo() == 'en' else 'portugués de Brasil')

        def listo(r):
            if v.cerrada:
                return
            v.ocupado, v.ultima = False, time.monotonic()
            try:
                v.cambiar(armar_lista(r, m['nombre'], nombre), False)
                camino.write_text(json.dumps(v.mod, ensure_ascii=False), encoding='utf-8')
            except (ValueError, OSError, RecursionError) as x:
                self.n.registro('lista: %s' % x)
                v.nota = T('No se pudo actualizar. Probá de nuevo')
                v.pie()

        self.consultar(motor, sistema, pedido, foto, listo)

    def idear(self, g):
        motor = self.motor()
        if self.ideando or not motor:
            return
        if self.listando:
            self.aviso = T('Tu IA está ocupada con una lista. Probá en un momento.')
            return self.avisar()
        self.ideando = g['id']
        self.avisar()
        ya = [m['nombre'] for m in self.leer_macros() if not m['juego'] or juegos.de(g, m['juego'])]

        def listo(r):
            self.ideando = ''
            try:
                self.ideas[g['id']] = leer_ideas(r, g['nombre'])
            except (ValueError, RecursionError) as x:
                self.n.registro('ideas: %s' % x)
                self.aviso = T('No pude armarlas. Probá de nuevo en un rato.')
            self.avisar()

        self.consultar(motor, orden(SISTEMA_IDEAS), 'Juego: %s\nPreguntas que ya tiene: %s' % (g['nombre'], '; '.join(ya)), None, listo)

    def cortar(self, *_):
        if self.listando:
            self.listando.cortar()


def iniciar(n):
    a = Atajos(n)
    a.carpeta.mkdir(parents=True, exist_ok=True)
    n.ops['macro'] = a.pedido
    n.compartido.update(atajo_macro=a.por_atajo, teclas_macro=lambda: set(a.teclas), macro_por_nombre=a.por_nombre,
                        ajustar_mod=a.ajustar_mod, lista_viva=a.boton_de_lista)
    n.al('listo', a.avisar)
    n.al('mods', a.avisar)
    n.al('chat_abre', a.avisar)
    n.al('general', lambda *_: a.pulso_teclas())
    n.al('segundo', a.pulso)
    n.al('cerrar', a.cortar)
    return a
