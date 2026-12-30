using System;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Shell;
using System.Windows.Media;

namespace TideDock {
    public partial class Preferences {
        // An unset preference follows the Windows UI culture until a language is chosen.
        public string Language="";
    }
    internal static class Ui {
        internal static bool English {get;private set;}
        internal static void Initialize(Preferences p){
            English=p.Language=="en"||(p.Language!="zh"&&CultureInfo.CurrentUICulture.TwoLetterISOLanguageName!="zh");
        }
        internal static string T(string zh,string en){return English?en:zh;}
        // Native popup menus have no ellipsis layout. Keep surrogate pairs and
        // combining marks intact when shortening a caption or shortcut name.
        internal static string ShortLabel(string text,int limit){
            if(String.IsNullOrEmpty(text))return "";
            if(text.Length<=limit)return text;
            var elements=StringInfo.GetTextElementEnumerator(text);
            int cut=0;
            for(int n=0;n<=limit;n++){
                if(!elements.MoveNext())return text;
                if(n==limit-1)cut=elements.ElementIndex;
            }
            return text.Substring(0,cut)+"…";
        }
    }

    internal sealed partial class DockWindow {
        void SwitchLanguage(){
            var old=panel;
            if(old==null||exiting)return;
            saveAfter=Now+1;
            // Do not tear down the source radio button during its Checked event.
            Dispatcher.BeginInvoke((Action)delegate{
                if(exiting||cleaned)return;
                RefreshLanguage();
                if(menuBar!=null)menuBar.ReloadLanguage();
                if(panel!=old)return;
                var bounds=old.RestoreBounds;
                bool maximized=old.WindowState==WindowState.Maximized;
                old.Close();
                Settings();
                if(panel==null)return;
                if(!bounds.IsEmpty){
                    panel.Width=Math.Max(panel.MinWidth,bounds.Width);
                    panel.Height=Math.Max(panel.MinHeight,bounds.Height);
                    panel.Left=bounds.Left;
                    if(bounds.Left>=0&&bounds.Left< SystemParameters.PrimaryScreenWidth)
                        panel.Left=Math.Max(0,Math.Min(bounds.Left,SystemParameters.PrimaryScreenWidth-panel.Width));
                    panel.Top=bounds.Top;
                }
                ((RadioButton)panel.FindName("NavSystem")).IsChecked=true;
                if(maximized)panel.WindowState=WindowState.Maximized;
            });
        }
    }

    internal static partial class Panel {
        static void WindowControls(Window w){
            var area=SystemParameters.WorkArea;
            double minimum=Ui.English?780:680;
            w.MinWidth=Math.Min(area.Width,minimum);
            w.MinHeight=Math.Min(area.Height,526);
            w.Width=Math.Min(area.Width,Ui.English?930:w.Width);
            w.Height=Math.Min(area.Height,w.Height);
            var chrome=new WindowChrome {CaptionHeight=60,ResizeBorderThickness=new Thickness(6),
                GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(0),UseAeroCaptionButtons=false};
            WindowChrome.SetWindowChrome(w,chrome);
            foreach(string id in new[]{"WindowButtons","MenuTabs","DockThemeSwitch","ColorOverlay"})
                WindowChrome.SetIsHitTestVisibleInChrome((IInputElement)w.FindName(id),true);
            var maximize=(Button)w.FindName("Maximize");
            Action state=delegate{
                bool full=w.WindowState==WindowState.Maximized;
                maximize.ToolTip=full?Ui.T("还原","Restore"):Ui.T("最大化","Maximize");
                maximize.Content=full?"\uE923":"\uE922";
                AutomationProperties.SetName(maximize,(string)maximize.ToolTip);
                ((Grid)w.Content).Margin=full?SystemParameters.WindowResizeBorderThickness:new Thickness(0);
            };
            w.StateChanged+=delegate{state();};
            state();
            ((Button)w.FindName("Minimize")).Click+=delegate{w.WindowState=WindowState.Minimized;};
            maximize.Click+=delegate{w.WindowState=w.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;};
            ((Button)w.FindName("Dismiss")).Click+=delegate{w.Close();};
            Action<double,double> size=(width,height)=>{
                if(width<1||height<1)return;
                ((ColumnDefinition)w.FindName("SidebarWidth")).Width=new GridLength(
                    width<(Ui.English?840:765)?180:Ui.English?209:199);
                ((StackPanel)w.FindName("KeyHint")).Visibility=height<596?Visibility.Collapsed:Visibility.Visible;
                foreach(string page in new[]{"Themes","Look","Menu","Styles","Input","Items","System"}){
                    var tab=(RadioButton)w.FindName("Nav"+page);
                    if(height<608)tab.Height=Math.Max(28,(height-206)/7);
                    else tab.ClearValue(FrameworkElement.HeightProperty);
                }
                double available=w.ActualWidth>0?w.ActualWidth:w.Width;
                var root=(Grid)w.Content;
                if(available<minimum){
                    var scale=root.LayoutTransform as ScaleTransform;
                    if(scale==null||Math.Abs(scale.ScaleX-available/minimum)>.001)
                        root.LayoutTransform=new ScaleTransform(available/minimum,available/minimum);
                }else root.LayoutTransform=Transform.Identity;
                foreach(string strip in new[]{"HueStrip","MotionColors"})
                    foreach(var child in ((StackPanel)w.FindName(strip)).Children)
                        if(child is RadioButton)((RadioButton)child).Width=width<748?25:31;
            };
            ((Grid)w.Content).SizeChanged+=delegate{
                if(w.WindowState!=WindowState.Minimized)size(((Grid)w.Content).ActualWidth,((Grid)w.Content).ActualHeight);
            };
            size(w.Width,w.Height);
        }
    }
}
