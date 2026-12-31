# Solo para la máquina de pruebas: firma con un certificado inventado, instala el paquete y lo usa. No correr en una PC propia.
$ErrorActionPreference='Stop'; Set-Location (Split-Path $PSScriptRoot)
if(-not $env:CI){throw 'Solo en CI'}
$c=New-SelfSignedCertificate -Type Custom -Subject 'CN=2E98F750-29B5-4FBE-9F8C-72A52956941A' -KeyUsage DigitalSignature -CertStoreLocation Cert:\LocalMachine\My -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.3','2.5.29.19={text}')
Export-Certificate -Cert $c -FilePath salida\c.cer | Out-Null; Import-Certificate -FilePath salida\c.cer -CertStoreLocation Cert:\LocalMachine\TrustedPeople | Out-Null; Import-Certificate -FilePath salida\c.cer -CertStoreLocation Cert:\LocalMachine\Root | Out-Null
$t=Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.*\x64\signtool.exe" | Select-Object -Last 1
Copy-Item salida\Solapita.msix salida\prueba.msix; & $t.FullName sign /fd SHA256 /sm /sha1 $c.Thumbprint salida\prueba.msix; if($LASTEXITCODE){throw 'firma'}
$v="$env:LOCALAPPDATA\Solapita"; New-Item -ItemType Directory $v -Force | Out-Null; '[{"id":1,"t":"Nota de antes","check":true}]' | Out-File "$v\notas.json" -Encoding ascii
[Environment]::SetEnvironmentVariable('WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS','--remote-debugging-port=9444','User')
Add-AppxPackage salida\prueba.msix; $p=Get-AppxPackage AxelRosso.Solapita; $p | Format-List Name,Version,PackageFamilyName,Status
$env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS='--remote-debugging-port=9444'
python tienda\probar.py $p.PackageFamilyName; exit $LASTEXITCODE
