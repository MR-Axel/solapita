# Solapita para Ubuntu

Para Ubuntu 22.04, 24.04 y 26.04 con GNOME (sesión Wayland o X11). En español, inglés y portugués:
toma el idioma del sistema y se cambia en Configuración, Barra.

## Instalar

    sudo apt install ./solapita-ubuntu.deb

Abrila desde el menú de aplicaciones. Desde la primera vez arranca sola al iniciar sesión
(se apaga en Configuración, Barra, "Abrir al iniciar sesión"). El modo juego se prende en Configuración, Juegos.

Para armar el paquete: `sh linux/empaquetar.sh` (queda en `linux/salida/`).

## Desinstalar

    sudo apt remove solapita

Cierra la app y saca los atajos y el arranque automático de quien tenga la sesión abierta.
Si otro usuario de la máquina la usaba y no estaba conectado, que corra `solapita --limpiar`
antes de desinstalar (o borre los atajos en Ajustes, Teclado). Tus notas no se borran.

## Atajos

| Atajo | Qué hace |
|---|---|
| Ctrl+Alt+B | Trae la barra al frente; otra vez, la devuelve |
| Ctrl+Alt+S | Recorta la pantalla |
| Ctrl+Alt+J | Panel del modo juego (solo con el modo juego prendido) |
| Ctrl+Alt+1 a 9 | Abre y minimiza lo que fijaste. Existen mientras haya algo fijado |

Son atajos personalizados de GNOME: se ven y se cambian en Ajustes, Teclado. Si una
combinación ya estaba ocupada, Solapita no la toca y te avisa.

Desde la terminal: `solapita --frente`, `--juego`, `--recorte`, `--fija 1`, `--salir`, `--version`.

## Qué cambia respecto de Windows

- La barra corre sobre X11 (XWayland en sesiones Wayland), que es lo que permite ubicarla.
  Con escala fraccionaria en Wayland el texto puede verse algo borroso.
- El mouse quieto en el borde derecho y la solapita funcionan con ventanitas propias en el
  borde, porque Wayland no deja saber dónde está el mouse.
- Una ventana en pantalla completa tapa la barra, la solapita y el borde.
- El ícono de arriba aparece si está `gir1.2-ayatanaappindicator3-0.1`. Sin él, para cerrar:
  clic derecho en el ícono del dock, "Salir", o `solapita --salir`.
- Los avisos son notificaciones de GNOME. Los de eventos y el temporizador van como urgentes, así GNOME
  los muestra encima de un juego a pantalla completa y quedan hasta que los cierres.
- Lo fijado se oculta al minimizar el juego y se mueve con su ventana. En Wayland, una ventana nativa
  encima del juego no se detecta, así que ahí lo fijado sigue a la vista.
- Las páginas fijadas usan la placa de video: una guía con árbol de habilidades ocupa más que en Windows.
- No hay opciones para esconder la hora ni el clima: son cosas de Windows.
- El panel del juego toma el teclado mientras se usa. Algún juego puede minimizarse al
  perder el foco.

## Dónde quedan las cosas

- Datos (notas, ajustes): `~/.local/share/solapita/`
- Registro de errores: `~/.local/share/solapita/errores.txt`
- Arranque automático: `~/.config/autostart/solapita.desktop`
- Las direcciones de tus calendarios van al llavero del sistema, no a un archivo.

La app no baja ni ejecuta programas por su cuenta. Una vez por día le pregunta a GitHub si
hay una versión nueva y, si la hay, muestra un aviso que abre la página.
