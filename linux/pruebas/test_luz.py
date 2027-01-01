"""Luz nocturna sin GNOME: las cuentas y lo que se le pide a la pantalla."""
import sys
import unittest
from pathlib import Path
from unittest import mock

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
sys.path.insert(0, str(Path(__file__).resolve().parent))

from solapita import luz  # noqa: E402
from test_servicios import Falso  # noqa: E402


class Pantalla:
    def __init__(self):
        self.si, self.k = False, 0

    def puede(self):
        return True

    def ajustes(self):
        return [False, 4000, True, 20.0, 6.0]

    def devolver(self, v):
        self.vuelto = v

    def poner(self, si, k):
        self.si, self.k = si, k

    def prendida(self):
        return self.si


class Cuentas(unittest.TestCase):
    def test_sol(self):
        for dia, lat, lon, huso, sale, entra in ((1, -34.6, -58.4, -180, 5 * 60 + 43, 20 * 60 + 10), (172, 51.5, -.12, 60, 4 * 60 + 43, 21 * 60 + 21)):
            s, p = luz.sol(dia, lat, lon, huso)
            self.assertLess(abs(s - sale), 5)
            self.assertLess(abs(p - entra), 5)
        self.assertEqual(luz.sol(172, 80, 0, 0), (420, 1260))

    def test_curva(self):
        z = dict(luz.FABRICA)
        v = {h: luz.cuanto(z, h * 60, 343, 1210) for h in (15, 21.5, .5, 4, 9)}
        self.assertEqual((v[15], v[.5], v[4], v[9]), (0, 1, 1, 0))
        self.assertAlmostEqual(v[21.5], .45)
        c = [luz.cuanto(z, m, 343, 1210) for m in range(1440)]
        self.assertLess(max(abs(a - b) for a, b in zip(c, c[1:] + c[:1])), .03)  # sin saltos
        z['modo'] = 'horario'
        self.assertEqual([round(luz.cuanto(z, h * 60, 0, 0), 2) for h in (20, 23, 3, 8)], [0, 1, 1, 0])

    def test_archivo_roto(self):
        self.assertEqual(luz.leida({'on': True, 'duerme': 'x', 'tono': 999})['duerme'], '00:30')
        self.assertEqual(luz.leida({'tono': 999})['tono'], 100)


class Uso(unittest.TestCase):
    def test_prende_pausa_y_respeta(self):
        p, n = Pantalla(), Falso()
        s, t = luz.Luz(n, p), [1000.0]
        with mock.patch.object(luz.time, 'time', lambda: t[0]):
            s.op({'k': 'modo', 'v': 'siempre'})
            s.op({'k': 'on', 'v': True})
            self.assertEqual((p.si, p.k), (True, 3240))
            s.op({'k': 'pausa'})
            self.assertFalse(p.si)
            s.op({'k': 'pausa'})
            self.assertTrue(p.si)
            s.estado.jugando = True
            s.pulso()
            self.assertFalse(p.si)
            s.estado.jugando = False
            s.pulso()
            self.assertTrue(p.si)
            p.si = False
            t[0] += 10
            s.pulso()
            self.assertFalse(s.z['on'])  # la apagaron desde GNOME
        self.assertEqual(n.datos['luz.json']['antes'], [False, 4000, True, 20.0, 6.0])


if __name__ == '__main__':
    unittest.main()
