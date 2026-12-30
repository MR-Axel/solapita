# Dibuja solapita.ico: una solapa que asoma del borde. Necesita Pillow.
from PIL import Image, ImageDraw

S = 1024
fondo = Image.new('RGBA', (S, S))
d = ImageDraw.Draw(fondo)
d.rounded_rectangle((64, 64, 960, 960), 214, fill='#2b353c')
d.rounded_rectangle((560, 250, 1100, 774), 130, fill='#4db6ac')
puntos = [(818, 416), (722, 512), (818, 608)]
d.line(puntos, fill='#17211f', width=60, joint='curve')
for x, y in (puntos[0], puntos[2]):
    d.ellipse((x - 30, y - 30, x + 30, y + 30), fill='#17211f')
marco = Image.new('L', (S, S))
ImageDraw.Draw(marco).rounded_rectangle((64, 64, 960, 960), 214, fill=255)
icono = Image.new('RGBA', (S, S))
icono.paste(fondo, (0, 0), marco)
icono.resize((256, 256), Image.LANCZOS).save('solapita.ico', sizes=[(n, n) for n in (16, 20, 24, 32, 48, 64, 128, 256)])
