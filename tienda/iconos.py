# Los íconos que pide Microsoft Store, sacados de solapita.ico. Necesita Pillow.
import sys
from pathlib import Path
from PIL import Image
aca = Path(__file__).resolve().parent
i = Image.open(aca.parent / 'solapita.ico'); i.size = (256, 256); i = i.convert('RGBA'); i = i.crop(i.getbbox())
d = Path(sys.argv[1]); d.mkdir(parents=True, exist_ok=True)
def poner(nombre, ancho, alto, parte):
    l = Image.new('RGBA', (ancho, alto)); n = max(1, round(min(ancho, alto) * parte))
    c = i.resize((n, n), Image.LANCZOS); l.alpha_composite(c, ((ancho - n) // 2, (alto - n) // 2)); l.save(d / nombre)
for e in (100, 125, 150, 200, 400):
    m = lambda v: round(v * e / 100)
    poner(f'StoreLogo.scale-{e}.png', m(50), m(50), 1)
    poner(f'Square44x44Logo.scale-{e}.png', m(44), m(44), 1)
    poner(f'Square150x150Logo.scale-{e}.png', m(150), m(150), .5)
    poner(f'Wide310x150Logo.scale-{e}.png', m(310), m(150), .5)
for n in (16, 20, 24, 32, 48, 256):
    for f in ('', '_altform-unplated', '_altform-lightunplated'):
        poner(f'Square44x44Logo.targetsize-{n}{f}.png', n, n, 1)
