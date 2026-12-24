using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Automation;

namespace TideDock
{
    // Called on a background MTA thread. Only inspect the shell's task buttons.
    internal static class TaskbarBadges
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);

        const RegexOptions Options = RegexOptions.CultureInvariant | RegexOptions.IgnoreCase;
        static readonly Regex Unread = new Regex(
            @"^\s*(?:(?:(?:你有|您有|有|you have)\s*)?(?<n>[0-9]{1,8})\+?\s*" +
            @"(?:(?:条|个)?\s*(?:未读(?:消息|通知|信息|邮件)?|新(?:消息|通知|邮件))|(?:unread|new)\s+(?:notifications?|messages?|emails?))" +
            @"|(?:未读(?:消息|通知|信息|邮件)?|unread\s+(?:notifications?|messages?|emails?))\s*[:：]\s*(?<n>[0-9]{1,8})\+?)\s*[.。!]?\s*$", Options);
        static readonly Regex AppName = new Regex(
            @"^\s*(微信|Weixin|WeChat|腾讯QQ|QQ|QQNT|TIM|ChatGPT|Codex|Microsoft Teams|Teams|钉钉|DingTalk|Slack|Telegram|Discord|飞书|Feishu|WhatsApp|Outlook|Microsoft Outlook)(?=$|[\s,，。:：·\-])", Options);

        static string Key(string name, string id)
        {
            var match = AppName.Match(name ?? "");
            string app = match.Groups[1].Value.ToLowerInvariant();
            if (id != null && id.IndexOf("OpenAI.Codex", StringComparison.OrdinalIgnoreCase) >= 0) return "chatgpt";
            switch (app)
            {
                case "微信": return "weixin";
                case "腾讯qq": case "qqnt": return "qq";
                case "microsoft teams": case "teams": return "ms-teams";
                case "钉钉": return "dingtalk";
                case "飞书": return "feishu";
                case "microsoft outlook": return "outlook";
                default: return app;
            }
        }

        public static Dictionary<string, int> Read()
        {
            var badges = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            try
            {
                IntPtr bar = FindWindow("Shell_TrayWnd", null);
                if (bar == IntPtr.Zero) return badges;
                // An offscreen Shell_TrayWnd can have an empty automation tree.
                IntPtr bridge = FindWindowEx(bar, IntPtr.Zero, "Windows.UI.Composition.DesktopWindowContentBridge", null);
                AutomationElement root = AutomationElement.FromHandle(bridge == IntPtr.Zero ? bar : bridge);
                if (root == null) return badges;
                var button = new PropertyCondition(AutomationElement.ClassNameProperty, "Taskbar.TaskListButtonAutomationPeer");
                var cache = new CacheRequest { TreeScope = TreeScope.Element, AutomationElementMode = AutomationElementMode.None };
                cache.Add(AutomationElement.NameProperty);
                cache.Add(AutomationElement.AutomationIdProperty);
                cache.Add(AutomationElement.HelpTextProperty);
                AutomationElementCollection buttons;
                using (cache.Activate()) buttons = root.FindAll(TreeScope.Descendants, button);
                foreach (AutomationElement element in buttons)
                {
                    var info = element.Cached;
                    // Name includes the number of open windows. Count only explicit HelpText badges.
                    string hint = info.HelpText;
                    if (String.IsNullOrEmpty(hint) || hint.Length > 128) continue;
                    var m = Unread.Match(hint);
                    int n;
                    if (!m.Success || !Int32.TryParse(m.Groups["n"].Value, out n) || n <= 0) continue;
                    string key = Key(info.Name, info.AutomationId);
                    if (key.Length == 0) continue;
                    int old;
                    if (!badges.TryGetValue(key, out old) || old < n) badges[key] = n;
                }
            }
            catch (ElementNotAvailableException) { }
            catch (COMException) { }
            catch (InvalidOperationException) { }
            catch (ArgumentException) { }
            return badges;
        }
    }
}
