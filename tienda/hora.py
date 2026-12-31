# En Windows 11: la hora de Windows se oculta con la barra a la vista y vuelve si otra ventana tapa la barra
import ctypes, subprocess, sys, time, winreg
sys.stdout.reconfigure(encoding='utf8'); u = ctypes.windll.user32; F = []
if sys.getwindowsversion().build < 22000: print('no aplica en esta versión'); sys.exit(0)
def ok(n, v): F.append(bool(v)); print('ok ' if v else 'MAL', n, flush=True)
def hora():
    try:
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, r'Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced') as k: return winreg.QueryValueEx(k, 'ShowSystrayDateTimeValueName')[0]
    except OSError: return 1
subprocess.run(['taskkill', '/F', '/IM', 'Solapita.exe'], capture_output=True); subprocess.run(['powershell', '-c', '(New-Object -ComObject Shell.Application).MinimizeAll()']); time.sleep(2)
p = subprocess.Popen([r'salida\app\Solapita.exe']); time.sleep(9); ok('barra a la vista: Windows no la repite', hora() == 0)
n = subprocess.Popen(['notepad.exe']); time.sleep(3); u.ShowWindow(u.GetForegroundWindow(), 3); time.sleep(3.5); ok('barra tapada: vuelve la de Windows', hora() == 1)
subprocess.run(['taskkill', '/F', '/IM', 'notepad.exe'], capture_output=True); subprocess.run(['powershell', '-c', '(New-Object -ComObject Shell.Application).MinimizeAll()']); time.sleep(4); ok('barra a la vista otra vez: se oculta', hora() == 0)
subprocess.run(['taskkill', '/F', '/IM', 'Solapita.exe'], capture_output=True); print('TODO BIEN' if all(F) else 'HAY FALLAS'); sys.exit(0 if all(F) else 1)
