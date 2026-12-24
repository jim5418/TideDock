using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TideDock
{
    internal static class AppIcons
    {
        [StructLayout(LayoutKind.Sequential)]
        struct SizeI { public int Width, Height; }

        [ComImport, Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"),
         InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItemImageFactory
        {
            [PreserveSig]
            int GetImage(SizeI size, uint flags, out IntPtr bitmap);
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int SHCreateItemFromParsingName(string path, IntPtr bind, ref Guid iid,
            [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory factory);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct ShellFileInfo
        {
            public IntPtr Icon;
            public int Index;
            public uint Attributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string DisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string TypeName;
        }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SHGetFileInfo(string path, uint attr, out ShellFileInfo info, uint size, uint flags);
        [DllImport("gdi32.dll")]
        static extern bool DeleteObject(IntPtr bitmap);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern uint PrivateExtractIcons(string path, int index, int w, int h, out IntPtr icon, IntPtr id, uint count, uint flags);
        [DllImport("user32.dll")]
        static extern bool DestroyIcon(IntPtr icon);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessageTimeout(IntPtr hwnd, uint msg, UIntPtr wParam, IntPtr lParam,
            uint flags, uint ms, out IntPtr result);
        [DllImport("user32.dll", EntryPoint = "GetClassLongPtrW")]
        static extern IntPtr ClassLong64(IntPtr hwnd, int index);
        [DllImport("user32.dll", EntryPoint = "GetClassLongW")]
        static extern IntPtr ClassLong32(IntPtr hwnd, int index);

        public static BitmapSource Load(string path, IntPtr hwnd)
        {
            BitmapSource icon = null;
            if (!String.IsNullOrWhiteSpace(path))
            {
                try
                {
                    if (LocalPaths.IsShellItem(path))
                    {
                        // Downloads may be redirected to a network drive. Load the
                        // stock glyph from Windows without resolving that folder.
                        if (path.Equals("shell:Downloads", StringComparison.OrdinalIgnoreCase))
                            return WindowsGlyph(184) ?? WindowsGlyph(3);
                    }
                    else
                    {
                        if (!LocalPaths.Available(path)) return WindowIcon(hwnd);
                        if (Directory.Exists(path)) return WindowsGlyph(3);
                        if (path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                            path = LocalPaths.ShortcutExe(path);
                        // Avoid shell extension handlers, shortcut IconLocation,
                        // desktop.ini and .url metadata during background refreshes.
                        if (path == null || !path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                            return WindowIcon(hwnd) ?? WindowsGlyph(2);
                    }
                    icon = ShellIcon(path);
                    if (icon != null && (hwnd == IntPtr.Zero || !IsGenericExe(path))) return icon;
                }
                catch (Exception) { /* Invalid or inaccessible shell item. */ }
            }
            return WindowIcon(hwnd) ?? icon;
        }

        static BitmapSource WindowsGlyph(int resource)
        {
            string library = Path.Combine(Environment.SystemDirectory, "imageres.dll");
            if (!LocalPaths.Available(library)) return null;
            IntPtr icon;
            if (PrivateExtractIcons(library, -resource, 128, 128, out icon, IntPtr.Zero, 1, 0) != 1 ||
                icon == IntPtr.Zero) return null;
            try
            {
                return Trim(Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()));
            }
            finally { DestroyIcon(icon); }
        }

        // Some hosts only provide the system's placeholder on disk but set a real window icon.
        static bool IsGenericExe(string path)
        {
            if (!path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return false;
            const uint Index = 0x4000, UseAttributes = 0x10;
            uint cb = (uint)Marshal.SizeOf(typeof(ShellFileInfo));
            ShellFileInfo actual, placeholder;
            return SHGetFileInfo(path, 0, out actual, cb, Index) != IntPtr.Zero &&
                   SHGetFileInfo("placeholder.exe", 0x80, out placeholder, cb, Index | UseAttributes) != IntPtr.Zero &&
                   actual.Index == placeholder.Index;
        }

        static BitmapSource WindowIcon(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return null;
            try
            {
                // WM_GETICON and class icons are owned by the target, not the dock.
                foreach (int kind in new[] { 1, 0 })
                {
                    IntPtr h;
                    if (SendMessageTimeout(hwnd, 0x7f, (UIntPtr)(uint)kind, IntPtr.Zero, 2, 40, out h) == IntPtr.Zero)
                        return null;
                    if (h == IntPtr.Zero)
                    {
                        int index = kind == 1 ? -14 : -34;
                        h = IntPtr.Size == 8 ? ClassLong64(hwnd, index) : ClassLong32(hwnd, index);
                    }
                    if (h != IntPtr.Zero)
                        return Trim(Imaging.CreateBitmapSourceFromHIcon(h, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()));
                }
            }
            catch (Exception) { /* The target window may have closed. */ }
            return null;
        }

        static BitmapSource ShellIcon(string path)
        {
            IShellItemImageFactory factory;
            var id = typeof(IShellItemImageFactory).GUID;
            if (SHCreateItemFromParsingName(path, IntPtr.Zero, ref id, out factory) < 0) return null;
            IntPtr bitmap = IntPtr.Zero;
            try
            {
                // ICONONLY | BIGGERSIZEOK. Retain a 256px original if one is available.
                var size = new SizeI { Width = 128, Height = 128 };
                if (factory.GetImage(size, 5, out bitmap) < 0 || bitmap == IntPtr.Zero) return null;
                var source = Imaging.CreateBitmapSourceFromHBitmap(bitmap, IntPtr.Zero,
                    Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                return Trim(source);
            }
            finally
            {
                if (bitmap != IntPtr.Zero) DeleteObject(bitmap);
                Marshal.ReleaseComObject(factory);
            }
        }

        static BitmapSource Trim(BitmapSource source)
        {
            if (source.Format != PixelFormats.Pbgra32)
                source = new FormatConvertedBitmap(source, PixelFormats.Pbgra32, null, 0);
            int w = source.PixelWidth, h = source.PixelHeight;
            byte[] pixels = new byte[w * h * 4];
            source.CopyPixels(pixels, w * 4, 0);
            int l = w, t = h, r = -1, b = -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (pixels[(y * w + x) * 4 + 3] < 12) continue;
                    if (x < l) l = x;
                    if (y < t) t = y;
                    if (x > r) r = x;
                    if (y > b) b = y;
                }
            if (r < l) return null;
            int pad = Math.Max(1, w / 64);
            l = Math.Max(0, l - pad);
            t = Math.Max(0, t - pad);
            r = Math.Min(w - 1, r + pad);
            b = Math.Min(h - 1, b + pad);
            var icon = new CroppedBitmap(source, new Int32Rect(l, t, r - l + 1, b - t + 1));
            icon.Freeze();
            return icon;
        }
    }
}
