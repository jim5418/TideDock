using System;
using System.Runtime.InteropServices;

namespace TideDock
{
    internal static class Fullscreen
    {
        const uint Maximized = 0x01000000;
        const uint Visible = 0x10000000, Minimized = 0x20000000, Child = 0x40000000;
        const uint NoActivate = 0x08000000;

        [StructLayout(LayoutKind.Sequential)]
        struct WindowInfo
        {
            public uint Size;
            public Native.Box Window, Client;
            public uint Style, ExtendedStyle, Status, BorderX, BorderY;
            public ushort ClassAtom, Version;
        }
        static readonly uint InfoSize = (uint)Marshal.SizeOf(typeof(WindowInfo));
        [DllImport("user32")] static extern bool GetWindowInfo(IntPtr hwnd, ref WindowInfo info);
        [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr GetProp(IntPtr hwnd, string name);
        [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out Native.Box frame, int size);

        // A maximized player can leave a one-pixel strip for the auto-hidden
        // taskbar. Only allow fractional scaling drift without WS_MAXIMIZE.
        static bool Fits(Native.Box box, int width, int height, uint style)
        {
            int tolerance = (style & Maximized) == 0 ? 1 : 0;
            return width > 0 && height > 0 &&
                box.Left >= -tolerance && box.Left <= tolerance && box.Top >= -tolerance && box.Top <= tolerance &&
                box.Right >= width - tolerance && box.Right <= width + tolerance &&
                box.Bottom >= height - tolerance && box.Bottom <= height + tolerance;
        }

        internal static bool Matches(Native.Box window, Native.Box client, Native.Box frame,
                                     uint style, int width, int height)
        {
            if (!Fits(client, width, height, style)) return false;
            // Some F11 implementations keep WS_MAXIMIZE and WS_CAPTION but
            // remove the actual non-client area. A native maximized frame has
            // a caption inset or invisible resize borders beyond the screen.
            if (Fits(window, width, height, style)) return true;
            return (style & Maximized) == 0 && Fits(frame, width, height, style);
        }

        internal static bool Desktop(string name)
        {
            return name=="Progman" || name=="WorkerW" || name=="SHELLDLL_DefView" || name=="SysListView32";
        }

        internal static bool Transient(string name)
        {
            switch (name)
            {
                case "": case "#32768": case "MultitaskingViewFrame": case "TaskListThumbnailWnd":
                case "Shell_TrayWnd": case "Shell_SecondaryTrayWnd": case "NotifyIconOverflowWindow":
                case "TopLevelWindowForOverflowXamlIsland": case "XamlExplorerHostIslandWindow":
                    return true;
                default: return false;
            }
        }

        internal static bool ShellSurface(string name)
        {
            return Desktop(name) || Transient(name) || name=="Windows.UI.Core.CoreWindow" ||
                name=="Windows.UI.Composition.DesktopWindowContentBridge";
        }

        internal static bool OnPrimary(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return false;
            var info = new WindowInfo { Size = InfoSize };
            if (!GetWindowInfo(hwnd, ref info) || (info.Style & (Visible | Minimized | Child)) != Visible ||
                (info.ExtendedStyle & NoActivate) != 0) return false;
            int width = Native.GetSystemMetrics(0), height = Native.GetSystemMetrics(1);
            if (!Fits(info.Client, width, height, info.Style)) return false;
            Native.Box frame = info.Window;
            if (!Fits(info.Window, width, height, info.Style) &&
                ((info.Style & Maximized) != 0 ||
                 DwmGetWindowAttribute(hwnd, 9, out frame, 16) != 0)) return false; // DWMWA_EXTENDED_FRAME_BOUNDS
            return Matches(info.Window, info.Client, frame, info.Style, width, height) &&
                !ShellSurface(Native.Class(hwnd)) && GetProp(hwnd, "NonRudeHWND") == IntPtr.Zero &&
                !Tasks.Cloaked(hwnd);
        }
    }
}
