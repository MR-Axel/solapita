"""Lo fijado durante un juego se guarda al cerrarlo y vuelve al abrirlo (como Mesas.cs). Lo que la persona cierra se borra."""
import json
import os
import time
from pathlib import Path

from . import fijadas, sigue

ESPERA, ENTRE = 40, 3


def espera(inicio, ahora):
    """Primero carga el juego. Si Solapita se reinicia con el juego ya abierto, no espera."""
    if not inicio:
        return ESPERA
    return max(0, min(ESPERA, ESPERA - (ahora - inicio)))


def pausa(puesto):
    """Después de una página que carga se esperan unos segundos antes de la siguiente."""
    return ENTRE if puesto.get('tipo') == 'pagina' and not puesto.get('min') else .2


def reponer(lista, poner, programar, vigente, al_final):
    """De a una y en orden. `lista` se va vaciando: lo que falta sigue contando como puesto."""
    def paso():
        if not vigente():
            return
        if not lista:
            return al_final()
        p = lista[0]
        try:
            poner(p)
        finally:
            lista.pop(0)
            if lista:
                programar(pausa(p), paso)
            else:
                al_final()

    paso()


def vaciar(d, usados):
    for f in os.listdir(d):
        if f not in usados and (f == 'mesa.json' or f.endswith('.tmp') or (f.startswith('img-') and f.endswith('.png'))):
            os.unlink(os.path.join(d, f))
    if not usados and not os.listdir(d):
        os.rmdir(d)


def guardar(n, clave, puestas, pendientes):
    """`puestas` son las ventanas abiertas de ese juego."""
    d = n.datos / 'juegos' / (clave + '.mesa')
    marco = n.compartido.get('marco_del_juego', lambda _c: None)(clave) or (0, 0, 0, 0)
    l = [dict(x.estado(), jx=marco[0], jy=marco[1], ja=marco[2], jl=marco[3]) for x in puestas] + list(pendientes)
    usados = {Path(p.get('archivo', '')).name for p in pendientes if p.get('tipo') == 'imagen'}
    if not l:
        if d.is_dir():
            vaciar(d, usados)
        return
    d.mkdir(parents=True, exist_ok=True)
    for x in puestas:
        if x.tipo != 'imagen':
            continue
        usados.add(x.archivo)
        if not (d / x.archivo).exists():
            bien, b = x.pb.save_to_bufferv('png', [], [])
            if bien:
                (d / x.archivo).write_bytes(bytes(b))
    n.escribir('juegos/%s.mesa/mesa.json' % clave, l)
    vaciar(d, usados | {'mesa.json'})


def reubicar(p, era, es):
    x, y = sigue.paso(tuple(int(p.get(k) or 0) for k in ('x', 'y', 'ancho', 'alto')), era, es)
    bx, by = sigue.paso((int(p.get('bx') or 0), int(p.get('by') or 0), 46, 46), era, es)
    return dict(p, x=x, y=y, bx=bx, by=by)


def leer(n, clave):
    l = n.leer('juegos/%s.mesa/mesa.json' % clave)
    return [p for p in l if isinstance(p, dict)] if isinstance(l, list) else []


def iniciar(n):
    pendientes, abiertos = {}, set()
    estado = {'sucia': 0, 'cerrando': False}

    def movio():
        if not estado['cerrando'] and not estado['sucia']:
            estado['sucia'] = time.time() + 1.5

    def grabar(clave):
        n._proteger(guardar, n, clave, [f for f in fijadas.TODAS if f.juego == clave], pendientes.get(clave, []))

    def revisar(*_):
        if estado['sucia'] and time.time() >= estado['sucia']:
            estado['sucia'] = 0
            for clave in list(abiertos):
                grabar(clave)

    def cierra(j):
        grabar(j.clave)
        pendientes.pop(j.clave, None)
        abiertos.discard(j.clave)
        estado['cerrando'] = True
        try:
            for f in [f for f in fijadas.TODAS if f.juego == j.clave]:
                f.cerrar()
        finally:
            estado.update(cerrando=False, sucia=0)

    def programar(segundos, f):
        from gi.repository import GLib
        GLib.timeout_add(int(segundos * 1000), lambda: (n._proteger(f), False)[1])

    def poner(clave, p):
        d = n.datos / 'juegos' / (clave + '.mesa')
        tipo, ventana = p.get('tipo'), None
        if tipo == 'imagen':
            r = d / Path(str(p.get('archivo', ''))).name
            if r.is_file():
                from . import captura
                ventana = fijadas.Imagen(n, captura.de_bytes(r.read_bytes()), dict(p, archivo=r.name))
        elif tipo == 'mod':
            abrir = n.compartido.get('ventana_mod')
            ventana = abrir(str(p.get('archivo', ''))) if abrir else None
        elif fijadas.sirve(p.get('url')) and not any(f.tipo == 'pagina' and f.destino == p['url'] for f in fijadas.TODAS):
            ventana = fijadas.Pagina(n, p['url'], p)
        if ventana:
            ventana.juego, ventana.suelta = clave, False
            # si la ventana del juego quedó en otro lado que la vez pasada, lo suyo va con ella
            era = tuple(int(p.get(k) or 0) for k in ('jx', 'jy', 'ja', 'jl'))
            es = n.compartido.get('marco_del_juego', lambda _c: None)(clave)
            ventana.ubicar(reubicar(p, era, es) if es and sigue.sirve(era) and es != era else p)

    def abre(j):
        abiertos.add(j.clave)
        boot = 0
        try:
            with open('/proc/stat', encoding='ascii') as f:
                boot = next(int(r.split()[1]) for r in f if r.startswith('btime '))
        except (OSError, StopIteration, ValueError):
            pass
        inicio = boot + j.inicio / os.sysconf('SC_CLK_TCK') if boot and j.inicio and hasattr(os, 'sysconf') else 0
        # lo fijado con el juego ya abierto, pero antes de detectarlo, también es de ese juego
        for f in fijadas.TODAS:
            if f.juego == '' and inicio and f.nacio > inicio:
                f.juego = j.clave
                movio()
        l = leer(n, j.clave)
        if not l:
            return
        pendientes[j.clave] = l

        def vigente():
            return pendientes.get(j.clave) is l  # no se cerró el juego mientras tanto

        def fin():
            pendientes.pop(j.clave, None)
            fijadas.avisar(n)
            movio()

        programar(espera(inicio, time.time()), lambda: reponer(l, lambda p: n._proteger(poner, j.clave, p), programar, vigente, fin))

    def olvidar_paginas():
        for l in pendientes.values():
            l[:] = [p for p in l if p.get('tipo') != 'pagina']
        movio()

    def salir(*_):
        for clave in list(abiertos):
            grabar(clave)
        estado['cerrando'] = True

    fijadas.al_mover(movio)
    n.compartido['olvidar_paginas_pendientes'] = olvidar_paginas
    n.al('partida_abre', abre)
    n.al('partida_cierra', cierra)
    n.al('segundo', revisar)
    n.al('cerrar', salir)
