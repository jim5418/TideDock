<p align="center">
  <img src="docs/Logo.png" width="84" alt="TideDock">
</p>

<h1 align="center">TideDock · 潮汐程序坞</h1>

<p align="center">
  Windows 11 x64 · 免安装 · 离线运行<br>
  A portable Windows dock with six themes, live window previews and an optional top menu bar.
</p>

<p align="center">
  <strong><a href="https://github.com/jim5418/TideDock/releases/download/v1.9.8/TideDock-1.9.8-Windows-x64.zip">下载 Windows 版 · Download for Windows</a></strong>
  &nbsp; · &nbsp; <a href="https://github.com/jim5418/TideDock/releases/tag/v1.9.8">v1.9.8 · Release notes</a>
</p>

<p align="center">
  <a href="使用说明.md">中文使用说明</a> &nbsp; · &nbsp;
  <a href="User-Guide.md">English user guide</a> &nbsp; · &nbsp;
  <a href="docs/Build.md">源码构建 · Build from source</a>
</p>

## 流星 · Comet

<p align="center">
  <img src="docs/Comet.gif" width="620" alt="流星从菜单文字下方和图标上方掠过 · A comet sweeps below a menu title and above a Dock icon">
</p>

在「风格与动效 → 点击动效」或「Menu Bar → 动效 → 点击反馈」选择 **流星**。两处可以分别设置。光尾跟随各自的点缀色，点击后只播放一次，关闭 Windows 动画时停用。

Choose **Comet** under **Style & motion → Click effect** or **Menu Bar → Effects → Click**. Each bar uses its own accent and plays the effect once per click. Turning off Windows animations disables the effect.

## 主题画廊 · Theme gallery

<p align="center">
  <img src="docs/Themes.png" width="680" alt="六套主题与程序坞预览 · TideDock theme gallery and dock preview">
</p>

打开「程序坞设置」，在 **晴海、暮樱、薄荷湾、流萤、橘子洲、极夜** 中选一套预览。插画不会替换桌面壁纸。勾选「同步菜单栏颜色」可让顶部菜单栏一同换色，点 **应用主题** 后生效。

- **Dock 主题**　关闭画廊右上角的开关可切回普通 Dock，重新开启可恢复主题。菜单栏底色和布局保持不变。
- **撤销主题**　恢复上次应用主题前的外观。重启后仍可撤销一次。

Open **程序坞设置** (Dock settings) to preview six themes. The illustrations leave your wallpaper untouched. To include the menu bar background, select **同步菜单栏颜色** (Match menu bar color) before choosing **应用主题** (Apply theme).

- **Dock 主题** (Dock theme) at the top right switches between the regular dock and your theme. The menu bar background and layout stay the same.
- **撤销主题** (Undo theme) restores the previous look once, even after a restart.

![TideDock hovering over sample apps and sliding out of view](docs/TideDock.gif)

## Menu Bar · 顶部菜单栏

在 **程序坞设置 → Menu Bar → 外观 → 系统状态位置** 选择 **顶部菜单栏**，把系统状态移到主屏顶端。应用启动栏留在底部。在「显示项目」里分别开关托盘、网络、音量、电量、日期和时间。首次使用默认选「底部程序坞」，升级时保留原布局。

Under **程序坞设置 → Menu Bar → 外观 → 系统状态位置** (Settings → Menu Bar → Appearance → System status location), choose **顶部菜单栏** (Top menu bar) to move system status to the top of the primary screen. The app launcher stays at the bottom. Use **显示项目** (Visible items) to toggle the tray, network, volume, battery, date and time. New installations default to the bottom dock. Upgrades preserve your layout.

![顶部菜单栏 · TideDock menu bar with the active app, window menus, search and system status](docs/MenuBar.png)

- **左侧**　左上角用常规字重显示应用名，过长时以省略号截断。切换对话、文档或网页时，应用名保持不变。单击图标打开 TideDock 菜单。单击应用名可操作当前窗口，有多个窗口时可按原始标题选择。部分应用还提供「文件」和「编辑」快捷操作。
- **右侧**　放大镜打开 Windows 搜索。单击网络、音量或电量打开 Windows 快捷设置，单击日期或时间打开通知与日历。

- **Left**　The app name uses regular text and ends in an ellipsis if space runs out. It stays the same across chats, documents and tabs. Click the icon for the TideDock menu. Click the app name for window controls or to choose between multiple windows by title. Some apps also offer **File** and **Edit** shortcuts.
- **Right**　The magnifying glass opens Windows Search. Click network, volume or battery for Windows Quick Settings, or the date or time for notifications and the calendar.

### 自动隐藏 · Auto-hide

想让菜单栏只在桌面常驻，选 **Menu Bar → 外观 → 自动隐藏 → 使用应用时**。打开应用后，将指针移到主屏顶边并稍停即可唤出。移开后菜单栏收起。

To keep the bar visible only on the desktop, select **Menu Bar → Appearance → Auto-hide → In apps**. In an app, pause at the top edge of the primary display to reveal the bar. Move away to hide it.

| 模式 · Mode | 菜单栏行为 | Menu bar behavior |
| --- | --- | --- |
| 仅全屏时 · Full screen | 默认。普通窗口和最大化窗口保留菜单栏，全屏时收起。 | Default. Stays visible above normal and maximized windows. Hides in full screen. |
| 使用应用时 · In apps | 桌面常驻，使用应用时收起，不预留顶部空间。 | Visible on the desktop. Hides in apps without reserving space. |
| 始终 · Always | 桌面和应用内都自动隐藏，不预留顶部空间。 | Hides everywhere without reserving space. |
| 从不 · Never | 全屏时也保持显示。 | Stays visible even in full screen. |

全屏时，程序坞即使平时常驻也会收起。将指针移到主屏底边中央即可唤出。开启 **交互 → 全屏时停用屏幕边缘唤出** 会停用上下边缘唤出，菜单栏的「从不」仍然有效。

In full screen the Dock hides even if you normally keep it visible. Move to the bottom center to reveal it. **Interaction → Disable edge activation in full screen** disables both edge gestures. **Never** still keeps the menu bar visible.

### 颜色与不透明度 · Colors and opacity

**Dock 外观** 和 **Menu Bar** 可分开调色。两者默认「跟随系统」，也可选预设色、打开取色器或输入 HEX 色值。菜单栏默认高 **20 个逻辑像素**，可调至 18–34。程序坞底板不透明度默认 **42%**，可调至 10–95%。

Customize **Dock 外观** (Dock appearance) and **Menu Bar** independently. Each follows the Windows light or dark theme by default. Pick a swatch, use the color picker or enter a hex code. The menu bar defaults to **20 logical pixels** (18–34). Dock opacity defaults to **42%** (10–95%).

**Menu Bar → 外观 → 当前应用图标** 默认开启。切换应用时，左上角的图标和应用名称一起更新。浏览器显示浏览器图标，切换网页不会换成网站图标。回到桌面、读不到图标或关闭选项时，显示 TideDock 波浪标志。单击此处始终打开 TideDock 菜单。

**Menu Bar → 外观 → 跟随顶部背景** 首次安装默认关闭，升级沿用原来的取色开关。开启后，TideDock 从屏幕顶部可见范围最宽的窗口标题栏取色。比如微信小窗浮在最大化的浏览器上，菜单栏仍显示微信图标和名称，底色跟随浏览器。无法取色时使用基础色。取色只在本机进行，不保存图像。

**窗口不透明度** 和 **桌面不透明度** 可分别调至 0–100%。窗口占据顶边最宽区域时默认 **100%**，升级保留已有值。壁纸占据顶边最宽区域时默认 **0%**，图标和文字仍然可见，壁纸色调仅用于调整文字对比度。两项都独立于取色开关。悬停或用键盘选中桌面滑块可预览，单击旁边的「恢复默认」只重置这一项。**底部分隔线** 默认关闭，可单独开启。

**Menu Bar → Appearance → Active app icon** is on by default. The leftmost icon changes with the app name. Browsers keep their own icon across tabs. On the desktop, when an icon is unavailable, or when the switch is off, the TideDock wave appears. Clicking this spot always opens the TideDock menu.

**Menu Bar → Appearance → Match top edge** is off on new installs and retains your previous color matching preference on upgrade. TideDock samples the title bar of the window with the widest visible stretch along the top edge. If WeChat floats over a maximized browser, the menu bar shows WeChat’s icon and name but matches the browser’s color. It falls back to the base color when sampling is unavailable. Sampling stays local and saves no images.

**Window opacity** and **Desktop opacity** each range from 0–100%, independent of color matching. Window opacity defaults to **100%** and keeps your previous value on upgrade. When wallpaper covers the widest stretch at the top, desktop opacity defaults to **0%**. Icons and text remain visible. The wallpaper tone only guides text contrast. Hover over the desktop slider or focus it with the keyboard to preview. Click **Reset** beside a slider to reset just that value. **Bottom divider** remains optional and off by default.

<p align="center">
  <img src="docs/MenuSettings.png" width="680" alt="Menu Bar 设置 · Status location, auto-hide, color, opacity and height">
</p>

### 菜单栏动效 · Menu bar effects

![菜单栏悬停、点击与展开动效 · Menu bar hover, click and opening effects](docs/MenuEffects.gif)

**Menu Bar** 默认打开「外观」。切到「动效」，在示例栏里悬停、点击，或点「演示动效」即可试用，不会启动应用。动效支持离线使用，关闭总开关或 Windows 动画后显示静态效果。

**Menu Bar** opens on **外观** (Appearance). Switch to **动效** (Effects) and hover or click in the sample bar, or choose **演示动效** (Try effects) to preview the animation without launching apps. Effects work offline and stay static when you turn off the master switch or Windows animations.

| 设置 · Setting | 可选项 · Options | 默认 · Default |
| --- | --- | --- |
| 悬停样式 · Hover | 滑块、光轨、柔光 · Slide, light trail, soft glow | 滑块 · Slide |
| 点击反馈 · Click | 涟漪、星芒、流星、无 · Ripple, Sparkle, Comet, None | 涟漪 · Ripple |
| 菜单展开 · Open | 轻落、淡入、无 · Glide down, fade in, none | 轻落 · Glide down |
| 动效颜色 · Accent | 跟随 Dock、12 种预设色或自定义 · Follow Dock, 12 presets or a custom color | 跟随 Dock · Follow Dock |
| 动效强度 · Intensity | 20–100% | 75% |

**风格与动效 → 点缀色** 和 **Menu Bar → 动效 → 动效颜色** 都有 12 种预设色，含纯黑和纯白。点 **＋** 可调色相、饱和度、明暗，或输入 HEX 色值。选「跟随 Dock」时，切换 Dock 主题也会同步菜单栏动效颜色。

Both **风格与动效 → 点缀色** (Style & motion → Accent) and **Menu Bar → 动效 → 动效颜色** (Effects → Accent) offer 12 presets including pure black and white. Click **＋** to adjust hue, saturation and brightness or enter a hex code. With **跟随 Dock** (Follow Dock), the menu bar effects track the Dock accent when you switch themes.

<details>
<summary>菜单栏动效设置 · Menu bar effects settings</summary>

<p align="center">
  <img src="docs/MenuEffects.png" width="680" alt="菜单栏动效设置与示例栏 · Menu bar effects settings and interactive preview">
</p>
</details>

## 快速开始

桌面默认保留一排小图标。打开小窗口后，只要底部仍露出足够的桌面空间，程序坞就会保持显示。前台或后方窗口一旦挡住程序坞所在区域，它就会自动收起。将鼠标移到主屏幕底边中央即可唤出。

1. 在[发布页](https://github.com/jim5418/TideDock/releases/tag/v1.9.8)下载 **`TideDock-1.9.8-Windows-x64.zip`**。
2. 右键选择「全部解压」，存放到准备长期保留的本机文件夹。双击 `TideDock.exe` 启动。默认会暂时隐藏 Windows 任务栏。
3. 首次手动启动时，若当前程序尚未注册登录自启，TideDock 会询问一次。选择「允许自启」即可开启。选择「暂不开启」、关闭弹窗或按 Esc 都不会开启。

再次双击程序打开设置。在 **系统 → 界面语言** 可切换中文或 English。首次启动跟随 Windows 显示语言，之后记住你的选择。「系统」也可以切换登录自启或保留原任务栏。自启只对当前 Windows 账号生效，无需管理员权限。已注册的程序不会重复询问，登录时静默启动。如果你曾在 Windows 中手动禁用 TideDock 自启，程序会保留该选择。若登录后没有自动启动，请在「Windows 设置 → 应用 → 启动」中检查 TideDock。

| 想做什么 | 操作 |
| --- | --- |
| 设置窗口 | 拖动边框调整大小，双击标题栏切换最大化和还原。右上角可最小化，单击程序坞中的 TideDock 图标即可还原。 |
| 显示与隐藏 | 在「交互」中关闭「底部有空位时保持显示」，即可在使用应用时始终自动隐藏。此选项需要同时开启「在桌面上保留一排小图标」和「使用应用时自动隐藏程序坞」。 |
| 切换窗口 | 横向移动鼠标放大图标，悬停应用图标时显示缩略图。再悬停缩略图可在主屏预览大窗口。移开鼠标恢复原画面，单击缩略图才切换窗口。单击标题行右侧的 **×** 可请求关闭该窗口。 |
| 选择缩略图 | 缩略图的位置会随图标实际大小调整。斜着移向缩略图、途中短暂停顿时，预览仍保持展开。停在「×」或 Chrome 的放大镜上时，只保留缩略图。 |
| 窗口标题 | 缩略图沿用 Windows 窗口标题，保留末尾的应用名，同名窗口不另加编号。标题显示不全时，把鼠标停在标题上即可查看全文。 |
| 预览大小 | 缩略图画面参照 Windows 原生预览，最大为 200 × 110 逻辑像素。大窗口预览尽量保留原尺寸和位置，过大时按比例缩小到主屏范围内。 |
| 多窗口顺序 | 同一应用的新窗口依次排在右侧，切换焦点不会打乱顺序。启动程序坞前已打开的窗口，按当时的叠放层级估算初始顺序。 |
| 查找标签页 | 单击 Chrome 缩略图标题行的放大镜，或右键单击 Chrome 图标并选择「搜索标签页」。 |
| 固定应用 | 拖入本机应用或快捷方式即可固定，右键单击图标可取消固定。 |
| 拖动排序 | 按住图标横向拖动，标记指示落点。向上拖出程序坞再松手即可取消。顺序保存在本机。 |
| 分区规则 | 固定项和正在运行的应用各自在区内排序。右侧可交换下载和回收站的位置。桌面按钮始终在最右侧，状态区不参与排序。 |
| 运行中的应用 | 拖动应用不会将它固定。关闭后图标消失，重新打开时优先按手动顺序排列，新应用排在后面。 |
| 使用系统功能 | 在所选位置单击托盘箭头可查看隐藏图标。单击音量或电量打开快捷设置，单击时间打开日历。程序坞最右侧的显示器按钮切换桌面。 |
| 自定义 | 右键应用图标打开「程序坞设置…」，调整透明度、滚轮、消息角标和时钟。在「交互」中可单独关闭「悬停缩略图时预览大窗口」，保留缩略图。 |
| 还原单项 | 每个滑杆旁都有「恢复默认」按钮。悬停可查看默认值，当前值已是默认值时按钮变灰。单击只还原该数值，其他开关和固定应用保持不变。 |
| 键盘操作 | **Ctrl + Alt + 空格** 唤出，方向键选择，Enter 打开，Esc 收起。 |

**退出与恢复**　按 **Ctrl + Alt + F12** 退出并恢复原任务栏。也可双击解压目录里的 `Restore-Taskbar.cmd`。退出后确认任务栏恢复，再移动或删除程序目录。

[查看完整中文指南，了解回收文件、更新、卸载和隐私设置](使用说明.md)

## Quick start

By default, a row of small icons stays visible on the desktop. The dock stays in place when a small window leaves its area clear. It hides if any window covers that area, even one behind the active window. Move the pointer to the bottom center of the primary display to reveal it.

1. Download **`TideDock-1.9.8-Windows-x64.zip`** from the [release page](https://github.com/jim5418/TideDock/releases/tag/v1.9.8).
2. Choose **Extract All** and keep the folder in a permanent local location. Double-click `TideDock.exe`. By default, TideDock temporarily hides the Windows taskbar.
3. On the first manual launch, TideDock asks once about starting at sign-in if this copy is not already registered. Choose **Allow** to enable it. **Not Now**, closing the prompt, or pressing Esc leaves it off.

Double-click the executable again and open **System → Language** (系统 → 界面语言) to choose **English** or **中文**. TideDock starts with the Windows display language and remembers your selection. **System** also lets you change startup or keep the taskbar visible. Startup applies only to your Windows account and needs no administrator rights. Registered copies skip the prompt and start silently at sign-in. If you manually disabled startup in Windows, TideDock respects that choice. If the dock does not start at sign-in, check TideDock in **Windows Settings → Apps → Startup**.

| Task | Action |
| --- | --- |
| Settings window | Drag an edge to resize. Double-click the title bar to maximize or restore. After minimizing, click the TideDock icon in the Dock to bring settings back. |
| Dock visibility | To always auto-hide in apps, turn off **底部有空位时保持显示** (Stay visible when space is clear) under **交互** (Interaction). This option requires both **在桌面上保留一排小图标** (Keep small icons on the desktop) and **使用应用时自动隐藏程序坞** (Auto-hide the Dock in apps). |
| Switch windows | Move across icons to magnify them. Hover over an icon to see thumbnails, then over a thumbnail for a larger preview. Move away to restore the previous view. Click the thumbnail to switch, or click **×** on the right of the title row to request a close. |
| Select a thumbnail | Thumbnails sit just above the scaled icons and stay open as you move diagonally or pause briefly. Hovering over **×** or Chrome’s search button keeps the thumbnails visible without showing a full-size preview. |
| Window titles | Thumbnails show the title Windows reports for each window, including any app name at the end. TideDock adds no numbers to identical titles. Hover over a shortened title to read it in full. |
| Preview size | Thumbnail images follow the Windows preview layout and fit within 200 × 110 logical pixels. The larger preview keeps the original size and position where possible and scales down proportionally to fit the primary display. |
| Window order | New windows for the same app appear on the right. Switching focus keeps the order intact. TideDock estimates the initial order of windows already open at startup from their stacking order. |
| Find a tab | Click the magnifying glass in the Chrome thumbnail title row, or right-click the Chrome icon and choose **搜索标签页** (Search tabs). |
| Pin apps | Drag a local app or shortcut onto the dock to pin it. Right-click its icon to unpin it. |
| Reorder icons | Hold an icon and drag it horizontally. A marker shows where it will land. To cancel, drag up out of the dock and release. TideDock saves the order locally. |
| Dock sections | Reorder pinned items and running apps within their own sections. On the right, you can swap Downloads and Recycle Bin. The desktop button stays at the far right of the dock. Status items move together through settings. |
| Running apps | Dragging a running app leaves it unpinned. Its icon disappears when you close it. Reopened apps follow your saved order, with new apps at the end. |
| Use system controls | Click the tray arrow for hidden icons, volume or battery for Quick Settings, and the time for the calendar. The monitor icon at the far right of the dock toggles the desktop. |
| Customize | Right-click an app and choose **Dock Settings…** to adjust opacity, wheel navigation, badges, or the clock. Under **交互** (Interaction), turn off **Preview full windows when hovering over thumbnails** to keep thumbnails without the larger preview. |
| Reset a slider | Hover over **恢复默认** (Reset) beside a slider to see its default. The button is gray at the default value. Clicking it resets only that slider and leaves switches and pinned apps unchanged. |
| Navigate by keyboard | Press **Ctrl + Alt + Space**, select with the arrow keys, then press Enter to open or Esc to dismiss. |

**Exit and restore the taskbar** with **Ctrl + Alt + F12** or double-click `Restore-Taskbar.cmd` in the extracted folder. Verify that the taskbar is back before moving or deleting the folder.

[Read the English guide for recycling files, updates, removal and privacy](User-Guide.md)

## 设置预览 · Settings

<p align="center">
  <img src="docs/Settings.png" width="680" alt="Dock 外观 · Dock appearance, color, opacity, icon size and magnification">
</p>

### 风格与动效 · Style & motion

![四种风格下的悬停和点击效果 · Hover and click effects in all four styles](docs/Styles.gif)

默认沿用「经典玻璃」和点击时的「轻弹」。在「风格与动效」页顶部横向移过示例图标，查看高亮与放大效果。单击图标可试用动效，不会打开应用。

- 底板可选「经典玻璃」「分段胶囊」「极光渐变」「悬浮图标」。选择「悬浮图标」时，留在程序坞的系统状态有独立的小底板。
- 点缀色也用于窗口预览的悬停高亮和菜单选中项。「悬停柔光」可单独开关。点击动效有轻弹、涟漪、星芒、流星，也可关闭。
- 在「显示项目」开启「运行标识」后，可选圆点或短线。「突出当前应用」默认开启，当前应用的标识会变成较长的渐变条，多个窗口时分为两段。缩略图标题可放在上方或下方。

「收藏当前」将此页的组合保存到本机唯一的收藏位，再次收藏会覆盖旧组合。用「应用收藏」重新套用。底部的「恢复默认风格」只重置此页，保留收藏、「Dock 外观」和「Menu Bar」设置。

<p align="center">
  <img src="docs/Styles.png" width="680" alt="TideDock 风格与动效 · Interactive dock preview, backgrounds, accent colors and click effects">
</p>

TideDock keeps the classic glass background and gentle bounce on click by default. Open **风格与动效** (Style & motion) and move across the sample icons at the top to preview highlights and magnification. Click an icon to try the effect without launching an app.

- Choose Classic glass, Capsules, Aurora, or Floating icons. With floating icons, status items get a small background if you keep them in the dock.
- The accent also highlights hovered window previews and selected menu items. Toggle hover glow separately. For clicks, choose Bounce, Ripple, Sparkle, Comet or no effect.
- Enable running indicators under **显示项目** (Visible items) to use dots or short lines. **突出当前应用** (Highlight active app) is on by default. It replaces the active app’s indicator with a longer gradient line, split in two for multiple windows. Place thumbnail titles above or below previews.

**收藏当前** saves the settings on this page as one local favorite, replacing any previous favorite. **应用收藏** reapplies it. **恢复默认风格** at the bottom resets only this page, keeping your favorite, Dock appearance and Menu Bar settings intact.

<details>
<summary>交互设置与单项恢复 · Interaction settings and per-slider defaults</summary>

<p align="center">
  <img src="docs/Interaction.png" width="680" alt="收起延迟与预览等待时间 · Reset hide and preview delays independently">
</p>
</details>

<details>
<summary>语言选择 · Language settings</summary>

<p align="center">
  <img src="docs/Language.png" width="725" alt="系统 → 界面语言 · System → Language">
</p>
</details>

<details>
<summary>首次启动授权框 · First-launch prompt</summary>

<p align="center">
  <img src="docs/Startup.png" width="456" alt="TideDock 登录自启确认框 · Optional sign-in startup prompt">
</p>
</details>

## 兼容性与隐私 · Compatibility and privacy

- **环境 / Platform**　Windows 11 x64，主显示器，.NET Framework 4.8 或更高版本。Windows 11 x64, primary display, .NET Framework 4.8 or later.
- **语言 / Language**　首次启动跟随 Windows 显示语言，在「系统 → 界面语言」选择中文或 English。TideDock follows the Windows display language on first launch and remembers your choice under **System → Language**.
- **离线 / Offline**　窗口预览和设置均留在本机，无需账号。Previews and preferences stay on your PC. Apps you launch may use the network.
- **显示限制 / Display limits**　独占全屏应用可能阻止两栏显示。Windows 安全桌面不提供两栏。Exclusive full-screen apps may block both bars. Neither bar appears on the Windows secure desktop.
- **预览与角标 / Previews and badges**　角标取决于应用提供的提醒。受保护或最小化的窗口可能只显示最后一帧，或无法预览。Badges depend on app signals. Protected or minimized windows may show only the last frame or no preview.
- **发行 / Release**　当前可执行文件未进行代码签名。The executable is unsigned. Each release includes a SHA-256 checksum for the portable archive.
