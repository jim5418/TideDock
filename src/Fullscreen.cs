using System;
using System.Runtime.InteropServices;

namespace TideDock
{
    internal static class Fullscreen
    {
        const uint Caption = 0x00C00000, ThickFrame = 0x00040000, Maximized = 0x01000000;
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

        // Both WINDOWINFO rectangles use screen coordinates. A single pixel of
        // rounding is possible at fractional scaling. Reject oversized, spanning
        // and secondary windows as well as those fitting only the work area.
        static bool Fits(Native.Box box, int width, int height)
        {
            return width > 0 && height > 0 &&
                box.Left >= -1 && box.Left <= 1 && box.Top >= -1 && box.Top <= 1 &&
                box.Right >= width - 1 && box.Right <= width + 1 &&
                box.Bottom >= height - 1 && box.Bottom <= height + 1;
        }

        internal static bool Matches(Native.Box window, Native.Box client, Native.Box frame,
                                     uint style, int width, int height)
        {
            if (!Fits(client, width, height)) return false;
            // Some F11 implementations keep WS_MAXIMIZE and WS_CAPTION but
            // remove the actual non-client area. A native maximized frame has
            // a caption inset or invisible resize borders beyond the screen.
            if (Fits(window, width, height)) return true;
            if ((style & Maximized) != 0 && (style & (Caption | ThickFrame)) != 0) return false;
            return Fits(frame, width, height);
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
            if (!Fits(info.Client, width, height)) return false;
            Native.Box frame = info.Window;
            if (!Fits(info.Window, width, height) &&
                DwmGetWindowAttribute(hwnd, 9, out frame, 16) != 0) return false; // DWMWA_EXTENDED_FRAME_BOUNDS
            return Matches(info.Window, info.Client, frame, info.Style, width, height) &&
                !ShellSurface(Native.Class(hwnd)) && GetProp(hwnd, "NonRudeHWND") == IntPtr.Zero &&
                !Tasks.Cloaked(hwnd);
        }
    }
}
