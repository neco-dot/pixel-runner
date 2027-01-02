# 素跑（Pixel Runner）

一个用 **Unity（2022.3.62f3c1 LTS）** 制作的 **2D 像素闯关跑酷游戏**。
支持单人闯关、2P 本地分屏对战、长图冒险、**跨设备联机对战（房间号）**、存档点、暂停菜单、显示设置以及**自定义地图**。越过尖刺、熔岩、炮台子弹和巡逻小怪，收集金币、走到终点木门即可过关；主线共 6 关，难度递增。

> 美术素材来自用户提供的 **Kenney CC0 像素素材包**（New Platformer Pack 1.1 / Pixel Platformer 1.2），可免费商用、无需署名。

> **GitHub 仓库**：<https://github.com/neco-dot/pixel-runner>  
> **网页版（GitHub Pages，手机/电脑直接玩）**：<https://neco-dot.github.io/pixel-runner/>  
> **网页地图编辑器**：<https://neco-dot.github.io/pixel-runner/editor.html>  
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
打开 <https://neco-dot.github.io/pixel-runner/> 。手机建议横屏：左下角是「左 / 右」移动键，右下角是「跳」键；桌面浏览器也可以直接用键盘或鼠标点按钮。主菜单有 8 项：`1P 单人闯关` / `2P 双人对战` / `长图冒险` / `联机对战` / `自定义地图` / `自定义键位` / `显示设置` / `作弊选项`。

> WebGL 引擎使用 **Brotli 压缩 + JS 解压回退**，首次加载需下载约 3.5 MB 引擎文件（此前约 14.7 MB）。如果网络较慢，加载条可能长时间停在 90%；页面加载 15 秒后会显示说明，45 秒后会提供「重新加载」按钮。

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

- **默认 P1 键位**：`A` / `D` 左右移动，`空格` 跳跃；单人模式也可鼠标左键跳跃；支持**二段跳**（空中总共只能再跳一次）。
- **默认 P2 键位**：`←` / `→` 左右移动，`↑` 跳跃（2P 需键盘；WebGL 触屏按钮仅用于单人）。
- **触屏（WebGL 单人）**：左下角「左 / 右」按钮移动，右下角「跳」按钮跳跃（支持多指同时操作）。
- **自定义键位**：主菜单 →「自定义键位」。上下键选择动作 → `Enter` / 空格 进入改键 → 按下新按键；`R` 恢复默认；`Esc` 返回。支持 61 个常用键（字母、数字、方向键、空格、回车、Shift/Ctrl/Alt、标点等），若新键与别的动作冲突会自动交换；键位自动保存到本机。
- **2P 规则**：左右分屏竞速，P1 在左半屏、P2 在右半屏；**先走到木门者赢下本关**，各自吃自己的金币；倒下 1 秒后在最近的存档点（没有则起点）复活继续追；6 关后胜场多者获得总冠军，胜场相同显示「平局！」。
- **联机对战**：主菜单 →「联机对战」。一位玩家选「创建房间（我做房主）」，把显示出来的 **4 位房间号**告诉朋友；朋友选「加入房间（我做客人）」，用屏幕键盘或物理键盘输入房间号即可。双方设备都需联网；网页版可开两个浏览器标签页 / 两台设备，Windows 与 macOS 版也可使用相同房间号跨平台联机。房主用 P1 默认键位（`A`/`D`/`空格`），客人用 P2 默认键位（方向键）。**双方各跑各的 6 关**：只有开始、最终通关（6 关全部完成）与总用时通过中继同步；双方都通关后按总用时短者获胜，用时相同显示平局。通关较早的一方可等待对手完成。
- **联机视角与手机操作**：联机时每个客户端都是**全屏单人视角**，相机跟随自己控制的角色（房主看 P1，客人看 P2），HUD 与触屏按钮也只显示本机玩家；本地 2P 对战仍保留左右分屏。网页版加入房间时内置了 32 键屏幕键盘（字母 A–Z 去掉 I/O，数字 2–9，另有退格/连接/取消），手机无需外接键盘；进入对战后左下/右下虚拟按键控制自己的角色。**联机时双方都会显示**：对手是“幽灵位置”——同关卡时显示其移动/跳跃/受击动作，跨关卡时自动隐藏；对手不可碰撞、不可踩头，不参与你的死亡、金币、机关或关卡判定。
- **联机同步范围**：位置只用于显示对手幽灵（约 10Hz），不参与本地物理；按键、金币、死亡、复活和关卡推进仍各自本地判定，因此不会因为对手/房主端的延迟而突然死亡或被迫切关。每个客户端本地判定自己的障碍、死亡（1 秒后在自己最近的存档点复活）、金币和过关；最终仅上报最终通关与总用时，并通过约 0.8 秒一次的心跳检测掉线。
- **联机传输方式（v1.4.0 起）**：网页版双方会优先尝试 **WebRTC 点对点直连**（PeerJS DataChannel，信令服务器 `0.peerjs.com`，房间号映射为固定 PeerJS ID）；点对点建立后，开始、通关、用时和心跳直接在两台设备间传输，不再经过公共 MQTT 中继，也不再依赖房主端的输入/关卡同步。对手幽灵位置（约 10Hz）在 P2P 可用时只走 P2P，不可用时回退 MQTT。无法打洞（严格 NAT、PeerJS 不可用等）或与桌面版联机时会自动回退到公共 MQTT over WebSocket 中继（`broker.emqx.io`），桌面端始终使用 MQTT。两边都保持连接，网页直连成功时同一消息可能走两条通道，协议对重复的通关/心跳做了幂等处理。PeerJS Cloud 与 EMQX 都是第三方公共服务，可能需要网络能访问相应服务；点对点直连仍受双方 NAT/防火墙影响。
- **作弊选项**：主菜单 →「作弊选项」。可切换：`踩怪会消灭小怪`（默认开；关闭后踩小怪仍会弹起，但小怪不会被消灭）、`无限空中跳`（默认关）。设置自动保存；联机时死亡、金币和关卡由本机判定，只有最终通关与总用时用于比较。
- **空气跳修复**：着地检测收紧为“脚底贴地”才算落地，起跳时会清空离地宽限时间；空中最多只能再跳一次，不会再出现离地后连续超多段跳。
- **踩头 / 精准踩踏弹跳**：本地双人对战时，从上方落到对方头上会自动弹起（可连续踩头升天）。踩头判定已放宽到 0.78 格水平距离、0.75 格高度带，并加入跨帧检测；两人出生时相距 0.6 格，原地跳下即可踩到对方。联机时对手是不可碰撞的幽灵占位（同关卡显示），不能踩头。**小怪、子弹、尖刺、熔岩需要精准踩踏**：玩家必须正在下落、从上方接触，并在接触前后按跳跃键（提前 0.3 秒内，或接触后 0.16 秒内）才能弹起；没按或从侧面碰到会失败。小怪和子弹被成功踩中后消除（小怪受作弊选项控制），尖刺和熔岩保留；判定范围已放大。**金币**仍然是从上方踩到就自动弹起并收集，不需要按跳。
- **蹦床 B**：本项目自绘的青绿弹垫像素图（红色包边、金色弹簧、深色支脚）。从上方落到弹垫会以更高的力度弹起并刷新空中跳次数，可连续弹；主线每关自动放置 3 个，长图冒险 5 个，网页地图编辑器与自定义地图也支持图块 `B`。
- **尖刺**：下落并从上方接触时及时按跳可精准踩踏弹起；没按对或从侧面/下方碰到会失败。尖刺保留，判定范围已放大。
- **沟壑**：掉下去即失败。
- **地图边界**：每关左右两端有实体边墙，走不出地图；想返回掉头走即可。
- **金币**：从上方踩到会弹起并收集，计入 HUD。
- **木门**：走到木门即过关，木门会播放「关 → 半开 → 全开」开门动画，然后进入下一关；通过第 6 关显示通关提示。
- **炮台**：玩家进入射程后会按间隔发射子弹；**炮台本体不再有碰撞箱和伤害**。子弹需要下落+及时按跳才能精准踩踏弹起并消除；没按对或从侧面碰到会失败。被炮台锁定时，角色头顶会显示跳动的红色锁定标记。
- **熔岩**：熔岩只出现在**地下熔岩坑**（沟壑底部），只播放原地冒泡动画（不横向流动）；下落并从上方接触时及时按跳可踩踏弹起，否则失败。熔岩保留。
- **巡逻小怪**：在出生点左右来回巡逻；下落并从上方接触时及时按跳可踩踏弹起，默认会消灭小怪（可在作弊选项中关闭消灭），否则遇到会失败。
- **受击表现**：没按对精准踩踏、从侧面碰到尖刺/熔岩/小怪/子弹，或掉出地图底部时，主角会切成素材包里的皱眉吃痛受击帧，短暂停顿后在存档点重生。
- **暂停 / 返回主菜单**：游戏中按 `Esc` 暂停（`Time.timeScale = 0`，炮台不会开火、锁定标记暂时清除），可用上下键或鼠标选择「继续游戏 / 回到主菜单」；再按 `Esc` 继续。暂停期间触屏和跳跃输入被屏蔽，不会积攒跳跃。
- **存档点**：普通关自动放置 2 个，长图冒险放置 6 个；碰到旗子后旗子变绿，之后单人/冒险死亡或双人/联机重生都会回到最近激活的存档点（以列号较大的为准）。存档仅在当前关卡内有效。
- **长图冒险**：主菜单 →「长图冒险」。196 列超长地图、6 个存档点、78 枚金币，包含平台、尖刺、熔岩坑、巡逻小怪、炮台与蹦床；走到终点显示「冒险通关！」。背景会自动横向扩展覆盖整张长图。
- **显示设置**：主菜单 →「显示设置」。可在 `窗口模式：窗口 / 全屏` 与 4 档分辨率（`1920×1080`、`1600×900`、`1280×720`、`960×540`）之间切换，设置保存在本机；网页版请使用页面右上角「全屏」按钮（WebGL 内也会提示）。
- **自定义地图 / 地图集（导入 / 导出）**：
  - 在网页打开 [地图编辑器](https://neco-dot.github.io/pixel-runner/editor.html)，用鼠标/触摸绘制 11 行地图，支持全图块、撤销/重做、调整宽度、示例地图和底层铺地面。
  - 编辑器支持**制作地图集**：在顶部给地图集和当前地图**命名**；侧边栏可切换地图、新增示例地图、复制地图、上下移动顺序、删除地图；可新建/载入/删除多个地图集。编辑内容会自动保存在本机浏览器（localStorage），换设备请用导出或分享。
  - 可**导出当前地图 `.txt`**、**导出地图集 `.json`**，复制地图文本 / 地图集 JSON，复制当前地图或整个地图集的分享链接；可**试玩当前地图**或**按列表顺序试玩整个地图集**。
  - 游戏主菜单 →「自定义地图」可粘贴单张地图文本或地图集 JSON（`Ctrl+V`，`Ctrl+Enter` 开始）；单张地图需为 11 行、20～240 列，字符为 `# = ^ o F . T L E C B`，且至少包含地面 `#` 和终点 `F`。地图集最多 60 张，每张都需通过相同校验。
  - 游戏内按列表顺序游玩：HUD 显示「地图集名 · 地图名 进度」，每过一张显示「下一张 · 地图名」，最后一张通关后显示自定义地图通关；按 `Enter` 返回主菜单。
  - 分享链接形如 `https://neco-dot.github.io/pixel-runner/?maps=<base64url>`（地图集 JSON）；旧的单图链接 `?map=<base64url>` 仍然可用。地图集链接打开后直接进入第一张，按顺序游玩。
  - **通关验证**：编辑器必须先点「通关验证」并在游戏里**完整通关当前地图集的全部地图**；游戏会把验证凭据回传到浏览器，编辑器显示「已通关验证」后才启用上传/发布。修改任何地图内容都会使验证失效，需要重新通关。
  - **上传到云端（无需 GitHub）**：点「☁ 上传到云端（无需 GitHub）」会把地图集 JSON 上传到 dpaste 公共粘贴服务，并生成可直接试玩的链接（`cloud.html?url=https://dpaste.com/xxx.txt`）、编辑器链接（`editor.html?cloud=...`）和原始链接；**链接最长保存 365 天**，不会自动出现在云端地图库的永久列表里。把链接粘贴到 [云端地图库](https://neco-dot.github.io/pixel-runner/maps.html) 顶部的「打开云端地图」输入框，或直接打开试玩链接即可。上传限制：最多 20 张地图、总内容不超过约 60000 字符。dpaste 是第三方公共服务，可用性和保存期限由它决定。
  - **GitHub 发布（进入永久地图库）**：点「GitHub 发布」会打开预填好的 GitHub 发布页，登录后提交；云端 GitHub Action 会校验 JSON、地图规则与验证 hash，通过后自动写入 `docs/maps/` 并更新 [云端地图库](https://neco-dot.github.io/pixel-runner/maps.html) 的永久列表。
  - 云端地图库：主页面右上角「☁ 地图库」或 <https://neco-dot.github.io/pixel-runner/maps.html>。每张地图集可一键试玩，也可在编辑器打开。本地游玩/导入仍支持最多 60 张地图。
- **关卡与主题**：主线共 6 关，依次为「入门」「浮空平台」「尖刺之路」「熔岩初现」「炮塔走廊」「熔岩要塞」，天空按 白天蓝 → 森林绿 → 黄昏橙 循环，并且**每关首次进入时用素材包天空瓦片随机拼出一张背景**（云/山/树剪影布局每局不同）；通过第 6 关显示通关提示。长图冒险与自定义地图使用白天蓝主题。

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
│   │   │   ├── GameManager.cs        # 启动引导、关卡切换、主题/背景、UI、暂停、联机大厅、自定义地图
│   │   │   ├── PlayerController.cs   # 移动 + 二段跳 + 踩头/踩碰撞箱 + 联机输入/木偶快照
│   │   │   ├── KeyBindings.cs         # 6 个动作的可自定义键位（PlayerPrefs 持久化）
│   │   │   ├── Checkpoint.cs          # 存档点旗子（激活变色 + 重生列）
│   │   │   ├── DisplaySettings.cs     # 窗口模式 / 分辨率（PlayerPrefs 持久化）
│   │   │   ├── OnlineSession.cs       # 房间号 MQTT 会话、握手、输入/快照/离开
│   │   │   ├── NetTransport.cs        # WebSocket 传输（桌面 ClientWebSocket / WebGL JS 插件）
│   │   │   ├── LevelBuilder.cs       # 从 ASCII 地图构建地面/平台/障碍/门/装饰
│   │   │   ├── Trampoline.cs         # 自绘蹦床：弹垫弹起与弹簧抖动
│   │   │   ├── Obstacles.cs          # 炮台、子弹、巡逻小怪、熔岩动画
│   │   │   ├── BackgroundGenerator.cs # 运行时用 16 张天空瓦片随机拼 140×12 格背景
│   │   │   ├── TouchControls.cs       # WebGL 触屏虚拟按键（左下 左/右，右下 跳）
│   │   │   ├── LevelData.cs          # 6 个关卡的地图数据（自动生成）
│   │   │   ├── PixelArt.cs           # 从 Resources/Art 加载 PNG 生成精灵
│   │   │   ├── PixelUI.cs            # 像素风 UI 文字贴图加载
│   │   │   ├── CameraFollow.cs       # 平滑跟随
│   │   │   └── Markers.cs            # 尖刺/金币/终点 标记与金币旋转动画
│   │   ├── Plugins/WebGL/PixelRunnerNet.jslib  # WebGL 浏览器 WebSocket 桥
│   │   └── Resources/Art/            # 运行素材（*.bytes 是原样 PNG 字节）
│   ├── Packages/manifest.json
│   └── ProjectSettings/ProjectVersion.txt
├── asset-pack/                       # Kenney 素材说明 + CC0 许可、Fusion Pixel 字体与 OFL 许可、素材来源清单
├── docs/                              # GitHub Pages 发布目录（网页游戏 + 地图编辑器 + Build/webgl.*）
├── docs/editor.html                   # 网页地图编辑器（导出 .txt / 分享链接 / 试玩）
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
- **中文显示为方块**：固定 UI 文案是烘焙好的像素字贴图；地图集名/地图名使用随包的 Fusion Pixel 动态字体（`Resources/Fonts`）。若固定文字缺失，重新运行 `pixel-ui-generator.py`；若地图名称显示异常，确认 `Assets/Resources/Fonts/fusion-pixel-12px-proportional-zh_hans.ttf` 存在。
- **运行时报找不到素材**：确认 `Assets\Resources\Art\*.bytes` 存在，重新运行 `apply-asset-pack.py` 即可恢复。
- **macOS 提示“无法打开 / 来自身份不明的开发者”**：这是未公证构建的正常提示。右键 `PixelRunner.app` → 打开；仍不行再执行 `xattr -dr com.apple.quarantine PixelRunner.app`。
- **macOS 版交叉构建说明**：本 Mac 版是在 Windows 上通过 Unity Mac Build Support 构建；已在 zip 中补上主程序与 dylib 的 Unix 可执行权限（755），但本机没有 macOS 实机，未做真机启动测试。
- **Mac（Apple Silicon）黑屏**：Unity 2022 在 Apple Silicon 上以 Windowed 模式调用 `Screen.SetResolution` 会黑屏（UUM-44008），因此 macOS 版启动时不再强制改分辨率/窗口模式，使用工程默认窗口模式与系统窗口按钮；macOS 上的「显示设置」分辨率项不生效。
- **Safari 网页版启动画面后黑屏**：WebGL 构建已关闭 Data Caching（IndexedDB 缓存）并给资源加版本号；如果仍遇到，请先强制刷新（⌘⇧R），或改用 Chrome / Edge 打开网页版。
- **联机一直停在“正在连接联机服务器…”**：联机依赖第三方公共中继 `wss://broker.emqx.io:8084/mqtt`，请确认设备能访问互联网（特别是 8084 端口的 WSS），或稍后重试；公司/校园网若拦截 WebSocket 也会失败。网页版和桌面版都使用同一中继。
- **联机时对方加入后没有开始**：请确认双方输入的是同一个 4 位房间号，且一人是房主、一人是客人；房主需要停留在联机大厅等待。如果房间号被其他玩家占用，可返回后重新创建房间。
- **自定义地图/地图集怎么在桌面版玩**：打开网页地图编辑器，修改后点「试玩整个地图集」或复制地图集分享链接；也可以导出 `.txt`/`.json`，复制地图文本或地图集 JSON，在桌面版主菜单 →「自定义地图」里粘贴（`Ctrl+V`），按 `Ctrl+Enter` 开始。
- **为什么发布按钮是灰的 / 无法发布云端**：必须先在编辑器点「通关验证」，在打开的网页游戏里从第一张打到通关全部地图；游戏通关后编辑器收到凭据才会启用上传/发布。无需 GitHub 的「上传到云端」会上传到 dpaste 并生成最长 365 天的试玩链接；要进入云端地图库永久列表才需要走 GitHub Issue + GitHub Actions（需要 GitHub 账号）。
- **网页版按浏览器返回/刷新后要重新联机**：房间只保存在当前页面内存里，刷新页面后需要重新创建/加入房间。
- **网页版加载一直停在 90%**：这是 WebGL 引擎下载/解压阶段。新版已将引擎压缩到约 3.5 MB；如果仍长时间不动，请点击加载页的「重新加载」或切换网络。GitHub Pages 的跨境线路在部分网络环境下会限速。桌面版不经过这个阶段。
