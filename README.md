# Floating Guide Browser

一个面向 Windows 10/11 的轻量悬浮攻略浏览器。它使用 WebView2 打开 Bilibili，在游戏保持前台时仍可通过全局快捷键控制网页中的 HTML5 视频。

## 功能

- Bilibili 浏览、登录状态和上次 URL 保持
- 搜索结果和新窗口链接在当前浏览器窗口中打开
- 窗口置顶、普通/无边框悬浮模式
- 普通模式失去焦点时自动悬浮，重新聚焦时自动还原；手动悬浮不受影响
- 主窗口采用圆角矩形外观；视频暂停且窗口失焦一段时间后会向最近的屏幕侧边收起并降低整体透明度，聚焦窗口、继续播放或快进/快退时平滑恢复
- 普通和悬浮模式均可拖动，并可通过 Windows 原生窗口边缘缩放（最小 320 × 180）
- 悬浮顶部栏显示视频标题、播放时间/总时长、合集或多 P 位置及当前集名称、当前倍速
- Alt+鼠标中键播放/暂停、Alt+滚轮向上快退 2 秒、Alt+滚轮向下快进 2 秒、↑/↓ 提高/降低一档倍速
- 倍速档位：0.5x、0.75x、1.0x、1.25x、1.5x、2.0x
- 快捷键可录入键盘按键、鼠标左/右/中键、滚轮向上/向下，也支持 Ctrl、Alt、Shift、Win 组合键
- 窗口位置、尺寸和设置持久化
- 显示器变化后自动将屏外窗口恢复到主屏

## 运行要求

- Windows 10 1809 或更高版本 / Windows 11 x64
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Microsoft Edge WebView2 Evergreen Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)
- 管理员权限（用于在高完整性游戏或启动器位于前台时接收快捷键）

## 构建与运行

```powershell
dotnet restore FloatingGuideBrowser.sln
dotnet build FloatingGuideBrowser.sln -c Release
dotnet run --project FloatingGuideBrowser/FloatingGuideBrowser.csproj
```

发布 framework-dependent x64 版本：

```powershell
dotnet publish FloatingGuideBrowser/FloatingGuideBrowser.csproj -c Release -r win-x64 --self-contained false
```

## 使用

1. 在普通模式中输入 Bilibili 视频地址并登录。
2. 用窗口内按钮先确认视频可被控制。
3. 点击“↑”切换到无边框悬浮模式，将窗口拖至需要的位置；点击悬浮栏的“↓”可还原。
4. 游戏位于前台时使用 Alt+鼠标中键、Alt+滚轮向上/向下、↑、↓ 控制视频。

可在“设置”中点击快捷键输入框，然后按下键盘快捷键；如需设置鼠标，先点击输入框使其获得焦点，再次点击鼠标左/右/中键或滚动滚轮。支持 `Ctrl+F8`、`Shift+鼠标中键` 等组合，五个功能不能使用完全相同的组合。程序启动时会请求管理员权限，以便在管理员权限的游戏或启动器位于前台时继续接收快捷键。

“设置”中也可以关闭暂停后的自动收起功能，或修改触发前的等待秒数（1～300 秒）。

快捷键监听不会拦截系统或其他程序处理按键，因此应避免使用 `Alt+F4`、`Win+L` 等 Windows 已占用的组合。

## 打包与分发

生成依赖 .NET 运行时的 x64 发布目录：

```powershell
dotnet publish FloatingGuideBrowser/FloatingGuideBrowser.csproj -c Release -r win-x64 --self-contained false -o publish
Compress-Archive -Path publish/* -DestinationPath FloatingGuideBrowser-win-x64.zip -Force
```

将生成的 ZIP 发给其他人。对方需要完整解压后运行 `FloatingGuideBrowser.exe`，不能只复制 EXE；同时需要安装 .NET 8 Desktop Runtime x64 和 Microsoft Edge WebView2 Evergreen Runtime。首次启动会请求管理员权限，这是全局快捷键在管理员程序位于前台时继续生效所必需的。

如果希望对方不必安装 .NET 8 Desktop Runtime，可将上述发布命令改为 `--self-contained true`。自包含包体积会明显增大，WebView2 Runtime 仍需安装或由 Windows/Edge 提供。

## 数据位置

- 设置与日志：`%AppData%\FloatingGuideBrowser\`
- WebView2 登录资料：`%LocalAppData%\FloatingGuideBrowser\WebView2\`

退出应用后删除上述两个目录即可清理全部本地数据和 Bilibili 登录状态。

## 已知问题

- 全屏独占游戏通常会覆盖所有普通置顶窗口；建议游戏使用无边框窗口模式。
- 视频控制依赖页面中的标准 HTML5 `<video>` 元素。页面没有视频或网站结构特殊时，命令会安全失败。
- WebView2 的 Chromium 进程会带来正常的额外内存占用。

## 权限与安全边界

程序需要管理员权限来跨越 Windows 的输入权限边界，但不会读取游戏内存、注入或修改游戏进程、修改游戏文件、截取游戏画面或模拟游戏输入。它只显示网页、控制自身页面中的 HTML5 视频，并观察用户配置的五个键盘或鼠标输入。监听不会拦截输入，事件会继续传递给启动器或游戏。
