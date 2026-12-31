# -*- coding: utf-8 -*-
"""静态校验：PixelArt / PixelUI 引用的资源文件是否都存在、关卡数据是否完整。"""
import re, os, sys

sys.stdout.reconfigure(encoding='utf-8')
ROOT = os.path.dirname(os.path.abspath(__file__))
ART = os.path.join(ROOT, 'UnityProject', 'Assets', 'Resources', 'Art')
SCRIPTS = os.path.join(ROOT, 'UnityProject', 'Assets', 'Scripts')

src = open(os.path.join(SCRIPTS, 'PixelArt.cs'), encoding='utf-8').read()
names = re.findall(r'LoadOnce\(ref _\w+, "([^"]+)"', src)
missing = [n for n in names if not os.path.exists(os.path.join(ART, n + '.bytes'))]
print('PixelArt sprites:', len(names), 'missing:', missing)

blocks = open(os.path.join(ROOT, 'level-preview.txt'), encoding='utf-8').read().split('==== 关卡')[1:]
need = ['ui_hud_level_%d' % i for i in range(len(blocks))] + ['ui_hud_controls', 'ui_overlay_clear', 'ui_overlay_complete', 'ui_overlay_fail']
for i, block in enumerate(blocks):
    total = block.count('o')
    need += ['ui_hud_coins_%d_%d' % (i, n) for n in range(total + 1)]
missing_ui = [n for n in need if not os.path.exists(os.path.join(ART, n + '.bytes'))]
print('levels:', len(blocks), 'UI textures required:', len(need), 'missing:', missing_ui[:10])

ld = open(os.path.join(SCRIPTS, 'LevelData.cs'), encoding='utf-8').read()
rows = re.findall(r'"([.#=^oFTLE]{20,})"', ld)
print('map rows:', len(rows), 'levels:', len(rows) // 12)
print('T=', sum(r.count('T') for r in rows), 'L=', sum(r.count('L') for r in rows), 'E=', sum(r.count('E') for r in rows))
print('levels with T/L/E:',
      [i + 1 for i in range(0, len(rows), 12)
       if any(c in ''.join(rows[i:i + 12]) for c in 'TLE')])
for li in range(len(rows) // 12):
    rr = rows[li * 12:(li + 1) * 12]
    print('L%d lava above ground=%d underground=%d' % (
        li + 1, sum(r.count('L') for r in rr[:10]), sum(r.count('L') for r in rr[10:])))
