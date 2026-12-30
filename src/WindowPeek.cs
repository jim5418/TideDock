using System;
using System.Runtime.InteropServices;
using System.Windows;

namespace TideDock
{
    internal sealed partial class WindowPicker
    {
        // The dock already tracks the pointer. No extra idle timer or global mouse hook.
        const double HoverMilliseconds = 140;
        TaskItem candidate;
        double showAfter;
        IntPtr foreground, previewHost, largeThumbnail;

        bool OverAction(FrameworkElement button, Point local)
        {
            return button != null && new Rect(button.RenderSize).Contains(tiles.TranslatePoint(local, button));
        }

        internal void TrackPeek(IntPtr dock, double x, double y, double now)
        {
            TaskItem next = null;
            Point local = TranslatePoint(new Point(x, y), tiles);
            for (int i = 0; i < tiles.Children.Count; i++)
            {
                var tile = (FrameworkElement)tiles.Children[i];
                var bounds = new Rect(tile.TranslatePoint(new Point(), tiles), tile.RenderSize);
                if (!bounds.Contains(local)) continue;
                // A title-bar command should never bring up a full-size window
                // behind the button, even when a neighboring card was peeking.
                if (OverAction(closeButtons[i], local) || OverAction(searchButton, local)) break;
                next = items[page * capacity + i];
                break;
            }
            if (candidate != next)
            {
                StopPeek();
                if (next == null) return;
                candidate = next;
                showAfter = now + HoverMilliseconds;
                foreground = Tasks.Foreground();
            }
            if (candidate == null || now < showAfter) return;
            if (foreground != Tasks.Foreground() || !Available(candidate))
            {
                StopPeek();
                return;
            }
            if (previewHost != IntPtr.Zero) return;
            // Only retry a failed DWM registration on a new hover.
            if (!ShowPeek(dock, candidate.Handle))
            {
                showAfter = double.PositiveInfinity;
                ReleasePeek();
            }
        }

        static bool Available(TaskItem task)
        {
            uint pid;
            return task.ProcessId != 0 && Native.GetWindowThreadProcessId(task.Handle, out pid) != 0 &&
                pid == task.ProcessId && Tasks.IsWindowVisible(task.Handle) && !Tasks.Cloaked(task.Handle);
        }

        // Keep the entire DWM surface in both views, with no stretch or clipping.
        internal static Native.Box FitSource(int sw, int sh, int width, int height, bool upscale)
        {
            double scale = Math.Min((double)width / sw, (double)height / sh);
            if (!upscale) scale = Math.Min(1, scale);
            int w = Math.Max(1, (int)Math.Round(sw * scale));
            int h = Math.Max(1, (int)Math.Round(sh * scale));
            int x = (width - w) / 2, y = (height - h) / 2;
            return new Native.Box { Left=x, Top=y, Right=x+w, Bottom=y+h };
        }

        static bool Display(IntPtr thumbnail, int x, int y, int w, int h)
        {
            var props = new ThumbnailProperties {
                Flags = 1 | 8 | 16, Visible = 1, ClientOnly = 0,
                Destination = new NativeRect { Left=x, Top=y, Right=x+w, Bottom=y+h }
            };
            return DwmUpdateThumbnailProperties(thumbnail, ref props) == 0;
        }

        bool ShowPeek(IntPtr dock, IntPtr source)
        {
            if (destination == IntPtr.Zero || !IsVisible || !Tasks.IsWindowVisible(dock)) return false;
            // A click-through, no-activate host behind the picker and dock. Never
            // restore, move, activate or change the z-order of the source window.
            const int Layered = 0x80000, Transparent = 0x20, ToolWindow = 0x80;
            const int NoActivate = 0x08000000, TopmostStyle = 8;
            const uint Popup = 0x80000000;
            previewHost = CreateWindowEx(Layered | Transparent | ToolWindow | NoActivate | TopmostStyle,
                "STATIC", Ui.T("TideDock · 窗口速览","TideDock · Window Peek"), Popup, 0, 0, 1, 1, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
            if (previewHost == IntPtr.Zero || !SetLayeredWindowAttributes(previewHost, 0, 255, 2)) return false;
            if (DwmRegisterThumbnail(previewHost, source, out largeThumbnail) != 0) return false;
            NativeSize size;
            if (DwmQueryThumbnailSourceSize(largeThumbnail, out size) != 0 || size.Width < 1 || size.Height < 1)
                return false;
            int width = Native.GetSystemMetrics(0), height = Native.GetSystemMetrics(1);
            var r = FitSource(size.Width, size.Height, width, height, false);
            int w = r.Right - r.Left, h = r.Bottom - r.Top, x = r.Left, y = r.Top;
            Native.Box frame;
            if (SourcePosition(source, out frame) &&
                frame.Right > 0 && frame.Left < width && frame.Bottom > 0 && frame.Top < height)
            {
                x = Math.Max(0, Math.Min(width - w, (frame.Left + frame.Right - w) / 2));
                y = Math.Max(0, Math.Min(height - h, (frame.Top + frame.Bottom - h) / 2));
            }
            // Position before the first composite so no empty surface flashes.
            const uint NoActivation = 0x10, Show = 0x40, NoOwnerOrder = 0x200;
            if (!Native.SetWindowPos(previewHost, dock, x, y, w, h, NoActivation | NoOwnerOrder)) return false;
            if (!Display(largeThumbnail, 0, 0, w, h)) return false;
            return Native.SetWindowPos(previewHost, dock, x, y, w, h, NoActivation | NoOwnerOrder | Show);
        }

        static bool SourcePosition(IntPtr source, out Native.Box frame)
        {
            if (!Tasks.IsIconic(source)) return Native.GetWindowRect(source, out frame);
            // A minimized HWND itself lives offscreen. Use its normal workspace
            // bounds unless Windows intends to restore it maximized.
            var placement = new WindowPlacement { Length = Marshal.SizeOf(typeof(WindowPlacement)) };
            bool valid = GetWindowPlacement(source, ref placement);
            frame = placement.Normal;
            if (!valid || (placement.Flags & 2) != 0) return false;
            if (frame.Left >= 0 && frame.Top >= 0)
            {
                int dx = Native.GetSystemMetrics(0), dy = Native.GetSystemMetrics(1);
                if (frame.Left >= dx || frame.Top >= dy) return false;
                Native.Box work;
                if (SystemParametersInfo(0x0030, 0, out work, 0)) // SPI_GETWORKAREA
                {
                    frame.Left += work.Left; frame.Right += work.Left;
                    frame.Top += work.Top; frame.Bottom += work.Top;
                }
            }
            return true;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct WindowPlacement
        {
            public int Length, Flags, ShowCommand;
            public Native.XY Min, Max;
            public Native.Box Normal;
        }
        [DllImport("user32")] static extern bool GetWindowPlacement(IntPtr hwnd, ref WindowPlacement placement);
        [DllImport("user32")] static extern bool SystemParametersInfo(uint action, uint param, out Native.Box rect, uint update);

        internal void StopPeek()
        {
            candidate = null;
            ReleasePeek();
        }

        void ReleasePeek()
        {
            if (largeThumbnail != IntPtr.Zero) DwmUnregisterThumbnail(largeThumbnail);
            largeThumbnail = IntPtr.Zero;
            if (previewHost != IntPtr.Zero) DestroyWindow(previewHost);
            previewHost = IntPtr.Zero;
        }

        [DllImport("user32", CharSet = CharSet.Unicode)]
        static extern IntPtr CreateWindowEx(int exStyle, string cls, string title, uint style,
            int x, int y, int width, int height, IntPtr owner, IntPtr menu, IntPtr instance, IntPtr param);
        [DllImport("user32")] static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint key, byte alpha, uint flags);
        [DllImport("user32")] static extern bool DestroyWindow(IntPtr hwnd);

    }
}
