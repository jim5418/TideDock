# TideDock 1.9.8 · 从源码构建 · Build from source

[项目主页 · Home](../README.md) · [中文使用说明](../使用说明.md) · [English guide](../User-Guide.md)

## 中文

在 Windows 11 x64 上使用 64 位 PowerShell，从仓库根目录执行下方命令。项目使用 C#、WPF 和 Windows 本机 API。构建脚本调用 .NET Framework 自带的 64 位 C# 编译器，路径为 `%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`。源码下载完成后，构建和测试无需联网，也无需还原 NuGet 包。

- 运行 `.\build.ps1` 在仓库根目录生成 `TideDock.exe`。如果正在使用同名文件，可选用 `.\build.ps1 -Output TideDock.local.exe`。
- 运行 `.\tests\run.ps1` 在交互式 Windows 桌面测试悬停、键盘、窗口预览、关闭请求、面板切换与偏好保存格式。测试会短暂显示测试窗口，使用模拟应用和窗口，不接管系统任务栏。
- 运行 `.\package.ps1` 重新构建程序，并在 `dist` 中生成免安装压缩包 `TideDock-1.9.8-Windows-x64.zip` 和对应的 SHA-256 校验文件。打包只收录程序、恢复脚本和两份使用指南。
- 运行 `.\tests\render-menu.ps1 -Mode Image` 生成静态菜单栏预览，使用 `-Mode Effects` 可通过 FFmpeg 生成动效 GIF。静态预览使用示例窗口和当前系统状态。可选的 `.\tests\check-workspace.ps1` 会短暂在主屏显示菜单栏，检查最大化窗口、布局切换与工作区恢复，不修改用户偏好。
- 可选的 `.\tests\render.ps1` 和 `.\tests\render-styles.ps1` 需要本机 PATH 中有 FFmpeg。前者生成程序坞演示，后者生成四种风格的对比动图。图标取决于本机安装的应用，演示不读取真实窗口列表。

## English

Use a 64-bit PowerShell session on Windows 11 x64. The project uses C#, WPF and native Windows APIs. The scripts use the .NET Framework compiler at `%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`. Once you have the source, builds and tests run offline without a NuGet restore.

- Run `.\build.ps1` to produce `TideDock.exe` in the project root. If the executable is already running, use `.\build.ps1 -Output TideDock.local.exe`.
- Run `.\tests\run.ps1` on an interactive Windows desktop. It briefly displays test windows and checks hover, keyboard navigation, previews, close requests, panel switching and preference serialization. The tests use sample apps and windows and leave the taskbar in place.
- Run `.\package.ps1` to produce `TideDock-1.9.8-Windows-x64.zip` and its SHA-256 checksum in `dist`. The archive includes only the application, the recovery script and the two user guides.
- Run `.\tests\render-menu.ps1 -Mode Image` to render the menu preview with sample windows and local system indicators. Use `-Mode Effects` with FFmpeg to render the effects GIF. The optional `.\tests\check-workspace.ps1` briefly shows the top menu on the primary screen to verify maximized windows, layout switching and cleanup. It does not write preferences.
- With FFmpeg on PATH, run `.\tests\render.ps1` for the main demonstration or `.\tests\render-styles.ps1` for the four-style comparison. Both use sample layouts and local icons without enumerating your open windows.

## PowerShell

```powershell
git clone --branch v1.9.8 https://github.com/jim5418/TideDock.git
Set-Location -LiteralPath .\TideDock
.\build.ps1
.\tests\run.ps1
.\package.ps1
```

## 目录 · Project layout

| 文件 / Files | 用途 / Purpose |
| --- | --- |
| [src/Main.cs](../src/Main.cs) · [src/DockWindow.cs](../src/DockWindow.cs) | 程序入口、显示与输入事件 · Entry point, visibility and input events |
| [src/Shelf.cs](../src/Shelf.cs) · [src/StatusArea.cs](../src/StatusArea.cs) | 程序坞布局、动画、状态区 · Layout, animation and system indicators |
| [src/WindowPicker.cs](../src/WindowPicker.cs) · [src/Interactions.cs](../src/Interactions.cs) | 窗口预览、关闭、系统面板 · Live previews, close requests and shell panels |
| [src/DockSpace.cs](../src/DockSpace.cs) · [src/WindowOrder.cs](../src/WindowOrder.cs) · [src/WindowPeek.cs](../src/WindowPeek.cs) | 底部空位、窗口顺序和悬停大预览 · Available space, window order and large previews |
| [src/Taskbar.cs](../src/Taskbar.cs) · [Restore-Taskbar.cmd](../Restore-Taskbar.cmd) | 原任务栏接管与恢复 · Windows taskbar visibility and recovery |
| [src/Panel.xaml](../src/Panel.xaml) · [src/Panel.cs](../src/Panel.cs) · [src/Model.cs](../src/Model.cs) | 设置界面、固定项、偏好 · Settings, pinned items and preferences |
| [src/Ui.cs](../src/Ui.cs) · [src/EnglishPanel.cs](../src/EnglishPanel.cs) | 设置窗口缩放与「系统 → 界面语言」切换，首次跟随系统并记住选择 · Window resizing and System → Language. The UI starts in the Windows display language and remembers the selection. |
| [src/ThemeGallery.cs](../src/ThemeGallery.cs) · [src/DockThemes.cs](../src/DockThemes.cs) | 主题画廊与普通 Dock 切换 · Theme gallery and regular dock switching |
| [src/TidePalette.cs](../src/TidePalette.cs) · [src/ThemeScenery.cs](../src/ThemeScenery.cs) | 主题组合、点缀色、撤销记录与矢量风景 · Theme presets, accents, undo state and vector landscapes |
| [src/ShelfStyles.cs](../src/ShelfStyles.cs) · [src/StylePanel.cs](../src/StylePanel.cs) · [src/StylePreview.cs](../src/StylePreview.cs) | 底板、动效、收藏与交互预览 · Dock styles, effects, favorites and interactive previews |
| [src/MenuBar.xaml](../src/MenuBar.xaml) · [src/MenuBar.cs](../src/MenuBar.cs) · [src/MenuCommands.cs](../src/MenuCommands.cs) | 顶部菜单栏与当前应用命令 · Menu bar and foreground app commands |
| [src/Appearance.cs](../src/Appearance.cs) · [src/SurfacePicker.cs](../src/SurfacePicker.cs) | 系统配色、取色器、菜单栏高度与窗口和桌面不透明度 · System colors, color picker, menu height, window and desktop opacity |
| [src/AppTint.cs](../src/AppTint.cs) | 顶边窗口标题栏取色与壁纸文字对比度 · Title bar sampling along the top edge and text contrast over wallpaper |
| [src/MenuMotion.cs](../src/MenuMotion.cs) | 菜单栏动效、颜色与强度 · Menu bar effects, accent and intensity |
| [src/MenuBarReservation.cs](../src/MenuBarReservation.cs) · [src/MenuIntegration.cs](../src/MenuIntegration.cs) | 屏幕工作区与布局切换 · Work area and layout switching |
| [src/Fullscreen.cs](../src/Fullscreen.cs) · [src/MenuVisibility.cs](../src/MenuVisibility.cs) | 主屏全屏检测、菜单栏自动隐藏与顶边唤出 · Primary-display full-screen detection, menu bar auto-hide and top-edge activation |
| [tests](../tests) | 交互测试与演示渲染 · Interaction tests and demo rendering |
