"""Módulo B sin GTK, sin D-Bus, sin llavero y sin salir a internet. Todos los datos son inventados."""
import json
import sys
import unittest
from pathlib import Path
from unittest import mock

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from solapita import calendarios, clima, memoria, musica, red  # noqa: E402

SECRETA = 'https://calendar.google.com/calendar/ical/inventado/private-abc123/basic.ics'


class Falso:
    """Un núcleo de mentira: los hilos corren en el momento y los mensajes se juntan."""
    prueba = True

    def __init__(self, datos=None):
        self.ops, self.compartido, self.sucesos = {}, {}, {}
        self.datos, self.salida, self.log = datos or {}, [], []

    def al(self, s, f):
        self.sucesos.setdefault(s, []).append(f)

    def mandar(self, o):
        json.dumps(o)
        self.salida.append(o)

    def leer(self, nombre, defecto=None):
        return self.datos.get(nombre, defecto)

    def escribir(self, nombre, o):
        self.datos[nombre] = json.loads(json.dumps(o))

    def hilo(self, f, *a, luego=None):
        r = f(*a)
        if luego:
            luego(r)

    def registro(self, t):
        self.log.append(t)

    def abrir(self, u):
        self.log.append(u)

    def de(self, op):
        return [m for m in self.salida if m['op'] == op]


class Red(unittest.TestCase):
    def test_cuentas(self):
        self.assertEqual(red.mediana([5, 1, 9, 3]), 5)
        self.assertEqual(red.normal([10, 40, 20, 30]), 30)
        self.assertEqual(red.ruido([10, -1, 16, 12]), 5)
        self.assertEqual(red.perdida([1, -1, 1]), 33)
        self.assertEqual(red.actual([100, 1, 2, 3, 4, -1, 5]), 3)

    def test_umbrales(self):
        self.assertEqual(red.evaluar([20] * 10 + [-1] * 2, 20, 2, False, 0, 0), 'cortes')
        self.assertEqual(red.evaluar([90] * 6, 20, 2, False, 0, 0), 'lenta')
        self.assertEqual(red.evaluar([90] * 6, 20, 2, True, 0, 0), 'bien')
        self.assertEqual(red.evaluar([201] * 6, 0, 0, False, 0, 0), 'lenta')
        self.assertEqual(red.evaluar([20, 60] * 3, 40, 2, False, 0, 0), 'ruido')
        self.assertEqual(red.evaluar([], 0, 0, False, 40, 100), 'baja')

    def test_rutas_y_contadores(self):
        r4 = ('Iface Destination Gateway Flags RefCnt Use Metric Mask MTU Window IRTT\n'
              'eth9 00000000 0101A8C0 0003 0 0 100 00000000 0 0 0\n'
              'eth9 0001A8C0 00000000 0001 0 0 100 00FFFFFF 0 0 0\n')
        cero = '0' * 32
        r6 = '%s 00 %s 00 %s ffffffff 00000001 00000000 00200200 lo\n' % (cero, cero, cero)
        self.assertEqual(red.con_salida(r4, r6), {'eth9'})
        dev = 'x|y\n  lo: 9 0 0 0 0 0 0 0 9 0\n eth9: 1000 1 0 0 0 0 0 0 250 1\n'
        self.assertEqual(red.contadores(dev, {'eth9'}), (1000, 250))
        self.assertEqual(red.tiempo_de_ping('64 bytes: icmp_seq=1 ttl=57 time=12.6 ms'), 13)
        self.assertEqual(red.tiempo_de_ping('nada'), -1)

    def test_latencia_solo_de_la_primera(self):
        with mock.patch.object(red, 'ping', side_effect=[-1, 30]):
            self.assertEqual(red.probar(), (True, -1))
        with mock.patch.object(red, 'ping', return_value=None), mock.patch.object(red, 'tcp', return_value=25):
            self.assertEqual(red.probar(), (True, 25))

    def test_memoria_y_mensaje(self):
        n = Falso()
        r = red.Red(n)
        for _ in range(30):
            r.anotar(20)
        self.assertEqual(n.datos['red.json']['ms'], [20])
        m = r.mensaje(1000, 10, True)
        self.assertEqual(set(m), {'op', 'estado', 'fallo', 'baja', 'sube', 'ms', 'base', 'ruido', 'ruidoBase', 'perdida', 'vd', 'vu',
                                  'vb', 'vbs', 'wifi', 'nombre', 'enlace', 'probando', 'cuando'})
        self.assertEqual((m['estado'], m['ms'], m['base']), ('bien', 20, 0))
        self.assertEqual(r.mensaje(0, 0, False)['estado'], 'cable')

    def test_no_mide_en_prueba_ni_apagado(self):
        with mock.patch.object(red, 'caudal', side_effect=AssertionError('no tenía que medir')):
            red.Red(Falso()).op_red({'m': 'medir'})
            n = Falso({'general.json': {'red': False}})
            n.prueba = False
            r = red.Red(n)
            r.medir()
            r.pulso()
        self.assertEqual(n.salida, [])

    def test_baja_se_confirma_una_vez(self):
        n = Falso({'red.json': {'baja': [100, 100, 100]}})
        r = red.Red(n)
        with mock.patch.object(red.time, 'time', return_value=1000):
            r.medido((10, 5))
            self.assertEqual(r.proxima_medida, 1600)
            r.medido((10, 5))
            self.assertEqual(r.proxima_medida, 1000 + 3600)
            r.corte_desde, r.hubo_red = 990, True
            r.mirar_corte('bien', 1000, 2)
            self.assertEqual(r.proxima_medida, 1120)  # volvió la conexión: mide pronto
            r.medido((100, 50))
            self.assertEqual(r.proxima_medida, 1000 + 21600)
            r.medido((0, 0))
            self.assertTrue(r.mensaje(0, 0, True)['fallo'])
            r = red.Red(Falso({'red.json': {'baja': [100, 100, 100], 'sube': [50, 50, 50]}}))
            r.medido((100, 10))
            self.assertEqual(r.proxima_medida, 1600)


class Wifi(unittest.TestCase):
    def test_el_nombre_solo_por_wifi(self):
        r = red.Red(Falso())
        r.con_nombre('Casa')
        r.fijo = False
        m = r.mensaje(0, 0, True)
        self.assertEqual((m['wifi'], m['nombre']), (True, 'Casa'))
        r.fijo = True
        m = r.mensaje(0, 0, True)
        self.assertEqual((m['wifi'], m['nombre']), (False, ''))


class Opciones(unittest.TestCase):
    def test_las_nuevas_heredan_lo_elegido(self):
        from solapita import servicios_comun
        for guardado, cpu, corte in (({}, True, True), ({'ram': False, 'red': False}, False, False), ({'ram': False, 'cpu': True, 'red': False, 'corte': True}, True, True)):
            e = servicios_comun.Estado(Falso({'general.json': guardado}))
            self.assertEqual((e.activo('cpu'), e.activo('corte')), (cpu, corte))


class Corte(unittest.TestCase):
    def setUp(self):
        self.avisos = []
        n = Falso()
        n.compartido['notificar'] = lambda t, d, *a, **k: self.avisos.append((t, d))
        self.r = red.Red(n)

    def pasa(self, *pasos):
        for estado, ahora, paso in pasos:
            self.r.mirar_corte(estado, ahora, paso)
        return [t for t, _ in self.avisos]

    def test_avisa_una_vez_y_cuando_vuelve(self):
        self.assertEqual(self.pasa(('bien', 100, 2), ('cable', 102, 2), ('cable', 104, 2)), [])
        self.assertEqual(self.pasa(('cable', 108, 2), ('internet', 110, 2), ('bien', 282, 2), ('bien', 284, 2)),
                         ['Te quedaste sin conexión', 'Volvió internet'])
        self.assertEqual(self.avisos[1][1], 'Estuviste 3 minutos sin conexión')

    def test_un_parpadeo_no_avisa(self):
        self.assertEqual(self.pasa(('bien', 100, 2), ('cable', 102, 2), ('bien', 106, 2), ('cable', 108, 2), ('bien', 110, 2)), [])

    def test_ni_al_arrancar_ni_al_despertar(self):
        self.assertEqual(self.pasa(('cable', 100, 0), ('cable', 120, 2)), [])
        self.assertEqual(self.pasa(('bien', 130, 2), ('cable', 900, 770), ('cable', 920, 2), ('bien', 925, 2)), [])

    def test_sin_internet_con_red(self):
        self.assertEqual(self.pasa(('bien', 100, 2), ('internet', 102, 2)), ['Te quedaste sin internet'])


class Memoria(unittest.TestCase):
    def test_meminfo(self):
        m = memoria.mensaje('MemTotal: 8388608 kB\nMemFree: 100 kB\nMemAvailable: 2097152 kB\n')
        self.assertEqual(m, {'op': 'ram', 'usada': 6.0, 'total': 8.0, 'uso': 75})
        self.assertIsNone(memoria.mensaje('MemTotal: 10 kB\n'))

    def test_cpu(self):
        t = memoria.tiempos('cpu  100 0 50 800 50 0 0 0 0 0\ncpu0 1 2 3\n')
        self.assertEqual(t, (850, 1000))
        self.assertEqual(memoria.cpu(t, (925, 1100)), 25)
        self.assertEqual(memoria.cpu(None, t), -1)

    def test_los_que_mas_usan(self):
        mb = 1048576
        antes = {1: (0, 1, 0, 0, ''), 10: (1, 5, 100, 0, 'juego'), 20: (1, 6, 0, 0, 'Solapita')}
        ahora = {1: (0, 1, 0, 50 * mb, ''), 10: (1, 5, 300, 4000 * mb, 'juego'), 20: (1, 6, 0, 100 * mb, 'Solapita'),
                 21: (20, 7, 0, 5 * mb, 'bwrap'), 22: (21, 8, 0, 200 * mb, 'WebKitWebProcess'),
                 30: (1, 9, 0, 10 * mb, 'chico'), 31: (1, 9, 0, 70 * mb, 'gnome-shell')}
        ahora[30] = (1, 9, 400, 10 * mb, 'chico')
        antes[30] = (1, 9, 100, 0, 'chico')
        m, c = memoria.sumar(antes, ahora, 1000, 2, lambda e: e or 'Sistema')
        self.assertEqual([(x['n'], round(x['mb'])) for x in m], [('juego', 4000), ('Solapita', 305)])
        self.assertEqual([(x['n'], x['cpu']) for x in c], [('chico', 30), ('juego', 20)])


class Calendarios(unittest.TestCase):
    def test_direcciones(self):
        self.assertTrue(calendarios.valida(SECRETA))
        self.assertTrue(calendarios.valida('HTTPS://Calendar.Google.com/calendar/ical/x/basic.ics'))
        for mala in ('http://calendar.google.com/calendar/ical/x', 'https://calendar.google.com.ejemplo.net/calendar/ical/x',
                     'https://ejemplo.net/calendar/ical/x', 'https://calendar.google.com/calendar/render',
                     'https://a@calendar.google.com/calendar/ical/x', 'https://calendar.google.com/calendar/ical/../../x',
                     'https://calendar.google.com/calendar/ical/%2e%2e/x', 'https://calendar.google.com:x/calendar/ical/x',
                     'https://ejemplo.net\\@calendar.google.com/calendar/ical/x', ''):
            self.assertFalse(calendarios.valida(mala), mala)

    def test_sin_redirigir_a_otro_dominio(self):
        h = calendarios.SoloGoogle()
        self.assertIsNone(h.redirect_request(None, None, 302, '', {}, 'https://ejemplo.net/x'))

    def test_guardar_leer_y_borrar(self):
        n = Falso()
        c = calendarios.iniciar(n)
        c.listo()
        n.ops['cal']({'id': 0, 'nombre': 'Trabajo', 'url': SECRETA})
        self.assertEqual([m['op'] for m in n.salida[-3:]], ['error', 'guardado', 'cals'])
        self.assertEqual(n.salida[-1]['lista'], [{'id': 1, 'nombre': 'Trabajo', 'color': '#5b9bd5', 'estado': 'leyendo', 'tiene': True}])
        n.prueba = False
        with mock.patch.object(calendarios, 'bajar', return_value='BEGIN:VCALENDAR\n'):
            n.ops['sinc']({})
            c.pulso()
        self.assertEqual(n.de('ics')[-1]['datos'], [{'color': '#5b9bd5', 'texto': 'BEGIN:VCALENDAR\n'}])
        with mock.patch.object(calendarios, 'bajar', side_effect=ValueError(SECRETA)):
            n.ops['sinc']({})
            c.pulso()
        self.assertEqual(n.de('cals')[-1]['lista'][0]['estado'], 'sin actualizar')
        self.assertNotIn('private-abc123', json.dumps([n.salida, n.log, n.datos]))
        n.ops['calborrar']({'id': 1})
        self.assertEqual(n.de('ics')[-1]['datos'], [])
        self.assertEqual(c.llavero.t, '[]')

    def test_en_prueba_no_lee(self):
        n = Falso()
        c = calendarios.iniciar(n)
        c.listo()
        n.ops['cal']({'id': 0, 'nombre': 'Casa', 'url': SECRETA})
        with mock.patch.object(calendarios, 'bajar', side_effect=AssertionError):
            c.pulso()
        self.assertEqual(n.de('ics')[-1]['datos'], [])

    def test_sin_llavero(self):
        class Roto:
            def leer(self):
                raise OSError(SECRETA)

            def guardar(self, t):
                raise AssertionError('no se pisa lo que no se pudo leer')

        n = Falso()
        c = calendarios.Calendarios(n, Roto())
        c.listo()
        c.op_cal({'id': 0, 'nombre': 'Casa', 'url': SECRETA})
        self.assertEqual(n.de('error')[-1]['texto'], calendarios.SIN_LLAVERO)
        self.assertEqual(n.de('guardado'), [])
        self.assertNotIn('private-abc123', json.dumps([n.salida, n.log, n.datos]))

    def test_validaciones_de_la_interfaz(self):
        n = Falso()
        calendarios.iniciar(n)
        n.ops['cal']({'id': 0, 'nombre': '', 'url': ''})
        n.ops['cal']({'id': 0, 'nombre': 'x', 'url': 'https://ejemplo.net/a'})
        self.assertEqual([m['texto'] for m in n.salida], ['Ponele un nombre al calendario.', calendarios.NO_ES])


class Clima(unittest.TestCase):
    RESPUESTA = {'current': {'temperature_2m': 21.6, 'apparent_temperature': 20.2, 'weather_code': 3, 'is_day': 1},
                 'daily': {'temperature_2m_max': [25.4], 'temperature_2m_min': [14.6], 'precipitation_probability_max': [None]}}

    def test_mensaje(self):
        self.assertEqual(clima.mensaje('Villa Inventada', self.RESPUESTA),
                         {'op': 'clima', 'ciudad': 'Villa Inventada', 't': 22, 'st': 20, 'cod': 3, 'dia': True,
                          'min': 15, 'max': 25, 'lluvia': -1})

    def test_buscar_y_ordenar(self):
        def consultar(nombre):
            if nombre != 'Barrio':
                return []
            return [{'name': 'Barrio', 'country': 'Norlandia', 'latitude': 1.0, 'longitude': 2.0},
                    {'name': 'Barrio', 'admin1': 'Sur', 'country': 'Sudlandia', 'latitude': -3.456, 'longitude': 4.5}]
        r = clima.buscar('Barrio Sudlandia', 'America/Inventada', consultar)
        self.assertEqual(r[0], {'nombre': 'Barrio', 'donde': 'Sur, Sudlandia', 'lat': '-3.46', 'lon': '4.5'})
        self.assertEqual(len(r), 2)

    def test_elegir(self):
        n = Falso()
        c = clima.iniciar(n)
        n.ops['ciudadok']({'nombre': 'x', 'lat': '91', 'lon': '0'})
        n.ops['ciudadok']({'nombre': 'x', 'lat': 'nan', 'lon': '0'})
        self.assertEqual(n.salida, [])
        n.ops['ciudadok']({'nombre': 'Villa Inventada', 'lat': '-3.5', 'lon': '4'})
        self.assertEqual(n.salida, [{'op': 'ciudad', 'nombre': 'Villa Inventada'}])
        with mock.patch.object(clima, 'pedir', return_value=json.dumps(self.RESPUESTA).encode()):
            c.pulso()
        self.assertEqual(n.de('clima')[0]['t'], 22)


class Musica(unittest.TestCase):
    P = {'PlaybackStatus': 'Playing', 'CanGoNext': True, 'CanGoPrevious': False, 'Position': 5_000_000,
         'Metadata': {'xesam:title': 'Tema', 'xesam:artist': ['Una', 'Otra'], 'mpris:length': 200_000_000}}

    def test_elegir(self):
        sonaron, pausa = [], {'PlaybackStatus': 'Paused'}
        self.assertIsNone(musica.elegir(sonaron, {'a': pausa}))
        self.assertEqual(musica.elegir(sonaron, {'a': self.P, 'b': pausa}), 'a')
        self.assertEqual(musica.elegir(sonaron, {'a': pausa, 'b': pausa}), 'a')
        self.assertIsNone(musica.elegir(sonaron, {'b': pausa}))

    def test_mensaje_y_repeticion(self):
        n = Falso()
        m = musica.Musica(n)
        d = musica.datos(self.P)
        m.publicar(d, '', 1000)
        self.assertEqual(n.salida[0], {'op': 'musica', 'titulo': 'Tema', 'artista': 'Una, Otra', 'suena': True, 'sig': True,
                                       'ant': False, 'tapa': '', 'dura': 200.0, 'pos': 5.0, 'cuando': 1000})
        m.publicar(dict(d, pos=15), '', 11000)  # avanzó lo esperado
        self.assertEqual(len(n.salida), 1)
        m.publicar(dict(d, pos=90), '', 12000)  # saltó
        m.publicar(None, '', 13000)
        m.publicar(None, '', 14000)
        self.assertEqual([x.get('pos') for x in n.salida], [5.0, 90, None])

    def test_controles(self):
        class Bus:
            hechos = []

            def jugadores(self):
                return {'org.mpris.MediaPlayer2.inventado': Musica.P}

            def mover(self, j, metodo):
                self.hechos.append(metodo)

        n = Falso()
        m = musica.Musica(n, Bus())
        m.listo()
        for que in ('ant', 'pausa', 'sig'):
            m.op_musica({'m': que})
        self.assertEqual(Bus.hechos, ['Previous', 'PlayPause', 'Next'])

    def test_arte_solo_https_o_archivo(self):
        self.assertEqual(musica.bytes_de_arte('http://ejemplo.net/a.png'), b'')
        self.assertEqual(musica.bytes_de_arte(''), b'')


if __name__ == '__main__':
    unittest.main()
