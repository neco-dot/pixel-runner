# 像素闯关跑酷（Pixel Runner）

一个用 **Unity（2022.3.62f3c1 LTS）** 制作的**简单 2D 像素闯关跑酷游戏**。
玩家可单人闯关，也可 **2P 双人对战（左右分屏竞速）**；越过尖刺、熔岩、炮台子弹和警戒小怪，收集金币、走到终点木门即可过关，共 6 关，难度递增。

> 美术素材来自用户提供的 **Kenney CC0 像素素材包**（New Platformer Pack 1.1 / Pixel Platformer 1.2），可免费商用、无需署名。

> **GitHub 仓库**：<https://github.com/neco-dot/pixel-runner>  
> **触屏网页版（GitHub Pages，手机/电脑直接玩）**：<https://neco-dot.github.io/pixel-runner/>  
> **Windows / macOS 可执行版下载**：<https://github.com/neco-dot/pixel-runner/releases/latest>

---

## 一、已完成的准备工作

| 项目 | 位置 |
|------|------|
| Unity 编辑器（2022.3.62f3c1） | `D:\Unity\2022.3.62f3c1` |
| Unity Hub | `D:\UnityHub` |
| Unity 项目（源码） | `pixel-runner\UnityProject` |
| 游戏运行素材（PNG 字节，运行时加载） | `pixel-runner\UnityProject\Assets\Resources\Art` |
| 原素材包授权与说明 | `pixel-runner\asset-pack` |
| 素材应用 / UI 字 / 关卡生成脚本 | `pixel-runner\apply-asset-pack.py`、`pixel-runner\pixel-ui-generator.py`、`pixel-runner\level-generator.py` |

> 原始素材包位于 `C:\Users\neco_\Doubao\chats\2026-12-31\new-chat\像素素材`，项目里只挑选了需要的文件并做了派生处理，原包没有改动。

---

## 二、如何运行

### 最快方式：直接玩现成版本
双击 `pixel-runner\Build\PixelRunner.exe`（已构建好的 Windows 版，无需打开 Unity）。

### 触屏网页版（手机 / 电脑浏览器，无需安装）
打开 <https://neco-dot.github.io/pixel-runner/> 。手机建议横屏：左下角是「左 / 右」移动键，右下角是「跳」键；桌面浏览器也可以直接用键盘或鼠标点按钮。开局主菜单可选「1P 单人闯关 / 2P 双人对战 / 自定义键位」。

### macOS 版
从 [Releases](https://github.com/neco-dot/pixel-runner/releases/latest) 下载 `PixelRunner-macOS-Universal.zip`（Intel + Apple Silicon 通用），解压得到 `PixelRunner.app`。
该构建未做 Apple 公证：首次打开若被 Gatekeeper 拦截，请**右键 `PixelRunner.app` → 打开**；或在终端执行 `xattr -dr com.apple.quarantine PixelRunner.app` 后再打开。

### 在 Unity 里运行 / 继续编辑
1. 打开 **Unity Hub**（`D:\UnityHub\Unity Hub.exe`）并登录 Unity 账号。
2. 在 Unity Hub 中添加并打开 `pixel-runner\UnityProject`。
3. 双击打开 `Assets\Scenes\Main.unity`。
4. 点编辑器顶部 **▶ Play** 即可游玩。

> 许可证已在本机激活过；若换机器，需在 Hub 登录账号并激活免费 **Personal** 许可证。

---

## 三、玩法与操作

- **默认 P1 键位**：`A` / `D` 左右移动，`空格` 跳跃；单人模式也可鼠标左键跳跃；支持**二段跳**（空中可再跳一次）。
- **默认 P2 键位**：`←` / `→` 左右移动，`↑` 跳跃（2P 需键盘；WebGL 触屏按钮仅用于单人）。
- **触屏（WebGL 单人）**：左下角「左 / 右」按钮移动，右下角「跳」按钮跳跃（支持多指同时操作）。
- **自定义键位**：主菜单 →「自定义键位」。上下键选择动作 → `Enter` / 空格 进入改键 → 按下新按键；`R` 恢复默认；`Esc` 返回。支持 61 个常用键（字母、数字、方向键、空格、回车、Shift/Ctrl/Alt、标点等），若新键与别的动作冲突会自动交换；键位自动保存到本机。
- **2P 规则**：左右分屏竞速，P1 在左半屏、P2 在右半屏；**先走到木门者赢下本关**，各自吃自己的金币；倒下 1 秒后在起点复活继续追；6 关后胜场多者获得总冠军，胜场相同显示「平局！」。
- **尖刺**：碰到即失败，本关重新开始。
- **沟壑**：掉下去即失败。
- **地图边界**：每关左右两端有实体边墙，走不出地图；想返回掉头走即可。
- **金币**：收集并计入 HUD。
- **木门**：走到木门即过关，木门会播放「关 → 半开 → 全开」开门动画，然后进入下一关；通过第 6 关显示通关提示。
- **炮台**：玩家进入射程后会按间隔发射子弹；碰到炮台或子弹都会失败，可跳过子弹或炮台。
- **熔岩**：熔岩只出现在**地下熔岩坑**（沟壑底部），只播放原地冒泡动画（不横向流动）；碰到或掉进去即失败，地表不再摆熔岩块。
- **巡逻小怪**：在出生点左右来回巡逻，碰到即失败，可以跳过去。
- **受击表现**：碰到尖刺、熔岩、炮台、子弹或小怪时，主角会切成素材包里的皱眉吃痛受击帧，短暂停顿后重开本关。
- **关卡与主题**：共 6 关，依次为「入门」「浮空平台」「尖刺之路」「熔岩初现」「炮塔走廊」「熔岩要塞」，天空按 白天蓝 → 森林绿 → 黄昏橙 循环，并且**每关首次进入时用素材包天空瓦片随机拼出一张背景**（云/山/树剪影布局每局不同）；通过第 6 关显示通关提示。

---

## 四、文件结构

```
pixel-runner/
├── UnityProject/                     # 用 Unity Hub 打开这个文件夹
│   ├── Assets/
│   │   ├── Scenes/Main.unity         # 唯一场景（启动时由代码构建一切）
│   │   ├── Editor/
│   │   │   └── BuildTargets.cs        # 菜单 / 命令行构建 Windows、macOS、WebGL
│   │   ├── Scripts/
│   │   │   ├── GameManager.cs        # 启动引导、关卡切换、主题/背景、UI、胜负判定
│   │   │   ├── PlayerController.cs   # A/D 移动 + 跳跃 + 待机/走路/跳跃动画
│   │   │   ├── KeyBindings.cs         # 6 个动作的可自定义键位（PlayerPrefs 持久化）
│   │   │   ├── LevelBuilder.cs       # 从 ASCII 地图构建地面/平台/障碍/门/装饰
│   │   │   ├── Obstacles.cs          # 炮台、子弹、巡逻小怪、熔岩动画
│   │   │   ├── BackgroundGenerator.cs # 运行时用 16 张天空瓦片随机拼 140×12 格背景
│   │   │   ├── TouchControls.cs       # WebGL 触屏虚拟按键（左下 左/右，右下 跳）
│   │   │   ├── LevelData.cs          # 6 个关卡的地图数据（自动生成）
│   │   │   ├── PixelArt.cs           # 从 Resources/Art 加载 PNG 生成精灵
│   │   │   ├── PixelUI.cs            # 像素风 UI 文字贴图加载
│   │   │   ├── CameraFollow.cs       # 平滑跟随
│   │   │   └── Markers.cs            # 尖刺/金币/终点 标记与金币旋转动画
│   │   └── Resources/Art/            # 运行素材（*.bytes 是原样 PNG 字节）
│   ├── Packages/manifest.json
│   └── ProjectSettings/ProjectVersion.txt
├── asset-pack/                       # Kenney 素材说明 + CC0 许可、Fusion Pixel 字体与 OFL 许可、素材来源清单
├── docs/                              # GitHub Pages 发布目录（自响应 WebGL 页面 + Build/webgl.*）
├── Build/                             # 验证通过的 Windows 独立版（PixelRunner.exe）
├── apply-asset-pack.py               # 把提供的素材包应用到项目（可重复运行）
├── pixel-ui-generator.py             # 用 Fusion Pixel 12px 字体烘焙 HUD/过关/失败像素字贴图
├── level-generator.py                # 生成关卡地图 + LevelData.cs
├── asset-pack-preview.png            # 场景合成预览图
├── ui-font-preview.png               # 像素风 UI 字样预览
├── bg-themes-preview.png             # 三套天空背景（固定种子样例）缩略图
├── new-obstacles-preview.png         # 炮台/熔岩/小怪/子弹贴图预览
├── hit-frames-preview.png            # 五种配色的主角受击帧预览
├── level-maps-overview.png           # 6 关地图总览（由 render-map-overview.py 生成）
├── render-map-overview.py            # 把 LevelData.cs 渲染成地图总览图
├── level-preview.txt                 # 关卡 ASCII 预览
└── README.md
```

---

## 五、素材来源与授权

### 实际运行素材（来自用户提供的 Kenney 素材包）
- **主角**：Kenney《New Platformer Pack 1.1》绿色角色 —— `站立` / `走路 a,b` / `跳跃` / `受击` 帧。
- **金币、尖刺、炮台、熔岩、小怪、木门、松树、草丛、红蘑菇、仙人掌**：Kenney《Pixel Platformer 1.2》。
- **炮台子弹**：沿用素材包暖色配色的原创 12×12 像素火球。
- **天空背景**：`白天蓝` / `森林绿` / `黄昏橙` 三套共 16 张 24×24 天空瓦片，运行时随机拼成 140×12 格宽幅背景。
- **地面 / 平台**：用素材包里的 `小台阶.png` 与同套配色派生的可平铺瓦片。
- **UI 像素字（HUD / 过关 / 失败）**：用 **Fusion Pixel Font 12px 简体中文**（OFL-1.1）预烘焙成像素字贴图，不依赖系统字体。
- 授权：**CC0 1.0 Universal**（个人/商用均可，无需署名）。许可证文件见 `asset-pack\LICENSE-Kenney.txt`，逐项来源见 `asset-pack\ASSET-SOURCES.md`。

### 为什么能保证像素清晰
运行素材以 `*.bytes` 保存原始 PNG 字节，`PixelArt.cs` 运行时用 `Texture2D.LoadImage` 读取并设置 `FilterMode.Point`，绕开导入压缩导致的糊边。

---

## 六、如何自定义

- **改关卡**：编辑 `level-generator.py` 里的 `spikes / gaps / coins / ledges / platforms / turrets / enemies / lava_pits`，重新运行
  `python level-generator.py`（会重写 `LevelData.cs`），然后再运行 `pixel-ui-generator.py`（金币总数变化时同步更新 HUD 贴图）。
- **改素材**：修改 `apply-asset-pack.py` 顶部的 `SRC` 与 `SPRITES` 映射后重新运行；或在 Photoshop/像素编辑器里改 PNG 后覆盖 `Assets\Resources\Art\<name>.bytes`。
  - 换主角配色：把 `SPRITES` 里 `player_idle / player_walk_a / player_walk_b / player_jump` 的 `绿色` 改成 `米色 / 粉色 / 紫色 / 黄色` 后重新运行即可；`character-options.png` 是全部候选预览。
- **改 UI 文案**：编辑 `pixel-ui-generator.py` 里的文字，重新运行（会重写 `Resources\Art\ui_*.bytes`）。
- **改手感**：`PlayerController.cs` 顶部 `moveSpeed`（移动速度）、`jumpForce`（跳跃力）、`gravityScale`（重力，在 Awake 中为 3.0）。
- **重新构建**：Unity 菜单「Pixel Runner」里有 `Build Windows x64` / `Build macOS Universal` / `Build WebGL (touch controls)`；也可命令行调用 `-executeMethod BuildTargets.BuildMac` 等。

---

## 七、常见问题

- **打开项目报缺包 / 卡在导入**：首次需要联网解析 `Packages`，等待即可。
- **中文显示为方块**：现在 UI 全部是烘焙好的像素字贴图，不依赖系统字体；若文字缺失，重新运行 `pixel-ui-generator.py` 即可恢复。
- **运行时报找不到素材**：确认 `Assets\Resources\Art\*.bytes` 存在，重新运行 `apply-asset-pack.py` 即可恢复。
- **macOS 提示“无法打开 / 来自身份不明的开发者”**：这是未公证构建的正常提示。右键 `PixelRunner.app` → 打开；仍不行再执行 `xattr -dr com.apple.quarantine PixelRunner.app`。
- **macOS 版交叉构建说明**：本 Mac 版是在 Windows 上通过 Unity Mac Build Support 构建；已在 zip 中补上主程序与 dylib 的 Unix 可执行权限（755），但本机没有 macOS 实机，未做真机启动测试。
