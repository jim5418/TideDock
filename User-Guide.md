# TideDock 1.8.0 User Guide

[简体中文](使用说明.md) · **English** · [Project home](https://github.com/jim5418/TideDock) · [Latest release](https://github.com/jim5418/TideDock/releases/latest)

TideDock is a portable dock for the primary display on Windows 11 x64. The main interface is in Simplified Chinese. The startup prompt is in Chinese and English. The dock works offline without an account or installer.

## First launch

1. Download [`TideDock-1.8.0-Windows-x64.zip`](https://github.com/jim5418/TideDock/releases/download/v1.8.0/TideDock-1.8.0-Windows-x64.zip) from the [release page](https://github.com/jim5418/TideDock/releases/tag/v1.8.0).
2. Right-click the ZIP, select **Extract All**, and choose a dedicated local folder you plan to keep. Leave `TideDock.exe`, `Restore-Taskbar.cmd`, and both guides together in that folder.
3. Double-click the extracted `TideDock.exe`. On the first manual launch, TideDock asks once about starting at sign-in if this copy is not already registered. Choose **允许自启 / Allow** to enable it. **暂不开启 / Skip**, closing the prompt, or pressing Esc leaves it off.
4. By default, TideDock temporarily hides the Windows taskbar and keeps a row of small icons on the desktop. The dock stays in place when a small window leaves its area clear. It hides if any window covers that area, even one behind the active window. Move the pointer to the bottom center of the primary display to reveal it. Move across the icons to try magnification.

Double-click `TideDock.exe` again to open settings.

- To always auto-hide in apps, turn off **底部有空位时保持显示** (Stay visible when space is clear) under **交互** (Interaction). This option requires both **在桌面上保留一排小图标** (Keep the dock on the desktop) and **使用应用时自动隐藏程序坞** (Auto-hide in apps).
- To hide the dock on the desktop too, turn off **在桌面上保留一排小图标** under **交互**.
- To keep the Windows taskbar visible, turn off **暂时隐藏 Windows 任务栏** under **系统** (System).

## 主题画廊 · Theme gallery

Settings opens on the theme gallery. Click a card to preview a theme in Settings. Click **查看当前** (View current look) to compare it with your setup. Your desktop wallpaper stays the same.

| Theme | Dock style | Accent | Click effect |
| --- | --- | --- | --- |
| 晴海 · Sunny sea | Classic glass | 海蓝 · Ocean blue | Ripple |
| 暮樱 · Cherry dusk | Aurora gradient | 樱粉 · Blossom pink | Sparkle |
| 薄荷湾 · Mint bay | Segmented capsules | 青绿 · Teal | Bounce |
| 流萤 · Fireflies | Aurora gradient | 鸢尾 · Iris | Sparkle |
| 橘子洲 · Orange isle | Segmented capsules | 橘红 · Red-orange | Ripple |
| 极夜 · Polar night | Classic glass | 碧波 · Turquoise | None |

- **应用主题** (Apply theme) applies the combination above, the dock color, hover glow and indicator style. To keep the current menu bar background, clear **同步菜单栏颜色** (Match menu bar color) before applying.
- Your menu height, opacity for both bars, status location, thumbnail title position, saved favorite and active app highlight setting stay the same.
- **撤销主题** (Undo theme) restores the look you had before you applied the last theme. One undo is available even after restarting TideDock. If you left the menu bar color out, undo leaves it alone too.

## Menu Bar and system status location

1. Right-click an app icon on the dock, choose **程序坞设置…** (Dock settings) and open **Menu Bar** in the sidebar.
2. Under **系统状态位置** (System status location), choose **顶部菜单栏** (Top menu bar) or **底部程序坞** (Bottom dock). App icons stay at the bottom. New installations default to the bottom dock. Upgrades preserve your layout.
3. Open **显示项目** (Visible items) to toggle the tray, network, volume, battery, date and time. TideDock remembers your switches across layouts and displays the indicators in one location at a time.

**Left side**　Open settings from the TideDock icon or select **将状态移回底部** (Move status back to the dock). Click the app name to pick one of its windows, newest last. Use **前往** (Go) to open common locations and **窗口** (Window) to switch windows. Some apps also have **文件** (File) and **编辑** (Edit) shortcuts. Use the app itself to access its full set of commands.

**Right side**　The magnifying glass opens Windows Search. Tray and status icons open native Windows panels. **日期** (Date) includes the day of the week. **时间** (Time) is a separate switch.

**Maximized and full-screen windows**　Regular maximized windows fit below the menu bar. On narrow displays, some menus hide to make room for status icons. The bar hides in full screen. Pause the pointer at the top edge to reveal it unless you disabled full-screen edge activation under **交互** (Interaction). Switching back to the bottom dock or exiting TideDock releases the reserved space.

## Independent colors and opacity

| Settings page | Background | Opacity | Height |
| --- | --- | --- | --- |
| Dock 外观 (Dock appearance) | 底板颜色 (Dock color) | 10–95%, default 42% | Scales with icon size |
| Menu Bar | Menu bar color | 0–100%, default 100% | 18–34 logical pixels, default 20 |

Both backgrounds follow the Windows light or dark theme by default. On either page, pick a swatch, use the color picker or enter a hex code such as `#20304A`. TideDock chooses light or dark text based on the background. Select **跟随系统** (Follow system) to resume automatic colors for that bar. If you manually enabled a dark dock in an older version, TideDock keeps that choice.

Adjust the menu bar height to change the vertical space around labels and icons. Use 18 for the most compact layout. Opacity is independent and 100% is fully opaque. **恢复菜单栏外观** (Reset menu bar appearance) resets its color, opacity and height while preserving status location and dock settings.

## Apps and windows

| Goal | How to do it |
| --- | --- |
| Open or switch apps | Point at an icon or use the mouse wheel over the dock to select one, then click. If an app has a single window already in front, click again to minimize it. |
| Preview or switch windows | With dot indicators, one dot means one window and two dots mean multiple windows. Hover over an app icon to see thumbnails. Use the wheel or arrows to browse pages. Hover over a thumbnail for a larger preview on the primary display. Move away to restore the previous view. Only clicking the thumbnail switches windows. |
| Preview size | Thumbnail images follow the Windows preview layout and fit within 200 × 110 logical pixels. The larger preview keeps the original size and position where possible and scales down proportionally to fit the primary display. |
| Window order | New windows for the same app appear on the right. Switching focus keeps the order intact. TideDock estimates the initial order of windows already open at startup from their stacking order. |
| Close one window | Click **×** (关闭此窗口) on the right of the thumbnail title row. This requests a normal close. Respond to any save prompt in the app. To dismiss the preview alone, move the pointer away. |
| Choose from a list | Right-click the icon and select a window title. If you turn off **悬停应用图标时显示缩略图** under **交互**, clicking an app with multiple windows also opens this list. |
| Find a tab | Click the magnifying glass in the Chrome thumbnail title row, or right-click the Chrome icon and choose **搜索标签页** (Search tabs). |
| Request a new window | Middle-click or Shift-click the app icon. The app decides whether to open another window. |
| Use the keyboard | Press **Ctrl + Alt + Space** to bring up the dock. Use the arrow keys to select, Enter to open, and Esc to dismiss. If the shortcut is unavailable, use the bottom edge. |

## Pin and arrange icons

- Drag a local app, shortcut, file, or folder to the app area of the dock. Release when you see **固定到程序坞** (Pin to dock). You can also right-click an existing icon and select **添加应用或快捷方式…** (Add app or shortcut).
- Right-click a running app and choose **固定到程序坞**.
- Right-click and choose **取消固定** (Unpin) to remove a pin. The original file or app stays in place. A running app may still appear on the dock.

### Reorder icons

Hold an icon and drag it horizontally. A marker shows where it will land. Release to place it, or drag up out of the dock and release to cancel. TideDock saves your order locally.

- **Pinned items** can move within the pinned section.
- **Running apps** can move within the middle section. Dragging a running app leaves it unpinned. Its icon disappears when you close it. Reopened apps follow your saved order, with new apps at the end.
- **Shortcuts on the right** let you swap Downloads and Recycle Bin. The desktop button stays at the far right of the dock. Status items move together through settings.

## System tray and Recycle Bin

**System tray**　Click the tray arrow on the right of the dock or menu bar, or right-click an app icon on the dock and choose **系统托盘**. If Windows does not provide a hidden-icons menu, open **系统**, turn off **暂时隐藏 Windows 任务栏**, and use the original taskbar to access the tray.

**System panels**　Click the network, volume, or battery indicator to open Windows Quick Settings. Click the time or date for notifications and the calendar. Click **显示桌面** (Show desktop) on the dock to switch between the desktop and your previous windows.

**Recycle files.** Click the **回收站** icon to open the Windows Recycle Bin. To move files there, follow these steps.

1. Drag regular files from a local fixed drive onto the Recycle Bin icon. Release when you see **松开后确认移到回收站** (Release to confirm).
2. Check the total and file paths in the confirmation dialog. It lists up to six paths. If unsure, cancel and use smaller batches. Files begin moving only after you confirm.
3. Folders, network locations, sync folders, symbolic links, and system files are unsupported. If recycling fails, TideDock stops without switching to permanent deletion. Check both the source folder and Recycle Bin if a batch stops partway through. Some files may already have moved.

## Settings and startup

While TideDock is running, double-click `TideDock.exe` again or right-click a dock icon and choose **程序坞设置…** (Dock settings). Themes take effect when you choose **应用主题** (Apply theme). Other changes take effect immediately and save automatically. **完成** (Done) closes the settings window and leaves the dock running.

| Page | Controls |
| --- | --- |
| 主题画廊 · Theme gallery | Preview, apply or undo a theme. Optionally match the menu bar color. |
| Dock 外观 · Dock appearance | Background color, opacity, icon size, hover magnification, zoom level and app names. **恢复默认外观** resets only this page. |
| Menu Bar | System status location, menu bar color, opacity and height. |
| 风格与动效 · Style and motion | Try backgrounds, colors, and effects. Choose running indicators and title placement, or save a favorite. |
| 交互 · Interaction | Desktop visibility, auto-hide in apps, hide delay, full-screen edge activation, wheel selection and direction, window previews, and preview delay. Turn off **悬停缩略图时预览大窗口** to keep thumbnails without the larger preview. |
| 显示项目 · Visible items | Toggle individual system status indicators, running apps, running indicators, Start, Show desktop, Downloads and Recycle Bin. |
| 系统 · System | Windows taskbar, sign-in startup, badges, and brief alert icons. Keyboard shortcuts are listed here too. |

Hover over **恢复默认** (Reset) beside a slider to see its default. The button is gray at the default value. Clicking it resets only that slider and leaves switches and pinned apps unchanged.

- **Dock 外观 (Dock appearance)** defaults to 42% background opacity, 40 px icons and 1.85× magnification.
- **Menu Bar** defaults to 100% opacity and a height of 20 logical pixels.
- **交互 (Interaction)** defaults to a 150 ms hide delay and a 325 ms preview delay.

**Startup at sign-in.** Under **系统** (System), toggle **登录 Windows 时启动 TideDock** at any time. This applies only to your Windows account and requires no administrator rights. A registered copy skips the prompt and starts silently at sign-in. Before moving the folder, turn startup off. Launch TideDock from the new location and turn it back on.

If you manually disabled startup in Windows, TideDock respects that choice. If the dock does not start at sign-in, check TideDock in [Windows Settings → Apps → Startup](https://support.microsoft.com/en-us/windows/experience/startup-boot/configure-startup-applications-in-windows).

### 风格与动效 · Style and motion

TideDock keeps the classic glass background and gentle bounce on click by default. Move across the sample icons at the top of the page to preview highlights and magnification. Click an icon to try the effect without launching an app.

| Setting | Options |
| --- | --- |
| 底板 · Background | Choose 经典玻璃 (Classic glass), 分段胶囊 (Segmented capsules), 极光渐变 (Aurora gradient), or 悬浮图标 (Floating icons). With floating icons, status items get a small background if you keep them in the dock. |
| 点缀色 · Accent color | Choose from ten colors. Hover highlights in window previews and selected menu items use this accent too. Toggle **悬停柔光** (Hover glow) independently. |
| 点击动效 · Click effect | Choose 轻弹 (Bounce), 涟漪 (Ripple), 星芒 (Sparkle) or 无 (None). |
| 运行标识 · Running indicators | Choose 圆点 (Dots) or 短线 (Short lines). These appear only when running indicators are enabled under **显示项目** (Visible items). |
| 突出当前应用 · Highlight active app | The active app gets a longer gradient line, split in two for multiple windows. Enabled by default. Requires **显示项目 → 运行标识** (Visible items → Running indicators). |
| 缩略图标题 · Thumbnail titles | Place the title row 上方 (Above) or 下方 (Below) the preview. |

Click **收藏当前** (Save current style) to save just this page’s settings on your PC. There is one favorite slot, so saving again replaces the previous style. After trying another look, click **应用收藏** (Apply favorite) to switch back. **恢复默认风格** (Reset style) at the bottom resets only this page. Your favorite, Dock appearance and Menu Bar settings stay intact.

## Exit and restore the taskbar

- **Normal exit.** Press **Ctrl + Alt + F12** or click **退出并恢复任务栏** at the lower left of Settings. You can also right-click an app icon and choose **退出并恢复 Windows 任务栏**.
- **Unexpected exit.** While TideDock hides the taskbar, a second TideDock process watches the main one and attempts to restore the taskbar if the main process exits unexpectedly. If the taskbar originally used auto-hide, move the pointer to the bottom edge to check it.
- **Manual recovery.** Double-click `Restore-Taskbar.cmd` in the program folder. Alternatively, open PowerShell in that folder and run `.\TideDock.exe --restore`. This requests an exit if the dock is running. Otherwise, it attempts recovery from the saved taskbar state. Keep the program files and local data until you verify the taskbar is back.

## Update or remove TideDock

**Update.** Download the new ZIP from the [release page](https://github.com/jim5418/TideDock/releases/latest). If you use sign-in startup and plan to change folders, disable startup first. Exit TideDock and check that the original taskbar is back before extracting and starting the update. You can replace the program files in the original location. If you move folders, re-enable startup as needed. The same Windows account retains its preferences and pins in the local data folder.

**Remove.** Disable sign-in startup, exit, and verify that the taskbar is back. Delete the extracted TideDock folder and any shortcuts you created for it. To erase preferences, pin records, and logs as well, delete `%LOCALAPPDATA%\TideDock`. This removes local settings and leaves the pinned files and apps in place.

## Local data and limitations

Enter `%LOCALAPPDATA%\TideDock` in the File Explorer address bar. The folder contains `preferences.xml` for settings and pinned paths, `taskbar.state` when taskbar recovery data is needed, and possibly `errors.log` if an error occurred. Check logs for local paths before sharing them.

TideDock reads window titles, system status, and app-provided alert information locally. Windows supplies live thumbnails. TideDock does not upload this data or check for updates online. Apps, websites, and shortcuts you open may access the network according to their own settings.

- Protected or minimized windows may show only the last frame or no preview. Exclusive full-screen or elevated windows may restrict previewing, switching, or closing. Use the app’s controls in that case.
- The network icon reflects local connectivity only. Badges depend on information supplied by each app. **清除程序坞提醒** dismisses the dock alert and leaves the message’s read status unchanged.
