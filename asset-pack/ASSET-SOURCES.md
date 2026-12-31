# 素材来源清单（ASSET SOURCES）

## 原始素材包

- 用户提供路径：`C:\Users\neco_\Doubao\chats\2026-12-31\new-chat\像素素材`
- 作者 / 来源：**Kenney**（www.kenney.nl）
  - 《New Platformer Pack 1.1》：主角（当前使用绿色款，另有米色/粉色/紫色/黄色可选）的 idle / walk / jump 帧
  - 《Pixel Platformer 1.2》：金币、尖刺、木门、平台部件、场景装饰、天空背景
- 许可证：**Creative Commons Zero (CC0 1.0 Universal)** —— 可个人/教学/商用，可修改，无需署名。
- 原始许可文本：`LICENSE-Kenney.txt`；原始素材包说明：`README-Kenney-素材包.md`。

## 实际进入游戏的素材映射

| 游戏内名称 | 来源文件（相对素材包） | 说明 |
|---|---|---|
| `player_idle` | `小人\站立\绿色_idle.png` | 站立 |
| `player_walk_a` / `player_walk_b` | `小人\走路\绿色_walk_a.png` / `...walk_b.png` | 走路两帧循环 |
| `player_jump` | `小人\跳跃\绿色_jump.png` | 跳跃 |
| `player_hit` | `小人\受击\绿色_hit.png` | 受击（皱眉吃痛，失败暂停时显示） |
| `coin0` / `coin1` | `金币\金币_正面.png` / `金币\金币_侧面（旋转帧）.png` | 金币旋转两帧 |
| `spike` | `障碍\尖刺.png` | 尖刺障碍 |
| `turret_0` / `turret_1` | `障碍\炮台_帧1.png` / `炮台_帧2.png` | 炮台待机 / 开火帧 |
| `lava_0..3` | 以 `障碍\熔岩_块A.png` 为底派生 | 清除原来的流动高光，改为原位泡泡四帧循环（只冒泡、不横向移动） |
| `enemy_0` / `enemy_1` | `障碍\敌人\小怪_帧1.png` / `小怪_帧2.png` | 巡逻小怪两帧动画 |
| `door` / `door_half` / `door_open` | `场景装饰\门.png` / `门_半开.png` / `门_开.png` | 终点木门：关 / 半开 / 全开（三帧开门动画） |
| `tree` | `场景装饰\松树.png` | 装饰（无碰撞） |
| `grass` | `场景装饰\草丛.png` | 装饰（无碰撞） |
| `mushroom` | `场景装饰\红蘑菇.png` | 装饰（无碰撞） |
| `cactus` | `场景装饰\仙人掌.png` | 装饰（无碰撞） |
| `sky_day_base_0..3` / `sky_day_deco_0..3` | `天空\白天蓝\bg_0000..0003` / `bg_0008..0011` | 白天蓝随机背景瓦片（纯色底 / 云山剪影） |
| `sky_forest_base_0..1` / `sky_forest_deco_0..1` | `天空\森林绿\bg_0006,0007` / `bg_0014,0015` | 森林绿随机背景瓦片 |
| `sky_sunset_base_0..1` / `sky_sunset_deco_0..1` | `天空\黄昏橙\bg_0004,0005` / `bg_0012,0013` | 黄昏橙随机背景瓦片 |

## 本项目派生内容（基于同套素材）

| 资源 | 制作方式 |
|---|---|
| `tile_ground` | 取 `小台阶.png` 的顶面 5 行 + 用素材包配色（棕/橙）绘制土层 |
| `tile_platform` | 取 `小台阶.png` 的顶面 + 同套木色砖块（可横向平铺） |
| 随机背景 | `BackgroundGenerator.cs` 在运行时用 `System.Random` 选瓦片，拼成 140×12 格宽幅背景；每关首次进入随机一次，重试保持同一张 |
| `projectile` | 原创 12×12 像素火球，使用素材包暖色（暗棕/亮黄/橙/红）绘制，供炮台子弹使用 |

## 未使用的原包内容

本版本已接入：炮台、熔岩、小怪。原包中还有备选经典像素小人、其它敌人（机器人/蝙蝠/火箭怪/方块怪等）、移动平台、木桥、梯子、爱心、宝石、钥匙、剑等，后续可继续扩展。

---

## UI 像素字体

- 字体：**Fusion Pixel Font（缝合像素字体）12px proportional zh_hans**，版本 2026.11.10
- 作者 / 来源：TakWolf，<https://github.com/TakWolf/fusion-pixel-font>（发布于 2026-11-10 的 release）
- 许可证：**SIL Open Font License 1.1（OFL-1.1）**，允许免费商用、修改与再分发；许可全文见 `fonts/OFL.txt` 及 `fonts/LICENSES/`。
- 使用方式：仅用作烘焙游戏 HUD 与「过关 / 通关 / 失败」像素字贴图（`pixel-ui-generator.py`），游戏运行时不再依赖系统字体。
