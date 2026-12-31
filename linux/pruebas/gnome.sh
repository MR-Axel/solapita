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
timeout 90 python3 -u pruebas/recorrido.py
R=$?
kill $S 2>/dev/null
exit $R
