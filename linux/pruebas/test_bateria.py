import os
import tempfile
import unittest

from solapita import memoria


class Bateria(unittest.TestCase):
    def arma(self, **piezas):
        d = tempfile.mkdtemp()
        for nombre, campos in piezas.items():
            os.mkdir(os.path.join(d, nombre))
            for k, v in campos.items():
                with open(os.path.join(d, nombre, k), 'w') as f:
                    f.write(str(v) + '\n')
        return d

    def test_sin_bateria(self):
        self.assertIsNone(memoria.bateria('/no/existe'))
        self.assertIsNone(memoria.bateria(self.arma(AC=dict(type='Mains', online=1))))

    def test_la_del_mouse_no_cuenta(self):
        self.assertIsNone(memoria.bateria(self.arma(hidpp=dict(type='Battery', scope='Device', capacity=80))))

    def test_gastando(self):
        b = memoria.bateria(self.arma(BAT0=dict(type='Battery', capacity=57, status='Discharging', energy_now=30000000, power_now=10000000)))
        self.assertEqual(b, (57, False, 10800))
        m = memoria.mensaje_bateria(b)
        self.assertEqual((m['op'], m['n'], m['carga']), ('bateria', 57, False))
        self.assertIn('57 %', m['dice'])

    def test_cargando(self):
        self.assertEqual(memoria.bateria(self.arma(BAT1=dict(type='Battery', capacity=100, status='Full'))), (100, True, -1))


if __name__ == '__main__':
    unittest.main()
