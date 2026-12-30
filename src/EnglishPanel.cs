using System;
using System.Collections.Generic;
using System.Xml;

namespace TideDock
{
    internal static class EnglishPanel
    {
        static readonly Dictionary<string, string> Labels = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "TideDock · 程序坞设置", "TideDock · Dock settings" },
            { "程序坞设置", "Dock settings" },
            { "恢复默认", "Reset" },
            { "主题画廊", "Theme gallery" },
            { "Dock 外观", "Dock appearance" },
            { "Menu Bar 顶部菜单栏", "Menu Bar" },
            { "风格与动效", "Style & motion" },
            { "交互", "Interaction" },
            { "显示项目", "Visible items" },
            { "系统", "System" },
            { "界面语言", "Language" },
            { "唤出程序坞", "Show Dock" },
            { "Ctrl + Alt + 空格", "Ctrl + Alt + Space" },
            { "退出并恢复任务栏", "Exit & restore taskbar" },
            { "最小化", "Minimize" },
            { "最大化", "Maximize" },
            { "还原", "Restore" },
            { "关闭设置", "Close settings" },
            { "完成", "Done" },

            { "Dock 主题", "Dock theme" },
            { "查看当前", "View current" },
            { "在当前外观和所选主题之间切换", "Compare the selected theme with your current look" },
            { "同步菜单栏颜色", "Match menu bar color" },
            { "只同步菜单栏底色，保留原来的高度、不透明度和显示位置", "Change only the menu bar color. Keep its height, opacity and position." },
            { "撤销主题", "Undo theme" },
            { "应用主题", "Apply theme" },

            { "底板与图标", "Background & icons" },
            { "底板颜色", "Dock color" },
            { "底板不透明度", "Dock opacity" },
            { "图标大小", "Icon size" },
            { "鼠标悬停", "On hover" },
            { "放大鼠标下方的图标", "Magnify icons on hover" },
            { "放大倍数", "Magnification" },
            { "显示应用名称", "Show app names" },
            { "恢复默认外观", "Reset appearance" },
            { "只重置外观页中的设置", "Reset Dock appearance only" },

            { "外观", "Appearance" },
            { "动效", "Effects" },
            { "系统状态位置", "System status location" },
            { "底部程序坞", "Bottom Dock" },
            { "顶部菜单栏", "Top menu bar" },
            { "顶部菜单栏 · Menu Bar", "Show system status in the top menu bar" },
            { "菜单栏外观", "Menu bar appearance" },
            { "自动隐藏", "Auto-hide" },
            { "仅全屏时", "Full screen" },
            { "使用应用时", "In apps" },
            { "始终", "Always" },
            { "从不", "Never" },
            { "全屏时自动隐藏，普通窗口和最大化窗口保留菜单栏", "Hide in full screen. Keep the menu bar visible over ordinary and maximized windows." },
            { "只在桌面上常驻，使用应用时移到屏幕顶边唤出", "Keep the menu bar on the desktop. In apps, move to the top edge to show it." },
            { "始终自动隐藏，移到屏幕顶边唤出", "Always hide the menu bar until you move to the top edge." },
            { "即使在全屏时也显示菜单栏", "Keep the menu bar visible even in full screen." },
            { "当前应用图标", "Active app icon" },
            { "在菜单栏左侧显示当前应用的图标。回到桌面或关闭此选项时显示 TideDock 波浪标志。", "Show the active app’s icon at the left of the menu bar. The TideDock wave appears on the desktop or when this option is off." },
            { "跟随顶部背景", "Match top edge" },
            { "菜单栏跟随屏幕顶部可见的窗口配色。小窗口未贴顶时，使用背后窗口的颜色。无法取色时使用基础颜色。", "Match the window visible at the top of the screen, even behind a smaller window. Use the base color if no match is available." },
            { "底部分隔线", "Bottom divider" },
            { "在菜单栏下沿显示一条细线。", "Show a thin line along the bottom of the menu bar." },
            { "基础颜色", "Base color" },
            { "窗口不透明度", "Window opacity" },
            { "屏幕顶部有窗口时的菜单栏不透明度。", "Menu bar opacity when a window reaches the top of the screen." },
            { "桌面不透明度", "Desktop opacity" },
            { "屏幕顶部露出桌面壁纸时的菜单栏不透明度。设为 0% 时仅背景透明，图标和文字仍然可见。", "Menu bar opacity when wallpaper is visible at the top of the screen. At 0% the background is transparent and icons and text remain visible." },
            { "菜单栏高度", "Menu bar height" },
            { "调整文字和图标的上下间距，松开后应用高度", "Adjust vertical spacing around text and icons. Release to apply." },
            { "恢复菜单栏外观", "Reset appearance" },
            { "显示当前应用图标，关闭跟随顶部背景和底部分隔线。恢复系统配色、默认高度、窗口不透明度 100% 和桌面不透明度 0%。保留显示位置和自动隐藏设置。", "Show the active app icon. Turn off top edge matching and the bottom divider. Restore system color, default height, 100% window opacity and 0% desktop opacity. Keep the status location and auto-hide settings." },
            { "菜单栏动效", "Menu bar effects" },
            { "悬停样式", "Hover" },
            { "滑块", "Slide" },
            { "光轨", "Light trail" },
            { "柔光", "Soft glow" },
            { "点击反馈", "Click" },
            { "涟漪", "Ripple" },
            { "星芒", "Sparkle" },
            { "流星", "Comet" },
            { "无", "None" },
            { "菜单展开", "Open menu" },
            { "轻落", "Glide down" },
            { "淡入", "Fade in" },
            { "动效颜色", "Accent" },
            { "跟随 Dock", "Follow Dock" },
            { "随 Dock 的点缀色变化", "Use the current Dock accent" },
            { "动效强度", "Intensity" },
            { "演示动效", "Try effects" },
            { "恢复默认动效", "Reset effects" },
            { "只重置菜单栏动效", "Reset menu bar effects only" },
            { "显示项目  ›", "Visible items  ›" },

            { "经典玻璃", "Classic glass" },
            { "分段胶囊", "Segmented capsules" },
            { "极光渐变", "Aurora gradient" },
            { "悬浮图标", "Floating icons" },
            { "点缀色", "Accent" },
            { "用于当前应用、窗口预览、菜单、设置和图标动效", "Used for the active app, window previews, menus, settings and icon effects" },
            { "悬停柔光", "Hover glow" },
            { "一束柔光跟随鼠标移动，移开后淡出。", "A soft glow follows the pointer and fades as you move away." },
            { "点击动效", "Click effect" },
            { "轻弹", "Bounce" },
            { "运行标识", "Running indicators" },
            { "圆点", "Dots" },
            { "短线", "Lines" },
            { "突出当前应用", "Highlight active app" },
            { "缩略图标题", "Thumbnail titles" },
            { "上方", "Above" },
            { "下方", "Below" },
            { "恢复默认风格", "Reset style" },
            { "只重置本页，保留收藏和其他设置", "Reset only this page. Keep your favorite and other settings." },
            { "收藏当前", "Save favorite" },
            { "将本页组合设为唯一收藏，替换旧收藏", "Save this style as your favorite, replacing the previous one" },
            { "应用收藏", "Apply favorite" },

            { "显示与隐藏", "Visibility" },
            { "在桌面上保留一排小图标", "Keep small icons on the desktop" },
            { "使用应用时自动隐藏程序坞", "Auto-hide the Dock in apps" },
            { "鼠标移开后收起，移到屏幕底边中央可再次唤出。", "The Dock hides when the pointer leaves. Move to the bottom center to show it again." },
            { "底部有空位时保持显示", "Stay visible when space is clear" },
            { "打开小窗口后，底下放得下程序坞就继续显示。窗口挡住时自动收起。", "The Dock stays visible below small windows and hides when a window covers its area." },
            { "收起延迟", "Hide delay" },
            { "全屏时停用屏幕边缘唤出", "Disable edge activation in full screen" },
            { "鼠标滚轮", "Mouse wheel" },
            { "滚动选择应用", "Scroll to select apps" },
            { "反转滚动方向", "Reverse scrolling" },
            { "窗口预览", "Window previews" },
            { "悬停应用图标时显示缩略图", "Show thumbnails when hovering over app icons" },
            { "关闭后，单击有多个窗口的应用可从列表中选择。", "When off, click an app with multiple windows to choose one from a list." },
            { "悬停缩略图时预览大窗口", "Preview full windows when hovering over thumbnails" },
            { "预览等待时间", "Preview delay" },

            { "菜单栏设置  ›", "Menu Bar settings  ›" },
            { "系统状态", "System status" },
            { "系统托盘", "System tray" },
            { "网络", "Network" },
            { "音量", "Volume" },
            { "电量", "Battery" },
            { "时间", "Time" },
            { "日期", "Date" },
            { "应用与快捷入口", "Apps & shortcuts" },
            { "运行中的应用", "Running apps" },
            { "尚未固定的应用也会显示在程序坞里。", "Show running apps even if they are not pinned." },
            { "开始菜单", "Start menu" },
            { "显示桌面", "Show desktop" },
            { "下载文件夹", "Downloads" },
            { "回收站", "Recycle Bin" },

            { "Windows 集成", "Windows integration" },
            { "暂时隐藏 Windows 任务栏", "Temporarily hide the Windows taskbar" },
            { "关闭此项可让两栏共存。退出 TideDock 时会恢复原任务栏。", "Turn off to show both bars. Exiting TideDock restores the taskbar." },
            { "登录 Windows 时启动 TideDock", "Start TideDock at sign-in" },
            { "仅限此账户。可在 Windows 设置 → 应用 → 启动中检查。", "For this account only. Check Windows Settings → Apps → Startup if needed." },
            { "消息提醒", "Notifications" },
            { "显示消息角标", "Show notification badges" },
            { "在支持的应用上显示未读数或红点。", "Show an unread count or a red dot on supported apps." },
            { "收到提醒时短暂显示应用图标", "Briefly show app icons for alerts" },
            { "程序坞隐藏时，提醒图标会从屏幕底边浮出。", "When the Dock is hidden, alert icons appear at the bottom edge." },
            { "快捷键", "Keyboard shortcuts" },
            { "选择应用", "Select app" },
            { "打开应用 / 收起程序坞", "Open app / Hide Dock" },
            { "十六进制颜色", "Hex color" },
            { "输入 6 位色值，如 #D5E7FF", "Enter a six-digit hex color, such as #D5E7FF" },
            { "取消", "Cancel" },
            { "应用颜色", "Apply color" }
        };

        // Replace only complete UI strings. XML handles entities in both directions,
        // leaving the names, bindings, keys and event handlers intact.
        public static string Translate(string xaml)
        {
            var panel = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
            panel.LoadXml(xaml);
            panel.DocumentElement.SetAttribute("Language", "en-US");
            foreach (XmlElement element in panel.GetElementsByTagName("*"))
            {
                foreach (XmlAttribute attribute in element.Attributes)
                {
                    bool contentSetter = attribute.Name == "Value" && element.Name == "Setter" &&
                        element.GetAttribute("Property") == "Content";
                    if (!contentSetter && attribute.Name != "Content" && attribute.Name != "Title" &&
                        attribute.Name != "Text" && attribute.Name != "ToolTip" &&
                        attribute.Name != "AutomationProperties.Name" && attribute.Name != "Tag") continue;
                    string translated;
                    if (Labels.TryGetValue(attribute.Value, out translated)) attribute.Value = translated;
                }
                if (element.Name == "TextBlock" && element.FirstChild is XmlText && element.ChildNodes.Count == 1)
                {
                    string translated;
                    if (Labels.TryGetValue(element.InnerText, out translated)) element.FirstChild.Value = translated;
                }
                // Keep the navigation labels readable in the compact 180-unit sidebar.
                if (element.GetAttribute("GroupName") == "Pages")
                    element.SetAttribute("FontSize", "13.5");
                if (element.Name == "ContentPresenter" && element.GetAttribute("Margin") == "50,0,0,0")
                    element.SetAttribute("Margin", "43,0,0,0");
                switch (element.GetAttribute("x:Name"))
                {
                    case "Exit": element.SetAttribute("FontSize", "13"); break;
                    case "DockThemeSwitch": element.SetAttribute("Width", "150"); break;
                    case "MenuTabs": element.SetAttribute("Width", "200"); break;
                    case "MenuHideModes": element.SetAttribute("Width", "336"); break;
                    case "ThemeMenu": element.SetAttribute("Width", "216"); break;
                    // The compact cards keep their full accessible names.
                    case "Skin1": element.SetAttribute("Tag", "Capsules"); break;
                    case "Skin2": element.SetAttribute("Tag", "Aurora"); break;
                    case "SaveStyle": element.SetAttribute("Width", "106"); break;
                    case "LoadStyle": element.SetAttribute("Width", "112"); break;
                }
            }
            return panel.OuterXml;
        }
    }
}
