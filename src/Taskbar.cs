using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace TideDock
{
    // The guard runs from the same winexe, before the WPF dispatcher or single-instance lock.
    internal static class Taskbar
    {
        const uint GetState = 4, SetState = 10, AutoHide = 1;
        const int Hide = 0, ShowNoActivate = 8;
        const string Prefix = @"Local\TideDock.Taskbar.";
        static readonly string Folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TideDock");
        static readonly string Backup = Path.Combine(Folder, "taskbar.state");

        [StructLayout(LayoutKind.Sequential)]
        struct BarData
        {
            public uint size;
            public IntPtr window;
            public uint callback, edge;
            public int left, top, right, bottom;
            public IntPtr param;
        }

        [DllImport("shell32.dll")]
        static extern UIntPtr SHAppBarMessage(uint message, ref BarData data);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")]
        static extern bool ShowWindowAsync(IntPtr window, int command);

        static IntPtr Bar() { return FindWindow("Shell_TrayWnd", null); }
        static uint State(IntPtr bar)
        {
            var data = new BarData { size = (uint)Marshal.SizeOf(typeof(BarData)), window = bar };
            return (uint)SHAppBarMessage(GetState, ref data).ToUInt64();
        }

        static bool Change(IntPtr bar, bool hide)
        {
            uint original = State(bar);
            if (((original & AutoHide) != 0) == hide) return true;
            var data = new BarData {
                size = (uint)Marshal.SizeOf(typeof(BarData)), window = bar,
                param = (IntPtr)(int)(hide ? original | AutoHide : original & ~AutoHide)
            };
            // ABM_SETSTATE always returns TRUE, including when the shell refuses a change.
            SHAppBarMessage(SetState, ref data);
            for (int i = 0; i < 20; i++)
            {
                if (Bar() != bar) return false;
                if (((State(bar) & AutoHide) != 0) == hide) return true;
                Thread.Sleep(20);
            }
            return false;
        }

        static bool Locked(Func<bool> action)
        {
            try
            {
                using (var mutex = new Mutex(false, Prefix + "State"))
                {
                    try { if (!mutex.WaitOne(3500)) return false; }
                    catch (AbandonedMutexException) { /* a previous dock exited in a transition */ }
                    try { return action(); }
                    finally { mutex.ReleaseMutex(); }
                }
            }
            catch { return false; }
        }

        // Validate ownership under a cross-process lock. A delayed guard must never
        // undo the next instance's work, even when Windows reuses a process ID.
        static bool Recover(string owner)
        {
            if (!File.Exists(Backup)) return true;
            string[] saved = File.ReadAllLines(Backup);
            Guid token;
            if (saved.Length != 4 || !Guid.TryParseExact(saved[0], "N", out token)
                || (saved[3] != "0" && saved[3] != "1")) return false;
            if (owner != null && saved[0] != owner) return true;
            if (owner == null)
            {
                int id = int.Parse(saved[1], CultureInfo.InvariantCulture);
                long ticks = long.Parse(saved[2], CultureInfo.InvariantCulture);
                try
                {
                    using (var process = Process.GetProcessById(id))
                        if (!process.HasExited && process.StartTime.ToUniversalTime().Ticks == ticks)
                            return false;
                }
                catch (ArgumentException) { }
                catch (InvalidOperationException) { }
            }
            IntPtr bar = Bar();
            if (bar == IntPtr.Zero) return false;
            // We only take over a visible taskbar. If the user turned off auto-hide
            // independently while we were running, leave their new preference alone.
            // An earlier hide can still be queued when the parent exits unexpectedly.
            ShowWindowAsync(bar, ShowNoActivate);
            if (saved[3] == "0" && !Change(bar, false)) return false;
            for (int i = 0; i < 15 && !IsWindowVisible(bar); i++) Thread.Sleep(20);
            if (Bar() != bar || !IsWindowVisible(bar)) return false;
            File.Delete(Backup);
            return true;
        }

        // Wait on the parent's actual kernel process handle, not on a PID poll.
        sealed class ParentExit : WaitHandle
        {
            public ParentExit(Process p) { SafeWaitHandle = new SafeWaitHandle(p.Handle, false); }
        }

        public static bool HandleArgs(string[] args)
        {
            if (args == null || args.Length == 0 || args[0] != "--guard") return false;
            try
            {
                Guid key;
                if (args.Length != 4 || !Guid.TryParseExact(args[3], "N", out key)) return true;
                string owner = args[3];
                using (var ready = EventWaitHandle.OpenExisting(Prefix + owner + ".Ready"))
                using (var done = EventWaitHandle.OpenExisting(Prefix + owner + ".Done"))
                using (var parent = Process.GetProcessById(int.Parse(args[1], CultureInfo.InvariantCulture)))
                using (var exited = new ParentExit(parent))
                {
                    if (parent.StartTime.ToUniversalTime().Ticks != long.Parse(args[2], CultureInfo.InvariantCulture))
                        return true;
                    ready.Set();
                    if (WaitHandle.WaitAny(new WaitHandle[] { done, exited }) == 1)
                    {
                        for (int i = 0; i < 12; i++)
                        {
                            if (Locked(delegate { return Recover(owner); })) break;
                            Thread.Sleep(250);
                        }
                    }
                }
            }
            catch { /* No Ready signal means the parent won't change the shell. */ }
            return true;
        }

        static string lease;
        static Process guard;
        static EventWaitHandle completed;
        static IntPtr hidden, showHook;
        static int lastCheck;
        delegate void WinEvent(IntPtr hook, uint kind, IntPtr hwnd, int obj, int child, uint thread, uint time);
        static readonly WinEvent BarShown = delegate(IntPtr hook, uint kind, IntPtr hwnd, int obj, int child, uint thread, uint time)
        {
            if (obj == 0 && child == 0 && lease != null && hwnd == hidden && IsWindowVisible(hwnd))
                ShowWindowAsync(hwnd, Hide);
        };
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr dll, WinEvent callback, uint pid, uint thread, uint flags);
        [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr hook);

        static void ObserveBar(IntPtr bar)
        {
            if (showHook != IntPtr.Zero) UnhookWinEvent(showHook);
            showHook=IntPtr.Zero;
            hidden=bar;
            if (bar == IntPtr.Zero) return;
            // Observe only EVENT_OBJECT_SHOW on the taskbar thread, out of process.
            uint pid;
            uint thread=GetWindowThreadProcessId(bar,out pid);
            if(thread!=0 && pid!=0) showHook=SetWinEventHook(0x8002,0x8002,IntPtr.Zero,BarShown,pid,thread,0);
            if(IsWindowVisible(bar)) ShowWindowAsync(bar, Hide);
        }

        static void ReleaseGuard(bool restored)
        {
            lease = null;

            ObserveBar(IntPtr.Zero);
            if (completed != null)
            {
                if (restored) completed.Set();
                completed.Dispose();
                completed = null;
            }
            if (guard != null) { guard.Dispose(); guard = null; }
        }

        public static bool Start()
        {
            if (lease != null) return true;
            return Locked(delegate
            {
                if (!Recover(null)) return false;
                IntPtr bar = Bar();
                if (bar == IntPtr.Zero || !IsWindowVisible(bar)) return false;
                string key = Guid.NewGuid().ToString("N");
                bool saved = false, success = false;
                try
                {
                    Directory.CreateDirectory(Folder);
                    using (var self = Process.GetCurrentProcess())
                    using (var ready = new EventWaitHandle(false, EventResetMode.ManualReset, Prefix + key + ".Ready"))
                    {
                        string id = self.Id.ToString(CultureInfo.InvariantCulture);
                        string ticks = self.StartTime.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture);
                        completed = new EventWaitHandle(false, EventResetMode.ManualReset, Prefix + key + ".Done");
                        guard = Process.Start(new ProcessStartInfo(self.MainModule.FileName,
                            "--guard " + id + " " + ticks + " " + key) {
                            UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden
                        });
                        if (guard == null || !ready.WaitOne(3000) || guard.HasExited || Bar() != bar)
                            return false;
                        bool wasHidden = (State(bar) & AutoHide) != 0;
                        string temp = Backup + ".tmp";
                        File.WriteAllLines(temp, new string[] { key, id, ticks, wasHidden ? "1" : "0" });
                        File.Move(temp, Backup);
                        saved = true;
                    }
                    if (!Change(bar, true) || guard.HasExited || Bar() != bar) return false;
                    lease = key;
                    lastCheck = Environment.TickCount;
                    ObserveBar(bar);
                    success = true;
                    return true;
                }
                finally
                {
                    if (!success)
                    {
                        bool restored = !saved;
                        try { if (saved) restored = Recover(key); }
                        finally { ReleaseGuard(restored); }
                    }
                }
            });
        }

        // The shell can recreate the bar or raise it for an app notification.
        // Keep its state independent of the dock's own hover and visibility.
        public static bool KeepHidden()
        {
            if (lease == null) return false;
            int now = Environment.TickCount;
            if (unchecked(now - lastCheck) >= 500)
            {
                lastCheck = now;
                if (guard.HasExited) { Stop(); return false; }
                IntPtr bar = Bar();
                if (bar != hidden)
                {
                    if (bar != IntPtr.Zero) Change(bar,true);
                    ObserveBar(bar);
                }
            }

            if (hidden != IntPtr.Zero && IsWindowVisible(hidden) && Bar()==hidden)
                ShowWindowAsync(hidden,Hide);
            return true;
        }

        public static void Stop()
        {
            if (lease == null) return;
            ObserveBar(IntPtr.Zero);
            bool restored = Locked(delegate { return Recover(lease); });
            ReleaseGuard(restored);
        }

        public static void Restore()
        {
            if (lease != null) Stop();
            else Locked(delegate { return Recover(null); });
        }
    }
}
