# Floating Guide Browser — SPEC

> Windows 桌面悬浮攻略浏览器技术规格。  
> 技术栈：C# / .NET 8 / WPF / WebView2 / Win32 RegisterHotKey。  
> 本版本不包含 AI 导航、图像识别、游戏地图定位或自动操作游戏。

---

# 1. 项目目标

实现一个轻量 Windows 桌面工具，使用户能够：

1. 打开 Bilibili 攻略视频；
2. 将浏览器窗口始终置顶；
3. 以无边框悬浮窗覆盖在游戏画面上；
4. 游戏拥有输入焦点时，仍可通过全局快捷键控制攻略视频；
5. 支持播放/暂停、快退、快进、倍速；
6. 保存窗口位置、尺寸和用户设置；
7. 重启后恢复上次使用状态。

核心价值：

> 跟着 Bilibili 攻略玩游戏时，不再需要频繁 Alt+Tab。

---

# 2. 非目标

V0.1 明确不实现：

- AI 导航；
- OpenCV / OCR；
- 游戏画面识别；
- 原神地图定位；
- 自动寻路；
- 自动键鼠操作游戏；
- 视频下载；
- 弹幕分析；
- 多标签浏览器；
- 浏览器插件；
- 非 Windows 平台。

---

# 3. 技术栈

```text
Language        C#
Runtime         .NET 8
UI              WPF
Browser         Microsoft Edge WebView2
Hotkey          Win32 RegisterHotKey
Settings        System.Text.Json
Architecture    Lightweight MVVM / Services
Target OS       Windows 10 / 11 x64
```

选择 WPF 的原因：

- 原生支持 Windows 窗口模型；
- 方便实现 Topmost、无边框、拖动、Resize；
- 易于调用 Win32 API；
- 适合多显示器和 DPI；
- 与 WebView2 配合成熟。

选择 WebView2 的原因：

- 使用 Edge Chromium；
- 可直接访问现代 Bilibili；
- 支持登录、Cookie 和 Local Storage；
- C# 可以向网页执行 JavaScript；
- 可直接控制标准 HTML5 `<video>`；
- 无需自行维护 Chromium。

---

# 4. 总体架构

```text
┌─────────────────────────────────────────┐
│                  App                    │
│                                         │
│  ┌───────────────────────────────────┐  │
│  │ MainWindow                        │  │
│  │                                   │  │
│  │  ┌─────────────────────────────┐  │  │
│  │  │ WebView2                    │  │  │
│  │  │ Bilibili                    │  │  │
│  │  └─────────────────────────────┘  │  │
│  └───────────────────────────────────┘  │
│         │                    │          │
│         ▼                    ▼          │
│  WindowService       VideoController   │
│                              │          │
│                              ▼          │
│                    ExecuteScriptAsync   │
│                              │          │
│                              ▼          │
│                         HTML5 video      │
│                                         │
│  ┌───────────────────────────────────┐  │
│  │ HotkeyService                    │  │
│  │ RegisterHotKey / WM_HOTKEY       │  │
│  └───────────────────────────────────┘  │
│                                         │
│  ┌───────────────────────────────────┐  │
│  │ SettingsService                  │  │
│  │ JSON Persistence                 │  │
│  └───────────────────────────────────┘  │
└─────────────────────────────────────────┘
```

---

# 5. 推荐目录结构

```text
FloatingGuideBrowser/
│
├── App.xaml
├── App.xaml.cs
│
├── Views/
│   └── MainWindow.xaml
│
├── ViewModels/
│   └── MainWindowViewModel.cs
│
├── Services/
│   ├── HotkeyService.cs
│   ├── VideoController.cs
│   ├── WindowService.cs
│   └── SettingsService.cs
│
├── Models/
│   └── AppSettings.cs
│
├── Interop/
│   └── NativeMethods.cs
│
└── Resources/
```

V0.1 不需要引入复杂框架。

---

# 6. 浏览器功能

## FR-BROWSER-001

应用启动后显示 WebView2。

## FR-BROWSER-002

默认首页：

```text
https://www.bilibili.com
```

用户可以打开 Bilibili 视频 URL。

## FR-BROWSER-003

WebView2 使用固定 UserDataFolder，保持：

- 登录状态；
- Cookie；
- Local Storage。

## FR-BROWSER-004

页面跳转、刷新、网络错误不得导致主程序退出。

## FR-BROWSER-005

普通模式至少提供：

- 后退；
- 前进；
- 刷新；
- 地址栏。

---

# 7. 窗口功能

## FR-WINDOW-001 — Always On Top

默认：

```text
Topmost = true
```

用户可随时切换 ON/OFF。

切换时不得刷新 WebView。

---

## FR-WINDOW-002 — 两种窗口模式

### Normal Mode

显示：

- 标题栏；
- 地址栏；
- 导航按钮；
- 设置入口。

### Floating Mode

隐藏：

- 系统标题栏；
- 地址栏；
- 非必要控件。

重点保留攻略页面。

---

## FR-WINDOW-003 — 无边框

Floating Mode：

```text
WindowStyle = None
```

---

## FR-WINDOW-004 — 拖动

无边框窗口必须保留自定义 Drag Region。

WebView 内容区域本身不应误触发拖动。

---

## FR-WINDOW-005 — Resize

悬浮窗口支持调整宽高。

建议最小尺寸：

```text
Width  >= 320
Height >= 180
```

---

# 8. 视频控制

核心原则：

> 尽量只依赖标准 HTML5 `<video>`，避免依赖 Bilibili 内部 CSS class。

优先：

```javascript
document.querySelector("video")
```

使用：

```text
video.play()
video.pause()
video.currentTime
video.playbackRate
video.volume
video.muted
```

---

## FR-VIDEO-001 — 播放/暂停

默认快捷键：

```text
F8
```

行为：

```text
if paused:
    play
else:
    pause
```

---

## FR-VIDEO-002 — 快退

默认：

```text
F9
```

行为：

```text
currentTime -= 5
```

---

## FR-VIDEO-003 — 快进

默认：

```text
F10
```

行为：

```text
currentTime += 5
```

---

## FR-VIDEO-004 — 倍速

至少支持：

```text
0.5x
0.75x
1.0x
1.25x
1.5x
2.0x
```

V0.1 可先通过 UI 控制。

---

# 9. VideoController

建议定义接口：

```text
TogglePlayPause()
SeekBackward(seconds)
SeekForward(seconds)
SetPlaybackRate(rate)
```

调用链：

```text
Hotkey / UI
    ↓
VideoController
    ↓
WebView2.ExecuteScriptAsync()
    ↓
document.querySelector("video")
```

上层业务逻辑不得散落大量 JavaScript 字符串。

VideoController 应负责封装网页控制。

---

# 10. 全局快捷键

第一版采用：

```text
RegisterHotKey
UnregisterHotKey
WM_HOTKEY
```

而不是 Low-Level Keyboard Hook。

原因：

- 更简单；
- 系统级支持；
- 不需要截获所有键盘事件；
- 足够完成固定快捷键；
- 更容易 Debug。

生命周期：

```text
App Start
↓
RegisterHotKey

Running
↓
WM_HOTKEY

App Exit
↓
UnregisterHotKey
```

如果热键被其他程序占用：

- 不崩溃；
- 显示注册失败；
- 允许用户修改或恢复默认值。

---

# 11. Native → JavaScript 调用

核心链路：

```text
用户在游戏中按 F8
        ↓
Windows WM_HOTKEY
        ↓
HotkeyService
        ↓
VideoController
        ↓
ExecuteScriptAsync()
        ↓
HTML5 Video
        ↓
Pause / Play
```

这是项目最核心的技术链。

---

# 12. Settings

`AppSettings` 至少包含：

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

PlayPauseHotkey
BackwardHotkey
ForwardHotkey
```

---

# 13. 配置持久化

建议目录：

```text
%AppData%/
FloatingGuideBrowser/
settings.json
```

启动：

```text
Load Settings
```

退出：

```text
Save Settings
```

如果配置不存在或损坏：

> 使用默认配置，不允许启动失败。

---

# 14. 窗口位置恢复

必须处理多显示器变化。

典型情况：

```text
上次使用双屏
↓
窗口保存在第二屏
↓
下一次只连接一个屏幕
```

程序应检查保存的窗口 Rect 是否与任何当前显示器相交。

若完全不可见：

> 将窗口恢复到主显示器中心。

---

# 15. DPI

程序应支持：

```text
100%
125%
150%
200%
```

至少保证：

- UI 可正常使用；
- WebView 不明显错位；
- 多显示器之间移动窗口时尺寸合理；
- 保存/恢复坐标不导致窗口消失。

---

# 16. WebView2 Runtime

启动时检测 WebView2 Runtime。

缺失时：

- 明确提示；
- 不直接崩溃。

V0.1 可以要求用户安装 Evergreen Runtime。

---

# 17. 权限边界

程序正常情况下：

> 不需要管理员权限。

本项目不：

- 读写游戏内存；
- 注入游戏进程；
- 修改游戏文件；
- 模拟游戏操作；
- 读取游戏截图。

它只：

- 显示网页；
- 控制自己的 HTML5 视频；
- 注册系统热键。

---

# 18. 可选 V0.2 功能

后续可加入：

- 快捷键自定义；
- 倍速快捷键；
- Opacity；
- 系统托盘；
- 最近观看；
- 收藏攻略；
- 一键恢复布局；
- 一键启用/禁用全局快捷键；
- 视频区域裁剪；
- 临时鼠标穿透。

---

# 19. 暂缓实现

第一版不要过早实现：

```text
Low-Level Keyboard Hook
Mouse Hook
Click Through
Multi-tab Browser
Browser Extension
Custom CSS Injection
AI Navigation
OpenCV
OCR
Game Window Detection
Auto Input
```

这些都会扩大 Debug 面积，却不会显著提升核心使用价值。

---

# 20. 错误处理

以下情况不得导致应用直接崩溃：

- WebView2 初始化失败；
- 网络错误；
- URL 错误；
- 页面没有 `<video>`；
- JavaScript 执行失败；
- Hotkey 注册失败；
- settings.json 损坏；
- 配置保存失败；
- 上次窗口位置无效。

---

# 21. 日志

开发阶段至少记录：

```text
Application start
WebView initialized
Navigate URL
Hotkey registered
Hotkey registration failed
WM_HOTKEY received
Video command success/failure
Settings loaded
Settings saved
```

VideoController 建议区分：

```text
Success
NoVideoFound
WebViewNotReady
JavascriptError
```

---

# 22. 性能目标

不计 Chromium 视频解码本身：

```text
Idle CPU < 2%
```

快捷键响应目标：

```text
Hotkey → Video Action < 100 ms
```

WebView2 内存占用可能达到：

```text
150 MB ~ 数百 MB
```

属于正常 Chromium 开销。

---

# 23. V0.1 功能清单

必须完成：

```text
✓ WPF 主窗口
✓ WebView2
✓ Bilibili 可正常浏览
✓ 登录状态保持
✓ Topmost
✓ Normal / Floating Mode
✓ 无边框
✓ 拖动
✓ Resize
✓ F8 播放/暂停
✓ F9 后退5秒
✓ F10 前进5秒
✓ 倍速基础控制
✓ Settings 保存
✓ 窗口位置恢复
✓ 多显示器安全恢复
```

---

# 24. 验收测试

## AC-01

启动后正常显示 Bilibili。

## AC-02

登录 Bilibili 后重启，登录状态仍存在。

## AC-03

打开一个视频并切换到游戏后，按 F8 可暂停视频。

## AC-04

再次按 F8 可继续播放。

## AC-05

F9 快退约 5 秒。

## AC-06

F10 快进约 5 秒。

## AC-07

Topmost 开启后，游戏成为前台时悬浮窗仍可见。

## AC-08

Floating Mode 中窗口可拖动。

## AC-09

Floating Mode 中窗口可 Resize。

## AC-10

重启后恢复上次窗口尺寸和位置。

## AC-11

拔掉第二显示器后重新启动，窗口不会出现在屏幕外。

## AC-12

页面没有 video 时按快捷键不会崩溃。

## AC-13

热键冲突时给出清晰错误。

---

# 25. 预计代码规模

结构清晰但不过度工程化：

```text
MainWindow / XAML       100 ~ 200
Window Logic             50 ~ 100
HotkeyService            80 ~ 150
VideoController          80 ~ 150
WindowService            80 ~ 150
SettingsService          80 ~ 120
Models + Interop         50 ~ 100
```

预计 V0.1：

```text
约 500 ~ 900 行有效代码
```

若采用极简结构：

```text
约 250 ~ 400 行
```

也能完成 MVP。

---

# 26. Definition of Done

满足全部条件才认为 V0.1 完成：

```text
✓ 能正常打开并观看 Bilibili 视频
✓ 登录状态可保持
✓ 窗口可置顶
✓ 可切换悬浮模式
✓ 可拖动和缩放
✓ 游戏前台时全局热键仍可控制视频
✓ 播放/暂停正确
✓ 前进/后退正确
✓ 基础倍速正确
✓ 配置可保存
✓ 重启后布局恢复
✓ 多显示器变化不会丢失窗口
✓ 不依赖管理员权限
✓ 不包含游戏注入或自动操作逻辑
```

---

# 27. 最终 V0.1 形态

```text
┌───────────────────────────────┐
│      Floating Guide Browser   │
│ ┌───────────────────────────┐ │
│ │                           │ │
│ │      Bilibili Video       │ │
│ │                           │ │
│ └───────────────────────────┘ │
└───────────────────────────────┘

Topmost = true

F8  → Play / Pause
F9  → -5 sec
F10 → +5 sec
```
