using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace TideDock
{
    // UI-thread only. Keep app keys, window handles and badge state; never store
    // titles or inspect controls, message databases or notification contents.
    internal sealed class Attention : IDisposable
    {
        const int Flash = 0x8006, Activated = 4, FullscreenActivated = 0x8004;
        sealed class Signal
        {
            public int TitleCount, Badge;
            public IntPtr Source;
        }
        readonly Dictionary<string, Signal> signals = new Dictionary<string, Signal>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<IntPtr, string> byHandle = new Dictionary<IntPtr, string>();
        readonly IntPtr hwnd;
        readonly int shellMessage;
        bool registered, disposed;
        public event Action<string> Arrived;

        public Attention(IntPtr hwnd)
        {
            this.hwnd = hwnd;
            shellMessage = RegisterWindowMessage("SHELLHOOK");
            if (hwnd != IntPtr.Zero && shellMessage != 0)
                registered = RegisterShellHookWindow(hwnd);
        }

        public void Dispose()
        {
            if (registered) DeregisterShellHookWindow(hwnd);
            registered = false;
            disposed = true;
            Arrived = null;
            byHandle.Clear();
            signals.Clear();
        }

        public int Badge(string key)
        {
            Signal s;
            return key != null && signals.TryGetValue(key, out s) ? s.Badge : 0;
        }

        public void Clear(string key)
        {
            Signal s;
            if (key == null || !signals.TryGetValue(key, out s)) return;
            s.Source = IntPtr.Zero;
            s.Badge = 0;
            // Keep TitleCount until the title changes so an acknowledged
            // counter doesn't reappear on the next window enumeration.
        }

        Signal For(string key)
        {
            Signal s;
            if (!signals.TryGetValue(key, out s)) signals[key] = s = new Signal();
            return s;
        }

        string KeyFor(IntPtr window)
        {
            string key;
            if (window == IntPtr.Zero || window == hwnd) return null;
            if (byHandle.TryGetValue(window, out key)) return key;
            // A minimized-to-tray app may signal using a hidden helper window.
            uint pid;
            if (GetWindowThreadProcessId(window, out pid) == 0 || pid == 0 || pid == GetCurrentProcessId()) return null;
            try
            {
                using (var p = Process.GetProcessById((int)pid))
                    return p.ProcessName.ToLowerInvariant();
            }
            catch (ArgumentException) { }
            catch (InvalidOperationException) { }
            catch (System.ComponentModel.Win32Exception) { }
            return null;
        }

        public void Message(int msg, IntPtr w, IntPtr l)
        {
            if (disposed || shellMessage == 0 || msg != shellMessage || l == IntPtr.Zero) return;
            int code = unchecked((int)w.ToInt64());
            if (code == Activated || code == FullscreenActivated)
            {
                if (signals.Count > 0 && l == Tasks.Foreground()) Clear(KeyFor(l));
                return;
            }
            if (code != Flash) return;
            string key = KeyFor(l);
            if (String.IsNullOrEmpty(key)) return;
            IntPtr active = Tasks.Foreground();
            if (l == active || String.Equals(key, KeyFor(active), StringComparison.OrdinalIgnoreCase)) return;
            Signal s = For(key);
            s.Source = l;
            if (s.Badge != 0) return; // multiple pulses are one request for attention
            s.Badge = -1;
            var arrived = Arrived;
            if (arrived != null) arrived(key);
        }

        static readonly HashSet<string> Clients = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "weixin", "wechat", "wechatappex", "wxwork", "qq", "qqnt", "tim", "ms-teams",
            "teams", "telegram", "slack", "discord", "whatsapp", "dingtalk", "feishu",
            "lark", "line", "signal", "outlook", "olk", "chatgpt", "codex"
        };
        const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        const string Number = @"(?<n>[1-9][0-9]{0,5})(?<cap>\+)?";
        static readonly Regex NamedCount = new Regex(
            @"(?<![0-9])" + Number + @"\s*(?:[条封个]\s*)?(?:未读|新消息|新通知|新邮件|unread\b|new (?:messages?|mails?|notifications?)\b)" +
            @"|(?:未读(?:消息|通知|邮件)?|新消息|unread(?: messages?)?)\s*[:：]\s*" + Number + @"(?![0-9])", Options);
        static readonly Regex EdgeCount = new Regex(
            @"^\s*(?:(?:微信|企业微信|腾讯QQ|QQ|WeChat|Weixin|Microsoft Teams|Teams|Telegram|Slack|Discord|WhatsApp|飞书|钉钉|TIM|Signal|LINE)\s*)?"
            + @"[\(（\[【]\s*" + Number + @"\s*[\)）\]】](?![0-9])", Options);

        static int Count(string key, string title)
        {
            if (String.IsNullOrEmpty(title) || !Clients.Contains(key)) return 0;
            Match m = NamedCount.Match(title);
            // Avoid treating a group member total, a date or a browser tab
            // count as unread items. Only accept bracketed prefix counters.
            if (!m.Success && key != "chatgpt" && key != "codex" && key != "outlook" && key != "olk")
                m = EdgeCount.Match(title);
            if (!m.Success) return 0;
            if (m.Groups["cap"].Success) return -1; // e.g. 99+ is not an exact count
            return Int32.Parse(m.Groups["n"].Value, System.Globalization.CultureInfo.InvariantCulture);
        }

        public void Update(List<TaskItem> tasks, IntPtr fg)
        {
            if (disposed || tasks == null) return;
            byHandle.Clear();
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var t in tasks)
            {
                if (t == null || String.IsNullOrEmpty(t.Key)) continue;
                if (t.Handle != IntPtr.Zero) byHandle[t.Handle] = t.Key;
                int n = Count(t.Key, t.Title), old;
                counts.TryGetValue(t.Key, out old);
                // Several windows can repeat the same app-wide unread count.
                counts[t.Key] = n == -1 || old == -1 ? -1 : Math.Max(n, old);
                if (n != 0) For(t.Key);
            }
            string active;
            byHandle.TryGetValue(fg, out active);
            foreach (string key in new List<string>(signals.Keys))
            {
                Signal s = signals[key];
                int n;
                bool present = counts.TryGetValue(key, out n);
                if (s.Source != IntPtr.Zero && !present && !IsWindow(s.Source)) Clear(key);
                if (String.Equals(key, active, StringComparison.OrdinalIgnoreCase))
                    Clear(key);
                else if (n != s.TitleCount)
                {
                    bool more = n == -1 || (n > 0 && s.TitleCount >= 0 && n > s.TitleCount);
                    bool announce = more && s.Badge != -1;
                    if (more || s.Badge != 0) s.Badge = n;
                    if (n == 0) s.Source = IntPtr.Zero;
                    s.TitleCount = n;
                    var arrived = Arrived;
                    if (announce && arrived != null) arrived(key);
                }
                s.TitleCount = n;
                if (s.Badge == 0 && n == 0) signals.Remove(key);
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessage(string name);
        [DllImport("user32.dll")] static extern bool RegisterShellHookWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool DeregisterShellHookWindow(IntPtr h);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
        [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
    }
}
