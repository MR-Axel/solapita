import json, os, subprocess, sys, time
from pathlib import Path
from PIL import ImageGrab
from playwright.sync_api import sync_playwright
sys.stdout.reconfigure(encoding='utf8')
F = []
def ok(n, v): F.append(bool(v)); print('ok ' if v else 'MAL', n, flush=True)
pfn = sys.argv[1]; datos = Path(os.environ['LOCALAPPDATA'], 'Packages', pfn, 'LocalState', 'Solapita')
subprocess.Popen(['explorer.exe', r'shell:AppsFolder\%s!Solapita' % pfn]); time.sleep(14)
def abiertas(): return subprocess.run(['tasklist', '/FI', 'IMAGENAME eq Solapita.exe'], capture_output=True, text=True).stdout.count('Solapita.exe')
def captura(n):
    try: ImageGrab.grab().save('salida/%s.png' % n)
    except Exception as x: print('sin captura', x)
captura('tienda-1'); ok('abre', abiertas() == 1); ok('trae las notas de la versión en ZIP', 'Nota de antes' in (datos / 'notas.json').read_text() if (datos / 'notas.json').exists() else False)
print(sorted(x.name for x in datos.iterdir()) if datos.exists() else 'sin carpeta')
try:
    with sync_playwright() as pw:
        g = pw.chromium.connect_over_cdp('http://127.0.0.1:9444').contexts[0].pages[0]
        ok('la interfaz', g.locator('#hora').inner_text().count(':') == 1); ok('muestra la nota', 'Nota de antes' in g.locator('body').inner_text())
        subprocess.run(['powershell', '-c', '(New-Object -ComObject Shell.Application).MinimizeAll()']); time.sleep(2)
        g.evaluate("()=>document.querySelector('#cf').click()"); time.sleep(.12); captura('solapas-abriendo'); time.sleep(1.2); captura('solapas')
        for i, n in enumerate(['Barra', 'Mostrar', 'Fijar', 'Accesos', 'Calendarios', 'Juegos']): g.evaluate('n=>pest(n)', i); time.sleep(.7); captura('solapa-%d' % (i + 1))
        g.evaluate('()=>pest(0)'); time.sleep(.5)
        t = g.locator('label', has_text='Abrir con Windows').locator('input'); ok('arranque apagado de entrada', not t.is_checked())
        ok('sin la hora de Windows', not g.locator('[data-k=hora]').is_visible())
        g.evaluate("()=>[...document.querySelectorAll('label')].find(l=>l.textContent.includes('Abrir con Windows')).querySelector('input').click()"); time.sleep(3); ok('prende el arranque', t.is_checked()); g.screenshot(path='salida/tienda-2.png')
        g.evaluate("()=>[...document.querySelectorAll('label')].find(l=>l.textContent.includes('Abrir con Windows')).querySelector('input').click()"); time.sleep(2); ok('lo apaga', not t.is_checked())
except Exception as x: ok('CORTADO ' + repr(x)[:400], False)
e = datos / 'errores.txt'; t = e.read_text(encoding='utf8') if e.exists() else ''; print(t[-1500:]); ok('sin errores', not [l for l in t.splitlines() if 'Exception' in l and 'otro programa' not in l])
print('TODO BIEN' if all(F) else 'HAY FALLAS'); sys.exit(0 if all(F) else 1)
