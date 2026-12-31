# -*- coding: utf-8 -*-
"""
用 Fusion Pixel 12px 中文像素字体（OFL-1.1）烘焙游戏 UI 文字贴图：
  - HUD：关卡、金币数量（按每一关、每个金币数预烘焙）、操作提示
  - 大号提示：过关！ / 恭喜！通关全部关卡！ / 失败！重新开始...
输出：Assets/Resources/Art/ui_*.bytes + ui-font-preview.png
阈值化 + 最近邻缩放，边缘保持硬像素；运行时由 PixelUI.cs 读取 GUI.DrawTexture。
"""
import os, io, math, importlib.util
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = os.path.dirname(os.path.abspath(__file__))
PROJ = os.path.join(ROOT, 'UnityProject')
ART_OUT = os.path.join(PROJ, 'Assets', 'Resources', 'Art')
FONT_PATH = os.path.join(ROOT, 'asset-pack', 'fonts', 'fusion-pixel-12px-proportional-zh_hans.ttf')
OUTLINE = (34, 32, 52)
WHITE = (255, 255, 255)

FONT = ImageFont.truetype(FONT_PATH, 12)


def render_text(text, fill, outline=OUTLINE, stroke=1, pad=4):
    """把文字渲染成硬边像素 RGBA 贴图（带深色描边）。"""
    bbox = FONT.getbbox(text)
    w = max(1, bbox[2] - bbox[0])
    h = max(1, bbox[3] - bbox[1])
    mask = Image.new('L', (w + pad * 2, h + pad * 2), 0)
    d = ImageDraw.Draw(mask)
    d.text((pad - bbox[0], pad - bbox[1]), text, font=FONT, fill=255)
    # 阈值化：把灰度抗锯齿变成硬像素（Fusion Pixel 在 12px 下本就是对像素网格）
    mask = mask.point(lambda v: 255 if v >= 96 else 0)

    outline_mask = mask.filter(ImageFilter.MaxFilter(2 * stroke + 1)) if stroke > 0 else None
    img = Image.new('RGBA', mask.size, (0, 0, 0, 0))
    if outline_mask is not None:
        img.paste(Image.new('RGBA', mask.size, outline + (255,)), (0, 0), outline_mask)
    img.paste(Image.new('RGBA', mask.size, fill + (255,)), (0, 0), mask)

    bb = img.getbbox()
    return img.crop(bb) if bb else img


def save_bytes(name, img):
    buf = io.BytesIO()
    img.save(buf, 'PNG')
    with open(os.path.join(ART_OUT, name + '.bytes'), 'wb') as f:
        f.write(buf.getvalue())


def load_coin_totals():
    spec = importlib.util.spec_from_file_location('level_generator', os.path.join(ROOT, 'level-generator.py'))
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return [sum(row.count('o') for row in lv) for lv in mod.LEVELS]


def main():
    os.makedirs(ART_OUT, exist_ok=True)
    # 清理旧的 UI 文字贴图
    for fn in os.listdir(ART_OUT):
        if fn.startswith('ui_') and fn.endswith('.bytes'):
            os.remove(os.path.join(ART_OUT, fn))

    totals = load_coin_totals()
    print('coin totals per level:', totals)

    generated = {}

    # ---- HUD ----
    for i in range(len(totals)):
        name = 'ui_hud_level_%d' % i
        generated[name] = render_text('第 %d / %d 关' % (i + 1, len(totals)), WHITE)
        save_bytes(name, generated[name])
    generated['ui_hud_controls'] = render_text('操作：A/D 左右移动，W/空格 跳跃（可二段跳）', WHITE)
    save_bytes('ui_hud_controls', generated['ui_hud_controls'])

    for li, total in enumerate(totals):
        for n in range(total + 1):
            name = 'ui_hud_coins_%d_%d' % (li, n)
            img = render_text('金币 %d / %d' % (n, total), WHITE)
            generated[name] = img
            save_bytes(name, img)

    # ---- 大号提示 ----
    big = {
        'ui_overlay_clear': ('过关！', (124, 255, 138)),
        'ui_overlay_complete': ('恭喜！通关全部关卡！', (255, 225, 74)),
        'ui_overlay_fail': ('失败！重新开始...', (255, 107, 107)),
    }
    for name, (text, fill) in big.items():
        img = render_text(text, fill, stroke=1)
        generated[name] = img
        save_bytes(name, img)

    # ---- 预览图 ----
    W, H = 760, 460
    prev = Image.new('RGBA', (W, H), (223, 246, 245, 255))

    def put(img, x, y, scale):
        im = img.resize((img.width * scale, img.height * scale), Image.NEAREST)
        prev.paste(im, (x, y), im)

    y = 12
    for nm in ('ui_hud_level_0', 'ui_hud_coins_0_12', 'ui_hud_controls'):
        put(generated[nm], 14, y, 2)
        y += generated[nm].height * 2 + 8
    y += 8
    for nm in ('ui_overlay_clear', 'ui_overlay_complete', 'ui_overlay_fail'):
        img = generated[nm]
        st = 4 if img.width * 4 <= W - 24 else 3
        put(img, (W - img.width * st) // 2, y, st)
        y += img.height * st + 10

    prev.save(os.path.join(ROOT, 'ui-font-preview.png'))
    print('generated %d UI textures + ui-font-preview.png' % len(generated))


if __name__ == '__main__':
    main()
