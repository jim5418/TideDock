# TideDock 1.4.1 User Guide

[简体中文](使用说明.md) · **English** · [Project home](https://github.com/jim5418/TideDock) · [Latest release](https://github.com/jim5418/TideDock/releases/latest)

TideDock is a portable dock for the primary display on Windows 11 x64. The main interface is in Simplified Chinese. The startup prompt is in Chinese and English. The dock works offline without an account or installer.

## First launch

1. Download [`TideDock-1.4.1-Windows-x64.zip`](https://github.com/jim5418/TideDock/releases/download/v1.4.1/TideDock-1.4.1-Windows-x64.zip) from the [release page](https://github.com/jim5418/TideDock/releases/tag/v1.4.1).
2. Right-click the ZIP, select **Extract All**, and choose a dedicated local folder you plan to keep. Leave `TideDock.exe`, `Restore-Taskbar.cmd`, and both guides together in that folder.
3. Double-click the extracted `TideDock.exe`. On the first manual launch, TideDock asks once about starting at sign-in if this copy is not already registered. Choose **允许自启 / Allow** to enable it. **暂不开启 / Skip**, closing the prompt, or pressing Esc leaves it off.
4. By default, TideDock temporarily hides the Windows taskbar. Move the pointer to the **center of the bottom edge of your primary display** to reveal the dock. Move across icons to try magnification. The dock hides when you move away while using an app. A small row stays visible on the desktop by default.

To hide the dock on the desktop too, double-click `TideDock.exe` again. Under **交互** (Interaction), turn off **在桌面上保留一排小图标**. To keep the Windows taskbar visible alongside the dock, open **系统** (System) and turn off **暂时隐藏 Windows 任务栏**.

## Apps and windows

| Goal | How to do it |
| --- | --- |
| Open or switch apps | Point at an icon or use the mouse wheel over the dock to select one, then click. If an app has a single window already in front, click again to minimize it. |
| Preview or switch windows | One dot under an icon means one window. Two dots mean multiple windows. Hover to preview, then click a thumbnail to switch. Use the wheel or arrows to browse additional pages. |
| Close one window | Click **×** (关闭此窗口) at the top right of its preview. This requests a normal close. Respond to any save prompt in the app. To dismiss the preview alone, move the pointer away. |
| Choose from a list | Right-click the icon and select a window title. If you turn off **悬停时预览窗口** under **交互**, clicking an app with multiple windows also opens this list. |
| Find a tab | In Google Chrome, choose **搜索标签页** to open Chrome’s own tab search. |
| Request a new window | Middle-click or Shift-click the app icon. The app decides whether to open another window. |
| Use the keyboard | Press **Ctrl + Alt + Space** to bring up the dock. Use the arrow keys to select, Enter to open, and Esc to dismiss. If the shortcut is unavailable, use the bottom edge. |

## Pin and arrange icons

- Drag a local app, shortcut, file, or folder to the app area of the dock. Release when you see **固定到程序坞** (Pin to dock). You can also right-click an existing icon and select **添加应用或快捷方式…** (Add app or shortcut).
- Right-click a running app and choose **固定到程序坞**. Drag pinned icons to reorder them.
- Right-click and choose **取消固定** (Unpin) to remove a pin. The original file or app stays in place. A running app may still appear on the dock.

## System tray and Recycle Bin

**System tray.** Click the up arrow on the right or right-click an app icon and choose **系统托盘**. If Windows does not provide a hidden-icons menu, open **系统**, turn off **暂时隐藏 Windows 任务栏**, and use the original taskbar to access the tray.

**System panels.** Click the network, volume, or battery indicator to open Quick Settings. Click the time or date for notifications and the calendar. Click **显示桌面** (Show desktop) to switch between the desktop and your previous windows.

**Recycle files.** Click the **回收站** icon to open the Windows Recycle Bin. To move files there, follow these steps.

1. Drag regular files from a local fixed drive onto the Recycle Bin icon. Release when you see **松开后确认移到回收站** (Release to confirm).
2. Check the total and file paths in the confirmation dialog. It lists up to six paths. If unsure, cancel and use smaller batches. Files begin moving only after you confirm.
3. Folders, network locations, sync folders, symbolic links, and system files are unsupported. If recycling fails, TideDock stops without switching to permanent deletion. Check both the source folder and Recycle Bin if a batch stops partway through. Some files may already have moved.

## Settings and startup

While TideDock is running, double-click `TideDock.exe` again or right-click a dock icon and choose **程序坞设置…** (Dock settings). Changes take effect immediately and save automatically. **完成** (Done) closes the settings window and leaves the dock running.

| Page | Controls |
| --- | --- |
| 外观 · Appearance | Dark background, opacity, icon size, hover magnification, zoom level, and app names. Try the preview at the top. **恢复默认外观** resets only this page. |
| 交互 · Interaction | Desktop visibility, auto-hide in apps, hide delay, full-screen edge activation, wheel selection and direction, window previews, and preview delay. |
| 显示项目 · Visible items | Running apps, indicator dots, Start, Show desktop, Downloads, Recycle Bin, and individual system indicators. |
| 系统 · System | Windows taskbar, sign-in startup, badges, and brief alert icons. Keyboard shortcuts are listed here too. |

**Startup at sign-in.** Under **系统** (System), toggle **登录 Windows 时启动 TideDock** at any time. This applies only to your Windows account and requires no administrator rights. A registered copy skips the prompt and starts silently at sign-in. Before moving the folder, turn startup off. Launch TideDock from the new location and turn it back on.

If you manually disabled startup in Windows, TideDock respects that choice. If the dock does not start at sign-in, check TideDock in [Windows Settings → Apps → Startup](https://support.microsoft.com/en-us/windows/experience/startup-boot/configure-startup-applications-in-windows).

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

- Exclusive full-screen, protected, or elevated windows may prevent previewing, switching, or closing. Use the app’s controls in that case.
- The network icon reflects local connectivity only. Badges depend on information supplied by each app. **清除程序坞提醒** dismisses the dock alert and leaves the message’s read status unchanged.
