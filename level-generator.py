# -*- coding: utf-8 -*-
"""
关卡生成器：程序化构建 ASCII 关卡，校验后输出 LevelData.cs 与文本预览。
坐标约定：12 行，row = 11 - y（y=0 在最底）。
字符：
  # 地面   = 浮空平台   ^ 尖刺   o 金币   F 终点门   T 炮台   L 地下熔岩   E 巡逻小怪   . 空
  L 只会出现在沟壑底部（y=0,1），不再有摆在地表的熔岩块。
"""
import os

ROOT = os.path.dirname(os.path.abspath(__file__))
OUT_CS = os.path.join(ROOT, 'UnityProject', 'Assets', 'Scripts', 'LevelData.cs')
OUT_TXT = os.path.join(ROOT, 'level-preview.txt')

HEIGHT = 12
VALID = set('#=^oF.TLECB')


def make_level(width, spikes=(), gaps=(), coins=(), ledges=(), platforms=(),
               turrets=(), enemies=(), lava_pits=(), flag_col=None, checkpoint_fracs=(0.34, 0.67),
               trampoline_fracs=(0.24, 0.62, 0.84)):
    rows = [['.'] * width for _ in range(HEIGHT)]
    # 地面：底部两行 (y=0,1 -> rows 11,10)
    for r in (10, 11):
        for c in range(width):
            rows[r][c] = '#'
    for (s, e) in gaps:
        for r in (10, 11):
            for c in range(s, e):
                rows[r][c] = '.'
    # 熔岩坑：在沟壑底部两层铺熔岩
    for (s, e) in lava_pits:
        for r in (10, 11):
            for c in range(s, e):
                rows[r][c] = 'L'

    conflicts = []

    def place(c, y, ch):
        r = 11 - y
        if c < 0 or c >= width or r < 0 or r >= HEIGHT:
            conflicts.append((c, y, ch, 'out of bounds'))
            return
        if rows[r][c] != '.':
            conflicts.append((c, y, ch, 'on ' + rows[r][c]))
            return
        rows[r][c] = ch

    def place_ledge(c, y):
        r = 11 - y
        if rows[r][c] != '.':
            conflicts.append((c, y, '#', 'on ' + rows[r][c]))
            return
        rows[r][c] = '#'

    # 尖刺在 y=2 -> row 9
    for c in spikes:
        place(c, 2, '^')
    # 抬高的台阶 (ledges): (start,end,height) 在 y=2 起向上堆 #
    for (s, e, h) in ledges:
        for c in range(s, e):
            for k in range(h):
                place_ledge(c, 2 + k)
    # 浮空平台: (col, y)
    for (c, y) in platforms:
        place(c, y, '=')
    # 炮台 / 小怪: 位于 y=2
    for c in turrets:
        place(c, 2, 'T')
    for c in enemies:
        place(c, 2, 'E')
    # 金币: (col, y)
    for (c, y) in coins:
        place(c, y, 'o')
    # 终点门在 y=2 -> row 9
    if flag_col is not None:
        place(flag_col, 2, 'F')

    if conflicts:
        raise ValueError('placement conflicts: %r' % (conflicts,))
    result = [''.join(r) for r in rows]
    if trampoline_fracs:
        result = add_trampolines(result, trampoline_fracs)
    if checkpoint_fracs:
        result = add_checkpoints(result, checkpoint_fracs)
    return result


def add_trampolines(rows, fractions):
    """在出生点安全列的上方（y=2，站在地面前方）自动放蹦床 B，远离已有障碍/门/存档点。"""
    out = [list(r) for r in rows]
    w = len(out[0]); h = len(out)
    r = h - 3                      # 与机关/金币/门同一高度（主关是 y=2）
    chosen = []
    for frac in fractions:
        ideal = int(w * frac)
        best = None
        for off in range(w):
            for c in (ideal + off, ideal - off):
                if c < 6 or c > w - 7 or c in chosen or c - 1 in chosen or c + 1 in chosen: continue
                if out[r][c] != '.' or out[r + 1][c] != '#': continue
                if out[r - 1][c] != '.' or out[r - 2][c] != '.': continue
                if out[r][c - 1] in 'BTECF^' or out[r][c + 1] in 'BTECF^': continue
                best = c
                break
            if best is not None: break
        if best is not None:
            out[r][best] = 'B'
            chosen.append(best)
    return [''.join(r) for r in out]


def add_checkpoints(rows, fractions):
    """在安全空地（脚下是地面、左右无尖刺/障碍/门）自动放置存档点 C，尽量靠近目标比例位置。"""
    out = [list(r) for r in rows]
    w = len(out[0])
    chosen = []
    for frac in fractions:
        ideal = int(w * frac)
        best = None
        for off in range(w):
            for c in (ideal + off, ideal - off):
                if c < 6 or c > w - 6 or c in chosen: continue
                if c - 1 in chosen or c + 1 in chosen: continue
                if out[9][c] != '.' or out[8][c] != '.': continue
                if out[10][c] != '#': continue
                if out[9][c - 1] in '^TLECFB' or out[9][c + 1] in '^TLECFB': continue
                best = c
                break
            if best is not None: break
        if best is not None:
            out[9][best] = 'C'
            chosen.append(best)
    return [''.join(r) for r in out]


def coins_flat(cols, y=2):
    return [(c, y) for c in cols]


def coins_arc(center, y=2):
    return [(center - 1, y), (center, y + 1), (center + 1, y)]


LEVELS = []

# ---- 关卡 1：教程 ----
L1_w = 52
l1_coins = coins_flat([3, 5, 7, 9]) + coins_flat([16, 18, 20]) + coins_flat([42, 44, 46])
l1_coins += coins_arc(12) + coins_arc(24) + coins_arc(36)
l1_coins += [(30, 3), (31, 3), (32, 3)]
LEVELS.append(make_level(L1_w, spikes=[12, 24, 36], gaps=[(30, 32)], coins=l1_coins,
                         ledges=[], platforms=[], flag_col=49))

# ---- 关卡 2：更多障碍 + 浮空平台 ----
L2_w = 64
l2_coins = coins_flat([3, 5, 7]) + coins_arc(10) + coins_flat([26, 28, 30], y=3)
l2_coins += coins_arc(22) + coins_arc(34) + coins_arc(46) + coins_arc(58)
l2_coins += [(17, 3), (18, 3), (39, 3), (40, 3), (41, 3)]
LEVELS.append(make_level(L2_w, spikes=[10, 22, 34, 46, 58],
                         gaps=[(16, 18), (38, 41)],
                         coins=l2_coins,
                         ledges=[(26, 28, 1), (50, 52, 2)],
                         platforms=[(30, 5), (31, 5), (32, 5), (33, 5), (54, 4), (55, 4), (56, 4)],
                         flag_col=61))

# ---- 关卡 3：最难的新手村终关 ----
L3_w = 76
l3_coins = coins_flat([3, 5]) + coins_arc(8) + coins_arc(18) + coins_arc(30)
l3_coins += coins_arc(42) + coins_arc(54) + coins_arc(66)
l3_coins += [(24, 3), (25, 3), (26, 3), (47, 3), (48, 3), (49, 3), (50, 3)]
l3_coins += [(60, 3), (61, 3), (62, 3)]
LEVELS.append(make_level(L3_w,
                         spikes=[8, 18, 30, 42, 54, 66],
                         gaps=[(12, 14), (22, 25), (48, 51), (58, 60)],
                         coins=l3_coins,
                         ledges=[(35, 37, 1), (69, 71, 2)],
                         platforms=[(16, 5), (17, 5), (18, 5), (39, 5), (40, 5),
                                    (52, 5), (53, 5), (63, 4), (64, 4)],
                         flag_col=73))

# ---- 关卡 4：熔岩初现（引入熔岩 + 炮台 + 小怪） ----
L4_w = 88
l4_coins = coins_flat([2, 4, 6, 10, 11, 27, 28, 47, 48, 70, 71, 76, 77, 79, 83])
l4_coins += coins_arc(8)
l4_coins += [(14, 3), (23, 4), (24, 4), (25, 3), (33, 4), (34, 4),
             (37, 5), (38, 5), (39, 5), (44, 3), (45, 4), (46, 4),
             (56, 3), (57, 3), (58, 3), (64, 3), (65, 3),
             (73, 3), (74, 3), (79, 3), (80, 4), (81, 3)]
LEVELS.append(make_level(L4_w,
                         spikes=[8, 21, 42, 53, 61, 82],
                         gaps=[(13, 16), (23, 25), (32, 35), (45, 47), (55, 58), (72, 75), (80, 81)],
                         lava_pits=[(23, 25), (32, 35), (45, 47), (80, 81)],
                         coins=l4_coins,
                         ledges=[],
                         platforms=[(37, 4), (38, 4), (39, 4)],
                         turrets=[30, 50, 69],
                         enemies=[18, 40, 78],
                         flag_col=85))

# ---- 关卡 5：炮塔走廊 ----
L5_w = 96
l5_coins = coins_flat([2, 4, 10, 11, 12, 18, 19, 23, 24, 27, 28, 35, 37, 38, 41,
                       46, 47, 48, 51, 52, 57, 58, 67, 68, 72, 73, 77, 78, 81, 90, 91, 92])
l5_coins += coins_arc(8)
l5_coins += [(15, 4), (16, 4), (29, 3), (30, 4), (31, 4), (32, 3),
             (43, 3), (44, 3), (54, 3), (55, 3), (64, 3), (65, 3),
             (74, 4), (75, 4), (76, 4), (87, 3), (88, 3)]
LEVELS.append(make_level(L5_w,
                         spikes=[8, 36, 61, 82],
                         gaps=[(14, 17), (30, 32), (42, 45), (63, 66), (74, 77), (86, 89)],
                         lava_pits=[(14, 17), (30, 32), (63, 66), (74, 77)],
                         coins=l5_coins,
                         ledges=[(54, 56, 1)],
                         platforms=[],
                         turrets=[25, 49, 70, 84],
                         enemies=[21, 39, 59, 79],
                         flag_col=93))

# ---- 关卡 6：熔岩要塞（最终关） ----
L6_w = 108
l6_coins = coins_flat([2, 4, 16, 17, 27, 28, 50, 51, 53, 59, 64, 66, 67, 72,
                       83, 84, 89, 91, 94, 95, 97, 98, 103, 104])
l6_coins += [(6, 2), (7, 3), (8, 2)]                 # 尖刺 7 的金币弧
l6_coins += [(22, 3), (23, 4), (24, 4), (25, 3)]     # 熔岩 23-24 上方
l6_coins += [(34, 3), (35, 3)]                       # 沟 33-36 上方
l6_coins += [(37, 5), (38, 5), (39, 5)]              # 平台 37-39 上方
l6_coins += [(52, 3)]                                 # 尖刺 52 上方
l6_coins += [(54, 3), (55, 3)]                       # 台阶 54-55 上方
l6_coins += [(56, 4), (57, 4), (58, 4)]              # 熔岩 56-58 上方
l6_coins += [(69, 3), (70, 3)]                       # 熔岩坑 68-71 上方
l6_coins += [(78, 4), (79, 4)]                       # 熔岩 78-79 上方
l6_coins += [(86, 5), (87, 5), (88, 5)]              # 平台 86-88 上方
l6_coins += [(99, 3)]                                 # 尖刺 99 上方
l6_coins += [(100, 3), (101, 3)]                     # 台阶 100-101 上方
LEVELS.append(make_level(L6_w,
                         spikes=[7, 19, 40, 52, 62, 88, 99],
                         gaps=[(12, 15), (23, 25), (33, 36), (46, 49), (56, 59), (68, 71), (78, 80), (82, 85), (93, 96)],
                         lava_pits=[(12, 15), (23, 25), (56, 59), (68, 71), (78, 80), (93, 96)],
                         coins=l6_coins,
                         ledges=[(54, 56, 1), (100, 102, 1)],
                         platforms=[(37, 4), (38, 4), (39, 4), (86, 4), (87, 4), (88, 4)],
                         turrets=[26, 44, 60, 73, 90],
                         enemies=[10, 30, 42, 65, 76],
                         flag_col=105))


def make_adventure():
    """长地图冒险模式：196 列，6 个存档点，综合全部障碍。"""
    w = 196
    spikes = [10, 16, 36, 44, 66, 74, 96, 110, 122, 142, 150, 172, 182]
    gaps = [(24, 27), (52, 55), (80, 83), (100, 103), (116, 119), (134, 137), (160, 163), (186, 189)]
    lava_pits = [(52, 55), (100, 103), (134, 137), (186, 189)]
    ledges = [(30, 32, 1), (70, 72, 1), (90, 92, 2), (126, 128, 1), (152, 154, 2)]
    platforms = [(58, 4), (59, 4), (60, 4), (84, 4), (85, 4), (104, 4), (105, 4),
                 (140, 4), (141, 4), (164, 4), (165, 4), (166, 4)]
    turrets = [34, 62, 88, 112, 144, 170]
    enemies = [14, 40, 76, 108, 130, 156, 178]
    rows = make_level(w, spikes=spikes, gaps=gaps, coins=[], ledges=ledges, platforms=platforms,
                      turrets=turrets, enemies=enemies, lava_pits=lava_pits, flag_col=191,
                      checkpoint_fracs=(0.15, 0.30, 0.45, 0.60, 0.75, 0.90),
                      trampoline_fracs=(0.20, 0.38, 0.56, 0.72, 0.88))
    out = [list(r) for r in rows]
    for c in range(4, w - 4, 4):
        if out[9][c] == '.': out[9][c] = 'o'
    for (s, e) in gaps:
        for c in range(s, e):
            if out[8][c] == '.': out[8][c] = 'o'
    for (c, y) in platforms:
        if out[11 - (y + 1)][c] == '.': out[11 - (y + 1)][c] = 'o'
    for (s, e, h) in ledges:
        for c in range(s, e):
            if out[11 - (2 + h)][c] == '.': out[11 - (2 + h)][c] = 'o'
    return [''.join(r) for r in out]


ADVENTURE = make_adventure()


def validate(levels):
    errs = []
    for i, rows in enumerate(levels):
        if len(rows) != HEIGHT:
            errs.append('L%d row count %d' % (i + 1, len(rows)))
        w = len(rows[0])
        if any(len(r) != w for r in rows):
            errs.append('L%d ragged width' % (i + 1))
        if any(ch not in VALID for r in rows for ch in r):
            errs.append('L%d bad char' % (i + 1))
        if not any('F' in r for r in rows):
            errs.append('L%d missing flag' % (i + 1))
        if not any('#' in r for r in rows):
            errs.append('L%d missing ground' % (i + 1))
        # 地面障碍（炮台/小怪/尖刺）应站在地面或台阶上
        for y, ch in ((9, 'T'), (9, 'E'), (9, '^')):
            for x, c in enumerate(rows[y]):
                if c == ch and rows[10][x] not in '#L=':
                    errs.append('L%d (%d,%d) %s has no support' % (i + 1, x, 11 - y, ch))
        # 熔岩必须位于地下（y=0,1）
        if any('L' in r for r in rows[:10]):
            errs.append('L%d has lava above ground' % (i + 1))
    return errs


def emit_csharp(levels):
    lines = []
    lines.append('// 由 level-generator.py 自动生成。')
    lines.append('public static class LevelData')
    lines.append('{')
    lines.append('    public const int PPU = 16;')
    lines.append('    public const float TileSize = 1f;')
    lines.append('    public const char Ground = \'#\';')
    lines.append('    public const char Platform = \'=\';')
    lines.append('    public const char Spike = \'^\';')
    lines.append('    public const char Coin = \'o\';')
    lines.append('    public const char Flag = \'F\';')
    lines.append('    public const char Turret = \'T\';')
    lines.append('    public const char Lava = \'L\';')
    lines.append('    public const char Enemy = \'E\';')
    lines.append('    public const char Checkpoint = \'C\';')
    lines.append('    public const char Trampoline = \'B\';')
    lines.append('    public const char Empty = \'.\';')
    lines.append('')
    for i, rows in enumerate(levels):
        lines.append('    static readonly string[] _level%d = new string[] {' % (i + 1))
        for r in rows:
            lines.append('        "%s",' % r)
        lines.append('    };')
        lines.append('')
    lines.append('    static readonly string[] _adventure = new string[] {')
    for r in ADVENTURE:
        lines.append('        "%s",' % r)
    lines.append('    };')
    lines.append('')
    lines.append('    public static readonly string[] AdventureLevel = _adventure;')
    lines.append('')
    lines.append('    public static readonly string[][] Levels = new string[][] {')
    for i in range(len(levels)):
        lines.append('        _level%d,' % (i + 1))
    lines.append('    };')
    lines.append('')
    lines.append('    public static int LevelCount { get { return Levels.Length; } }')
    lines.append('}')
    os.makedirs(os.path.dirname(OUT_CS), exist_ok=True)
    with open(OUT_CS, 'w', encoding='utf-8') as f:
        f.write('\n'.join(lines))


def main():
    errs = validate(LEVELS)
    aerrs = validate([ADVENTURE])
    if aerrs: errs += ['ADV ' + e for e in aerrs]
    if errs:
        print('ERRORS:', errs)
    else:
        print('levels OK: %d levels' % len(LEVELS))
    emit_csharp(LEVELS)
    # 文本预览（自上而下）
    with open(OUT_TXT, 'w', encoding='utf-8') as f:
        for i, rows in enumerate(LEVELS):
            f.write('==== 关卡 %d (width=%d) ====\n' % (i + 1, len(rows[0])))
            for r in rows:
                f.write(r + '\n')
            f.write('\n')
        f.write('==== 冒险长图 (width=%d) ====\n' % len(ADVENTURE[0]))
        for r in ADVENTURE:
            f.write(r + '\n')
    print('wrote LevelData.cs and level-preview.txt')


if __name__ == '__main__':
    main()
