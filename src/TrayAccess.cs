using System;
using System.Runtime.InteropServices;
using System.Windows.Automation;

namespace TideDock {
    internal static class TrayAccess {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);

        static bool Chevron(string text) {
            return text.Contains("隐藏的图标") || text.Contains("隐藏图标") ||
                text.IndexOf("hidden icons",StringComparison.OrdinalIgnoreCase)>=0 ||
                text.IndexOf("hidden icon menu",StringComparison.OrdinalIgnoreCase)>=0;
        }
        // Only ask Explorer for the overflow button. No cached icon enumeration,
        // no secondary click, and no temporary exposure of the Windows taskbar.
        public static bool InvokeOverflow(Func<bool> requestActive) {
            try {
                var bar=FindWindow("Shell_TrayWnd",null);
                if(bar==IntPtr.Zero||!requestActive())return false;
                var bridge=FindWindowEx(bar,IntPtr.Zero,"Windows.UI.Composition.DesktopWindowContentBridge",null);
                var root=AutomationElement.FromHandle(bridge==IntPtr.Zero?bar:bridge);
                var filter=new AndCondition(
                    new PropertyCondition(AutomationElement.ClassNameProperty,"SystemTray.NormalButton"),
                    new PropertyCondition(AutomationElement.AutomationIdProperty,"SystemTrayIcon"));
                foreach(AutomationElement button in root.FindAll(TreeScope.Descendants,filter)){
                    if(!requestActive())return false;
                    if(!Chevron(button.Current.Name??"")||!button.Current.IsEnabled)continue;
                    object action;
                    if(!button.TryGetCurrentPattern(InvokePattern.Pattern,out action)||!requestActive())return false;
                    ((InvokePattern)action).Invoke();
                    return true;
                }
            } catch(Exception) { /* Explorer can rebuild the tray during a request. */ }
            return false;
        }
    }
}
