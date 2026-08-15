# Floating Guide Browser — PLAN

> 基于《Floating Guide Browser — SPEC》的实施计划。  
> 技术栈：C# / .NET 8 / WPF / WebView2 / Win32 RegisterHotKey。

---

# 1. 实施原则

开发顺序：

```text
先浏览
↓
再窗口
↓
再视频控制
↓
再全局热键
↓
再持久化
↓
最后优化体验
```

核心原则：

> 每个阶段都必须得到一个可以独立运行和验证的版本。

不要一开始同时开发：

- WebView；
- Hotkey；
- 无边框；
- Settings；
- JS；
- 多显示器；

否则出现问题时很难定位。

---

# 2. Phase 0 — 初始化工程

## 目标

建立最小 WPF 项目。

## Tasks

- [ ] 创建 `.NET 8 WPF` 项目；
- [ ] 设置目标平台为 Windows x64；
- [ ] 安装 `Microsoft.Web.WebView2`；
- [ ] 建立目录：
  - `Views`
  - `ViewModels`
  - `Services`
  - `Models`
  - `Interop`
- [ ] 初始化 Git；
- [ ] 添加 `.gitignore`；
- [ ] 确认 `dotnet build` 成功。

## 输出

一个空白但可正常运行的 WPF 窗口。

## 验收

```text
Build Success
↓
App Start
↓
App Close
```

全部正常。

---

# 3. Phase 1 — WebView2 最小浏览器

## 目标

证明应用可以稳定加载 Bilibili。

## Tasks

- [ ] MainWindow 加入 WebView2；
- [ ] 初始化 CoreWebView2；
- [ ] 默认打开 `https://www.bilibili.com`；
- [ ] 监听 `NavigationStarting`；
- [ ] 监听 `NavigationCompleted`；
- [ ] 显示当前 URL；
- [ ] 增加最简单的刷新能力；
- [ ] 处理初始化失败。

## 此阶段不要做

- 全局热键；
- 无边框；
- Settings；
- JavaScript 视频控制。

## 验收

- [ ] Bilibili 首页正常；
- [ ] 可以打开具体视频；
- [ ] 视频可以播放；
- [ ] 页面跳转不崩溃。

---

# 4. Phase 2 — WebView 用户数据持久化

## 目标

保持 Bilibili 登录状态。

## Tasks

- [ ] 指定固定 UserDataFolder；
- [ ] 确认 Cookie 可持久化；
- [ ] 登录 Bilibili；
- [ ] 关闭应用；
- [ ] 再次打开验证仍保持登录。

## 验收

```text
Login
↓
Close
↓
Restart
↓
Still Logged In
```

---

# 5. Phase 3 — Topmost

## 目标

实现悬浮工具最关键的窗口能力。

## Tasks

- [ ] 默认 `Topmost = true`；
- [ ] 添加置顶 ON/OFF；
- [ ] 切换 Topmost 时不刷新页面；
- [ ] 在普通应用前测试；
- [ ] 在 Borderless Window 游戏模式下测试。

## 验收

```text
Game becomes foreground
↓
Guide window remains visible
```

---

# 6. Phase 4 — Normal / Floating Mode

## 目标

把普通浏览器转换成适合跟攻略的悬浮窗。

## Normal Mode

显示：

- 地址栏；
- 后退；
- 前进；
- 刷新；
- 设置入口。

## Floating Mode

隐藏：

- 标题栏；
- 地址栏；
- 非必要控制。

## Tasks

- [ ] 定义窗口模式状态；
- [ ] 切换 `WindowStyle`；
- [ ] 切换导航栏可见性；
- [ ] 提供退出悬浮模式的方法；
- [ ] 保证 WebView 不重新加载。

---

# 7. Phase 5 — 无边框拖动

## 目标

Floating Mode 下可移动窗口。

## 推荐方案

第一版直接使用：

```text
MouseLeftButtonDown
↓
DragMove()
```

## Tasks

- [ ] 增加 Drag Region；
- [ ] 拖动时窗口平滑移动；
- [ ] WebView 页面点击不触发拖动；
- [ ] 不影响视频交互。

---

# 8. Phase 6 — Resize

## 目标

无边框窗口仍可调整大小。

## 第一版建议

使用自定义 Resize Grip。

暂时不实现复杂：

```text
WM_NCHITTEST
```

## Tasks

- [ ] 右下角 Resize Grip；
- [ ] 调整 Width；
- [ ] 调整 Height；
- [ ] 限制最小尺寸：
  - Width >= 320
  - Height >= 180
- [ ] 确认 WebView 自动适配。

---

# 9. Phase 7 — VideoController

## 目标

先证明：

> C# 可以可靠控制 Bilibili 页面中的 HTML5 video。

必须先使用窗口内普通按钮验证，不要直接接全局热键。

## 创建

```text
Services/VideoController.cs
```

## API

```text
TogglePlayPause()
SeekBackward(seconds)
SeekForward(seconds)
SetPlaybackRate(rate)
```

## 实现方式

```text
CoreWebView2.ExecuteScriptAsync()
```

优先定位：

```javascript
document.querySelector("video")
```

## Tasks

- [ ] Play / Pause；
- [ ] Seek -5 sec；
- [ ] Seek +5 sec；
- [ ] Set Playback Rate；
- [ ] 没有 video 时安全返回；
- [ ] JS 执行失败时返回错误。

## 验收

通过普通 WPF Button：

```text
Play/Pause
-5
+5
```

全部正常。

---

# 10. Phase 8 — HotkeyService

## 目标

游戏拥有焦点时仍能控制视频。

## 创建

```text
Interop/NativeMethods.cs
Services/HotkeyService.cs
```

## 使用

```text
RegisterHotKey
UnregisterHotKey
WM_HOTKEY
```

## 默认映射

```text
F8  = Play / Pause
F9  = Seek -5 sec
F10 = Seek +5 sec
```

## Tasks

- [ ] 注册 F8；
- [ ] 注册 F9；
- [ ] 注册 F10；
- [ ] 接收 `WM_HOTKEY`；
- [ ] 映射至 VideoController；
- [ ] 退出时 Unregister；
- [ ] 注册失败时提示；
- [ ] 输出 Debug 日志。

## 验收

```text
打开游戏
↓
游戏获取输入焦点
↓
按 F8
↓
Bilibili 视频暂停
```

这是项目最重要的技术里程碑。

---

# 11. Milestone 1 — MVP

完成 Phase 8 后已经得到：

```text
WebView2
+
Bilibili
+
Topmost
+
Floating Mode
+
Global Hotkey
+
HTML5 Video Control
```

如果只是个人使用，此版本已经具备主要价值。

---

# 12. Phase 9 — AppSettings

## 目标

定义需要持久化的配置。

## 创建

```text
Models/AppSettings.cs
```

## 字段

```text
WindowLeft
WindowTop
WindowWidth
WindowHeight

Topmost
FloatingMode

LastUrl

SeekSeconds
PlaybackRate
```

后续加入：

```text
Hotkey Config
```

---

# 13. Phase 10 — SettingsService

## 目标

将设置保存到 JSON。

## 创建

```text
Services/SettingsService.cs
```

## 保存位置

```text
%AppData%/
FloatingGuideBrowser/
settings.json
```

## Tasks

- [ ] Load；
- [ ] Save；
- [ ] 文件不存在时返回默认值；
- [ ] JSON 损坏时返回默认值；
- [ ] 保存失败不导致应用退出；
- [ ] 可考虑临时文件写入后 Replace。

---

# 14. Phase 11 — 窗口状态恢复

## 目标

启动时恢复：

- WindowLeft；
- WindowTop；
- Width；
- Height；
- Topmost；
- FloatingMode。

## 重点问题

必须处理显示器变化。

## Tasks

- [ ] 获取当前显示器列表；
- [ ] 判断保存 Rect 是否与任一屏幕相交；
- [ ] 完全不可见时恢复主屏中央；
- [ ] 保证尺寸不低于最小值。

---

# 15. Phase 12 — Last URL

## 目标

下次启动返回上一次攻略页面。

## Tasks

- [ ] Navigation 完成后记录 URL；
- [ ] 启动读取 LastUrl；
- [ ] URL 不合法时回到 Bilibili 首页。

---

# 16. Phase 13 — Playback Rate

## 目标

增加基础倍速 UI。

## Values

```text
0.5x
0.75x
1.0x
1.25x
1.5x
2.0x
```

## Tasks

- [ ] ComboBox；
- [ ] 调 VideoController；
- [ ] 保存 PlaybackRate；
- [ ] 页面变化后允许重新应用倍速。

---

# 17. Phase 14 — 可配置快捷键

## 目标

允许用户修改默认按键。

## 注意

重新绑定时：

```text
Unregister Old
↓
Register New
```

如果新按键注册失败：

> 恢复旧配置。

不要让用户因为一次错误修改失去所有热键。

---

# 18. Phase 15 — UI 整理

## Normal Mode 建议

```text
┌───────────────────────────────────┐
│ ← → ⟳  URL                  📌 ⚙ │
├───────────────────────────────────┤
│                                   │
│            WebView2               │
│                                   │
└───────────────────────────────────┘
```

## Floating Mode 建议

```text
┌─────────────────────────────┐
│         Drag Region         │
├─────────────────────────────┤
│                             │
│       Bilibili Video        │
│                             │
└─────────────────────────────┘
```

控制区域应尽量小，避免遮挡攻略内容。

---

# 19. Phase 16 — Error Handling

逐项测试：

- [ ] WebView2 Runtime 缺失；
- [ ] 网络断开；
- [ ] 页面加载失败；
- [ ] 当前页面没有 video；
- [ ] WebView 尚未初始化；
- [ ] ExecuteScriptAsync 失败；
- [ ] Hotkey 被占用；
- [ ] settings.json 损坏；
- [ ] 上次窗口位置无效。

原则：

> 功能失败可以降级，程序不应该轻易崩溃。

---

# 20. Phase 17 — DPI / Multi-Monitor

## 测试 DPI

```text
100%
125%
150%
200%
```

## 测试显示器

```text
Single Monitor

Dual Monitor

Window on Secondary Monitor

Secondary Monitor Removed
```

## 重点

- 窗口位置；
- 尺寸；
- WebView；
- Drag；
- Resize；
- Restore Bounds。

---

# 21. Phase 18 — 打包

## 第一版推荐

```text
win-x64
```

可选择：

### Framework-dependent

优点：

- 包小。

缺点：

- 用户需要 .NET 8 Runtime。

### Self-contained

优点：

- 用户安装更简单。

缺点：

- 包体较大。

个人使用优先：

> Framework-dependent。

---

# 22. Phase 19 — README

README 至少包含：

- 项目用途；
- 安装要求；
- WebView2 Runtime；
- 默认热键；
- 设置目录；
- 使用方式；
- 已知问题；
- 数据如何清理；
- 项目不读取/修改游戏进程的说明。

---

# 23. 调试策略

## 23.1 WebView

开发环境可打开：

```text
CoreWebView2.OpenDevToolsWindow()
```

检查：

- `<video>` 是否存在；
- JavaScript console；
- 页面加载状态。

正式版关闭入口。

---

## 23.2 Hotkey

开发日志：

```text
Registered F8 -> ID 100
Registered F9 -> ID 101
Registered F10 -> ID 102

WM_HOTKEY ID=100
```

这样能快速判断：

> 是快捷键没收到，还是 VideoController 出错。

---

## 23.3 VideoController

每次调用返回明确结果：

```text
Success
NoVideoFound
WebViewNotReady
JavascriptError
```

不要只返回 `void`。

---

# 24. Git 提交建议

保持小提交：

```text
chore: initialize WPF project

feat: embed WebView2 browser

feat: persist WebView2 user profile

feat: add always-on-top support

feat: add floating window mode

feat: support borderless dragging

feat: support floating window resize

feat: add html5 video controller

feat: register global video hotkeys

feat: persist application settings

feat: restore window bounds safely

feat: support playback rate
```

每次 commit 尽量只解决一个技术问题。

---

# 25. 建议实际开发顺序

严格建议按：

```text
01 WPF Project
02 WebView2
03 Bilibili
04 Persistent Login
05 Topmost
06 Floating Mode
07 Drag
08 Resize
09 VideoController
10 Local Control Buttons
11 RegisterHotKey
12 Global Video Control
13 AppSettings
14 SettingsService
15 Restore Window
16 Last URL
17 Playback Rate
18 Error Handling
19 Multi-Monitor / DPI
20 Packaging
```

其中最重要的一条：

> **VideoController 必须先通过普通按钮验证，再接 Global Hotkey。**

这样出现问题时，可以明确区分：

```text
网页控制问题
```

和：

```text
系统热键问题
```

---

# 26. 关键里程碑

## M1 — Browser

```text
能正常打开和观看 Bilibili
```

## M2 — Floating

```text
能覆盖在游戏窗口上
```

## M3 — Video API

```text
C# 能控制 HTML5 video
```

## M4 — Global Hotkey

```text
游戏前台时仍能控制视频
```

## M5 — Persistence

```text
重启后不用重新摆窗口和登录
```

## M6 — V0.1

```text
可以日常作为跟攻略工具使用
```

---

# 27. MVP 预计代码量

```text
WebView             ~100 lines
Window              ~150
VideoController     ~100
HotkeyService       ~100
Interop              ~50
```

MVP：

```text
约 300 ~ 500 行
```

加入：

- Settings；
- Window Restore；
- UI；
- Error Handling；

完整 V0.1：

```text
约 500 ~ 900 行
```

---

# 28. V0.2 再考虑的功能

完成 V0.1 后再加入：

## Opacity

```text
0.4 ~ 1.0
```

## System Tray

- Show；
- Hide；
- Exit；
- Toggle Topmost。

## Reset Layout

恢复：

- Size；
- Position；
- Topmost；
- Floating Mode。

## Hotkey Enable

允许临时关闭全部全局热键。

## Recent Guides

保存少量最近观看 URL。

---

# 29. 不要过早做的功能

暂缓：

```text
Low-Level Keyboard Hook
Mouse Hook
Click Through
Multi-tab Browser
Browser Extension
Custom CSS Injection
Video Cropping
AI Navigation
Computer Vision
Game Window Detection
Game Auto Input
```

原因：

> 这些功能会显著增加工程复杂度，却不是 MVP 的核心技术风险。

---

# 30. 最终验收场景

完整手工验收：

```text
1. 启动程序

2. 打开 Bilibili

3. 登录

4. 打开一个长攻略视频

5. 切换 Floating Mode

6. 把窗口放到右上角

7. 启动游戏

8. 游戏获取焦点

9. 按 F8
   → 视频暂停

10. 再按 F8
    → 视频继续

11. 按 F9
    → 后退约5秒

12. 按 F10
    → 前进约5秒

13. 修改倍速
    → 视频速度正确变化

14. 关闭程序

15. 重新启动

16. 验证：
    - Bilibili 登录仍存在
    - URL 恢复
    - Window Size 恢复
    - Window Position 恢复
    - Topmost 恢复

17. 将窗口放到第二显示器

18. 关闭程序

19. 拔掉第二显示器

20. 重新启动

21. 验证窗口自动回到可见区域
```

全部通过：

> V0.1 完成。

---

# 31. 第一轮开发只需验证三件事

如果想最快看到成果，第一轮只做：

```text
WebView2
+
Topmost
+
RegisterHotKey → HTML5 Video
```

这三条链路打通后，项目的核心技术风险就已经基本消除。

剩下的：

- 无边框；
- Drag；
- Resize；
- Settings；
- 倍速；
- 托盘；

都属于桌面工程完善。
