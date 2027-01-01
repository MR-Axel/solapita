"""Idiomas y cuentas para acompañar al juego, sin pantalla."""
import datetime
import ast
import re
import sys
import unittest
from pathlib import Path

AQUI = Path(__file__).resolve()
sys.path.insert(0, str(AQUI.parents[1]))

from solapita import fotos, idiomas, sigue, sistema  # noqa: E402
from solapita.principal import opciones  # noqa: E402


class Idiomas(unittest.TestCase):
    def tearDown(self):
        idiomas._estado['codigo'] = 'es'

    def test_sistema(self):
        for env, c in (({'LANG': 'es_AR.UTF-8'}, 'es'), ({'LANG': 'pt_BR.UTF-8'}, 'pt'), ({'LANG': 'de_DE.UTF-8'}, 'en'),
                       ({'LANG': 'C.UTF-8'}, 'en'), ({}, 'en'), ({'LANGUAGE': 'pt:en', 'LANG': 'en_US.UTF-8'}, 'pt')):
            self.assertEqual(idiomas.del_sistema(env), c, env)

    def test_textos(self):
        self.assertEqual(idiomas.T('Cerrar'), 'Cerrar')
        for h, m, doce, t in ((0, 5, True, '12:05 am'), (12, 0, True, '12:00 pm'), (18, 30, True, '6:30 pm'), (0, 5, False, '00:05')):
            self.assertEqual(idiomas.hora(datetime.time(h, m), doce), t)
        idiomas.poner('en')
        self.assertEqual(idiomas.T('Cerrar'), 'Close')
        self.assertEqual(idiomas.T('no existe'), 'no existe')
        self.assertIn('"l": "en"', idiomas.guion())
        self.assertIn('inglés', idiomas.orden('Contestá en español, corto'))

    def test_todo_lo_envuelto_tiene_traduccion(self):
        faltan = []
        for f in (AQUI.parents[1] / 'solapita').glob('*.py'):
            for x in ast.walk(ast.parse(f.read_text(encoding='utf-8'))):
                if isinstance(x, ast.Call) and getattr(x.func, 'id', '') == 'T' and x.args and isinstance(x.args[0], ast.Constant):
                    if x.args[0].value not in idiomas.textos():
                        faltan.append((f.name, x.args[0].value))
        self.assertEqual(faltan, [])
        for k, v in idiomas.textos().items():
            self.assertEqual(len(v), 2, k)
            for t in v:
                self.assertEqual(sorted(re.findall(r'{\d}', k)), sorted(re.findall(r'{\d}', t)), k)


class Sigue(unittest.TestCase):
    A, B = (100, 100, 1200, 800), (0, 0, 2400, 1300)

    def test_paso(self):
        self.assertEqual(sigue.paso((200, 200, 46, 46), self.A, (150, 130, 1200, 800)), (250, 230))
        self.assertEqual(sigue.paso((3000, 200, 46, 46), self.A, (150, 130, 1200, 800)), (3000, 200))
        x, y = sigue.paso((1200, 700, 46, 46), self.A, self.B)
        self.assertTrue(x > 2100 and y > 950)

    def test_memoria_vuelve_exacto(self):
        m, r, a = sigue.Memoria(), (1200, 700, 46, 46), self.A
        for b in ((100, 100, 420, 310), self.B, (100, 100, 700, 320), self.A):
            r, a = (*m.mover('x', r, a, b), 46, 46), b
        self.assertEqual(r[:2], (1200, 700))

    def test_marco(self):
        m = sigue.Marco()
        self.assertIsNone(m.cambia(self.A, 0))
        self.assertIsNone(m.cambia((-32000, -32000, 160, 28), 1))
        self.assertEqual(m.cambia((150, 130, 1200, 800), 1), (self.A, (150, 130, 1200, 800)))
        self.assertIsNone(m.cambia(self.B, 2))
        self.assertIsNone(m.cambia(self.B, 2.2))
        self.assertEqual(m.cambia(self.B, 2.4)[1], self.B)

    def test_a_la_vista(self):
        m = sigue.Marco()
        self.assertTrue(m.a_la_vista(None))
        self.assertFalse(m.a_la_vista({'oculta': True, 'tapada': False}))
        m = sigue.Marco()
        self.assertTrue(m.a_la_vista({'oculta': False, 'tapada': True}))
        self.assertFalse(m.a_la_vista({'oculta': False, 'tapada': True}))
        self.assertTrue(sigue.tapa((0, 0, 1600, 1000), self.A))
        self.assertFalse(sigue.tapa((0, 0, 500, 400), self.A))


class Fotos(unittest.TestCase):
    def test_separar(self):
        r, l = fotos.separar('Así se ve.\nFOTO: https://a.com/x.png | El jefe\n**FOTO:** https://b.com/y | Otro\nFin')
        self.assertEqual((r, l), ('Así se ve.\nFin', [('https://a.com/x.png', 'El jefe'), ('https://b.com/y', 'Otro')]))

    def test_no_entra_a_la_red_de_la_casa(self):
        for u in ('http://example.com', 'https://127.0.0.1/x', 'https://192.168.0.1/', 'https://localhost/', 'https://a@example.com/', 'https://example.com:8443/', 'https://[::1]/'):
            self.assertFalse(fotos.publica(u), u)

    def test_principal_y_tipo(self):
        self.assertEqual(fotos.principal('<meta property="og:image" content="https://a.com/i.jpg?a=1&amp;b=2"/>'), 'https://a.com/i.jpg?a=1&b=2')
        self.assertEqual(fotos.principal("<meta content='/i.png' name='twitter:image'>"), '/i.png')
        self.assertEqual(fotos.principal('<meta property="og:title" content="x">'), '')
        self.assertEqual(fotos.tipo(b'RIFF0000WEBP' + b'0' * 80), 'image/webp')
        self.assertEqual(fotos.tipo(b'<html>' + b'0' * 80), '')


class Opciones(unittest.TestCase):
    def test_fija_y_ancho(self):
        self.assertEqual(opciones(['--fija', '3']).fija, 3)
        self.assertEqual([sistema.ancho_de(x) for x in ('', '120', 'x', 500, 10)], [100, 120, 100, 150, 90])


if __name__ == '__main__':
    unittest.main()
