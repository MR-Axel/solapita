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
        # con otra ventana atrás, tocar una solapa con el mouse no tiene que mandar todo al fondo
        import ctypes; from ctypes import wintypes as w; u = ctypes.windll.user32
        def ventana(t):
            r = []
            @ctypes.WINFUNCTYPE(ctypes.c_bool, w.HWND, w.LPARAM)
            def f(h, _):
                b = ctypes.create_unicode_buffer(80); u.GetWindowTextW(h, b, 80)
                if b.value == t and u.IsWindowVisible(h): z = w.RECT(); u.GetWindowRect(h, ctypes.byref(z)); r.append((h, z))
                return True
            u.EnumWindows(f, 0); return r[0] if r else None
        u.WindowFromPoint.argtypes = [w.POINT]
        def toca(x, y): u.SetCursorPos(x, y); time.sleep(.15); u.mouse_event(2, 0, 0, 0, 0); time.sleep(.05); u.mouse_event(4, 0, 0, 0, 0); time.sleep(.9)
        arriba = lambda t: bool(u.GetWindowLongW(ventana(t)[0], -20) & 8)
        NP = r'C:\Windows\System32\notepad.exe'  # abierto por el Explorador, sin permisos de administrador: a uno de administrador Windows no lo deja tapar
        def cierra(h): q = w.DWORD(); u.GetWindowThreadProcessId(h, ctypes.byref(q)); subprocess.run(['taskkill', '/F', '/PID', str(q.value)], capture_output=True)
        subprocess.Popen(['explorer.exe', NP]); time.sleep(3.5); h = u.GetForegroundWindow(); b = ventana('Solapita')[1]; u.SetWindowPos(h, 0, b.left - 700, 40, 640, 560, 0x40); time.sleep(.5)
        ok('con otra ventana adelante, la barra va atrás', not arriba('Solapita'))
        toca(b.left + 200, b.bottom - 60); ok('al tocar la barra vienen las dos', arriba('Solapita') and arriba('Solapita, solapas'))
        for i in (1, 4, 2):
            s = ventana('Solapita, solapas')[1]; toca(s.right - 60, s.top + i * 50 + 20); ok('tocar la solapa %d la abre y sigue adelante' % (i + 1), arriba('Solapita') and arriba('Solapita, solapas') and g.evaluate('()=>PN') == i)
        captura('solapa-tocada')
        # dos ventanas: una grande que tapa el lugar de la barra y otra al costado. Tocar la del costado no tiene que dejar que la grande tape la barra
        def duenio(x, y):
            q = w.DWORD(); u.GetWindowThreadProcessId(u.GetAncestor(u.WindowFromPoint(w.POINT(x, y)), 2), ctypes.byref(q)); return q.value
        q = w.DWORD(); u.GetWindowThreadProcessId(ventana('Solapita')[0], ctypes.byref(q)); mio = q.value; b = ventana('Solapita')[1]; px, py = b.left + 40, b.top + 24
        subprocess.Popen(['explorer.exe', NP]); time.sleep(3); c = u.GetForegroundWindow(); u.SetWindowPos(c, 0, b.left - 260, 0, 460, 700, 0x40); time.sleep(.5); ok('la grande tapa la barra al abrirla', duenio(px, py) != mio)
        toca(b.right - 40, b.bottom - 60); ok('se toca la barra y queda adelante', duenio(px, py) == mio)
        u.SetWindowPos(h, 0, 20, 60, b.left - 320, 500, 0x10); time.sleep(.2); toca(120, 400); ok('se toca la del costado: la barra sigue sobre la grande', not arriba('Solapita') and duenio(px, py) == mio); captura('al-costado')
        toca(b.left - 100, 500); ok('se toca la grande: ahora sí la tapa', duenio(px, py) != mio); captura('la-grande')
        def pila(t):
            print('   [%s] mouse %s' % (t, (px, py)))
            @ctypes.WINFUNCTYPE(ctypes.c_bool, w.HWND, w.LPARAM)
            def f(h, _):
                z = w.RECT(); u.GetWindowRect(h, ctypes.byref(z)); o = ctypes.c_int(); ctypes.windll.dwmapi.DwmGetWindowAttribute(h, 14, ctypes.byref(o), 4)
                if u.IsWindowVisible(h) and not o.value and z.right - z.left > 100 and z.bottom - z.top > 100:
                    k, q = ctypes.create_unicode_buffer(80), ctypes.create_unicode_buffer(80); u.GetClassNameW(h, k, 80); u.GetWindowTextW(h, q, 80)
                    print('      ', k.value[:40], '|', q.value[:30], (z.left, z.top, z.right, z.bottom), hex(u.GetWindowLongW(h, -20) & 0xffffffff), 'max' if u.IsZoomed(h) else '', 'min' if u.IsIconic(h) else '')
                return True
            u.EnumWindows(f, 0); sys.stdout.flush()
        # fijada: encima de lo común, pero una ventana maximizada la corre y el mouse en el borde la trae
        cierra(h); time.sleep(.5); u.SetForegroundWindow(c); u.SetCursorPos(300, 300); g.evaluate("()=>manda({op:'fijar'})"); time.sleep(1); pila('fijada'); ok('fijada, encima de una ventana común', arriba('Solapita'))
        if not arriba('Solapita'):  # qué variante de la orden acepta esta versión de Windows
            u.SetWindowPos.argtypes = [w.HWND, ctypes.c_void_p] + [ctypes.c_int] * 4 + [ctypes.c_uint]; b0 = ventana('Solapita')[0]
            for nombre, pasos in (('-1 sin dueña', [(-1, 0x213)]), ('-1', [(-1, 0x13)]), ('-1 activando', [(-1, 3)]), ('-1 mostrando', [(-1, 0x53)]), ('fondo y -1', [(1, 0x13), (-1, 0x13)]), ('arriba y -1', [(0, 0x13), (-1, 0x13)]), ('asincrónica', [(-1, 0x4013)]), ('sin avisar', [(-1, 0x413)])):
                for tras, m in pasos: r = u.SetWindowPos(b0, tras, 0, 0, 0, 0, m)
                time.sleep(.02); x = arriba('Solapita'); time.sleep(.5); print('   variante', nombre, 'devuelve', r, 'enseguida', x, 'después', arriba('Solapita'))
        u.ShowWindow(c, 3); u.SetForegroundWindow(c); time.sleep(1.5); ok('con una maximizada se corre', not arriba('Solapita') and duenio(px, py) != mio); captura('fijada-maximizada')
        ancho = u.GetSystemMetrics(0); u.SetCursorPos(ancho - 1, 380); time.sleep(.5); pila('borde .5'); time.sleep(.7); pila('borde 1.2'); ok('mouse en el borde: aparece', arriba('Solapita') and duenio(px, py) == mio); captura('fijada-borde')
        u.SetCursorPos(200, 380); time.sleep(1.6); ok('mouse afuera: se va', not arriba('Solapita'))
        u.ShowWindow(c, 9); time.sleep(1.5); pila('achicada'); ok('al achicar la ventana, vuelve', arriba('Solapita')); g.evaluate("()=>manda({op:'fijar'})"); time.sleep(.6)
        subprocess.run(['taskkill', '/F', '/IM', 'notepad.exe'], capture_output=True); g.evaluate('()=>pest(0)'); time.sleep(.5)
        t = g.locator('label', has_text='Abrir con Windows').locator('input'); ok('arranque apagado de entrada', not t.is_checked())
        ok('sin la hora de Windows', not g.locator('[data-k=hora]').is_visible())
        g.evaluate("()=>[...document.querySelectorAll('label')].find(l=>l.textContent.includes('Abrir con Windows')).querySelector('input').click()"); time.sleep(3); ok('prende el arranque', t.is_checked()); g.screenshot(path='salida/tienda-2.png')
        g.evaluate("()=>[...document.querySelectorAll('label')].find(l=>l.textContent.includes('Abrir con Windows')).querySelector('input').click()"); time.sleep(2); ok('lo apaga', not t.is_checked())
except Exception as x: ok('CORTADO ' + repr(x)[:400], False)
e = datos / 'errores.txt'; t = e.read_text(encoding='utf8') if e.exists() else ''; print(t[-1500:]); ok('sin errores', not [l for l in t.splitlines() if 'Exception' in l and 'otro programa' not in l])
print('TODO BIEN' if all(F) else 'HAY FALLAS'); sys.exit(0 if all(F) else 1)
