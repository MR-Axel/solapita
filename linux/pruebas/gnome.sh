#!/bin/bash
# El recorrido completo en GNOME de verdad, con Wayland y sin pantalla física. $1: gnome-shell o mutter
cd "$(dirname "$0")/.." && mkdir -p salida
export XDG_RUNTIME_DIR=${XDG_RUNTIME_DIR:-$(mktemp -d)} XDG_SESSION_TYPE=wayland XDG_CURRENT_DESKTOP=GNOME LIBGL_ALWAYS_SOFTWARE=1
export SOLAPITA_FOTO=$1
rm -f "$XDG_RUNTIME_DIR"/wayland-prueba*
if [ "$1" = gnome-shell ]; then
  gnome-shell --headless --unsafe-mode --virtual-monitor 1600x900 --wayland-display wayland-prueba > salida/gnome.txt 2>&1 &
else
  mutter --headless --virtual-monitor 1600x900 --wayland-display wayland-prueba > salida/mutter.txt 2>&1 &
fi
S=$!
for i in $(seq 30); do [ -S "$XDG_RUNTIME_DIR/wayland-prueba" ] && break; sleep .5; done
sleep 4
export WAYLAND_DISPLAY=wayland-prueba
# GNOME abre dos pantallas X: la pública es la que ven las apps
export DISPLAY=$(sed -n 's/.*public X11 display \(:[0-9]*\).*/\1/p' salida/gnome.txt salida/mutter.txt 2>/dev/null | tail -1)
for f in "$XDG_RUNTIME_DIR"/.mutter-Xwaylandauth.*; do [ -f "$f" ] && export XAUTHORITY=$f; done
echo "sesión: $1 $WAYLAND_DISPLAY X=$DISPLAY"
# GNOME arranca mostrando las actividades, que tapan todo
[ "$1" = gnome-shell ] && gdbus call --session --dest org.gnome.Shell --object-path /org/gnome/Shell --method org.gnome.Shell.Eval 'Main.overview.hide()'
sleep 2
timeout 120 python3 -u pruebas/recorrido.py
R=$?
if [ "$1" = gnome-shell ]; then
  # y ahora como la abre cualquiera: sin datos de prueba, con atajos y arranque automático
  foto() { gdbus call --session --dest org.gnome.Shell.Screenshot --object-path /org/gnome/Shell/Screenshot --method org.gnome.Shell.Screenshot.Screenshot false false "$PWD/salida/$1.png" >/dev/null; }
  mal() { echo "MAL   $1"; R=1; }
  solapita > salida/normal.txt 2>&1 & 
  sleep 9; foto 7-normal
  gsettings get org.gnome.settings-daemon.plugins.media-keys custom-keybindings | tee salida/atajos.txt | grep -qi solapita && echo "bien  dejó los atajos" || mal "atajos"
  ls "$HOME/.config/autostart/" 2>/dev/null | grep -qi solapita && echo "bien  arranca al iniciar sesión" || mal "arranque"
  C=org.gnome.settings-daemon.plugins.media-keys.custom-keybinding
  for r in $(gsettings get org.gnome.settings-daemon.plugins.media-keys custom-keybindings | tr -d "[],'" ); do echo "      $(gsettings get $C:$r binding) $(gsettings get $C:$r command)"; done
  timeout 8 solapita --frente && sleep 2 && foto 8-al-frente && echo "bien  --frente responde" || mal "--frente"
  timeout 8 solapita --salir; sleep 2
  pgrep -f /usr/bin/solapita >/dev/null && mal "--salir" || echo "bien  --salir la cierra"
  timeout 8 solapita --limpiar; gsettings get org.gnome.settings-daemon.plugins.media-keys custom-keybindings | grep -qi solapita && mal "--limpiar" || echo "bien  --limpiar saca los atajos"
  cat "$HOME/.local/share/solapita/errores.txt" 2>/dev/null | tee salida/normal-errores.txt | grep -q Traceback && mal "errores en uso normal"
fi
kill $S 2>/dev/null
exit $R
