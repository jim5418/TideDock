using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace TideDock
{
    // The shell owns the work area. Keep this registration attached to the
    // menu HWND, including while the menu is hidden over a full-screen app.
    internal sealed class MenuBarReservation : IDisposable
    {
        const uint NewBar = 0, Remove = 1, QueryPos = 2, SetPos = 3, Activate = 6, WindowPosChanged = 9;
        const uint TopEdge = 1;
        const int Callback = 0x8000 + 0x54, PositionChanged = 1;

        [StructLayout(LayoutKind.Sequential)]
        struct AppBarData
        {
            public uint Size;
            public IntPtr Window;
            public uint CallbackMessage, Edge;
            public int Left, Top, Right, Bottom;
            public IntPtr Param;
        }
        [DllImport("shell32.dll")]
        static extern UIntPtr SHAppBarMessage(uint message, ref AppBarData data);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int RegisterWindowMessage(string name);

        readonly HwndSource source;
        readonly IntPtr hwnd;
        readonly Action changed;
        readonly DispatcherTimer pending;
        readonly int taskbarCreated = RegisterWindowMessage("TaskbarCreated");
        int width, height, retries;
        bool registered, restart, updating, disposed;
        public Int32Rect Bounds { get; private set; }

        public MenuBarReservation(Window window, Action changed)
        {
            hwnd = new WindowInteropHelper(window).EnsureHandle();
            source = HwndSource.FromHwnd(hwnd);
            this.changed = changed;
            pending = new DispatcherTimer(DispatcherPriority.Background, window.Dispatcher);
            pending.Tick += Refresh;
            source.AddHook(Message);
        }

        AppBarData Data()
        {
            return new AppBarData {
                Size = (uint)Marshal.SizeOf(typeof(AppBarData)), Window = hwnd,
                CallbackMessage = Callback, Edge = TopEdge
            };
        }

        // The caller applies Bounds immediately. Only unsolicited changes
        // invoke the callback, never a synchronous Reserve from layout.
        public bool Reserve(int widthPixels, int heightPixels)
        {
            if (disposed || widthPixels < 1 || heightPixels < 1) return false;
            if (updating) return !Bounds.IsEmpty;
            if (width == widthPixels && height == heightPixels && !Bounds.IsEmpty) return true;
            width = widthPixels;
            height = heightPixels;
            if (Negotiate()) return true;
            Bounds = Int32Rect.Empty;
            return false;
        }

        bool Negotiate()
        {
            updating = true;
            try
            {
                // TaskbarCreated can also follow a DPI change with the old
                // registration still present. Remove only our own HWND.
                if (restart) { restart = false; Unregister(); }
                bool fresh = !registered;
                var data = Data();
                if (fresh)
                {
                    registered = SHAppBarMessage(NewBar, ref data) != UIntPtr.Zero;
                    if (!registered) return false;
                }
                data.Right = width;
                data.Bottom = height;
                if (SHAppBarMessage(QueryPos, ref data) != UIntPtr.Zero &&
                    data.Top >= 0 && data.Top <= Native.GetSystemMetrics(1) - height &&
                    data.Right > data.Left)
                {
                    // Explorer may move our top edge past another appbar.
                    // Restore the requested thickness before committing.
                    data.Bottom = data.Top + height;
                    if (!fresh && Bounds.X == data.Left && Bounds.Y == data.Top &&
                        Bounds.Width == data.Right - data.Left && Bounds.Height == height)
                        return true;
                    if (SHAppBarMessage(SetPos, ref data) != UIntPtr.Zero &&
                        data.Right > data.Left && data.Bottom > data.Top)
                    {
                        Bounds = new Int32Rect(data.Left, data.Top, data.Right - data.Left, data.Bottom - data.Top);
                        return true;
                    }
                }
                Unregister();
                return false;
            }
            finally { updating = false; }
        }

        void Schedule(int delay)
        {
            if (pending.IsEnabled || disposed || width == 0) return;
            pending.Interval = TimeSpan.FromMilliseconds(delay);
            pending.Start();
        }

        void Refresh(object sender, EventArgs e)
        {
            pending.Stop();
            if (disposed) return;
            if (updating) { Schedule(120); return; }
            var previous = Bounds;
            bool renewed = restart || !registered;
            if (!Negotiate())
            {
                // A new Explorer may not yet be ready for ABM_NEW.
                if (++retries <= 5) { Schedule(250 * retries); return; }
                Bounds = Int32Rect.Empty;
            }
            retries = 0;
            if (!disposed && (renewed || previous != Bounds)) changed();
        }

        IntPtr Message(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
        {
            if (disposed) return IntPtr.Zero;
            if (msg == 0x0002) Dispose(); // WM_DESTROY, before the HWND disappears
            else if (msg == taskbarCreated && taskbarCreated != 0)
            {
                restart = true;
                Schedule(180);
            }
            else if (msg == Callback && w == (IntPtr)PositionChanged)
            {
                // Never call SETPOS inline from an ABN_POSCHANGED broadcast.
                if (registered && !updating) Schedule(80);
            }
            else if (registered && !updating && (msg == 0x0006 || msg == 0x0047))
            {
                var data = Data();
                SHAppBarMessage(msg == 0x0006 ? Activate : WindowPosChanged, ref data);
            }
            return IntPtr.Zero;
        }

        void Unregister()
        {
            if (!registered) return;
            registered = false;
            var data = Data();
            SHAppBarMessage(Remove, ref data);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            pending.Stop();
            pending.Tick -= Refresh;
            Unregister();
            if (!source.IsDisposed) source.RemoveHook(Message);
            Bounds = Int32Rect.Empty;
        }
    }
}
