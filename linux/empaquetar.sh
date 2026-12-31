#!/bin/sh
# Arma linux/salida/solapita_<version>_all.deb con dpkg-deb. No baja nada.
set -eu
aqui=$(cd "$(dirname "$0")" && pwd)
raiz=$(dirname "$aqui")
version=$(sed -n 's/.*AssemblyVersion("\([0-9.]*\)").*/\1/p' "$raiz/Solapita.cs" | head -n 1)
[ -n "$version" ] || { echo "No encontré AssemblyVersion en Solapita.cs" >&2; exit 1; }
id=io.github.mr_axel.Solapita

tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
p="$tmp/paquete"

# copia sin los fines de línea de Windows
texto() { mkdir -p "$(dirname "$2")"; sed 's/\r$//' "$1" > "$2"; }

for f in "$aqui"/solapita/*.py "$aqui"/solapita/*.js; do texto "$f" "$p/usr/lib/solapita/solapita/$(basename "$f")"; done
for f in index.html solapita.css solapita.js ical.js; do texto "$raiz/web/$f" "$p/usr/lib/solapita/web/$f"; done
texto "$aqui/solapita/textos.json" "$p/usr/lib/solapita/solapita/textos.json"
texto "$raiz/idiomas.json" "$p/usr/lib/solapita/idiomas.json"
printf '%s\n' "$version" > "$p/usr/lib/solapita/VERSION"
texto "$aqui/deb/solapita" "$p/usr/bin/solapita"
texto "$aqui/deb/$id.desktop" "$p/usr/share/applications/$id.desktop"
texto "$aqui/deb/$id.svg" "$p/usr/share/icons/hicolor/scalable/apps/$id.svg"
texto "$raiz/LICENSE" "$p/usr/share/doc/solapita/copyright"
texto "$raiz/licencias/ical.js.txt" "$p/usr/share/doc/solapita/ical.js.txt"
texto "$aqui/LEEME.md" "$p/usr/share/doc/solapita/LEEME.md"
texto "$aqui/deb/prerm" "$p/DEBIAN/prerm"

find "$p" -type d -exec chmod 755 {} +
find "$p" -type f -exec chmod 644 {} +
chmod 755 "$p/usr/bin/solapita" "$p/DEBIAN/prerm"

tamano=$(du -sk "$p/usr" | cut -f1)
sed -e 's/\r$//' -e "s/@VERSION@/$version/" -e "s/@TAMANO@/$tamano/" "$aqui/deb/control" > "$p/DEBIAN/control"
chmod 644 "$p/DEBIAN/control"

mkdir -p "$aqui/salida"
dpkg-deb --root-owner-group --build "$p" "$aqui/salida/solapita_${version}_all.deb"
