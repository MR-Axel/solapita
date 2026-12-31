"""Lógica de sistema y accesos que no necesita pantalla ni GTK."""
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from solapita import accesos, sistema  # noqa: E402
from solapita.principal import opciones  # noqa: E402


class Falso:
    def __init__(self, datos):
        self.datos, self.prueba = Path(datos), True

    def escribir_texto(self, nombre, texto):
        (self.datos / nombre).write_text(texto, encoding='utf-8')


class Sistema(unittest.TestCase):
    def test_version(self):
        self.assertEqual(sistema.version_de('[assembly: System.Reflection.AssemblyVersion("1.20.0.0")]'), '1.20.0.0')
        self.assertRegex(sistema.version(), r'^\d+\.\d+')
        self.assertEqual(sistema.version_nueva('v1.21', '1.20.0.0'), '1.21')
        for vieja in ('v1.20', '1.20.5', 'v1.9', 'cualquiera', ''):
            self.assertEqual(sistema.version_nueva(vieja, '1.20.0.0'), '', vieja)

    def test_atajos(self):
        self.assertTrue(sistema.atajo_ocupado('<Control><Alt>s', ['<Alt><Primary>S']))
        self.assertFalse(sistema.atajo_ocupado('<Control><Alt>s', ['', '<Control><Shift><Alt>s', '<Super>s']))

    def test_reunion_y_evento(self):
        self.assertTrue(sistema.es_video('https://meet.google.com/abc-defg-hij'))
        self.assertTrue(sistema.es_video('https://algo.zoom.us/j/1'))
        for mala in ('http://meet.google.com/x', 'https://meet.google.com.ejemplo.com/x',
                     'https://meet.google.com@ejemplo.com/x', 'file:///etc/passwd', 'https://[mal'):
            self.assertFalse(sistema.es_video(mala), mala)
        self.assertTrue(sistema.EVENTO.fullmatch('20300101T100000/20300101T110000'))
        self.assertFalse(sistema.EVENTO.fullmatch('20300101T100000/20300101T110000&x=1'))

    def test_guardados(self):
        g = sistema.mezclar_general({'juego': True, 'clima': 'no', 'otra': True})
        self.assertTrue(g['juego'] and g['clima'] and 'otra' not in g)
        self.assertEqual(sistema.claras('7,90'), (7, 40))
        self.assertEqual(sistema.claras(''), (5, 10))
        self.assertEqual(sistema.punto_panel('x', (1, 2)), (1, 2))
        self.assertEqual(sistema.fin_de_reloj('{"fin": 5, "t": {}}'), 5)
        self.assertEqual(sistema.fin_de_reloj('[]'), 0)
        self.assertEqual(sistema.url_buscar('google', 'a b&c'), 'https://www.google.com/search?q=a%20b%26c')
        self.assertEqual(sistema.url_buscar('otro', 'x'), '')

    def test_arranque_se_prende_y_apaga(self):
        with tempfile.TemporaryDirectory() as d:
            n = Falso(d)
            self.assertFalse(sistema.arranca(n))
            sistema.arrancar(n, True)
            self.assertTrue(sistema.arranca(n))
            sistema.arrancar(n, False)
            self.assertFalse(sistema.arranca(n))
        self.assertFalse(sistema.autostart_activo('[Desktop Entry]\nHidden=true\n'))

    def test_opciones(self):
        o = opciones(['--datos', 'x', '--visible', '--frente'])
        self.assertEqual((o.datos, o.visible, o.frente, o.juego), ('x', True, True, False))


class Accesos(unittest.TestCase):
    def test_web(self):
        self.assertEqual(accesos.web_valida('wikipedia.org'), 'https://wikipedia.org/')
        self.assertEqual(accesos.nombre_de('https://www.ejemplo.com/'), 'ejemplo.com')
        for mala in ('', 'javascript://x', 'file:///etc', 'https://', 'http://a b.com', 'https://x.com:abc'):
            self.assertEqual(accesos.web_valida(mala), '', mala)

    def test_mensaje(self):
        estado = accesos.leer_estado(None)
        self.assertEqual(estado['activos'], ['calc', 'captura'])
        a = accesos.propio('n' * 60, 'https://ejemplo.com/', dibujo='web')
        estado['propios'].append(a)
        estado['activos'] += [a['id'], 'ya-no-esta']
        m = accesos.lista_mensaje(estado, lambda i: i == 'spotify')
        por_id = {x['id']: x for x in m['lista']}
        self.assertEqual(set(por_id['calc']), {'id', 'nombre', 'icono', 'dibujo', 'app', 'propio', 'activo'})
        self.assertEqual((por_id['captura']['activo'], por_id[a['id']]['activo'], por_id['gmail']['activo']), (1, 2, -1))
        self.assertEqual(len(por_id[a['id']]['nombre']), 40)
        self.assertTrue(por_id['spotify']['app'] and por_id[a['id']]['propio'])
        self.assertNotIn('ya-no-esta', estado['activos'])
        self.assertEqual(accesos.leer_estado(estado)['propios'][0]['destino'], 'https://ejemplo.com/')


if __name__ == '__main__':
    unittest.main()
