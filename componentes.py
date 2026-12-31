# Compara los componentes de terceros con los paquetes oficiales. Termina en 1 si alguno no coincide.
import io, json, sys, tarfile, urllib.request, zipfile
from pathlib import Path
R = Path(__file__).resolve().parent
WEBVIEW, ICAL = '1.0.4443.33', '2.2.1'
baja = lambda u: urllib.request.urlopen(u, timeout=60).read()
mal = 0
def compara(archivo, oficial, texto=False):
    global mal
    mio = (R / archivo).read_bytes()
    if texto: mio, oficial = mio.replace(b'\r\n', b'\n').strip(), oficial.replace(b'\r\n', b'\n').split(b'//# source')[0].strip()
    ok = mio.split(b'//# source')[0].strip() == oficial if texto else mio == oficial
    mal += not ok; print('igual al oficial' if ok else 'NO COINCIDE', archivo)
n = 'https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/'
z = zipfile.ZipFile(io.BytesIO(baja(f'{n}{WEBVIEW}/microsoft.web.webview2.{WEBVIEW}.nupkg')))
for a, d in (('Microsoft.Web.WebView2.Core.dll', 'lib/net462/'), ('Microsoft.Web.WebView2.WinForms.dll', 'lib/net462/'), ('WebView2Loader.dll', 'build/native/x64/')): compara('lib/' + a, z.read(d + a))
npm = json.loads(baja('https://registry.npmjs.org/ical.js'))
t = tarfile.open(fileobj=io.BytesIO(baja(npm['versions'][ICAL]['dist']['tarball'])))
compara('web/ical.js', t.extractfile('package/dist/ical.es5.min.cjs').read(), True)
ultima = [v for v in json.loads(baja(n + 'index.json'))['versions'] if '-' not in v][-1]
for nombre, uso, nueva in (('WebView2', WEBVIEW, ultima), ('ical.js', ICAL, npm['dist-tags']['latest'])): print(nombre, uso, '(la última)' if uso == nueva else 'HAY UNA MÁS NUEVA: ' + nueva)
sys.exit(1 if mal else 0)
