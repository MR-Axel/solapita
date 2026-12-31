#!/bin/bash
# Abre la app instalada en una pantalla virtual, con datos inventados, y falla si no arranca.
cd "$(dirname "$0")/.." && mkdir -p salida
D=$(mktemp -d)
openbox & sleep 1
xsetroot -solid '#24424a' 2>/dev/null
echo '[{"id":1,"t":"Comprar café","check":true}]' > "$D/notas.json"
solapita --datos "$D" --visible > salida/registro.txt 2>&1 &
P=$!
sleep 15
import -window root salida/barra.png
xwininfo -root -tree > salida/ventanas.txt
vivo=0; kill -0 $P 2>/dev/null && vivo=1
kill $P 2>/dev/null
cp "$D/errores.txt" salida/errores.txt 2>/dev/null
cat salida/registro.txt
[ $vivo = 1 ] || { echo "la app se cerró sola"; exit 1; }
grep -q Traceback salida/registro.txt && { echo "hubo errores"; exit 1; }
exit 0
