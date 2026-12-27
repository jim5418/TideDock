using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace TideDock
{
    internal static class StylePanel
    {
        public static Action Bind(Window window, Preferences pref, Action save)
        {
            var saveButton = (Button)window.FindName("SaveStyle");
            var loadButton = (Button)window.FindName("LoadStyle");
            var resetButton = (Button)window.FindName("ResetStyle");
            var glow = (CheckBox)window.FindName("HoverGlow");
            var active = (CheckBox)window.FindName("ActiveMarker");
            var marker = (FrameworkElement)window.FindName("MarkerGroup");
            var defaults = new StyleOptions();
            bool syncing = false;
            Func<string,int,RadioButton> option = (group,i) => (RadioButton)window.FindName(group+i);
            Action<string,int,Action<int>> choices = (group,count,set) => {
                for (int i=0; i<count; i++)
                {
                    int value = i;
                    var choice = option(group,i);
                    if (group == "Skin") choice.Content = new StyleTile(i);
                    if (group == "Hue") {
                        choice.Background = TidePalette.Ink(TidePalette.Accent(i));
                        choice.Foreground = ShellColors.LightInk(TidePalette.Accent(i)) ? Brushes.White : Brushes.Black;
                        choice.ToolTip = TidePalette.Name(i);
                        System.Windows.Automation.AutomationProperties.SetName(choice,TidePalette.Name(i));
                    }
                    choice.Checked += delegate {
                        if (syncing) return;
                        set(value);
                        save();
                    };
                }
            };
            choices("Skin",4,i=>pref.DockStyle=i);
            choices("Hue",TidePalette.Count,i=>pref.Accent=i);
            choices("ClickFx",TideThemes.Clicks.Length,i=>pref.ClickEffect=i);
            choices("Marker",2,i=>pref.LineIndicators=i==1);
            choices("TitleAt",2,i=>pref.TitlesBelow=i==1);
            active.Click += delegate { pref.ActiveMarker = active.IsChecked == true; save(); };
            glow.Click += delegate { pref.HoverGlow = glow.IsChecked == true; save(); };
            resetButton.Click += delegate { pref.CopyStyle(defaults); save(); };
            saveButton.Click += delegate {
                pref.FavoriteStyle = new StyleOptions();
                pref.FavoriteStyle.CopyStyle(pref);
                save();
            };
            loadButton.Click += delegate {
                if (pref.FavoriteStyle == null) return;
                pref.CopyStyle(pref.FavoriteStyle);
                save();
            };
            return delegate {
                syncing = true;
                try {
                    option("Skin",pref.DockStyle).IsChecked = true;
                    for(int i=0;i<TidePalette.Count;i++) option("Hue",i).IsChecked = i==pref.Accent;
                    option("ClickFx",pref.ClickEffect).IsChecked = true;
                    option("Marker",pref.LineIndicators?1:0).IsChecked = true;
                    option("TitleAt",pref.TitlesBelow?1:0).IsChecked = true;
                    glow.IsChecked = pref.HoverGlow;
                    active.IsChecked = pref.ActiveMarker;
                    active.IsEnabled = pref.Indicators;
                    active.ToolTip = pref.Indicators ? Ui.T("在当前应用下方显示高亮短条","Highlight the active app with a short line") : Ui.T("请先在「显示项目」开启运行标识","Enable running indicators in Visible items first");
                    ToolTipService.SetShowOnDisabled(active,true);
                    marker.IsEnabled = pref.Indicators;
                    ToolTipService.SetShowOnDisabled(marker,true);
                    marker.ToolTip = pref.Indicators ? null : Ui.T("请先在「显示项目」中开启运行标识","Enable running indicators in Visible items first");
                    bool saved = pref.SameStyle(pref.FavoriteStyle);
                    saveButton.Content = saved ? Ui.T("已收藏","Saved") : Ui.T("收藏当前","Save favorite");
                    saveButton.IsEnabled = !saved;
                    loadButton.IsEnabled = pref.FavoriteStyle != null && !saved;
                    loadButton.ToolTip = pref.FavoriteStyle == null ? Ui.T("先收藏一套喜欢的组合","Save a favorite first") :
                        saved ? Ui.T("正在使用收藏的组合","Your favorite is active") : Ui.T("切回上次收藏的风格与动效","Restore your favorite style and effects");
                    loadButton.Opacity = loadButton.IsEnabled ? 1 : .52;
                    saveButton.Opacity = saved ? .65 : 1;
                } finally { syncing = false; }
            };
        }

        // Draw a miniature of each plate with the same four abstract icons.
        // No bitmap assets, live windows or network access are needed.
        sealed class StyleTile : FrameworkElement
        {
            readonly int style;
            public StyleTile(int style) { this.style = style; }
            static SolidColorBrush Ink(string hex)
            {
                var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+hex));
                b.Freeze(); return b;
            }
            protected override void OnRender(DrawingContext d)
            {
                double w=ActualWidth, h=ActualHeight;
                if (w<=0 || h<=0) return;
                var clip = new RectangleGeometry(new Rect(0,0,w,h),7,7);
                d.PushClip(clip);
                var sky = new LinearGradientBrush(Color.FromRgb(117,184,245), Color.FromRgb(221,204,255), 18);
                d.DrawRectangle(sky,null,new Rect(0,0,w,h));
                d.DrawEllipse(Ink("7E8BDB"),null,new Point(w*.20,h*1.27),w*.72,h*.77);
                d.DrawEllipse(Ink("596AC9"),null,new Point(w*.85,h*1.44),w*.76,h*.92);
                double k=Math.Min(1.05,(w-8)/103);
                d.PushTransform(new TranslateTransform(w/2,h*.58));
                d.PushTransform(new ScaleTransform(k,k));
                var outline = new Pen(Ink("BFFFFFFF"),.9);
                var glass=Ink("86FFFFFF");
                if (style == StyleOptions.Islands)
                {
                    d.DrawRoundedRectangle(glass,outline,new Rect(-49,-15,46,30),10,10);
                    d.DrawRoundedRectangle(glass,outline,new Rect(3,-15,46,30),10,10);
                }
                else if (style!=StyleOptions.Floating)
                {
                    Brush fill=glass;
                    if (style==StyleOptions.Aurora)
                    {
                        var aurora=new LinearGradientBrush(Color.FromRgb(56,230,225),Color.FromRgb(245,140,219),15);
                        aurora.GradientStops.Add(new GradientStop(Color.FromRgb(110,108,249),.5));
                        fill=aurora;
                    }
                    d.DrawRoundedRectangle(fill,outline,new Rect(-49,-15,98,30),10,10);
                }
                double[] centers = style==StyleOptions.Islands ? new double[]{-36,-16,16,36} : new double[]{-33,-11,11,33};
                string[] tints = {"147FFA","FDFEFF","13BE8B","FF776B"};
                for (int i=0; i<4; i++)
                {
                    double x=centers[i];
                    d.DrawRoundedRectangle(Ink("37202A50"),null,new Rect(x-8,-7,16,16),4,4);
                    d.DrawRoundedRectangle(Ink(tints[i]),null,new Rect(x-8,-8.5,16,16),4,4);
                    if (i==0){
                        d.DrawEllipse(Brushes.White,null,new Point(x+2,-3),1.8,1.8);
                        d.DrawLine(new Pen(Brushes.White,1.6),new Point(x-4,3),new Point(x+4,1.5));
                    }
                    if (i==1){
                        d.DrawRoundedRectangle(Ink("FFB324"),null,new Rect(x-5,-4,10,8),1.6,1.6);
                        d.DrawRoundedRectangle(Ink("FFD971"),null,new Rect(x-5,-1.8,10,5.8),1.6,1.6);
                    }
                    if (i==2) d.DrawEllipse(Brushes.White,null,new Point(x,-.6),4.9,3.8);
                    if (i==3) d.DrawEllipse(null,new Pen(Brushes.White,1.8),new Point(x,-.5),3.9,3.9);
                }
                d.Pop(); d.Pop(); d.Pop();
            }
        }
    }
}
