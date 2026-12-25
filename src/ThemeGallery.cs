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
            owner.Closed+=delegate{menu.Detach();};
        }
        internal void Refresh(){
            if(scene.ActualWidth>0)menu.Width=scene.ActualWidth;
            menu.ApplyPreferences();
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
        readonly CheckBox matchMenu;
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
                var offset=new TranslateTransform();
                choice.RenderTransform=offset;
                choice.MouseEnter+=delegate{Lift(offset,-2);};
                choice.MouseLeave+=delegate{Lift(offset,0);};
            }
            compare.Click+=delegate{
                original=!original;
                Preview(false);
            };
            matchMenu.Click+=delegate{original=false;Preview(false);};
            apply.Click+=delegate{
                if(selected<0||original||TideThemes.All[selected].Matches(current,Link))return;
                current.PreviousTheme=new ThemeChoice(current,Link);
                TideThemes.All[selected].Apply(current,Link);
                save();
            };
            undo.Click+=delegate{
                if(current.PreviousTheme==null)return;
                var restore=current.PreviousTheme;
                current.PreviousTheme=null;
                restore.Apply(current,true);
                selected=-1;
                save();
            };
            nav.Checked+=delegate{Refresh();};
            nav.Unchecked+=delegate{TidePalette.Apply(owner,current.Accent);};
        }
        static void Lift(TranslateTransform offset,double y){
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
            tile.Children.Add(row);
            return tile;
        }
        internal void Refresh(){
            if(nav.IsChecked!=true)return;
            selected=TideThemes.Match(current,Link);
            original=false;
            syncing=true;
            try{for(int i=0;i<cards.Length;i++)cards[i].IsChecked=selected==i;}
            finally{syncing=false;}
            Preview(false);
        }
        void Preview(bool play){
            // A preview must not change settings, start apps or resize a maximized window.
            new ThemeChoice(current,true).Apply(draft,true);
            draft.Size=current.Size;draft.Zoom=current.Zoom;draft.Magnify=current.Magnify;
            draft.BarOpacity=current.BarOpacity;draft.MenuOpacity=current.MenuOpacity;
            draft.MenuHeight=current.MenuHeight;draft.ActiveMarker=current.ActiveMarker;
            draft.Indicators=current.Indicators;draft.ShowTime=current.ShowTime;draft.ShowDate=current.ShowDate;
            draft.ShowNetwork=current.ShowNetwork;draft.ShowVolume=current.ShowVolume;
            draft.ShowBattery=current.ShowBattery;draft.ShowTray=current.ShowTray;
            bool pending=selected>=0&&!TideThemes.All[selected].Matches(current,Link);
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
            title.Text=selected<0||original?"当前外观":TideThemes.Names[selected];
            summary.Text=Description(new ThemeChoice(draft,true));
            compare.Visibility=pending?Visibility.Visible:Visibility.Collapsed;
            compare.Content=original?"返回预览":"查看当前";
            apply.IsEnabled=pending&&!original;
            apply.Opacity=apply.IsEnabled?1:.54;
            apply.Content=selected>=0&&!pending?"已应用":"应用主题";
            undo.IsEnabled=current.PreviousTheme!=null;
            undo.Opacity=undo.IsEnabled?1:.54;
            undo.ToolTip=undo.IsEnabled?"恢复上一次应用主题前的配色和动效":"还没有可以撤销的主题";
            TidePalette.Apply(owner,draft.Accent);
        }
    }
}
