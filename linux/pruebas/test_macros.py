"""Preguntas guardadas, Mis juegos, acciones y listas vivas: la lógica sin GTK."""
import json
import sys
import tempfile
import unittest
from unittest import mock
from pathlib import Path

RAIZ = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(RAIZ / 'linux'))
sys.path.insert(0, str(Path(__file__).resolve().parent))

from solapita import acciones, ia, juego, juegos, macros, mods, sistema  # noqa: E402
from test_juego import del_cs  # noqa: E402


def atajo(id_='a' * 32, juego='', tecla=0, nombre='x', salida='chat'):
    return {'id': id_, 'nombre': nombre, 'pregunta': 'p', 'juego': juego, 'zona': [], 'minutos': 0, 'tecla': tecla,
            'salida': salida, 'lista': salida == 'lista'}


def juego_mio(nombre, clave=''):
    return {'id': juegos.liso(nombre), 'nombre': nombre, 'clave': clave}


class Falso:
    def __init__(self, datos):
        self.datos, self.compartido, self.mandados, self.prueba = Path(datos), {}, [], True

    def leer(self, nombre, defecto=None):
        try:
            return json.loads((self.datos / nombre).read_text(encoding='utf-8'))
        except (OSError, ValueError):
            return defecto

    def escribir(self, nombre, o):
        (self.datos / nombre).write_text(json.dumps(o, ensure_ascii=False), encoding='utf-8')

    def leer_texto(self, nombre, defecto=''):
        f = self.datos / nombre
        return f.read_text(encoding='utf-8') if f.is_file() else defecto

    def mandar(self, o):
        self.mandados.append(o)


class ConCarpeta(unittest.TestCase):
    def setUp(self):
        t = tempfile.TemporaryDirectory()
        self.addCleanup(t.cleanup)
        self.d = Path(t.name)
        (self.d / 'mods').mkdir()
        (self.d / 'juegos').mkdir()


class Iguales(unittest.TestCase):
    def test_prompts_iguales_a_csharp(self):
        self.assertEqual(macros.COMPARACION, del_cs('Macros.cs', 'Comparacion'))
        self.assertEqual(macros.FORMA_LISTA, del_cs('Macros.cs', 'FormaLista'))
        self.assertEqual(macros.SISTEMA_IDEAS, del_cs('Juegos.cs', 'SistemaIdeas'))
        self.assertEqual(acciones.SISTEMA_ACCIONES, del_cs('Acciones.cs', 'SistemaAcciones'))
        self.assertIn(acciones.SISTEMA_ACCIONES + 'El texto de la captura', ia.ORDENES)


class Emparejar(unittest.TestCase):
    def test_juego_y_atajo(self):
        dota = atajo(juego='dota', tecla=5)
        self.assertTrue(macros.vale(dota, 'steam-570', 'Dota 2'))
        self.assertFalse(macros.vale(dota, 'balatro', 'Balatro'))
        self.assertFalse(macros.vale(dota, '', ''))
        self.assertTrue(macros.vale(atajo(), '', ''))
        self.assertTrue(macros.vale(atajo(juego='deadcells,slay'), 'steam-646570', 'Slay the Spire'))
        # dos juegos de Steam con números que empiezan igual no se confunden
        self.assertFalse(macros.vale(atajo(juego='steam-400'), 'steam-4000', "Garry's Mod"))

    def test_gana_el_del_juego_y_las_teclas_solo_con_juego(self):
        l = [atajo('a' * 32, '', 5), atajo('b' * 32, 'balatro', 5), atajo('c' * 32, '', 1), atajo('d' * 32, 'dota', 6)]
        self.assertEqual(macros.por_tecla(l, 5, 'balatro', 'Balatro')['id'], 'b' * 32)
        self.assertEqual(macros.teclas_en_uso(l, 'balatro', 'Balatro'), {1, 5})
        self.assertEqual(macros.teclas_en_uso(l, '', ''), set())

    def test_atajos_del_sistema_sin_f4(self):
        teclas = {v[1] for k, v in sistema.ATAJOS.items() if k.startswith('macro')}
        self.assertEqual(teclas, {'<Control><Shift>F%d' % k for k in (1, 2, 3, 5, 6, 7, 8, 9)})


class Compartidos(unittest.TestCase):
    def test_apartar_no_toca_a_los_demas(self):
        m = atajo(juego='deadcells,hades,slay', tecla=5)
        otro = atajo('b' * 32, 'dota')
        l = [m, otro]
        juegos.apartar(l, m, juego_mio('Hades', 'steam-1145360'))
        self.assertEqual(m['juego'], 'deadcells,slay')
        self.assertEqual(otro['juego'], 'dota')
        juegos.apartar(l, otro, juego_mio('Dota 2'))
        self.assertEqual(l, [m])

    def test_cambiarlo_en_un_juego_lo_copia(self):
        m = atajo('elegir', 'deadcells,hades', 5)
        m['zona'] = [0, 0, .5, .5]
        l, hades = [m], juego_mio('Hades', 'hades')
        self.assertTrue(macros.guardar_atajo(l, [hades], {'id': 'elegir', 'en': hades['id'], 'nombre': 'Otro', 'pregunta': 'q', 'tecla': '6', 'salida': 'lista'}))
        self.assertEqual((m['juego'], m['nombre']), ('deadcells', 'x'))
        nuevo = l[1]
        self.assertEqual((nuevo['juego'], nuevo['nombre'], nuevo['tecla'], nuevo['lista'], nuevo['zona']), ('hades', 'Otro', 6, True, [0, 0, .5, .5]))

    def test_tecla_libre_nunca_f4(self):
        g = juego_mio('Hades', 'hades')
        l = []
        for esperada in (5, 6, 7, 8, 9, 0):
            k = juegos.tecla_libre(l, g)
            self.assertEqual(k, esperada)
            l.append(atajo(juego='hades', tecla=k))
        self.assertEqual(juegos.tecla_libre([atajo(juego='dota', tecla=5)], g), 5)
        self.assertNotIn(4, juegos.TECLAS)
        self.assertEqual(macros.limpiar([atajo(tecla=4)])[0]['tecla'], 0)


class MisJuegos(ConCarpeta):
    def test_migracion_de_la_primera_vez(self):
        (self.d / 'juegos' / 'steam-1145360.json').write_text(json.dumps({'nombre': 'Hades', 'ficha': 'x' * 30}), encoding='utf-8')
        (self.d / 'juegos' / 'balatro.json').write_text(json.dumps({'nombre': 'Balatro', 'ficha': 'corta'}), encoding='utf-8')
        mods.guardar(self.d / 'mods', mods.leer(json.dumps({'juego': 'Dota 2', 'nombre': 'Guía', 'secciones': [{'items': [{'t': 'a'}]}]})))
        n = Falso(self.d)
        n.escribir('macros.json', [atajo(juego='celeste'), atajo('elegir', 'skul'), atajo('b' * 32, 'hades')])
        a = macros.Atajos(n)
        self.assertEqual([g['nombre'] for g in a.leer_mios()], ['Hades', 'Dota 2', 'celeste'])
        self.assertEqual(n.leer('mis-juegos.json'), a.mios)
        # ya guardada, no se vuelve a armar
        n.escribir('mis-juegos.json', [])
        self.assertEqual(macros.Atajos(n).leer_mios(), [])

    def test_mensaje_y_pedidos(self):
        n = Falso(self.d)
        n.compartido['juego_abierto'] = lambda: ('balatro', 'Balatro')
        a = macros.Atajos(n)
        m = a.mensaje()
        self.assertEqual((m['combo'], m['juegos']['abierto'], len(m['lista'])), ('Ctrl+Shift+F', 'Balatro', 15))
        a.pedido({'que': 'jsuma', 'nombre': ''})
        self.assertEqual(n.mandados[-1]['op'], 'juegomio')
        g = a.mios[0]
        a.pedido({'que': 'borra', 'id': 'mano', 'en': g['id']})
        self.assertNotIn('mano', [x['id'] for x in a.macros])
        a.pedido({'que': 'jquita', 'en': g['id']})
        self.assertEqual(a.mios, [])
        self.assertIn('tienda', [x['id'] for x in n.leer('macros.json')])  # los de fábrica quedan

    def test_nombres_de_steam(self):
        d = self.d / '.local' / 'share' / 'Steam' / 'steamapps'
        d.mkdir(parents=True)
        for i, nombre in enumerate(('Hades', 'Proton 9.0', 'balatro')):
            (d / ('appmanifest_%d.acf' % i)).write_text('"AppState"\n{\n "name" "%s"\n}\n' % nombre, encoding='utf-8')
        self.assertEqual(juegos.de_steam(self.d), ['balatro', 'Hades'])


class Acciones(unittest.TestCase):
    def test_validas_e_invalidas(self):
        r = acciones.Registro()
        texto, l = r.separar('Hola\n'
                             'ACCION: {"tipo":"copiar","titulo":"Búsqueda","texto":"vida"}\n'
                             '- **ACCIÓN: {"tipo":"aviso","minutos":5,"texto":"mirá"}\n'
                             'ACCION: {"tipo":"archivo","nombre":"virus.exe","texto":"MZ"}\n'
                             'ACCION: {"tipo":"pagina","url":"http://x.com"}\n'
                             'ACCION: {roto\n'
                             'ACCION: {"tipo":"ejecutar","texto":"rm"}\n'
                             'ACCION: {"tipo":"nota","texto":"n"}\n'
                             'ACCION: {"tipo":"nota","texto":"cuarta"}\n')
        self.assertEqual(texto, 'Hola')
        self.assertEqual([a['tipo'] for a in l], ['copiar', 'aviso', 'nota'])
        self.assertEqual([a['id'] for a in l], [1, 2, 3])
        self.assertEqual(acciones.para_la_web(l)[0]['t'], 'Copiar: Búsqueda')

    def test_archivos_solo_de_texto(self):
        for nombre in ('a.exe', 'a.sh', 'a.desktop', '../a.txt', 'a.txt.exe', 'a'):
            self.assertIsNone(acciones.sirve({'tipo': 'archivo', 'nombre': nombre, 'texto': 'x'}), nombre)
        self.assertTrue(acciones.sirve({'tipo': 'archivo', 'nombre': 'botin.filter', 'texto': 'x'}))
        self.assertEqual(acciones.destino_de('/no/existe/a.sh', 'b.txt').name, 'a.sh.txt')
        self.assertEqual(acciones.ESPERAN_CLIC, ('pagina', 'archivo'))

    def test_las_que_esperan_clic_no_se_hacen_solas(self):
        class N:
            ops, compartido = {}, {}
            mandados = []
            def al(self, *_): pass
            def mandar(self, o): self.mandados.append(o)
        n, abiertas = N(), []
        n.compartido['fijar_direccion'] = abiertas.append
        acciones.iniciar(n)
        a = dict(acciones.sirve({'tipo': 'pagina', 'url': 'https://x.com'}), id=1)
        n.compartido['hacer_accion'](a, True)
        self.assertEqual(abiertas, [])
        n.compartido['hacer_accion'](a, False)
        self.assertEqual(abiertas, ['https://x.com'])


class ListasVivas(unittest.TestCase):
    def test_armar_desde_la_respuesta(self):
        m = macros.armar_lista('Dale:\n{"consejo":"Vas bien","secciones":[{"titulo":"Ahora","tildes":false,"items":[{"t":"Botas","d":"correr"}]}]} listo', 'Compras', 'Dota 2')
        self.assertEqual((m['nombre'], m['juego']), ('Compras', 'Dota 2'))
        self.assertEqual([(s['titulo'], s['tildes']) for s in m['secciones']], [('Consejo', False), ('Ahora', True)])
        for mala in ('', 'no hay', '{"secciones":[]}', '{"consejo":"solo"}', '{roto}'):
            with self.assertRaises(ValueError, msg=mala):
                macros.armar_lista(mala, 'n', '')

    def test_lo_tildado_queda(self):
        def lista(**secciones):
            return {'secciones': [{'titulo': k, 'tildes': True, 'items': [{'t': t, 'd': ''} for t in v]} for k, v in secciones.items()]}
        viejo, nuevo = lista(Ahora=['a', 'b']), lista(Despues=['b', 'c'])
        hechos = {'Ahora | a', 'Ahora | b'}
        r = mods.mezclar(viejo, nuevo, hechos)
        self.assertEqual({s['titulo']: [i['t'] for i in s['items']] for s in r['secciones']}, {'Despues': ['b', 'c'], 'Ahora': ['a']})
        self.assertIn('Despues | b', hechos)
        self.assertIn('[hecho] a', mods.texto_de_lista(r, hechos))

    def test_ideas(self):
        l = macros.leer_ideas(json.dumps({'atajos': [{'nombre': 'A', 'pregunta': 'p', 'salida': 'accion'}, {'nombre': ''}],
                                          'guia': {'nombre': 'G', 'secciones': [{'items': [{'t': 'x'}]}]}}), 'Hades')
        self.assertEqual([(i['nombre'], i['salida']) for i in l], [('A', 'chat'), ('G', 'chat')])
        self.assertEqual(l[1]['mod']['juego'], 'Hades')

    def test_consulta_sin_permisos_de_mas(self):
        argv, entrada, _ = ia.comando_consulta('claude', '/x/claude', 'haiku', 'sis', 'pedido', '.', None)
        self.assertEqual(argv[argv.index('--tools') + 1], 'WebSearch,WebFetch')
        self.assertIn('--strict-mcp-config', argv)
        self.assertEqual(json.loads(entrada)['message']['content'], [{'type': 'text', 'text': 'pedido'}])


class Recorrido(ConCarpeta):
    """De punta a punta, con la pantalla y la IA de mentira."""

    def setUp(self):
        super().setUp()
        n = self.n = Falso(self.d)
        n.hilo = lambda f, *a, luego=None: luego(f(*a)) if luego else f(*a)
        n.avisar = lambda *a: None
        n.registro = self.fail
        n._proteger = lambda f, *a: f(*a)
        self.s = s = juego.Modo(n)
        s.actual = juego.Partida('balatro', 'Balatro')
        s.actual.pid, s.elegida, s.modelo = 1, 'claude', 'haiku'
        s.sacar = lambda zona, listo: listo(None, '')
        s.juego_adelante = lambda: True
        n.compartido.update(modo=s, motor_ia=s.motor, juego_abierto=lambda: ('balatro', 'Balatro'))
        parche = mock.patch.object(ia, 'instaladas', lambda *a: {'claude': '/x/claude'})
        parche.start()
        self.addCleanup(parche.stop)

    def test_lista_viva(self):
        prueba = self

        class Ventana:
            ocupado, cerrada, minutos, nota, mod = False, False, 0, '', None
            def cambiar(self, m, nueva): self.mod = m
            def texto(self): return ''
            def pie(self): pass

        abiertas = {}
        self.n.compartido.update(ventana_viva=abiertas.get, abrir_mod=lambda f: abiertas.setdefault(f, Ventana()))
        a = macros.Atajos(self.n)
        a.carpeta.mkdir(exist_ok=True)
        with mock.patch.object(ia, 'consultar', lambda *x: '{"secciones":[{"titulo":"Ahora","items":[{"t":"Comprar"}]}]}'):
            a.correr(next(m for m in a.leer_macros() if m['id'] == 'objetivos'))
        f = 'vivo-objetivos.json'
        prueba.assertEqual(abiertas[f].mod['secciones'][0]['items'][0]['t'], 'Comprar')
        prueba.assertEqual(mods.leer_archivo(a.carpeta / f)['juego'], 'Balatro')
        prueba.assertIsNone(a.listando)
        prueba.assertEqual(mods.listar(a.carpeta), [])

    def test_atajo_de_chat_deja_hecho_solo_lo_que_puede(self):
        registro, hechas = acciones.Registro(), []
        self.n.compartido.update(separar_acciones=registro.separar, hacer_accion=lambda x, sola: hechas.append((x['tipo'], sola)))
        s = self.s
        s.chat = True
        s.capturar = lambda luego, zona=None: luego()
        a = macros.Atajos(self.n)

        def correr(corrida, argv, entrada, carpeta, limite, por_linea):
            r = 'ACCION: {"tipo":"copiar","texto":"vida"}'
            por_linea(json.dumps({'type': 'result', 'result': r}))
            return ''

        with mock.patch.object(ia.Corrida, 'correr', correr):
            a.correr(dict(atajo(nombre='Buscar', salida='accion')))
        fin = [m for m in self.n.mandados if m['op'] == 'jfin'][-1]
        self.assertEqual((fin['texto'], fin['acciones'][0]['tipo']), ('Listo:', 'copiar'))
        self.assertEqual(s.actual.turnos[-1][0], 'Buscar')
        self.assertEqual(hechas, [('copiar', True)])
        s.mandar_juego()
        self.assertEqual(self.n.mandados[-1]['turnos'][0]['acciones'], fin['acciones'])
        self.assertIn('jmacro', [m['op'] for m in self.n.mandados])


if __name__ == '__main__':
    unittest.main()
