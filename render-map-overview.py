# -*- coding: utf-8 -*-
"""把 6 关地图渲染成一张总览图 level-maps-overview.png。"""
import os, re
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.abspath(__file__))
LD = os.path.join(ROOT, 'UnityProject', 'Assets', 'Scripts', 'LevelData.cs')
OUT = os.path.join(ROOT, 'level-maps-overview.png')

src = open(LD, encoding='utf-8').read()
rows = re.findall(r'"([.#=^oFTLE]{20,})"', src)
colors = {'.': (223, 246, 245), '#': (159, 90, 82), '=': (240, 160, 95), '^': (67, 74, 95),
          'o': (244, 200, 50), 'F': (60, 130, 80), 'T': (53, 53, 65), 'L': (240, 80, 40),
          'E': (255, 210, 90)}
cell = 7
mh = 12 * cell
maxw = max(len(r) for r in rows)
pad = 16
titleh = 22
legendh = 30
W = maxw * cell + pad * 2
H = 6 * (mh + titleh + 12) + legendh + 10
img = Image.new('RGB', (W, H), (247, 247, 250))
d = ImageDraw.Draw(img)
for li in range(6):
    y0 = 10 + li * (mh + titleh + 12)
    d.text((pad, y0), 'LEVEL %d  %dx12' % (li + 1, len(rows[li * 12])), fill=(30, 30, 40))
    for ry, row in enumerate(rows[li * 12:(li + 1) * 12]):
        for cx, ch in enumerate(row):
            x = pad + cx * cell
            y = y0 + titleh + ry * cell
            d.rectangle([x, y, x + cell - 1, y + cell - 1], fill=colors.get(ch, (255, 0, 255)))
ly = H - legendh
lx = pad
for ch, name in [('#', 'ground'), ('=', 'platform'), ('^', 'spike'), ('o', 'coin'), ('F', 'door'),
                 ('T', 'turret'), ('L', 'lava pit'), ('E', 'enemy')]:
    d.rectangle([lx, ly, lx + 12, ly + 12], fill=colors[ch], outline=(50, 50, 60))
    d.text((lx + 16, ly), name, fill=(30, 30, 40))
    lx += 88
img.save(OUT)
print(OUT, img.size)
