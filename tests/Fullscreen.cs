using System;
using System.Windows;
using System.Windows.Interop;

namespace TideDock
{
    internal sealed partial class DockWindow
    {
        // Two unactivated, transparent fixtures exercise GetWindowInfo and DWM
        // without changing the foreground app or registering a shell appbar.
        static void TestWindowBounds()
        {
            var normal = new Window { Top = 50, Left = 50, Width = 360, Height = 260,
                ShowInTaskbar = false, ShowActivated = false, Opacity = 0 };
            var player = new Window { Top = 0, Left = 0, WindowStyle = WindowStyle.None,
                ResizeMode = ResizeMode.NoResize, Width = SystemParameters.PrimaryScreenWidth,
                Height = SystemParameters.PrimaryScreenHeight, ShowInTaskbar = false,
                ShowActivated = false, Opacity = 0 };
            try {
                normal.Show();
                var window = new WindowInteropHelper(normal).Handle;
                Native.SetWindowLong(window,-20,Native.GetWindowLong(window,-20)|0x20);
                Check(!Native.FullScreen(window), "live window with a normal title bar is not full screen");
                normal.WindowState = WindowState.Maximized;
                normal.UpdateLayout();
                Check(Native.IsZoomed(window)&&!Native.FullScreen(window), "live maximized window retains its frame");
                player.Show();
                var screen = new WindowInteropHelper(player).Handle;
                Native.SetWindowLong(screen,-20,Native.GetWindowLong(screen,-20)|0x20);
                Check(Native.FullScreen(screen), "live primary borderless window fills the screen");
                TestOverlay(window,screen);
                player.Height -= 80;
                player.UpdateLayout();
                Check(!Native.FullScreen(screen), "resizing the same borderless window leaves full screen");
                player.Hide();
                Check(!Native.FullScreen(screen), "hidden player is ignored");
            } finally {
                player.Close();
                normal.Close();
            }
        }

        static void TestOverlay(IntPtr window,IntPtr screen)
        {
            var p=SamplePreferences();
            p.MenuBar=true;
            p.MenuAutoHide=Preferences.InApps;
            var area=SystemParameters.WorkArea;
            var m=new MenuBarWindow(p){Opacity=0};
            try {
                var pid=(uint)System.Diagnostics.Process.GetCurrentProcess().Id;
                var list=new System.Collections.Generic.List<TaskItem>{
                    new TaskItem{Handle=window,ProcessId=pid,Name="First",Key="explorer",Title="Folder"},
                    new TaskItem{Handle=screen,ProcessId=pid,Name="Second",Key="player",Title="Media"}
                };
                var cursor=new Point(300,145);
                var edge=new Point(300,0);
                Check(m.Attach(Native.GetSystemMetrics(0)/SystemParameters.PrimaryScreenWidth)&&!m.IsVisible,
                    "overlay starts hidden without registering a top gap");
                var h=new WindowInteropHelper(m).Handle;
                Native.SetWindowLong(h,-20,Native.GetWindowLong(h,-20)|0x20);
                var title=(System.Windows.Controls.TextBlock)m.bar.FindName("ApplicationName");
                m.Observe(IntPtr.Zero,list,true,false,false,false,cursor,0);
                Check(m.IsVisible,"menu shows on desktop");
                m.Observe(window,list,false,false,false,false,cursor,120);
                Check(!m.IsVisible,"menu hides as soon as an app comes forward");
                m.Observe(window,list,false,false,true,false,cursor,250);
                Check(!m.IsVisible,"keyboard Dock navigation does not summon the menu");
                m.Observe(window,list,false,false,false,false,edge,500);
                m.Observe(window,list,false,false,false,false,edge,720);
                Check(m.IsVisible&&title.Text=="First","reveal targets the active app");
                m.Observe(window,list,false,false,true,false,cursor,1350);
                Check(m.IsVisible,"a status panel can hold an already visible menu");
                m.Observe(screen,list,false,false,false,true,edge,1450);
                m.Observe(screen,list,false,false,false,true,edge,1700);
                Check(!m.IsVisible,"opening a full screen player disarms a stationary pointer");
                m.Observe(screen,list,false,false,false,true,cursor,1850);
                m.Observe(screen,list,false,false,false,true,edge,2000);
                m.Observe(screen,list,false,false,false,true,edge,2140);
                Check(m.IsVisible&&title.Text=="Second","a fresh gesture targets the full screen player");
                m.Observe(screen,list,false,false,false,true,cursor,2700);
                Check(!m.IsVisible,"moving off the revealed menu hides it");
                m.Observe(window,list,false,false,false,false,cursor,2800);
                Check(!m.IsVisible,"return to a maximized app preserves in-app hiding");
                Check(SystemParameters.WorkArea==area,"repeated menu reveals leave the work area unchanged");
            } finally {m.Detach();}
        }

        static void TestFullscreen()
        {
            TestWindowBounds();
            const uint maximized = 0x01C40000; // WS_MAXIMIZE | WS_CAPTION | WS_THICKFRAME
            const uint popup = 0x80000000;
            var primary = new Native.Box { Right = 2880, Bottom = 1800 };
            Func<Native.Box, Native.Box, Native.Box, uint, bool> full =
                (rect, client, frame, style) => Fullscreen.Matches(rect, client, frame, style, 2880, 1800);
            var overscan = new Native.Box { Left = -13, Top = -13, Right = 2893, Bottom = 1813 };
            var app = new Native.Box { Top = 40, Right = 2880, Bottom = 1800 };
            var caption = new Native.Box { Top = 56, Right = 2880, Bottom = 1800 };
            Check(!Native.FullScreen(IntPtr.Zero), "no foreground window is not full screen");
            Check(full(primary, primary, primary, popup), "borderless primary display player fills the screen");
            Check(full(primary, primary, primary, maximized), "F11 with retained caption style has no caption inset");
            var playerMax = new Native.Box { Right = 2880, Bottom = 1799 };
            Check(!full(playerMax, playerMax, playerMax, 0x97C70000u),
                "maximized media player leaving a one-pixel taskbar strip stays windowed");
            Check(full(primary, primary, primary, 0x96070000u),
                "same media player entering exact full screen is recognized");
            Check(!full(primary, playerMax, primary, maximized) && !full(playerMax, primary, primary, maximized),
                "maximized client and outer rectangles must both match even with a full DWM frame");
            Check(full(playerMax, playerMax, playerMax, popup) && !full(playerMax, playerMax, playerMax, 0x81000000u),
                "one-pixel rounding is tolerated only without the maximize bit, even for captionless windows");
            Check(!full(overscan, caption, primary, maximized), "maximized app with native title bar stays windowed");
            Check(!full(overscan, primary, primary, maximized), "maximized custom frame has invisible resize margins");
            Check(!full(primary, caption, primary, maximized), "exact outer bounds alone cannot override title bar");
            Check(!full(app, app, app, popup), "borderless window below the reserved menu stays windowed");
            Check(full(overscan, primary, primary, popup), "DWM can exclude a borderless player's invisible margins");
            Check(!full(overscan, primary, overscan, popup), "oversized visible frame is not full screen");
            var secondary = new Native.Box { Left = 2880, Right = 5760, Bottom = 1800 };
            var spanning = new Native.Box { Right = 5760, Bottom = 1800 };
            Check(!full(secondary, secondary, secondary, popup) && !full(spanning, spanning, spanning, popup),
                "another display or a spanning window leaves primary controls alone");
            var rounded = new Native.Box { Left = 1, Top = -1, Right = 2881, Bottom = 1799 };
            Check(full(rounded, rounded, rounded, popup), "one pixel of fullscreen DPI rounding is tolerated");
            Check(Fullscreen.Transient("MultitaskingViewFrame")&&Fullscreen.Transient("#32768")&&
                !Fullscreen.Transient("WorkerW")&&Fullscreen.Desktop("WorkerW")&&!Fullscreen.Desktop("CabinetWClass"),
                "task switching and popup menus preserve the previous application context");
            Check(Fullscreen.ShellSurface("WorkerW") && Fullscreen.ShellSurface("Shell_TrayWnd") &&
                Fullscreen.ShellSurface("Windows.UI.Core.CoreWindow") && !Fullscreen.ShellSurface("ApplicationFrameWindow") &&
                !Fullscreen.ShellSurface("Chrome_WidgetWin_1"), "shell surfaces are distinct from app and browser frames");
        }
    }
}
