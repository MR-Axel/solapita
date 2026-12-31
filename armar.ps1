$ErrorActionPreference='Stop'; Set-Location $PSScriptRoot
$w="$env:WINDIR\System32\WinMetadata"; $c="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if(Test-Path salida){Remove-Item salida -Recurse -Force}
New-Item -ItemType Directory salida\app\web -Force | Out-Null
if(-not(Test-Path solapita.ico)){python icono.py}
& $c /nologo /utf8output /codepage:65001 /optimize /platform:x64 /target:winexe /win32icon:solapita.ico /win32manifest:solapita.manifest /out:salida\app\Solapita.exe /r:lib\Microsoft.Web.WebView2.Core.dll /r:lib\Microsoft.Web.WebView2.WinForms.dll /r:System.Net.Http.dll /r:System.Security.dll /r:System.Web.Extensions.dll /r:System.Runtime.dll /r:$w\Windows.Foundation.winmd /r:$w\Windows.Media.winmd /r:$w\Windows.Storage.winmd Solapita.cs Juego.cs Teclado.cs Clima.cs Avisos.cs Fijadas.cs Pagina.cs Ficho.cs Recorte.cs Mesas.cs Mods.cs
if($LASTEXITCODE){throw 'No compiló Solapita'}
Copy-Item lib\*.dll,solapita.ico salida\app; Copy-Item web\* salida\app\web; Copy-Item licencias salida\app -Recurse; Copy-Item LICENSE salida\app\licencias\Solapita.txt
Add-Type -A System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory("$PWD\salida\app","$PWD\salida\solapita.zip")
& $c /nologo /utf8output /codepage:65001 /optimize /platform:x64 /target:winexe /win32icon:solapita.ico /win32manifest:solapita.manifest /out:salida\InstalarSolapita.exe /resource:salida\solapita.zip,solapita.zip /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:Microsoft.CSharp.dll Instalar.cs
if($LASTEXITCODE){throw 'No compiló el instalador'}
Get-Item salida\InstalarSolapita.exe | Select-Object Name,Length
