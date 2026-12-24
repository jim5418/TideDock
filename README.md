<p align="center">
  <img src="docs/Logo.png" width="84" alt="TideDock">
</p>

<h1 align="center">TideDock · 潮汐程序坞</h1>

<p align="center">
  Windows 11 x64 · 免安装 · 离线运行<br>
  A portable Windows dock with hover magnification and live window previews.
</p>

<p align="center">
  <strong><a href="https://github.com/jim5418/TideDock/releases/download/v1.4.0/TideDock-1.4-Windows-x64.zip">下载 Windows 版 · Download for Windows</a></strong>
  &nbsp; · &nbsp; <a href="https://github.com/jim5418/TideDock/releases/latest">Release notes</a>
</p>

<p align="center">
  <a href="使用说明.md">中文使用说明</a> &nbsp; · &nbsp;
  <a href="User-Guide.md">English user guide</a> &nbsp; · &nbsp;
  <a href="docs/Build.md">源码构建 · Build from source</a>
</p>

![TideDock hovering over sample apps and sliding out of view](docs/TideDock.gif)

## 快速开始

桌面保留一排小图标，使用应用时自动收起。把鼠标移到主屏幕底边中央，程序坞就会滑出。横向移动可放大图标，停留可查看窗口缩略图。

1. 在[发布页](https://github.com/jim5418/TideDock/releases/latest)下载 **`TideDock-1.4-Windows-x64.zip`**。`Source code` 压缩包是给开发者的源码。
2. 右键选择「全部解压」，存放到准备长期保留的本机文件夹。双击 `TideDock.exe` 启动。
3. 首次启动默认暂时隐藏 Windows 任务栏。再次双击程序打开设置。在「系统」中可保留原任务栏或开启登录自启。

| 想做什么 | 操作 |
| --- | --- |
| 切换窗口 | 悬停应用图标，单击目标缩略图。预览右上角的 **×** 请求关闭对应窗口。 |
| 整理程序坞 | 拖入本机应用或快捷方式来固定，拖动图标排序，右键取消固定。 |
| 使用系统功能 | 上箭头打开托盘，音量或电量打开快捷设置，时间打开日历。最右侧的显示器按钮切换桌面。 |
| 自定义 | 右键应用图标打开「程序坞设置…」，分别调整透明度、滚轮、预览、消息角标和时钟。 |
| 键盘操作 | **Ctrl + Alt + 空格** 唤出，方向键选择，Enter 打开，Esc 收起。 |

**退出与恢复**　按 **Ctrl + Alt + F12** 退出并恢复原任务栏。也可双击解压目录里的 `Restore-Taskbar.cmd`。退出后确认任务栏恢复，再移动或删除程序目录。

[查看完整中文指南，了解回收文件、更新、卸载和隐私设置](使用说明.md)

## Quick start

TideDock keeps a small row of icons on the desktop and hides while you work in an app. Move the pointer to the bottom center of the primary display to reveal the dock. Move across icons to magnify them, then pause to see live window previews.

1. Download **`TideDock-1.4-Windows-x64.zip`** from [Releases](https://github.com/jim5418/TideDock/releases/latest). The separate **Source code** archives contain the developer files.
2. Choose **Extract All** and keep the extracted folder in a permanent local location. Double-click `TideDock.exe`.
3. On first launch, TideDock temporarily hides the Windows taskbar. Double-click the executable again to open settings. Under **系统** (System), you can keep the original taskbar visible or enable startup at sign-in.

| Task | Action |
| --- | --- |
| Switch windows | Hover over an app, then click a thumbnail. The **×** in the top-right corner asks that window to close. |
| Organize apps | Drag a local app or shortcut onto the dock to pin it. Drag to reorder or right-click to unpin. |
| Use system controls | Click the up arrow for the tray, volume or battery for Quick Settings, and the time for the calendar. The monitor icon at the far right toggles the desktop. |
| Customize | Right-click an app and choose **程序坞设置…** to adjust opacity, wheel navigation, previews, badges, or the clock. |
| Navigate by keyboard | Press **Ctrl + Alt + Space**, select with the arrow keys, then press Enter to open or Esc to dismiss. |

**Exit and restore the taskbar** with **Ctrl + Alt + F12** or double-click `Restore-Taskbar.cmd` in the extracted folder. Verify that the taskbar is back before moving or deleting the folder.

[Read the English guide for recycling files, updates, removal, privacy, and Chinese menu labels](User-Guide.md)

## 设置预览 · Settings

<p align="center">
  <img src="docs/Settings.png" width="680" alt="TideDock 外观设置 · Appearance settings with a live preview, opacity, icon size and magnification controls">
</p>

## 兼容性与隐私 · Compatibility and privacy

- **环境 / Platform**　Windows 11 x64，主显示器，.NET Framework 4.8 或更高版本。Windows 11 x64, primary display, .NET Framework 4.8 or later.
- **语言 / Language**　当前程序界面为简体中文。The interface is in Simplified Chinese. Both guides ship with the portable app.
- **离线 / Offline**　窗口预览和设置均留在本机，无需账号。Previews and preferences stay on your PC. Apps you launch may use the network.
- **范围 / Limits**　角标取决于应用提供的提醒。独占全屏和受保护窗口可能限制预览。Badges depend on app signals. Exclusive full-screen or protected windows may restrict previews.
- **发行 / Release**　当前可执行文件未进行代码签名。The executable is unsigned. Each release includes a SHA-256 checksum for the portable archive.
