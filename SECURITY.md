# Seguridad

## Avisar una falla

Usá el [reporte privado de GitHub](https://github.com/MR-Axel/solapita/security/advisories/new). Solo lo veo yo hasta que haya un arreglo. No abras un issue público ni mandes capturas con datos personales.

Contesto en menos de 7 días. Si es grave, el arreglo tiene prioridad sobre cualquier otra cosa.

## Versiones con soporte

Solo la última publicada.

## Comprobar una descarga

El ZIP lo arma GitHub desde el código público, y queda un certificado de origen. Con [GitHub CLI](https://cli.github.com):

```
gh attestation verify Solapita.zip --repo MR-Axel/solapita
```

Cada versión incluye también `SHA256.txt`. En PowerShell: `Get-FileHash Solapita.zip`.

## Qué hace el programa con lo delicado

| Tema | Cómo funciona | Dónde mirarlo |
|---|---|---|
| Teclado | En un juego, mientras el chat espera texto, un gancho pasa las teclas al chat. Fuera de eso no está puesto. No guarda las teclas | `Teclado.cs` |
| Capturas | Con un atajo tuyo o al copiar una imagen | `Recorte.cs`, `Fijadas.cs` |
| Direcciones de calendario | Cifradas con tu usuario de Windows. No aparecen en el registro de errores, y al borrar un calendario no queda copia | `Solapita.cs` |
| Tu IA | Claude se ejecuta solo con búsqueda web, sin consola ni archivos. Codex, en modo de solo lectura y sin consola. Antigravity, en su modo aislado. Reciben lo que ves arriba del cuadro | `Juego.cs` |
| Páginas fijadas | Perfil aparte del navegador. "Cerrar todas" borra la carpeta entera | `Pagina.cs`, `Mesas.cs` |
| Permisos | No pide administrador y no baja ni ejecuta programas por su cuenta | |

Los componentes de terceros están en [COMPONENTES.md](COMPONENTES.md), y lo que se guarda y se envía, en [PRIVACIDAD.md](PRIVACIDAD.md).
