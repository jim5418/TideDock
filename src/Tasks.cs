using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace TideDock
{
    internal sealed class TaskItem
    {
        public IntPtr Handle;
        public uint ProcessId;
        public string Title, Path, Key, Name;
        // A caption describes a document, tab or conversation, never the app.
        // Name already falls back to the executable name during metadata lookup.
        public string AppLabel { get { return String.IsNullOrWhiteSpace(Name) ? Key : Name; } }
    }

    internal static class Tasks
    {
        const int GWL_EXSTYLE = -20, WS_EX_APPWINDOW = 0x40000, WS_EX_TOOLWINDOW = 0x80,
                  WS_EX_NOACTIVATE = 0x08000000, GW_OWNER = 4, DWMWA_CLOAKED = 14,
                  PROCESS_QUERY_LIMITED_INFORMATION = 0x1000, SW_RESTORE = 9, SW_MINIMIZE = 6;
        const string AppsFolder = @"shell:AppsFolder\";
        static readonly uint Self = GetCurrentProcessId();
        // Cache only application metadata. A document or conversation title
        // must never become the permanent name of a pinned shortcut.
        static readonly Dictionary<string,string> names = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);

        static string AppName(string source, string fallback)
        {
            if (String.IsNullOrEmpty(source)) return fallback;
            lock (names)
            {
                string cached;
                if (names.TryGetValue(source, out cached)) return cached;
                if (names.Count >= 256) names.Clear();
                names[source] = fallback;
            }
            // Shell and version-resource lookups must not block pointer movement.
            System.Threading.ThreadPool.QueueUserWorkItem(delegate {
                string value = null;
                try
                {
                    if (source.StartsWith(AppsFolder, StringComparison.OrdinalIgnoreCase))
                    {
                        IntPtr item;
                        if (SHParseDisplayName(source, IntPtr.Zero, out item, 0, IntPtr.Zero) == 0)
                        {
                            try { SHGetNameFromIDList(item, 0, out value); } // SIGDN_NORMALDISPLAY
                            finally { Marshal.FreeCoTaskMem(item); }
                        }
                    }
                    else if (LocalPaths.Available(source))
                    {
                        var info = System.Diagnostics.FileVersionInfo.GetVersionInfo(source);
                        value = String.IsNullOrWhiteSpace(info.FileDescription) ? info.ProductName : info.FileDescription;
                    }
                }
                catch (Exception) { return; } // Package removed or executable no longer readable.
                if (!String.IsNullOrWhiteSpace(value))
                    lock (names) { if (names.ContainsKey(source)) names[source] = value; }
            });
            return fallback;
        }

        static string ReadTitle(IntPtr hwnd, StringBuilder buffer)
        {
            for (;;)
            {
                buffer.Clear();
                int length = GetWindowText(hwnd, buffer, buffer.Capacity);
                if (length < buffer.Capacity - 1 || buffer.Capacity >= 32768)
                    return buffer.ToString();
                buffer.EnsureCapacity(Math.Min(32768, buffer.Capacity * 2));
            }
        }

        // A tab can change between the catalog scan and the first hover. Read
        // the actual caption again without changing the shared scan snapshot.
        internal static string CurrentTitle(TaskItem item)
        {
            uint pid;
            if (item.Handle == IntPtr.Zero || item.ProcessId == 0 ||
                GetWindowThreadProcessId(item.Handle, out pid) == 0 || pid != item.ProcessId)
                return item.Title;
            return ReadTitle(item.Handle, new StringBuilder(256));
        }

        // Preserve the system's stacking order. A minimized UWP frame can be detached
        // from its CoreWindow, so index both before resolving frame ownership.
        public static List<TaskItem> Scan()
        {
            var result = new List<TaskItem>();
            var visible = new List<IntPtr>();
            var core = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var frames = new HashSet<IntPtr>();
            var processes = new Dictionary<uint, App>();
            var buffer = new StringBuilder(1024);
            IntPtr shell = GetShellWindow();
            EnumWindows(delegate(IntPtr hwnd, IntPtr unused) {
                if (hwnd == shell || !IsWindowVisible(hwnd)) return true;
                uint pid;
                GetWindowThreadProcessId(hwnd, out pid);
                if (pid == 0 || pid == Self) return true;
                buffer.Clear();
                GetClassName(hwnd, buffer, buffer.Capacity);
                string cls = buffer.ToString();
                if (cls == "Windows.UI.Core.CoreWindow")
                {
                    var app = Lookup(pid, processes);
                    if (app != null && app.AppId != null) core[app.AppId] = app.Executable;
                }
                if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" ||
                    cls == "Shell_SecondaryTrayWnd" || cls == "XamlExplorerHostIslandWindow" ||
                    cls == "Windows.UI.Composition.DesktopWindowContentBridge" || Cloaked(hwnd)) return true;
                int styles = GetWindowLong(hwnd, GWL_EXSTYLE);
                if ((styles & WS_EX_APPWINDOW) == 0)
                {
                    if ((styles & (WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE)) != 0) return true;
                    IntPtr owner = GetWindow(hwnd, GW_OWNER);
                    if (owner != IntPtr.Zero && IsWindowVisible(owner) && !Cloaked(owner)) return true;
                }
                if (cls == "ApplicationFrameWindow") frames.Add(hwnd);
                visible.Add(hwnd);
                return true;
            }, IntPtr.Zero);

            foreach (IntPtr hwnd in visible)
            {
                uint pid;
                GetWindowThreadProcessId(hwnd, out pid);
                if (pid == 0 || pid == Self) continue;
                string title = ReadTitle(hwnd, buffer);
                if (String.IsNullOrWhiteSpace(title)) continue;
                App app;
                if (frames.Contains(hwnd))
                {
                    string id = FrameAppId(hwnd);
                    string exe;
                    if (id != null && core.TryGetValue(id, out exe))
                        app = new App { AppId = id, Executable = exe };
                    else
                    {
                        IntPtr child = FindWindowEx(hwnd, IntPtr.Zero, "Windows.UI.Core.CoreWindow", null);
                        uint childPid;
                        GetWindowThreadProcessId(child, out childPid);
                        app = child == IntPtr.Zero || childPid == pid ? null : Lookup(childPid, processes);
                        if (app == null && id != null)
                            app = new App { AppId = id, Executable = id.Split('_')[0] + ".exe" };
                    }
                }
                else app = Lookup(pid, processes);
                if (app == null) continue;
                string shortName = Path.GetFileNameWithoutExtension(app.Executable);
                string key = shortName.ToLowerInvariant();
                if (key == "shellexperiencehost" || key == "startmenuexperiencehost" ||
                    key == "textinputhost" || key == "searchhost" || key == "applicationframehost" ||
                    key == "lockapp" || key == "sihost" || key == "widgets") continue;
                // An application can be launched from a share. Keep the live
                // window usable without handing its network path to the shell.
                string source = AppsFolder + app.AppId;
                if (!LocalPaths.IsShellItem(source))
                    source = LocalPaths.Available(app.Executable) ? app.Executable : "";
                result.Add(new TaskItem {
                    Handle = hwnd, ProcessId = pid, Title = title, Key = key, Name = AppName(source, shortName),
                    Path = source
                });
            }
            return result;
        }

        public static IntPtr Foreground() { return GetForegroundWindow(); }

        // Owned dialogs are intentionally absent from Scan. They can borrow
        // their app's identity, but never its command target or caption.
        internal static IntPtr VisibleOwner(IntPtr hwnd, uint process)
        {
            IntPtr owner = GetWindow(hwnd, GW_OWNER);
            uint pid;
            return owner != IntPtr.Zero && GetWindowThreadProcessId(owner, out pid) != 0 &&
                pid == process && IsWindowVisible(owner) && !Cloaked(owner) ? owner : IntPtr.Zero;
        }

        public static void Activate(IntPtr hwnd, bool minimizeIfActive)
        {
            if (hwnd == IntPtr.Zero || !IsWindowVisible(hwnd) || Cloaked(hwnd)) return;
            if (IsIconic(hwnd)) ShowWindowAsync(hwnd, SW_RESTORE);
            else if (minimizeIfActive && Foreground() == hwnd)
            {
                ShowWindowAsync(hwnd, SW_MINIMIZE);
                return;
            }
            IntPtr popup = GetLastActivePopup(hwnd);
            if (!IsWindowEnabled(hwnd) && IsWindowVisible(popup) && !Cloaked(popup)) hwnd = popup;
            SetForegroundWindow(hwnd);
        }

        internal static bool Cloaked(IntPtr hwnd)
        {
            int flags;
            return DwmGetWindowAttribute(hwnd, DWMWA_CLOAKED, out flags, sizeof(int)) == 0 && flags != 0;
        }

        sealed class App { public string Executable, AppId; }

        static App Lookup(uint pid, Dictionary<uint, App> cache)
        {
            App app;
            if (cache.TryGetValue(pid, out app)) return app;
            IntPtr process = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (process == IntPtr.Zero) return null;
            try
            {
                var path = new StringBuilder(1024);
                int length = path.Capacity;
                if (!QueryFullProcessImageName(process, 0, path, ref length)) return null;
                app = new App { Executable = path.ToString() };
                path.Clear();
                length = path.Capacity;
                if (GetApplicationUserModelId(process, ref length, path) == 0 && path.ToString().Contains("!"))
                    app.AppId = path.ToString();
                return cache[pid] = app;
            }
            finally { CloseHandle(process); }
        }

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        struct PropertyKey { public Guid Format; public int Index; }
        [StructLayout(LayoutKind.Explicit, Size = 24)]
        struct PropVariant
        {
            [FieldOffset(0)] public ushort Type;
            [FieldOffset(8)] public IntPtr Value;
        }
        [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPropertyStore
        {
            [PreserveSig] int GetCount(out int count);
            [PreserveSig] int GetAt(int index, out PropertyKey key);
            [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value);
        }
        static string FrameAppId(IntPtr hwnd)
        {
            var iid = typeof(IPropertyStore).GUID;
            var key = new PropertyKey { Format = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), Index = 5 };
            IPropertyStore store;
            if (SHGetPropertyStoreForWindow(hwnd, ref iid, out store) != 0 || store == null) return null;
            try
            {
                PropVariant value;
                if (store.GetValue(ref key, out value) != 0) return null;
                try
                {
                    string id = value.Type == 31 ? Marshal.PtrToStringUni(value.Value) : null;
                    return id != null && id.Contains("!") ? id : null;
                }
                finally { PropVariantClear(ref value); }
            }
            finally { Marshal.ReleaseComObject(store); }
        }

        delegate bool EnumProc(IntPtr hwnd, IntPtr context);
        [DllImport("user32")] static extern bool EnumWindows(EnumProc callback, IntPtr context);
        [DllImport("user32")] static extern IntPtr GetShellWindow();
        [DllImport("user32")] static extern IntPtr GetWindow(IntPtr hwnd, int command);
        [DllImport("user32")] static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr hwnd, StringBuilder buffer, int length);
        [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd, StringBuilder buffer, int length);
        [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
        [DllImport("user32")] internal static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32")] static extern bool IsWindowEnabled(IntPtr hwnd);
        [DllImport("user32")] internal static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32")] static extern IntPtr GetLastActivePopup(IntPtr hwnd);
        [DllImport("user32")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32")] static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32")] static extern bool ShowWindowAsync(IntPtr hwnd, int command);
        [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int value, int size);
        [DllImport("kernel32")] static extern uint GetCurrentProcessId();
        [DllImport("kernel32")] static extern IntPtr OpenProcess(int access, bool inherit, uint pid);
        [DllImport("kernel32")] static extern bool CloseHandle(IntPtr handle);
        [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr process, int flags, StringBuilder path, ref int size);
        [DllImport("kernel32", CharSet = CharSet.Unicode, ExactSpelling = true)] static extern int GetApplicationUserModelId(IntPtr process, ref int size, StringBuilder id);
        [DllImport("shell32")] static extern int SHGetPropertyStoreForWindow(IntPtr hwnd, ref Guid iid, out IPropertyStore store);
        [DllImport("shell32", CharSet=CharSet.Unicode, ExactSpelling=true)]
        static extern int SHParseDisplayName(string path, IntPtr bind, out IntPtr item, uint flags, IntPtr attributes);
        [DllImport("shell32", ExactSpelling=true)]
        static extern int SHGetNameFromIDList(IntPtr item, uint mode, [MarshalAs(UnmanagedType.LPWStr)] out string name);
        [DllImport("ole32")] static extern int PropVariantClear(ref PropVariant value);
    }
}
