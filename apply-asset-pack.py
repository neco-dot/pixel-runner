# -*- coding: utf-8 -*-
"""
把用户提供的 Kenney CC0 像素素材包应用到 Unity 项目：
  - 把选中的 PNG 写入 Assets/Resources/Art/<name>.bytes（运行时用 Texture2D.LoadImage 读取，避免导入压缩糊边）
  - 生成与素材包配色一致的 tile_ground / tile_platform
  - 用三种天空素材拼出宽幅背景 bg_day / bg_forest / bg_sunset
  - 生成 PixelArt.cs（从 Resources 加载 PNG 并创建 Point 过滤的 Sprite）
  - 生成预览图 asset-pack-preview.png
"""
import os, io, shutil, random
from PIL import Image, ImageDraw

SRC = r'C:\Users\neco_\Doubao\chats\2026-12-31\new-chat\像素素材'
ROOT = os.path.dirname(os.path.abspath(__file__))
PROJ = os.path.join(ROOT, 'UnityProject')
ART_OUT = os.path.join(PROJ, 'Assets', 'Resources', 'Art')
SCRIPT_OUT = os.path.join(PROJ, 'Assets', 'Scripts', 'PixelArt.cs')
PACK_OUT = os.path.join(ROOT, 'asset-pack')

# name, relative source path, PPU, pivot x, pivot y
SPRITES = [
    ('player_idle', r'小人\站立\绿色_idle.png', 80.0, 0.5, 0.02),
    ('player_walk_a', r'小人\走路\绿色_walk_a.png', 80.0, 0.5, 0.02),
    ('player_walk_b', r'小人\走路\绿色_walk_b.png', 80.0, 0.5, 0.02),
    ('player_jump', r'小人\跳跃\绿色_jump.png', 80.0, 0.5, 0.02),
    ('player_hit', r'小人\受击\绿色_hit.png', 80.0, 0.5, 0.02),
    ('coin0', r'金币\金币_正面.png', 18.0, 0.5, 0.5),
    ('coin1', r'金币\金币_侧面（旋转帧）.png', 18.0, 0.5, 0.5),
    ('spike', r'障碍\尖刺.png', 18.0, 0.5, 0.5),
    ('turret_0', r'障碍\炮台_帧1.png', 18.0, 0.5, 0.5),
    ('turret_1', r'障碍\炮台_帧2.png', 18.0, 0.5, 0.5),
    ('enemy_0', r'障碍\敌人\小怪_帧1.png', 24.0, 0.5, 0.5),
    ('enemy_1', r'障碍\敌人\小怪_帧2.png', 24.0, 0.5, 0.5),
    ('door', r'场景装饰\门.png', 18.0, 0.5, 0.5),
    ('door_half', r'场景装饰\门_半开.png', 18.0, 0.5, 0.5),
    ('door_open', r'场景装饰\门_开.png', 18.0, 0.5, 0.5),
    ('tree', r'场景装饰\松树.png', 18.0, 0.5, 0.5),
    ('grass', r'场景装饰\草丛.png', 18.0, 0.5, 0.5),
    ('mushroom', r'场景装饰\红蘑菇.png', 18.0, 0.5, 0.5),
    ('cactus', r'场景装饰\仙人掌.png', 18.0, 0.5, 0.5),
    ('sword', r'场景装饰\插地剑_A.png', 18.0, 0.5, 0.5),
]

GENERATED = [
    ('tile_ground', 18.0, 0.5, 0.5),
    ('tile_platform', 18.0, 0.5, 0.5),
    ('projectile', 24.0, 0.5, 0.5),
    ('lava_0', 18.0, 0.5, 0.5),
    ('lava_1', 18.0, 0.5, 0.5),
    ('lava_2', 18.0, 0.5, 0.5),
    ('lava_3', 18.0, 0.5, 0.5),
    ('checkpoint_off', 18.0, 0.5, 0.0),
    ('checkpoint_on', 18.0, 0.5, 0.0),
    ('marker_lock', 18.0, 0.5, 0.5),
    ('trampoline', 18.0, 0.5, 0.5),
]

# 天空瓦片：作为 24×24 独立 PNG 放进 Resources，由 BackgroundGenerator.cs 运行时随机拼成宽幅背景
SKY_TILES = [
    ('sky_day_base_0', r'天空\白天蓝\bg_0000.png'),
    ('sky_day_base_1', r'天空\白天蓝\bg_0001.png'),
    ('sky_day_base_2', r'天空\白天蓝\bg_0002.png'),
    ('sky_day_base_3', r'天空\白天蓝\bg_0003.png'),
    ('sky_day_deco_0', r'天空\白天蓝\bg_0008.png'),
    ('sky_day_deco_1', r'天空\白天蓝\bg_0009.png'),
    ('sky_day_deco_2', r'天空\白天蓝\bg_0010.png'),
    ('sky_day_deco_3', r'天空\白天蓝\bg_0011.png'),
    ('sky_forest_base_0', r'天空\森林绿\bg_0006.png'),
    ('sky_forest_base_1', r'天空\森林绿\bg_0007.png'),
    ('sky_forest_deco_0', r'天空\森林绿\bg_0014.png'),
    ('sky_forest_deco_1', r'天空\森林绿\bg_0015.png'),
    ('sky_sunset_base_0', r'天空\黄昏橙\bg_0004.png'),
    ('sky_sunset_base_1', r'天空\黄昏橙\bg_0005.png'),
    ('sky_sunset_deco_0', r'天空\黄昏橙\bg_0012.png'),
    ('sky_sunset_deco_1', r'天空\黄昏橙\bg_0013.png'),
]

DARK = (111, 62, 67, 255)
MID = (159, 90, 82, 255)
LIGHT = (203, 129, 94, 255)
HILITE = (244, 172, 102, 255)

# 炮台子弹贴图（原创 12x12 像素火球，沿用素材包的暖色配色）
PROJECTILE_ROWS = [
    "....KKKK....",
    "..KKYYYYKK..",
    ".KYYOOOOYYK.",
    "KYYOORROOYYK",
    "KYOORRRROOYK",
    "KYORRYYRROYK",
    "KYORRYYRROYK",
    "KYOORRRROOYK",
    "KYYOORROOYYK",
    ".KYYOOOOYYK.",
    "..KKYYYYKK..",
    "....KKKK....",
]
PROJ_COLORS = {
    'K': (111, 62, 67),
    'Y': (254, 228, 129),
    'O': (244, 180, 27),
    'R': (252, 104, 59),
}


def load_src(rel):
    return Image.open(os.path.join(SRC, rel)).convert('RGBA')


def save_bytes(name, img):
    buf = io.BytesIO()
    img.save(buf, 'PNG')
    data = buf.getvalue()
    with open(os.path.join(ART_OUT, name + '.bytes'), 'wb') as f:
        f.write(data)
    return data


def make_tiles():
    step = load_src(r'障碍\平台\小台阶.png')
    top = step.crop((0, 13, 18, 18))

    # 地面：小台阶顶面 + 以素材包配色绘制的土层
    g = Image.new('RGBA', (18, 18), (0, 0, 0, 0))
    g.paste(top, (0, 0))
    px = g.load()
    for y in range(5, 18):
        for x in range(18):
            c = MID
            if y == 17:
                c = DARK
            elif y in (8, 12, 16):
                c = LIGHT if y != 16 else DARK
                if (x + y) % 5 == 0:
                    c = MID
            elif y == 5:
                c = LIGHT
            elif (x * 7 + y * 3) % 23 == 0:
                c = DARK
            px[x, y] = c

    # 平台：小台阶顶面 + 木色砖块（可横向无缝重复）
    p = Image.new('RGBA', (18, 18), (0, 0, 0, 0))
    p.paste(top, (0, 0))
    px = p.load()
    for y in range(5, 18):
        for x in range(18):
            c = LIGHT if y < 10 else MID
            if x in (0, 1, 16, 17):
                c = DARK
            if y == 10:
                c = DARK
            if y == 17:
                c = DARK
            if y == 6 and x in (5, 6, 10, 11):
                c = HILITE
            px[x, y] = c
    return g, p


def make_projectile():
    img = Image.new('RGBA', (12, 12), (0, 0, 0, 0))
    px = img.load()
    for y, row in enumerate(PROJECTILE_ROWS):
        for x, ch in enumerate(row):
            if ch in PROJ_COLORS:
                px[x, y] = PROJ_COLORS[ch] + (255,)
    return img


def make_lava_frames():
    """以 熔岩_块A.png 为底：清掉内部会“流动”的高光，换成固定在原地的泡泡，形成四帧原地冒泡动画。"""
    base = load_src(r'障碍\熔岩_块A.png').copy()
    px = base.load()
    red = (221, 68, 44, 255)
    bubble = (220, 225, 231, 255)
    for y in range(4, 13):
        for x in range(18):
            if px[x, y][:3] == (220, 225, 231):
                px[x, y] = red

    # 每个泡泡固定在原位置：size 序列 = 每帧的直径（0=消失, 1=1px, 2=2x2）
    spots = [
        (4, 6, [1, 2, 1, 0]),
        (11, 8, [0, 1, 2, 1]),
        (7, 9, [1, 0, 1, 2]),
        (12, 10, [2, 1, 0, 1]),
        (3, 10, [1, 2, 0, 0]),
    ]
    frames = []
    for fi in range(4):
        im = base.copy()
        p = im.load()
        for (bx, by, seq) in spots:
            size = seq[fi]
            for yy in range(by, by + size):
                for xx in range(bx, bx + size):
                    if 0 <= xx < 18 and 4 <= yy <= 12:
                        p[xx, yy] = bubble
        frames.append(im)
    return frames


LOCK_ROWS = [
    "..KKKKKK..",
    ".KYYYYYYK.",
    "KYRRRRRRYK",
    "KYRRWWRRYK",
    "KYRRWWRRYK",
    "KYRRWWRRYK",
    "KYRRWWRRYK",
    "KYRRWWRRYK",
    "KYRRRRRRYK",
    "KYRRWWRRYK",
    "KYRRWWRRYK",
    "KYRRWWRRYK",
    ".KYRRRRYK.",
    "..KYYYYK..",
    "...KKKK...",
]


def make_lock_marker():
    cols = {'K': (34, 32, 52), 'Y': (255, 225, 74), 'R': (231, 73, 64), 'W': (255, 255, 255)}
    img = Image.new('RGBA', (10, len(LOCK_ROWS)), (0, 0, 0, 0))
    px = img.load()
    for y, row in enumerate(LOCK_ROWS):
        for x, ch in enumerate(row):
            if ch in cols: px[x, y] = cols[ch] + (255,)
    return img


def make_checkpoint(active):
    """存档点旗杆：未激活灰旗，激活后变绿色金纹旗。16x24，pivot 在底部。"""
    img = Image.new('RGBA', (16, 24), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    dark = (34, 32, 52, 255)
    pole = (111, 62, 67, 255)
    light = (246, 232, 198, 255)
    flag = (124, 255, 138, 255) if active else (200, 205, 215, 255)
    stripe = (255, 225, 74, 255) if active else (120, 124, 140, 255)
    d.rectangle([4, 1, 5, 23], fill=dark)
    d.rectangle([5, 2, 5, 22], fill=pole)
    d.rectangle([2, 22, 9, 23], fill=dark)
    d.rectangle([3, 21, 8, 21], fill=light)
    d.rectangle([6, 3, 13, 10], fill=dark)
    d.rectangle([7, 4, 12, 9], fill=flag)
    d.rectangle([8, 5, 11, 6], fill=stripe)
    d.rectangle([4, 0, 5, 1], fill=light)
    return img


def make_trampoline():
    """自绘蹦床像素图：青绿弹垫 + 红色包边 + 金色弹簧 + 深色支脚。"""
    img = Image.new('RGBA', (18, 18), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    K = (34, 32, 52, 255)
    Y = (255, 225, 74, 255)
    T = (57, 213, 200, 255)
    G = (124, 255, 138, 255)
    W = (255, 255, 255, 255)
    R = (231, 73, 64, 255)
    # 弹垫：深色外框 + 红色包边 + 青绿表面
    d.rectangle([0, 3, 17, 9], fill=K)
    d.rectangle([1, 4, 16, 8], fill=R)
    d.rectangle([2, 5, 15, 8], fill=T)
    d.rectangle([2, 5, 15, 6], fill=G)
    d.rectangle([4, 5, 11, 5], fill=W)
    d.rectangle([7, 7, 10, 7], fill=Y)
    # 弹簧
    for sx in (4, 12):
        d.line([(sx, 10), (sx + 2, 11), (sx, 12), (sx + 2, 13), (sx, 14)], fill=Y, width=1)
        d.point((sx + 1, 10), fill=K)
        d.point((sx + 1, 12), fill=K)
    # 支脚
    d.rectangle([2, 15, 5, 17], fill=K)
    d.rectangle([12, 15, 15, 17], fill=K)
    d.rectangle([3, 15, 4, 16], fill=Y)
    d.rectangle([13, 15, 14, 16], fill=Y)
    return img


def make_bg(theme):
    cfg = {
        'day': (['bg_0000', 'bg_0001', 'bg_0002', 'bg_0003'],
                ['bg_0008', 'bg_0009', 'bg_0010', 'bg_0011'], 20261231),
        'forest': (['bg_0006', 'bg_0007'],
                   ['bg_0014', 'bg_0015'], 20261232),
        'sunset': (['bg_0004', 'bg_0005'],
                   ['bg_0012', 'bg_0013'], 20261233),
    }
    base_names, deco_names, seed = cfg[theme]
    subdir = {'day': '白天蓝', 'forest': '森林绿', 'sunset': '黄昏橙'}[theme]
    bases = [load_src(os.path.join('天空', subdir, n + '.png')) for n in base_names]
    decos = [load_src(os.path.join('天空', subdir, n + '.png')) for n in deco_names]
    cols, rows = 140, 12
    rng = random.Random(seed)
    sheet = Image.new('RGB', (cols * 24, rows * 24), (223, 246, 245))
    for gy in range(rows):
        for gx in range(cols):
            if gy < 7 and rng.random() < 0.30:
                tile = rng.choice(decos)
            else:
                tile = rng.choice(bases)
            sheet.paste(tile, (gx * 24, gy * 24), tile)
    return sheet.convert('RGBA')


def build_preview(tile_g, tile_p, bgs):
    # 4x 像素的合成场景预览（720x360）
    W, H = 720, 360
    scene = Image.new('RGBA', (W, H), (223, 246, 245, 255))
    scene.paste(bgs['day'].convert('RGB').crop((0, 0, W, 288)), (0, 0))
    SCALE = 4
    GROUND_Y = 288

    def tile_img(img, scale=1.0):
        w = int(round(img.width * SCALE * scale)); h = int(round(img.height * SCALE * scale))
        return img.resize((w, h), Image.NEAREST)

    def put_center(img, cx, cy, scale=1.0):
        im = tile_img(img, scale)
        scene.paste(im, (int(cx - im.width * 0.5), int(cy - im.height * 0.5)), im)

    def put_feet(img, cx, feet_y, scale=1.0):
        im = tile_img(img, scale)
        scene.paste(im, (int(cx - im.width * 0.5), int(feet_y - im.height * 0.98)), im)

    tg = tile_img(tile_g)
    for i in range(W // tg.width + 1):
        scene.paste(tg, (i * tg.width, GROUND_Y), tg)
    tp = tile_img(tile_p)
    for i in range(3):
        scene.paste(tp, (360 + i * tp.width, 150), tp)

    put_feet(load_src(r'场景装饰\松树.png'), 600, GROUND_Y, 1.0)
    put_feet(load_src(r'场景装饰\草丛.png'), 505, GROUND_Y, 0.85)
    put_feet(load_src(r'场景装饰\红蘑菇.png'), 548, GROUND_Y, 0.8)
    put_feet(load_src(r'场景装饰\门.png'), 678, GROUND_Y, 1.0)
    put_feet(load_src(r'障碍\尖刺.png'), 330, GROUND_Y, 1.0)
    put_center(load_src(r'金币\金币_正面.png'), 272, 235, 0.9)
    put_center(load_src(r'金币\金币_正面.png'), 432, 115, 0.8)
    # 主角 84x102、PPU=80，在 1 格=72px 的预览里缩放为 72/80 = 0.9 的源像素比例 → 0.225
    put_feet(load_src(r'小人\走路\绿色_walk_a.png'), 170, GROUND_Y + 4, 0.225)
    return scene


def format_float(v):
    s = ('%.4f' % v).rstrip('0').rstrip('.')
    return s + 'f'


def emit_cs(all_sprites):
    L = []
    L.append('// 由 apply-asset-pack.py 自动生成。素材：Kenney CC0（New Platformer Pack 1.1 / Pixel Platformer 1.2）')
    L.append('// 资源以 .bytes 形式放在 Resources/Art，运行时用 Texture2D.LoadImage 读取，保证像素清晰（Point 过滤、无压缩）。')
    L.append('using UnityEngine;')
    L.append('')
    L.append('public static class PixelArt')
    L.append('{')
    for name, ppu, px, py in all_sprites:
        L.append('    static Sprite _%s;' % name)
    L.append('')
    L.append('    static Sprite LoadOnce(ref Sprite cache, string name, float ppu, Vector2 pivot)')
    L.append('    {')
    L.append('        if (cache != null) return cache;')
    L.append('        TextAsset bytes = Resources.Load<TextAsset>("Art/" + name);')
    L.append('        if (bytes == null)')
    L.append('        {')
    L.append('            Debug.LogError("[PixelArt] 找不到素材 Resources/Art/" + name + ".bytes");')
    L.append('            return null;')
    L.append('        }')
    L.append('        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);')
    L.append('        tex.LoadImage(bytes.bytes);')
    L.append('        tex.filterMode = FilterMode.Point;')
    L.append('        tex.wrapMode = TextureWrapMode.Clamp;')
    L.append('        tex.name = name;')
    L.append('        cache = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, ppu, 0, SpriteMeshType.FullRect);')
    L.append('        cache.name = name;')
    L.append('        return cache;')
    L.append('    }')
    L.append('')
    for name, ppu, px, py in all_sprites:
        L.append('    public static Sprite %s { get { return LoadOnce(ref _%s, "%s", %s, new Vector2(%s, %s)); } }' % (
            name, name, name, format_float(ppu), format_float(px), format_float(py)))
    L.append('')
    L.append('    public static Sprite PlayerRun(bool frame) { return frame ? player_walk_b : player_walk_a; }')
    L.append('    public static Sprite Coin(bool frame) { return frame ? coin1 : coin0; }')
    L.append('    public static Sprite Lava(int frame)')
    L.append('    {')
    L.append('        switch (frame & 3)')
    L.append('        {')
    L.append('            case 0: return lava_0;')
    L.append('            case 1: return lava_1;')
    L.append('            case 2: return lava_2;')
    L.append('            default: return lava_3;')
    L.append('        }')
    L.append('    }')
    L.append('    public static Sprite Enemy(int frame) { return (frame & 1) == 0 ? enemy_0 : enemy_1; }')
    L.append('}')
    with open(SCRIPT_OUT, 'w', encoding='utf-8') as f:
        f.write('\n'.join(L) + '\n')


def main():
    os.makedirs(ART_OUT, exist_ok=True)
    os.makedirs(PACK_OUT, exist_ok=True)

    # 1) 清理旧资源字节，避免残留
    for fn in os.listdir(ART_OUT):
        if fn.endswith('.bytes') and not fn.startswith('ui_'):
            os.remove(os.path.join(ART_OUT, fn))

    # 2) 复制选中的原素材
    for name, rel, ppu, px, py in SPRITES:
        img = load_src(rel)
        save_bytes(name, img)

    # 3) 生成 tile 与背景
    tg, tp = make_tiles()
    save_bytes('tile_ground', tg)
    save_bytes('tile_platform', tp)
    save_bytes('projectile', make_projectile())
    for i, img in enumerate(make_lava_frames()):
        save_bytes('lava_%d' % i, img)
    save_bytes('checkpoint_off', make_checkpoint(False))
    save_bytes('checkpoint_on', make_checkpoint(True))
    save_bytes('marker_lock', make_lock_marker())
    save_bytes('trampoline', make_trampoline())
    for name, rel in SKY_TILES:
        save_bytes(name, load_src(rel))
    bgs = {}
    for theme in ('day', 'forest', 'sunset'):
        bgs[theme] = make_bg(theme)

    # 4) 保存预览
    prev = build_preview(tg, tp, bgs)
    prev.save(os.path.join(ROOT, 'asset-pack-preview.png'))
    # 三主题背景缩略图
    th = Image.new('RGB', (3 * 384, 144), (30, 30, 30))
    for i, theme in enumerate(('day', 'forest', 'sunset')):
        th.paste(bgs[theme].convert('RGB').resize((384, 48), Image.NEAREST), (i * 384, 0))  # 全宽缩略
        th.paste(bgs[theme].convert('RGB').crop((0, 0, 384, 288)).resize((384, 96), Image.NEAREST), (i * 384, 48))
    th.save(os.path.join(ROOT, 'bg-themes-preview.png'))

    # 5) 复制许可与说明到 asset-pack
    shutil.copy(os.path.join(SRC, 'LICENSE-Kenney.txt'), os.path.join(PACK_OUT, 'LICENSE-Kenney.txt'))
    shutil.copy(os.path.join(SRC, 'README.md'), os.path.join(PACK_OUT, 'README-Kenney-素材包.md'))

    # 6) 生成 PixelArt.cs
    all_sprites = ([(n, ppu, px, py) for (n, rel, ppu, px, py) in SPRITES] + GENERATED
                   + [(n, 24.0, 0.5, 0.5) for (n, rel) in SKY_TILES])
    emit_cs(all_sprites)
    print('applied %d source sprites + %d generated sprites + %d sky tiles' % (len(SPRITES), len(GENERATED), len(SKY_TILES)))


if __name__ == '__main__':
    main()
