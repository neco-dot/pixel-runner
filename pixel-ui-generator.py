# -*- coding: utf-8 -*-
"""
用 Fusion Pixel 12px 中文像素字体（OFL-1.1）烘焙游戏 UI 文字贴图：
  - HUD：关卡、金币数量（按每一关、每个金币数预烘焙）、操作提示
  - 大号提示：过关！ / 恭喜！通关全部关卡！ / 失败！重新开始...
输出：Assets/Resources/Art/ui_*.bytes + ui-font-preview.png
阈值化 + 最近邻缩放，边缘保持硬像素；运行时由 PixelUI.cs 读取 GUI.DrawTexture。
"""
import os, io, math, importlib.util, string
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = os.path.dirname(os.path.abspath(__file__))
PROJ = os.path.join(ROOT, 'UnityProject')
ART_OUT = os.path.join(PROJ, 'Assets', 'Resources', 'Art')
FONT_PATH = os.path.join(ROOT, 'asset-pack', 'fonts', 'fusion-pixel-12px-proportional-zh_hans.ttf')
OUTLINE = (34, 32, 52)
WHITE = (255, 255, 255)

FONT = ImageFont.truetype(FONT_PATH, 12)
TITLE_FONT = ImageFont.truetype(FONT_PATH, 24)

# 键位贴图名 = "ui_key_" + KeyCode.ToString()，需与 KeyBindings.cs 的 AllowedKeys 完全对应
KEY_LABELS = {}
for ch in string.ascii_uppercase:
    KEY_LABELS[ch] = ch
for d in '0123456789':
    KEY_LABELS['Alpha' + d] = d
KEY_LABELS.update({
    'UpArrow': '上', 'DownArrow': '下', 'LeftArrow': '左', 'RightArrow': '右',
    'Space': '空格', 'Return': '回车', 'KeypadEnter': '回车', 'Tab': 'Tab',
    'LeftShift': '左Shift', 'RightShift': '右Shift',
    'LeftControl': '左Ctrl', 'RightControl': '右Ctrl',
    'LeftAlt': '左Alt', 'RightAlt': '右Alt', 'Backspace': '退格',
    'Minus': '-', 'Equals': '=', 'LeftBracket': '[', 'RightBracket': ']',
    'Semicolon': ';', 'Quote': "'", 'Comma': ',', 'Period': '.', 'Slash': '/', 'BackQuote': '`',
})


def render_text(text, fill, outline=OUTLINE, stroke=1, pad=4, font=None):
    """把文字渲染成硬边像素 RGBA 贴图（带深色描边）。"""
    font = font or FONT
    bbox = font.getbbox(text)
    w = max(1, bbox[2] - bbox[0])
    h = max(1, bbox[3] - bbox[1])
    mask = Image.new('L', (w + pad * 2, h + pad * 2), 0)
    d = ImageDraw.Draw(mask)
    d.text((pad - bbox[0], pad - bbox[1]), text, font=font, fill=255)
    # 阈值化：把灰度抗锯齿变成硬像素（Fusion Pixel 在 12px 下本就是对像素网格）
    mask = mask.point(lambda v: 255 if v >= 96 else 0)

    outline_mask = mask.filter(ImageFilter.MaxFilter(2 * stroke + 1)) if stroke > 0 else None
    img = Image.new('RGBA', mask.size, (0, 0, 0, 0))
    if outline_mask is not None:
        img.paste(Image.new('RGBA', mask.size, outline + (255,)), (0, 0), outline_mask)
    img.paste(Image.new('RGBA', mask.size, fill + (255,)), (0, 0), mask)

    bb = img.getbbox()
    return img.crop(bb) if bb else img


def make_touch_button(label, size=64):
    """64x64 像素风半透明虚拟按键（WebGL 触屏用）。"""
    img = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    # 像素切角方块：外圈亮色描边 + 深色内底
    layers = [(0, (246, 232, 198, 255)), (3, (111, 62, 67, 255)), (6, (30, 38, 58, 220))]
    for inset, color in layers:
        cut = 7
        x0, y0, x1, y1 = inset, inset, size - 1 - inset, size - 1 - inset
        d.polygon([(x0 + cut, y0), (x1 - cut, y0), (x1, y0 + cut), (x1, y1 - cut),
                   (x1 - cut, y1), (x0 + cut, y1), (x0, y1 - cut), (x0, y0 + cut)], fill=color)
    txt = render_text(label, (255, 255, 255), stroke=0)
    txt = txt.resize((txt.width * 2, txt.height * 2), Image.NEAREST)
    img.alpha_composite(txt, ((size - txt.width) // 2, (size - txt.height) // 2))
    return img


def save_bytes(name, img):
    buf = io.BytesIO()
    img.save(buf, 'PNG')
    with open(os.path.join(ART_OUT, name + '.bytes'), 'wb') as f:
        f.write(buf.getvalue())


def load_coin_totals():
    spec = importlib.util.spec_from_file_location('level_generator', os.path.join(ROOT, 'level-generator.py'))
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return [sum(row.count('o') for row in lv) for lv in mod.LEVELS], sum(row.count('o') for row in mod.ADVENTURE)


def main():
    os.makedirs(ART_OUT, exist_ok=True)
    # 清理旧的 UI 文字贴图
    for fn in os.listdir(ART_OUT):
        if fn.startswith('ui_') and fn.endswith('.bytes'):
            os.remove(os.path.join(ART_OUT, fn))

    totals, adv_total = load_coin_totals()
    print('coin totals per level:', totals)
    print('adventure coin total:', adv_total)

    generated = {}

    # ---- HUD ----
    for i in range(len(totals)):
        name = 'ui_hud_level_%d' % i
        generated[name] = render_text('第 %d / %d 关' % (i + 1, len(totals)), WHITE)
        save_bytes(name, generated[name])
    generated['ui_hud_controls'] = render_text('操作：A/D 左右移动，空格 跳跃（可二段跳）', WHITE)
    save_bytes('ui_hud_controls', generated['ui_hud_controls'])
    generated['ui_hud_controls_touch'] = render_text('操作：左下 左/右 移动 · 右下 跳 跳跃（可二段跳）', WHITE)
    save_bytes('ui_hud_controls_touch', generated['ui_hud_controls_touch'])

    for li, total in enumerate(totals):
        for n in range(total + 1):
            name = 'ui_hud_coins_%d_%d' % (li, n)
            img = render_text('金币 %d / %d' % (n, total), WHITE)
            generated[name] = img
            save_bytes(name, img)
            for p in (1, 2):
                pn = 'ui_hud_p%d_coins_%d_%d' % (p, li, n)
                pimg = render_text('P%d 金币 %d / %d' % (p, n, total), WHITE)
                generated[pn] = pimg
                save_bytes(pn, pimg)
    generated['ui_hud_adventure'] = render_text('长图冒险', WHITE)
    save_bytes('ui_hud_adventure', generated['ui_hud_adventure'])
    for n in range(adv_total + 1):
        nm = 'ui_hud_adv_coins_%d' % n
        img = render_text('金币 %d / %d' % (n, adv_total), WHITE)
        generated[nm] = img
        save_bytes(nm, img)
    generated['ui_hud_custom'] = render_text('自定义地图', (124, 255, 138))
    save_bytes('ui_hud_custom', generated['ui_hud_custom'])
    for n in range(401):
        nm = 'ui_hud_custom_coins_%d' % n
        img = render_text('金币 %d' % n, WHITE)
        generated[nm] = img
        save_bytes(nm, img)

    # ---- 动态操作提示用标签 ----
    for nm, txt in (('ui_hud_move', '移动'), ('ui_hud_jump', '跳跃（可二段跳）')):
        generated[nm] = render_text(txt, WHITE)
        save_bytes(nm, generated[nm])

    # ---- 大号提示 ----
    big = {
        'ui_overlay_clear': ('过关！', (124, 255, 138)),
        'ui_overlay_complete': ('恭喜！通关全部关卡！', (255, 225, 74)),
        'ui_overlay_fail': ('失败！重新开始...', (255, 107, 107)),
        'ui_overlay_p1_win': ('P1 获胜！', (124, 255, 138)),
        'ui_overlay_p2_win': ('P2 获胜！', (255, 180, 90)),
        'ui_overlay_champion_p1': ('P1 总冠军！', (255, 225, 74)),
        'ui_overlay_champion_p2': ('P2 总冠军！', (255, 180, 90)),
        'ui_overlay_draw': ('平局！', (255, 225, 74)),
        'ui_overlay_return_tip': ('按 Enter / 空格 返回主菜单', WHITE),
        'ui_overlay_adventure_clear': ('冒险通关！', (255, 225, 74)),
        'ui_overlay_custom_clear': ('自定义地图通关！', (255, 225, 74)),
    }
    for name, (text, fill) in big.items():
        img = render_text(text, fill, stroke=1)
        generated[name] = img
        save_bytes(name, img)

    # ---- 主菜单 / 自定义键位界面 ----
    generated['ui_menu_title'] = render_text('素跑', (124, 255, 138), stroke=2, font=TITLE_FONT)
    save_bytes('ui_menu_title', generated['ui_menu_title'])
    generated['ui_menu_sub'] = render_text('PIXEL RUNNER · 6 LEVELS · 2P', (255, 225, 74))
    save_bytes('ui_menu_sub', generated['ui_menu_sub'])
    generated['ui_menu_tip'] = render_text('上下键选择 · Enter/空格 确认 · 也可点击', WHITE)
    save_bytes('ui_menu_tip', generated['ui_menu_tip'])

    menu_opts = [('ui_menu_1p', '1P 单人闯关'), ('ui_menu_2p', '2P 双人对战'), ('ui_menu_adv', '长图冒险'),
                 ('ui_menu_online', '联机对战'), ('ui_menu_custom', '自定义地图'),
                 ('ui_menu_keys', '自定义键位'), ('ui_menu_display', '显示设置'),
                 ('ui_menu_cheats', '作弊选项')]
    for base, text in menu_opts:
        for suffix, col in (('', (246, 232, 198)), ('_sel', (255, 225, 74))):
            img = render_text(text, col)
            generated[base + suffix] = img
            save_bytes(base + suffix, img)

    generated['ui_keymenu_title'] = render_text('自定义键位', (124, 255, 138), stroke=2)
    save_bytes('ui_keymenu_title', generated['ui_keymenu_title'])
    generated['ui_keymenu_tip'] = render_text('上下键选择 · Enter/空格 改键 · R 恢复默认 · Esc 返回', WHITE)
    save_bytes('ui_keymenu_tip', generated['ui_keymenu_tip'])
    generated['ui_keymenu_capture'] = render_text('请按下新按键…（Esc 取消）', (255, 225, 74))
    save_bytes('ui_keymenu_capture', generated['ui_keymenu_capture'])

    row_texts = ['P1 左移', 'P1 右移', 'P1 跳跃', 'P2 左移', 'P2 右移', 'P2 跳跃']
    for i, text in enumerate(row_texts):
        for suffix, col in (('', (246, 232, 198)), ('_sel', (255, 225, 74))):
            nm = 'ui_keyrow_%d%s' % (i, suffix)
            img = render_text(text, col)
            generated[nm] = img
            save_bytes(nm, img)
    for nm, text in (('ui_btn_reset', '恢复默认'), ('ui_btn_back', '返回主菜单')):
        generated[nm] = render_text(text, WHITE)
        save_bytes(nm, generated[nm])

    for code, label in KEY_LABELS.items():
        nm = 'ui_key_' + code
        img = render_text(label, WHITE)
        generated[nm] = img
        save_bytes(nm, img)

    # ---- 暂停菜单 ----
    generated['ui_pause_title'] = render_text('已暂停', (255, 225, 74), stroke=2)
    save_bytes('ui_pause_title', generated['ui_pause_title'])
    generated['ui_pause_tip'] = render_text('Esc 继续 · 上下键选择 · Enter 确认 · 也可点击', WHITE)
    save_bytes('ui_pause_tip', generated['ui_pause_tip'])
    for base, text in (('ui_pause_resume', '继续游戏'), ('ui_pause_menu', '回到主菜单')):
        for suffix, col in (('', (246, 232, 198)), ('_sel', (255, 225, 74))):
            nm = base + suffix
            generated[nm] = render_text(text, col)
            save_bytes(nm, generated[nm])

    # ---- 显示设置 ----
    generated['ui_display_title'] = render_text('显示设置', (124, 255, 138), stroke=2)
    save_bytes('ui_display_title', generated['ui_display_title'])
    generated['ui_display_tip'] = render_text('上下键选择 · Enter/空格 切换 · Esc 返回', WHITE)
    save_bytes('ui_display_tip', generated['ui_display_tip'])
    generated['ui_display_web_tip'] = render_text('网页版请使用右上角「全屏」按钮', (255, 225, 74))
    save_bytes('ui_display_web_tip', generated['ui_display_web_tip'])
    for base, text in (('ui_display_full', '窗口模式：全屏'), ('ui_display_window', '窗口模式：窗口')):
        for suffix, col in (('', (246, 232, 198)), ('_sel', (255, 225, 74))):
            nm = base + suffix
            generated[nm] = render_text(text, col)
            save_bytes(nm, generated[nm])
    for idx, res in enumerate(('1920x1080', '1600x900', '1280x720', '960x540')):
        for suffix, col in (('', (246, 232, 198)), ('_sel', (255, 225, 74))):
            nm = 'ui_display_res_%d%s' % (idx, suffix)
            generated[nm] = render_text('分辨率：' + res, col)
            save_bytes(nm, generated[nm])
    for suffix, col in (('', (246, 232, 198)), ('_sel', (255, 225, 74))):
        nm = 'ui_display_back' + suffix
        generated[nm] = render_text('返回主菜单', col)
        save_bytes(nm, generated[nm])

    # ---- 自定义地图导入 / 编辑器入口 ----
    generated['ui_custom_title'] = render_text('自定义地图', (124, 255, 138), stroke=2)
    save_bytes('ui_custom_title', generated['ui_custom_title'])
    generated['ui_custom_tip'] = render_text('粘贴地图文本，或地图集 JSON（编辑器导出/复制）', WHITE)
    save_bytes('ui_custom_tip', generated['ui_custom_tip'])
    generated['ui_custom_help'] = render_text('网页地图编辑器：新建地图集、给地图命名并导出分享', (255, 225, 74))
    save_bytes('ui_custom_help', generated['ui_custom_help'])
    generated['ui_custom_help2'] = render_text('11 行地图字符 # = ^ o F . T L E C B；Ctrl+Enter 开始', WHITE)
    save_bytes('ui_custom_help2', generated['ui_custom_help2'])
    for base, text in (('ui_custom_start', '开始游戏'), ('ui_custom_copy', '复制地图'),
                       ('ui_custom_back', '返回主菜单'), ('ui_custom_clear', '清空')):
        for suffix, col in (('', (246, 232, 198)), ('_sel', (255, 225, 74))):
            nm = base + suffix
            generated[nm] = render_text(text, col)
            save_bytes(nm, generated[nm])
    generated['ui_custom_ok'] = render_text('地图已加载，准备开始！', (124, 255, 138))
    save_bytes('ui_custom_ok', generated['ui_custom_ok'])
    custom_errors = {
        'empty': '请先粘贴地图文本（11 行）',
        'rows': '地图必须是 11 行（800×450 像素画布）',
        'width': '地图宽度需在 20～240 列之间',
        'chars': '包含不支持的字符（可用 # = ^ o F . T L E C B）',
        'goal': '地图里至少要有一个终点木门 F',
        'ground': '地图里至少要有一段地面 #',
        'set': '地图集 JSON 无效，或其中某张地图不符合 11 行规则',
    }
    for key, text in custom_errors.items():
        nm = 'ui_custom_err_' + key
        generated[nm] = render_text(text, (255, 107, 107))
        save_bytes(nm, generated[nm])
    generated['ui_custom_copied'] = render_text('地图文本已复制到剪贴板', (124, 255, 138))
    save_bytes('ui_custom_copied', generated['ui_custom_copied'])

    # ---- 联机对战大厅 ----
    generated['ui_online_title'] = render_text('联机对战', (124, 255, 138), stroke=2)
    save_bytes('ui_online_title', generated['ui_online_title'])
    generated['ui_online_tip'] = render_text('同一房间号即可跨设备联机 · P1: A/D/空格 · P2: 方向键', WHITE)
    save_bytes('ui_online_tip', generated['ui_online_tip'])
    for base, text in (('ui_online_host', '创建房间（我做房主）'),
                       ('ui_online_join', '加入房间（我做客人）'),
                       ('ui_online_back', '返回主菜单')):
        for suffix, col in (('', (246, 232, 198)), ('_sel', (255, 225, 74))):
            nm = base + suffix
            generated[nm] = render_text(text, col)
            save_bytes(nm, generated[nm])
    for nm, text, col in (
        ('ui_online_code_label', '房间号（把它告诉朋友）：', (255, 225, 74)),
        ('ui_online_join_label', '输入 4 位房间号后按 Enter：', (255, 225, 74)),
        ('ui_online_input_tip', '点击下方键盘输入房间号（也可直接用键盘）', WHITE),
        ('ui_online_connecting', '正在连接联机服务器…', WHITE),
        ('ui_online_wait', '房间已创建，等待朋友加入…', (255, 225, 74)),
        ('ui_online_ready', '对手已加入，马上开始！', (124, 255, 138)),
        ('ui_online_wait_host', '已进入房间，等待房主开始…', (255, 225, 74)),
        ('ui_online_busy', '该房间已有其他玩家，请换个房间号', (255, 107, 107)),
        ('ui_online_failed', '连接失败：请检查网络后重试', (255, 107, 107)),
        ('ui_online_left', '对手已断开连接，联机结束', (255, 107, 107)),
    ):
        generated[nm] = render_text(text, col)
        save_bytes(nm, generated[nm])
    for base, text in (('ui_online_connect', '连接'), ('ui_online_cancel', '取消')):
        for suffix, col in (('', (246, 232, 198)), ('_sel', (255, 225, 74))):
            nm = base + suffix
            generated[nm] = render_text(text, col)
            save_bytes(nm, generated[nm])
    generated['ui_online_backspace'] = render_text('退格', (246, 232, 198))
    save_bytes('ui_online_backspace', generated['ui_online_backspace'])

    # ---- 作弊 / 辅助选项 ----
    generated['ui_cheat_title'] = render_text('作弊选项', (255, 225, 74), stroke=2)
    save_bytes('ui_cheat_title', generated['ui_cheat_title'])
    generated['ui_cheat_tip'] = render_text('上下选择 · Enter 切换 · Esc 返回', WHITE)
    save_bytes('ui_cheat_tip', generated['ui_cheat_tip'])
    for nm, text in (('ui_cheat_kill', '踩怪会消灭小怪'), ('ui_cheat_jumps', '无限空中跳'),
                     ('ui_cheat_hide', '联机隐藏对手'), ('ui_cheat_back', '返回主菜单')):
        generated[nm] = render_text(text, (246, 232, 198))
        save_bytes(nm, generated[nm])
    generated['ui_cheat_on'] = render_text('开', (124, 255, 138))
    save_bytes('ui_cheat_on', generated['ui_cheat_on'])
    generated['ui_cheat_off'] = render_text('关', (255, 107, 107))
    save_bytes('ui_cheat_off', generated['ui_cheat_off'])

    # ---- 触屏虚拟按键（WebGL 手机版显示） ----
    for name, label in (('ui_touch_left', '左'), ('ui_touch_right', '右'), ('ui_touch_jump', '跳')):
        img = make_touch_button(label)
        generated[name] = img
        save_bytes(name, img)

    # ---- 预览图 ----
    W, H = 760, 540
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
    bx = 40
    for nm in ('ui_touch_left', 'ui_touch_right', 'ui_touch_jump'):
        put(generated[nm], bx, y + 6, 2)
        bx += 150

    prev.save(os.path.join(ROOT, 'ui-font-preview.png'))
    print('generated %d UI textures + ui-font-preview.png' % len(generated))


if __name__ == '__main__':
    main()
