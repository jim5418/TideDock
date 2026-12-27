using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace TideDock
{
    internal static class DockSpace
    {
        internal static double Bottom(double screenHeight, double workBottom, bool manage, bool fullscreen)
        {
            // Keep the edge at the actual last pixel over video, including
            // when Windows normally reserves its own taskbar at the bottom.
            return manage || fullscreen ? screenHeight : Math.Min(screenHeight, workBottom);
        }

        // Test the resting plate, never the larger hover shape. Otherwise the
        // same pointer could repeatedly make the dock appear and disappear.
        internal static Native.Box Footprint(double screen, double bottom, double dpi, double width, double height)
        {
            return new Native.Box {
                Left = (int)Math.Floor((screen - width) * dpi / 2),
                Right = (int)Math.Ceiling((screen + width) * dpi / 2),
                Top = (int)Math.Floor((bottom - height) * dpi),
                Bottom = (int)Math.Ceiling(bottom * dpi)
            };
        }

        internal static bool Intersects(Native.Box box, Native.Box window)
        {
            return window.Left < box.Right && window.Right > box.Left &&
                   window.Top < box.Bottom && window.Bottom > box.Top &&
                   window.Right > window.Left && window.Bottom > window.Top;
        }

        static bool Covers(IntPtr h, Native.Box area)
        {
            Native.Box rect, frame;
            if (h == IntPtr.Zero || !Native.GetWindowRect(h, out rect) || !Intersects(area, rect) ||
                !Tasks.IsWindowVisible(h) || Tasks.IsIconic(h) || Tasks.Cloaked(h)) return false;
            // Exclude invisible resize margins from the overlap test.
            if (DwmGetWindowAttribute(h, 9, out frame, Marshal.SizeOf(typeof(Native.Box))) == 0 &&
                frame.Right > frame.Left && frame.Bottom > frame.Top) return Intersects(area, frame);
            return true;
        }

        internal static bool Clear(IntPtr foreground, IntPtr dock, List<TaskItem> windows,
            double screen, double bottom, double dpi, double width, double height, TaskItem settings=null)
        {
            var area = Footprint(screen, bottom, dpi, width, height);
            // The focused window can be newer than the last catalog refresh.
            if (foreground != dock && Covers(foreground, area)) return false;
            if (settings!=null && settings.Handle!=foreground && Covers(settings.Handle, area)) return false;
            for (int i = 0; i < windows.Count; i++)
            {
                var h = windows[i].Handle;
                if (h != foreground && h != dock && Covers(h, area)) return false;
            }
            return true;
        }

        [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out Native.Box rect, int size);
    }
}
