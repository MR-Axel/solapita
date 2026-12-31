# Solapita para Linux: contrato entre módulos

Objetivo: Ubuntu 22.04, 24.04 y 26.04 (GNOME, sesión Wayland o X11). La interfaz es la misma carpeta `web/` de
Windows: **no se duplica ni se bifurca**. Lo que en Windows hace C# acá lo hace Python 3.10+ con GTK 3 y
WebKitGTK 4.1 (`gi`: Gtk 3.0, WebKit2 4.1). Solo biblioteca estándar + paquetes de Ubuntu. Nada de pip.

## Reglas
- La referencia del comportamiento es el C# de la raíz. Mismos mensajes, mismos campos, mismos textos en castellano rioplatense.
- Un mensaje es un dict con `op`. JS a Python: lo que en C# está en los `case`. Python a JS: lo que en C# pasa por `Mandar(...)`.
- Nunca bloquear el hilo de GTK: red, procesos y disco lento van en `nucleo.hilo(...)`; se vuelve con `nucleo.en_ui(...)`.
- Nada oculto: la app no baja ni ejecuta programas por su cuenta, y nunca usa `shell=True` ni arma comandos con texto ajeno.
- Datos en `$XDG_DATA_HOME/solapita` (0700). Secretos (direcciones iCal) con libsecret; si no hay llavero, avisar y no guardarlos en texto plano.
- Sin datos personales en el código ni en las pruebas. Datos de prueba inventados.
- Comentarios y nombres en castellano, como el resto. Código corto, sin capas de más.
- Si algo no se puede hacer en Wayland, se dice en la pantalla o en LEEME.md. No se simula.

## Núcleo (`linux/solapita/nucleo.py`, ya escrito: no cambiarlo sin avisar)
Cada módulo tiene `def iniciar(n):` y ahí registra lo suyo:

    n.ops['musica'] = lambda m: ...      # recibe el mensaje de la interfaz
    n.al('listo', f)                     # sucesos: listo, juego(j|None), captura(ruta), general, cerrar, segundo
    n.avisar('juego', j)                 # disparar un suceso
    n.mandar({'op': 'ram', ...})         # a la interfaz
    n.leer('general.json', {}) / n.escribir('general.json', obj) / n.leer_texto / n.escribir_texto
    n.hilo(f, *a, luego=g) / n.en_ui(f, *a)
    n.abrir(url)                         # solo http(s), o una carpeta propia
    n.compartido                         # dict para lo que un módulo le ofrece a otro
    n.prueba                             # True con --datos: sin efectos afuera (atajos, autostart, red real)

## Quién hace qué
| Módulo | Archivos | Ops de la interfaz |
|---|---|---|
| A. Ventana y sistema | `ventana.py`, `sistema.py`, `accesos.py`, `principal.py`, `empaquetar.sh`, `deb/` | listo fijar esconder notas buscar gen pref evento verversion arranque widgets reloj timer acc accver accborrar accweb acceditar accprog google reunion mapa avisa |
| B. Servicios | `clima.py`, `red.py`, `musica.py`, `calendarios.py`, `memoria.py` | red musica ciudad ciudadok pronostico cal calborrar sinc |
| C. Juego e IA | `juego.py`, `ia.py`, `captura.py`, `fijadas.py`, `mesas.py`, `mods.py` | todas las `j*`, fijaabre fijacierra fijaimg sincaptura cierrasesiones modcargar modabre modborra modcarpeta |

`n.compartido` acordado:
- A pone `ventana` (con `mostrar()`, `al_frente()`, `ajustar(fijada, escondida)`, `gtk`) y `notificar(titulo, texto, boton=None, accion=None)`.
- A pone `panel_juego(alto, ancho)` y `cerrar_panel()`: convierten la ventana en el panel chico del modo juego y la devuelven.
- C pone `atajo_juego()` y `atajo_recorte()`; A los llama cuando llega `solapita --juego` o `solapita --recorte`.

## Lo que cambia respecto de Windows
- **Posición y siempre encima:** GTK 3 con `GDK_BACKEND=x11` (XWayland), que en GNOME permite ubicar la ventana, dejarla debajo o encima, y no aparecer en la barra de tareas.
- **Atajos globales:** una app no puede registrarlos en Wayland. Se crean como atajos propios de GNOME (gsettings `custom-keybindings`, sin pisar los del usuario) que ejecutan `solapita --frente | --juego | --recorte`. Instancia única por D-Bus (Gio.Application).
- **Captura:** portal `org.freedesktop.portal.Screenshot`. En X11 puede tomar la ventana directo.
- **Teclado en el juego:** no hay gancho de teclado. El panel toma el foco normal y se lo devuelve al juego al cerrarse.
- **Juego abierto:** por procesos (`SteamAppId` en el entorno, Proton, Lutris, Heroic) y ventana a pantalla completa con `_NET_ACTIVE_WINDOW`. En Wayland solo se ven las ventanas XWayland, que es donde corren casi todos los juegos.
- **Música:** MPRIS por D-Bus.
