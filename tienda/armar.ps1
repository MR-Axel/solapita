# Arma salida\Solapita.msix para Microsoft Store. Sin firmar: la firma Microsoft al publicarla.
$ErrorActionPreference='Stop'; $r=Split-Path $PSScriptRoot; Set-Location $r
& "$r\armar.ps1" | Out-Null
$sdk=Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.*\x64\makeappx.exe" | Sort-Object {[version]$_.Directory.Parent.Name} | Select-Object -Last 1 | ForEach-Object DirectoryName
if(-not $sdk){throw 'Falta el SDK de Windows'}
$p="$r\salida\msix"; Copy-Item "$r\salida\app" $p -Recurse; Remove-Item "$p\LEEME.txt"
$v=[regex]::Match((Get-Content Solapita.cs -Raw),'AssemblyVersion\("([\d.]+)"\)').Groups[1].Value
(Get-Content tienda\AppxManifest.xml -Raw -Encoding UTF8).Replace('@VERSION@',$v) | Out-File "$p\AppxManifest.xml" -Encoding utf8
Copy-Item tienda\Strings $p -Recurse; python tienda\iconos.py "$p\Assets"; if($LASTEXITCODE){throw 'íconos'}
& "$sdk\makepri.exe" createconfig /cf "$r\salida\pri.xml" /dq en-US /pv 10.0.0 /o | Out-Null
# sin esto separa los recursos en varios archivos y el paquete necesitaría partes extra
$x=[xml](Get-Content "$r\salida\pri.xml" -Raw); $q=$x.resources.SelectSingleNode('packaging'); if($q){[void]$x.resources.RemoveChild($q)}; $x.Save("$r\salida\pri.xml")
& "$sdk\makepri.exe" new /pr $p /cf "$r\salida\pri.xml" /mn "$p\AppxManifest.xml" /of "$p\resources.pri" /o | Out-Null; if($LASTEXITCODE){throw 'makepri'}; Remove-Item "$p\Strings" -Recurse -Force
& "$sdk\makeappx.exe" pack /d $p /p "$r\salida\Solapita.msix" /o | Out-Null; if($LASTEXITCODE){throw 'makeappx'}
Get-Item salida\Solapita.msix | Select-Object Name,Length
