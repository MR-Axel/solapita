# Solapita

Una barra lateral para Windows y Ubuntu con agenda, notas, música y un chat con tu IA que ve lo que estás jugando.

*A sidebar for Windows and Ubuntu with calendar, notes, music and a chat with your AI about the game you have open. The interface is in English, Spanish and Portuguese: it follows your Windows language and you can change it in Settings.*

### [Descargar para Windows](https://github.com/MR-Axel/solapita/releases/latest/download/Solapita.zip)

Descomprimís la carpeta y abrís `Solapita.exe`. Windows 10 u 11, sin permisos de administrador.

### [Descargar para Ubuntu](https://github.com/MR-Axel/solapita/releases/latest/download/solapita-ubuntu.deb)

Ubuntu 22.04, 24.04 y 26.04 con GNOME: `sudo apt install ./solapita-ubuntu.deb`. [Instalar y qué cambia respecto de Windows](linux/LEEME.md).

![El escritorio con la barra, una guía fijada y una captura lista para fijar](docs/solapita.webp)

[Ver el video de 24 segundos](https://axelrosso.com/solapita/)

## Qué tiene

- **Buscador** con Google, Perplexity, ChatGPT, Claude, YouTube, Maps, Wikipedia y GitHub.
- **Reloj, cronómetro y temporizador.** Siguen corriendo con Solapita escondida.
- **Clima** de la ciudad que elijas, sin usar tu ubicación.
- **Accesos** a programas y páginas, con un set de íconos.
- **En español, inglés y portugués.** Toma el idioma de Windows y se cambia en Configuración.
- **Notas y checks.** Las notas llevan color e ícono. Si un check dice "sábado" o "mañana 18:30", te avisa ese día. También podés ponerles fecha a mano, y con Shift+Enter bajás de renglón.
- **Aviso cinco minutos antes** de cada evento, con botón para entrar a la reunión. Sale encima de juegos y videos a pantalla completa, y si no lo cerraste vuelve cuando salís.
- **Varios Google Calendar juntos,** con botón para entrar a la reunión o ver la dirección en el mapa.
- **Lo que suena,** con pausa, anterior y siguiente.
- **Imágenes fijadas:** copiás una captura y la dejás siempre encima, del tamaño y la transparencia que quieras. Sirve para tener una guía a la vista mientras jugás. La última captura queda en memoria, no se guarda.
- **Página fijada:** copiás una dirección y la dejás en una ventanita siempre encima, para usar un árbol de habilidades o seguir un video sin salir del juego. No carga publicidad ni recuadros de otros sitios, y avisa si usa mucha memoria para tu PC. Podés tener varias, y se minimizan a un botón flotante.
- **Atajos con número:** cada cosa fijada tiene un número del 1 al 9. `Ctrl+Alt+número` la abre y la minimiza. Se apagan en Configuración, Fijar.
- **Lo fijado sigue al juego:** se oculta si lo minimizás o lo tapa otra ventana, y se mueve con él si está en ventana.
- **Cada juego recuerda lo suyo:** lo que fijaste se cierra con el juego y vuelve cuando lo abrís de nuevo, de a una ventana y después de que cargue.
- **Mods:** convertís una guía fijada en listas para tildar mientras jugás. El mod que uso suma 1,2 MB de RAM; la página de esa guía, unos 460 con el árbol de habilidades abierto.
- **Memoria y procesador en uso:** el porcentaje a la vista y, al tocarlo, los programas que más ocupan.
- **Reemplazar la barra de Windows:** Solapita pone la suya con tus programas y las ventanas abiertas, y si querés otra arriba con la hora y el estado. Arrastrando elegís en qué borde van tus programas y qué muestra cada barra. Si Solapita falla o se cierra, vuelve la de Windows. Solo en Windows, en la versión en ZIP.
- **Menú de Inicio propio:** fijados, recientes y todos los programas, con pestañas por categoría que se arman solas. Podés crear las tuyas, ocultar lo que no usás o pedirle a tu IA que las ordene. Se abre con la tecla Windows.
- **Buscador de la PC:** programas, archivos, ajustes de Windows y la web, con Windows + S. Elegís qué tipos de archivo mira.
- **Cerrar una aplicación del todo,** también las que siguen abiertas sin ventana.
- **Llevarte la configuración** a otra PC en un archivo, con o sin tus datos. Los datos van cifrados con una contraseña.
- **Luz nocturna:** un tono más cálido de noche, de a poco: empieza al atardecer de tu ciudad y llega al máximo antes de la hora en que te acostás. Se pausa sola en juegos y videos. Usa la que ya traen Windows y Ubuntu.
- **Estado de la red:** aprende cómo anda tu conexión y avisa cuando se aparta de eso. Si es por wifi, muestra a qué red estás conectado. Si se corta internet te avisa, y también cuando vuelve.
- **Modo juego:** captura y chat con tu IA, sin sacarle el foco al juego. Anda con cualquier tienda (Steam, Epic, GOG, Xbox, Amazon) a pantalla completa, maximizado o en ventana. En ventana lo reconoce si está en la carpeta de su tienda o si ya le fijaste algo.

## Instalar

Necesitás Windows 10 (versión 2004 o más nueva) o Windows 11, de 64 bits. Usa WebView2, que casi siempre ya está; si falta, Solapita te abre la descarga oficial de Microsoft.

Dónde está probada: la uso todos los días en una PC con Windows 11, y cada versión se prueba sola en Windows Server 2022. En Windows 10 todavía no la probé. En Ubuntu, cada versión se instala y se usa sola en 22.04, 24.04 y 26.04, con un juego simulado; falta verla con uno real. Si algo falla, abrí un issue.

1. Bajá [`Solapita.zip`](https://github.com/MR-Axel/solapita/releases/latest/download/Solapita.zip).
2. Clic derecho, "Extraer todo", y dejá la carpeta donde quieras.
3. Abrí `Solapita.exe`. No está firmado, así que Windows puede mostrar una advertencia: "Más información" y "Ejecutar de todas formas".

Para que arranque con Windows, prendelo en Configuración, General. Para actualizar, cerrala y reemplazá la carpeta: tus notas están en otro lado. Para sacarla, apagá "Abrir con Windows", cerrala y borrá la carpeta.

Hasta la 1.20 había un instalador `.exe`. Defender lo marcaba como `Wacatac.B!ml`, un falso positivo de su detección automática, así que ahora va en ZIP. Si ya la tenés instalada, copiá los archivos nuevos en `%LOCALAPPDATA%\Programs\Solapita`.

## Atajos

| Atajo | Qué hace |
|---|---|
| `Ctrl+Alt+B` | Trae el panel lateral al frente |
| `Ctrl+Alt+S` | Recorta la pantalla sin salir del juego: fijar, copiar o preguntarle a la IA |
| `Ctrl+Alt+J` | En un juego: saca una captura y abre el chat |
| `Ctrl+Alt+1` a `9` | Abre y minimiza lo que fijaste |

Los tres primeros andan también con Shift apretado. En teclados donde Ctrl+Alt+número escribe un símbolo, como el de España, los números van con Ctrl+Shift.

## Conectar un calendario

En Google Calendar, entrá a la configuración del calendario y copiá la **dirección secreta en formato iCal**. Pegala en Configuración, Calendarios. Google solo se la muestra a la cuenta dueña.

Quien tenga esa dirección puede ver tu calendario. Si se te escapa, tocá **Restablecer** al lado de la dirección secreta: la vieja deja de funcionar y pegás la nueva. Para desconectarlo, tocalo en Configuración, Calendarios, y Eliminar.

## Modo juego

![Una guía y una captura fijadas sobre un juego inventado, y el panel con la respuesta](docs/juego.webp)

Se prende en Configuración, Juegos. Usa [Claude Code](https://code.claude.com), Codex o Antigravity si ya los tenés instalados y con la sesión iniciada, también si vinieron con la extensión de VS Code. Arranca con la que usaste más recientemente y la cambiás arriba del chat: cada pregunta gasta de tu plan. Con Claude arranca en Haiku y podés pasar a Sonnet u Opus; "Buscar a fondo" repite la pregunta con el modelo que sigue. Si tenés cuenta de ChatGPT o de Claude pero no la herramienta, el menú la instala con winget y abre el inicio de sesión. Si no tenés ninguna, abre ChatGPT, Claude, Gemini o Perplexity en el navegador y pega ahí la captura y la pregunta.

- La IA también lee las páginas y las imágenes que tengas fijadas. Arriba del cuadro ves cuáles, y con un clic sacás la que no quieras.
- Pedile una foto de lo que sea, del juego o de otra cosa, y te la muestra en el chat. La podés fijar encima del juego. Si el sitio no deja sacarla, queda un botón para abrirlo.
- Las respuestas se ven con formato: tablas, listas, negritas.
- Para copiar algo de una página, marcalo: aparece una franja con "Copiar" y "Al chat". En el chat se pega con clic derecho.
- Cada juego tiene su ficha, de hasta 700 caracteres. La charla se borra al cerrar el juego.
- Si la captura sale negra, poné el juego en ventana sin bordes.
- Mientras escribís en el panel, Solapita recibe las teclas con un gancho de teclado de Windows, para que no lleguen al juego. Funciona solo con el cuadro activo y el juego adelante, y no guarda nada. No lee ni modifica el juego, pero no puedo asegurar cómo lo toma cada sistema antitrampas.

## Mods

Fijá una guía y tocá **Mod** arriba de la página. Tu Claude la lee una vez, arma las listas y abajo quedan el autor y el sitio. Después no gasta nada, y ya podés cerrar la página. Lo que tildás se guarda, y la IA del chat también lo lee.

Un mod es un archivo `.json` con datos, sin programas adentro. Se carga desde Configuración, Juegos:

```json
{
  "version": 1,
  "juego": "Nombre del juego",
  "nombre": "Mi build",
  "autor": "Quien escribió la guía",
  "fuente": "https://ejemplo.com/guia",
  "secciones": [
    { "titulo": "Equipo", "tildes": true, "items": [{ "t": "Casco con vida", "d": "Después, resistencias" }] },
    { "titulo": "Cómo se juega", "tildes": false, "items": [{ "t": "Quedate atrás de los esbirros" }] }
  ]
}
```

Los que armás desde una guía ajena son para tu uso. Para compartir uno, escribilo vos o pedile permiso a quien la hizo.

## Qué guarda y con quién habla

- Los datos quedan en `%LOCALAPPDATA%\Solapita`. Las direcciones de los calendarios se cifran con tu usuario de Windows.
- **Google Calendar:** lee tus calendarios cada 3 minutos.
- **Open-Meteo:** recibe la ciudad que elegís, cada 20 minutos. [Datos de Open-Meteo](https://open-meteo.com/), CC BY 4.0.
- **1.1.1.1, 8.8.8.8 y Cloudflare:** mide la respuesta cada 10 segundos y la velocidad cada 6 horas. Esa medición puede bajar varios cientos de MB en una conexión rápida, y se apaga con "Estado de la red". La respuesta se sigue mirando para avisarte si se corta internet: se apaga con "Se corta internet".
- **axelrosso.com:** solo si tocás "Sugerir una mejora". Recibe el idioma, la versión y la opción que elijas.
- **GitHub:** una vez por día se fija si hay una versión nueva. Si hay una, aparece un cartel que abre la página de descarga. La app no baja ni ejecuta nada por su cuenta.
- **Tu IA:** cuando apretás Enter recibe la pregunta, la captura, la ficha del juego y lo que hay en las ventanas fijadas abiertas. Las de correo y mensajes conocidos arrancan apagadas.
- **Las páginas fijadas** guardan sus sesiones en una carpeta aparte. "Cerrar todas", en Configuración, las borra.
- En Windows 11, "Ocultar la hora de Windows" viene prendido: cambia ese ajuste mientras Solapita está en el escritorio y lo repone al cerrarla.

## Compilar

Usa el compilador de C# que ya trae Windows. No hace falta Visual Studio.

```powershell
git clone https://github.com/MR-Axel/solapita
cd solapita
powershell -ExecutionPolicy Bypass -File armar.ps1
```

Queda en `salida\Solapita.zip`. El paquete de Ubuntu se arma con `sh linux/empaquetar.sh`. Para probar con datos aparte: `salida\app\Solapita.exe --datos C:\una\carpeta --visible`.

## Seguridad

Cómo avisar una falla en privado, cómo comprobar que la descarga sale de este código y qué hace el programa con lo delicado: [SECURITY.md](SECURITY.md). También: [privacidad](PRIVACIDAD.md) y [componentes de terceros](COMPONENTES.md).

## Licencia

MIT. Incluye [ical.js](https://github.com/kewisch/ical.js) (MPL 2.0) y [WebView2](https://aka.ms/webview2) (licencia de Microsoft), en `licencias/`.
