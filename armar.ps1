$ErrorActionPreference='Stop'; Set-Location $PSScriptRoot
$w="$env:WINDIR\System32\WinMetadata"; $c="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if(Test-Path salida){Remove-Item salida -Recurse -Force}
New-Item -ItemType Directory salida\app\web,salida\zip -Force | Out-Null
if(-not(Test-Path solapita.ico)){python icono.py}
& $c /nologo /utf8output /codepage:65001 /optimize /platform:x64 /target:winexe /win32icon:solapita.ico /win32manifest:solapita.manifest /out:salida\app\Solapita.exe /resource:idiomas.json,idiomas.json /r:lib\Microsoft.Web.WebView2.Core.dll /r:lib\Microsoft.Web.WebView2.WinForms.dll /r:System.Net.Http.dll /r:System.Security.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Web.Extensions.dll /r:System.Runtime.dll /r:$w\Windows.Foundation.winmd /r:$w\Windows.Media.winmd /r:$w\Windows.Networking.winmd /r:$w\Windows.System.winmd /r:$w\Windows.Storage.winmd /r:$w\Windows.ApplicationModel.winmd Solapita.cs Juego.cs Teclado.cs Clima.cs Avisos.cs Fijadas.cs Pagina.cs Ficho.cs Recorte.cs Mesas.cs Mods.cs Previo.cs Tienda.cs Solapas.cs Idiomas.cs Fotos.cs Equipo.cs Transicion.cs Inferior.cs Menus.cs PanelHora.cs Mudanza.cs Orden.cs Resguardo.cs Mochila.cs TeclaWindows.cs Luz.cs Bandeja.cs Lanzador.cs Busqueda.cs Inicio.cs Fondo.cs Sonido.cs Macros.cs Juegos.cs Acciones.cs
if($LASTEXITCODE){throw 'No compiló Solapita'}
Copy-Item lib\*.dll,solapita.ico,Solapita.exe.config,LEEME.txt salida\app; Copy-Item web\* salida\app\web; Copy-Item licencias salida\app -Recurse; Copy-Item LICENSE salida\app\licencias\Solapita.txt
# ZIP y no un instalador .exe: Defender marcaba el instalador como Wacatac.B!ml, un falso positivo
Copy-Item salida\app salida\zip\Solapita -Recurse
Add-Type -A System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory("$PWD\salida\zip","$PWD\salida\Solapita.zip")
Remove-Item salida\zip -Recurse -Force
Get-Item salida\Solapita.zip | Select-Object Name,Length
