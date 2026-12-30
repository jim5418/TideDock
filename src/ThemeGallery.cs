using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace TideDock {
    // Reuse the real menu controls, without an HWND, focus, or AppBar registration.
    internal sealed class MenuStripPreview {
        readonly MenuBarWindow menu;
        readonly Grid scene;
        readonly Preferences source;
        readonly System.Windows.Media.Imaging.BitmapSource sampleIcon;
        internal MenuStripPreview(Window owner,Grid host,Preferences p){
            scene=host;
            source=p;
            menu=new MenuBarWindow(p);
            menu.Content=null;
            KeyboardNavigation.SetTabNavigation(menu.bar,KeyboardNavigationMode.None);
            menu.bar.IsHitTestVisible=false;
            menu.bar.VerticalAlignment=VerticalAlignment.Top;
            host.Children.Add(menu.bar);
            host.SizeChanged+=delegate{
                scene.Clip=new RectangleGeometry(new Rect(scene.RenderSize),12,12);
                Refresh();
            };
            if(host.Name=="MenuScene"){
                sampleIcon=owner.Icon as System.Windows.Media.Imaging.BitmapSource;
                menu.SetContext(null,"TideDock",new System.Collections.Generic.List<TaskItem>());
                sample=new Border{Visibility=Visibility.Collapsed,Width=138,Height=52,CornerRadius=new CornerRadius(8),
                    Padding=new Thickness(10,5,10,5),HorizontalAlignment=HorizontalAlignment.Left,
                    VerticalAlignment=VerticalAlignment.Top,IsHitTestVisible=false};
                var label=new TextBlock{Text=Ui.T("菜单栏设置…\n显示程序坞","Menu Bar Settings…\nShow Dock"),FontSize=12,LineHeight=19};
                sample.Child=label;
                Grid.SetZIndex(sample,1);
                host.Children.Insert(host.Children.Count-1,sample);
                host.MouseMove+=delegate(object sender,MouseEventArgs e){PointAt(e.GetPosition(menu.bar),false);};
                host.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){PointAt(e.GetPosition(menu.bar),true);};
                host.MouseLeave+=delegate{Stop();};
                host.IsVisibleChanged+=delegate{if(!host.IsVisible)Stop();};
            }
            owner.Closed+=delegate{Stop();menu.Detach();};
        }
        readonly Border sample;
        int sequence;
        void Stop(){
            ++sequence;
            if(sample!=null)sample.Visibility=Visibility.Collapsed;
            menu.motion.Aim(Rect.Empty);
        }
        void PointAt(Point pt,bool click){
            ++sequence;
            bool heading;
            Rect bounds=menu.PreviewBounds(pt,out heading);
            if(click&&heading)ShowSample(bounds);
            else if(!heading||bounds.Left!=lastAnchor)sample.Visibility=Visibility.Collapsed;
            menu.motion.Aim(bounds,click,sample.Visibility==Visibility.Visible);
        }
        double lastAnchor;
        void ShowSample(Rect r){
            lastAnchor=r.Left;
            sample.Margin=new Thickness(Math.Max(0,Math.Min(r.Left,scene.ActualWidth-sample.Width)),source.MenuHeight+3,0,0);
            sample.Background=(Brush)menu.bar.Resources["Sheet"];
            ((TextBlock)sample.Child).Foreground=(Brush)menu.bar.Resources["Ink"];
            sample.Visibility=Visibility.Visible;
            menu.AnimateSheet(sample);
        }
        internal async void Simulate(){
            if(sample==null||!scene.IsVisible||!source.MenuEffects)return;
            int id=++sequence;
            sample.Visibility=Visibility.Collapsed;
            // Replay only the preview layer. Never invoke a shell command.
            foreach(string name in new[]{"SystemMenu","ActiveMenu","SystemMenu"}){
                var item=(MenuItem)menu.bar.FindName(name);
                if(item.ActualWidth<1)continue;
                Rect r=new Rect(item.TranslatePoint(new Point(),menu.bar),item.RenderSize);
                bool click=name=="ActiveMenu";
                menu.motion.Aim(r,click,click);
                if(click)ShowSample(r);
                await System.Threading.Tasks.Task.Delay(click?600:225);
                if(sequence!=id||!scene.IsVisible)return;
                sample.Visibility=Visibility.Collapsed;
            }
            Stop();
        }
        bool showDesktop;
        internal void PreviewDesktop(bool enabled){
            if(sample==null||showDesktop==enabled)return;
            showDesktop=enabled;
            menu.SetContext(null,enabled?Ui.T("桌面","Desktop"):"TideDock",new System.Collections.Generic.List<TaskItem>());
            Refresh();
        }
        internal void Refresh(){
            Stop();
            if(scene.ActualWidth>0)menu.Width=scene.ActualWidth;
            menu.ApplyPreferences();
            if(sample!=null){
                var art=scene.Children[0] as ThemeScenery;
                Color? tone=showDesktop&&art!=null?(Color?)art.SkyColor:null;
                menu.PaintMenu(null,false,showDesktop,tone);
            }
            menu.ShowIcon(showDesktop?null:sampleIcon);
            menu.bar.Height=source.MenuHeight;
        }
    }

    internal sealed class ThemeGallery {
        readonly Window owner;
        readonly Preferences current;
        readonly Preferences draft=new Preferences();
        readonly Action save;
        readonly RadioButton[] cards=new RadioButton[TideThemes.All.Length];
        readonly Button compare,apply,undo;
        readonly CheckBox matchMenu,themeSwitch;
        readonly TextBlock title,summary;
        readonly ThemeScenery art=new ThemeScenery();
        readonly StylePreview dock;
        readonly MenuStripPreview strip;
        readonly RadioButton nav;
        int selected=-1;
        bool original,syncing;
        bool Link {get{return matchMenu.IsChecked==true;}}
        internal ThemeGallery(Window window,Preferences pref,Action commit){
            owner=window;current=pref;save=commit;
            nav=(RadioButton)window.FindName("NavThemes");
            compare=(Button)window.FindName("CompareTheme");
            apply=(Button)window.FindName("ApplyTheme");
            undo=(Button)window.FindName("UndoTheme");
            title=(TextBlock)window.FindName("ThemeName");
            summary=(TextBlock)window.FindName("ThemeSummary");
            matchMenu=(CheckBox)window.FindName("ThemeMenu");
            themeSwitch=(CheckBox)window.FindName("DockThemeSwitch");
            themeSwitch.Click+=delegate{
                if(current.SetDockTheme(themeSwitch.IsChecked==true))save();
                else Refresh();
            };
            // Reopen a Dock-only selection as such, even after restarting.
            matchMenu.IsChecked=current.PreviousTheme==null||current.PreviousTheme.MenuColor!=null;
            var scene=(Grid)window.FindName("ThemeScene");
            draft.Pins=pref.Pins;
            dock=new StylePreview(draft,owner.Icon);
            scene.Children.Add(art);
            scene.Children.Add(dock);
            strip=new MenuStripPreview(window,scene,draft);
            var choices=(System.Windows.Controls.Primitives.UniformGrid)window.FindName("Themes");
            for(int i=0;i<cards.Length;i++){
                int index=i;
                var choice=new RadioButton{Style=(Style)owner.Resources["ThemeCard"],GroupName="GalleryChoice",
                    Content=Tile(index),ToolTip=TideThemes.Names[i]+"  ·  "+Description(TideThemes.All[i])};
                AutomationProperties.SetName(choice,TideThemes.Names[i]);
                cards[i]=choice;
                owner.RegisterName("Theme"+i,choice);
                choices.Children.Add(choice);
                choice.Checked+=delegate{
                    if(syncing)return;
                    selected=index;
                    original=false;
                    Preview(true);
                };
                choice.Click+=delegate{
                    if(original){original=false;Preview(true);}
                };
                choice.MouseEnter+=delegate{Lift(choice,-2);};
                choice.MouseLeave+=delegate{Lift(choice,0);};
            }
            compare.Click+=delegate{
                original=!original;
                Preview(false);
            };
            matchMenu.Click+=delegate{original=false;Preview(false);};
            apply.Click+=delegate{
                if(selected<0||original||(current.DockThemeEnabled&&TideThemes.All[selected].Matches(current,Link)))return;
                current.UseTheme(selected,Link);
                save();
            };
            undo.Click+=delegate{
                if(!current.UndoTheme())return;
                selected=-1;
                save();
            };
            nav.Checked+=delegate{Refresh();};
            nav.Unchecked+=delegate{TidePalette.Apply(owner,current.Accent);};
        }
        static void Lift(RadioButton choice,double y){
            // Keep the full hit area still while the artwork and check move together.
            var surface=choice.Template.FindName("LiftSurface",choice) as Grid;
            if(surface==null)return;
            var offset=surface.RenderTransform as TranslateTransform;
            if(offset==null)surface.RenderTransform=offset=new TranslateTransform();
            if(!SystemParameters.ClientAreaAnimation){offset.Y=y;return;}
            var slide=new DoubleAnimation(y,TimeSpan.FromMilliseconds(115)){
                EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop,
                From=offset.Y
            };
            offset.Y=y;
            offset.BeginAnimation(TranslateTransform.YProperty,slide);
        }
        static string Description(ThemeChoice theme){
            return TideThemes.Styles[theme.DockStyle]+"  ·  "+TidePalette.Name(theme.Accent)+"  ·  "+TideThemes.Clicks[theme.ClickEffect];
        }
        static Grid Tile(int i){
            var tile=new Grid();
            var picture=new ThemeScenery{Theme=i,Margin=new Thickness(0,0,0,34)};
            picture.SizeChanged+=delegate{picture.Clip=new RectangleGeometry(new Rect(picture.RenderSize),8,8);};
            tile.Children.Add(picture);
            var row=new DockPanel{Height=32,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(7,0,7,0)};
            var name=new TextBlock{Text=TideThemes.Names[i],VerticalAlignment=VerticalAlignment.Center};
            row.Children.Add(name);
            var dots=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
            Color surface;
            ShellColors.Parse(TideThemes.All[i].DockColor,out surface);
            int accent=TideThemes.All[i].Accent;
            foreach(Color tone in new[]{surface,TidePalette.Pair(accent),TidePalette.Accent(accent)}){
                dots.Children.Add(new Ellipse{Fill=TidePalette.Ink(tone),Width=13,Height=13,Margin=new Thickness(2,0,0,0),
                    Stroke=TidePalette.Ink(Color.FromArgb(28,18,35,59)),StrokeThickness=1});
            }
            row.Children.Add(dots);
            if(Ui.English)row.SizeChanged+=delegate{dots.Visibility=row.ActualWidth<135?Visibility.Collapsed:Visibility.Visible;};
            tile.Children.Add(row);
            return tile;
        }
        internal void Refresh(){
            if(nav.IsChecked!=true)return;
            themeSwitch.IsChecked=current.DockThemeEnabled;
            themeSwitch.IsEnabled=current.DockThemeEnabled||current.CanEnableTheme;
            themeSwitch.ToolTip=current.DockThemeEnabled?Ui.T("关闭主题，回到普通 Dock。保留菜单栏底色。","Use a plain Dock and keep the menu bar color"):
                current.CanEnableTheme?Ui.T("恢复上次使用的 Dock 主题","Restore your last Dock theme"):Ui.T("在下方选择主题并点击「应用主题」即可开启","Select a theme and click Apply theme to get started");
            selected=current.DockThemeEnabled?TideThemes.Match(current,Link):-1;
            original=false;
            syncing=true;
            try{for(int i=0;i<cards.Length;i++)cards[i].IsChecked=selected==i;}
            finally{syncing=false;}
            Preview(false);
        }
        void Preview(bool play){
            // A preview must not change settings, start apps or resize a maximized window.
            new ThemeChoice(current,true).Apply(draft,true);
            draft.CopyMenuEffects(current);
            draft.Size=current.Size;draft.Zoom=current.Zoom;draft.Magnify=current.Magnify;
            draft.BarOpacity=current.BarOpacity;draft.MenuOpacity=current.MenuOpacity;
            draft.MenuHeight=current.MenuHeight;draft.ActiveMarker=current.ActiveMarker;
            draft.Indicators=current.Indicators;draft.ShowTime=current.ShowTime;draft.ShowDate=current.ShowDate;
            draft.ShowNetwork=current.ShowNetwork;draft.ShowVolume=current.ShowVolume;
            draft.ShowBattery=current.ShowBattery;draft.ShowTray=current.ShowTray;
            bool pending=selected>=0&&(!current.DockThemeEnabled||!TideThemes.All[selected].Matches(current,Link));
            if(!pending)original=false;
            if(selected>=0&&!original)TideThemes.All[selected].Apply(draft,Link);
            // Compare the plates against the same landscape.
            art.Theme=selected<0?0:selected;
            if(play&&SystemParameters.ClientAreaAnimation){
                art.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.68,1,TimeSpan.FromMilliseconds(145)){
                    FillBehavior=FillBehavior.Stop
                });
            }
            dock.Margin=new Thickness(0,draft.MenuHeight,0,0);
            strip.Refresh();
            dock.Refresh();
            if(play)dock.PlayEffect();
            title.Text=selected<0||original?(current.DockThemeEnabled?Ui.T("当前外观","Current look"):Ui.T("普通 Dock","Plain Dock")):TideThemes.Names[selected];
            summary.Text=Description(new ThemeChoice(draft,true));
            compare.Visibility=pending?Visibility.Visible:Visibility.Collapsed;
            compare.Content=original?Ui.T("返回预览","Back to preview"):Ui.T("查看当前","View current");
            apply.IsEnabled=pending&&!original;
            apply.Opacity=apply.IsEnabled?1:.54;
            apply.Content=selected>=0&&!pending?Ui.T("已应用","Applied"):Ui.T("应用主题","Apply theme");
            undo.IsEnabled=current.PreviousTheme!=null;
            undo.Opacity=undo.IsEnabled?1:.54;
            undo.ToolTip=undo.IsEnabled?Ui.T("恢复上一次应用主题前的配色和动效","Restore the colors and effects from before the last theme"):Ui.T("还没有可以撤销的主题","No theme to undo");
            TidePalette.Apply(owner,draft.Accent);
        }
    }
}
