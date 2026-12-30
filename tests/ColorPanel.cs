using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TideDock {
    internal sealed partial class DockWindow {
        static void TestColorPanel(){
            var range=new Preferences{MenuDesktopOpacity=36.7};
            Check(range.MenuDesktopOpacity==37&&range.MenuOpacity==100,"desktop opacity rounds independently");
            foreach(double invalid in new[]{-1.0,101.0,Double.NaN,Double.PositiveInfinity}){
                range.MenuDesktopOpacity=invalid;
                Check(range.MenuDesktopOpacity==0,"invalid desktop opacity restores a transparent desktop: "+invalid);
            }
            var p=SamplePreferences();
            p.MenuBar=true;
            p.ShowVolume=false;
            int dock=0,menu=0;
            Action<Window,double> compact=(window,width)=>{
                ((RadioButton)window.FindName("NavMenu")).IsChecked=true;
                var root=(Grid)window.Content;
                ((ColumnDefinition)window.FindName("SidebarWidth")).Width=new GridLength(180);
                root.Measure(new Size(width,672));root.Arrange(new Rect(0,0,width,672));root.UpdateLayout();
            };
            Func<CheckBox,bool> labelFits=control=>{
                var text=new FormattedText((string)control.Content,control.Language.GetEquivalentCulture(),
                    control.FlowDirection,new Typeface(control.FontFamily,control.FontStyle,control.FontWeight,
                    control.FontStretch),control.FontSize,control.Foreground,VisualTreeHelper.GetDpi(control).PixelsPerDip);
                // The CheckBox template reserves 55 DIPs for the switch and its gutter.
                return text.Width<=control.ActualWidth-55;
            };
            var w=Panel.CreateWithMenu(p,delegate{dock++;},delegate{},true,delegate{menu++;});
            try{
                Func<string,Button> button=name=>(Button)w.FindName(name);
                Action<string> click=name=>button(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent,button(name)));
                var nav=(RadioButton)w.FindName("NavMenu");
                compact(w,680);
                var scene=(Grid)w.FindName("MenuScene");
                var bar=(Grid)scene.Children[scene.Children.Count-1];
                Func<Color> plate=()=>((SolidColorBrush)bar.Resources["Surface"]).Color;
                var height=(Slider)w.FindName("MenuHeight");
                var opacity=(Slider)w.FindName("MenuOpacity");
                var desktop=(Slider)w.FindName("MenuDesktopOpacity");
                var appIcon=(CheckBox)w.FindName("MenuAppIcon");
                var sampleIcon=(Image)bar.FindName("ApplicationIcon");
                var follow=(CheckBox)w.FindName("MenuFollowApp");
                var divider=(CheckBox)w.FindName("MenuDivider");
                Action<bool> match=enabled=>{
                    follow.IsChecked=enabled;
                    follow.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent,follow));
                };
                Check(dock+menu==0&&bar.Height==20&&plate().A==255&&button("ResetMenu").Visibility==Visibility.Visible,
                    "opening the Menu Bar page does not apply settings or reserve a screen edge");
                Check(appIcon.IsChecked==true&&appIcon.IsEnabled&&(string)appIcon.Content=="当前应用图标"&&labelFits(appIcon),
                    "the active app icon defaults on and fits in the compact appearance header");
                Check(w.Icon!=null&&sampleIcon.Source==w.Icon,"the menu preview uses the local settings app icon");
                var namePreview=(TextBlock)bar.FindName("ApplicationName");
                Check(((MenuItem)bar.FindName("ActiveMenu")).Visibility==Visibility.Visible&&
                    namePreview.Text=="TideDock"&&namePreview.ActualWidth>=50&&
                    namePreview.TranslatePoint(new Point(namePreview.ActualWidth,0),bar).X<
                        ((MenuSignals)bar.Children[bar.Children.Count-1]).TranslatePoint(new Point(),bar).X,
                    "minimum-width settings preview retains the app name beside its icon without covering Search");
                Check(follow.IsChecked==false&&(string)follow.Content=="跟随顶部背景"&&labelFits(follow)&&
                    ((ScrollViewer)w.FindName("Scroll")).ScrollableHeight==0,
                    "top edge matching is opt-in and visible in the compact menu appearance panel");
                Check(desktop.Minimum==0&&desktop.Maximum==100&&desktop.Value==0&&desktop.ActualWidth>65&&
                    !button("ResetMenuDesktopOpacity").IsEnabled&&((TextBlock)w.FindName("MenuDesktopOpacityValue")).Text=="0%",
                    "desktop opacity defaults to zero and fits the compact panel");
                Check(divider.IsChecked==false&&divider.IsEnabled&&(string)divider.Content=="底部分隔线"&&labelFits(divider),
                    "the bottom divider is off by default and fits alongside the matching switch");
                Check(button("MenuCustom").ActualWidth>=28&&height.ActualWidth>65&&height.Minimum==18&&height.Maximum==34,
                    "color controls and compact heights fit at minimum panel width");
                click("MenuSwatch1");
                Check(dock==0&&menu==1&&p.MenuDark&&p.DockColor==""&&plate()==p.MenuBackground,
                    "choosing a menu swatch repaints only the menu");
                opacity.Value=0;
                Check(plate().A==1&&((SolidColorBrush)bar.Resources["Ink"]).Color.A==255&&p.BarOpacity==42,
                    "transparent menu remains hit-testable with solid text and unchanged dock");
                opacity.Value=50;
                int beforeDesktop=menu;
                desktop.Value=75;
                Check(menu==beforeDesktop+1&&dock==0&&p.MenuDesktopOpacity==75&&p.MenuOpacity==50&&
                    button("ResetMenuDesktopOpacity").IsEnabled&&((TextBlock)w.FindName("MenuDesktopOpacityValue")).Text=="75%",
                    "desktop opacity applies only to the menu and preserves window opacity");
                click("ResetMenuDesktopOpacity");
                Check(menu==beforeDesktop+2&&p.MenuDesktopOpacity==0&&!button("ResetMenuDesktopOpacity").IsEnabled&&
                    p.MenuOpacity==50&&p.MenuDark,"desktop opacity reset leaves the window appearance alone");
                desktop.Value=100;
                int beforeDrag=menu;
                height.RaiseEvent(new DragStartedEventArgs(0,0){RoutedEvent=Thumb.DragStartedEvent});
                height.Value=26;height.Value=23;height.Value=18;
                Check(menu==beforeDrag&&bar.Height==18,"height drag changes preview without moving maximized windows");
                height.RaiseEvent(new DragCompletedEventArgs(20,0,false){RoutedEvent=Thumb.DragCompletedEvent});
                Check(menu==beforeDrag+1,"releasing the height slider updates the desktop once");
                Check(plate().A==128&&p.MenuHeight==18&&bar.Height==18,"menu preview reflects height and opacity");
                click("ResetMenuHeight");
                Check(p.MenuHeight==20&&p.MenuOpacity==50&&!button("ResetMenuHeight").IsEnabled,
                    "reset menu height keeps custom opacity");
                click("ResetMenuOpacity");
                Check(p.MenuOpacity==100&&plate().A==255&&!button("ResetMenuOpacity").IsEnabled&&p.MenuDark&&p.MenuDesktopOpacity==100,
                    "reset window opacity keeps color and desktop opacity");
                int before=menu;
                var hex=(TextBox)w.FindName("ColorHex");
                click("MenuCustom");hex.Text="#1234G6";
                Check(!button("ColorApply").IsEnabled&&p.MenuColor=="#212634","invalid editor color cannot commit");
                hex.Text="ab34ED";click("ColorCancel");
                Check(menu==before&&p.MenuColor=="#212634"&&((Grid)w.FindName("SettingsBody")).IsEnabled,
                    "cancel discards edits and restores the panel");
                click("MenuCustom");hex.Text="ab34ED";click("ColorApply");
                Check(p.MenuColor=="#AB34ED"&&menu==before+1&&dock==0&&plate()==p.MenuBackground,
                    "custom RGB editor commits a normalized menu color once");
                before=menu;
                match(true);
                Check(p.MenuFollowApp&&menu==before+1&&dock==0&&p.MenuColor=="#AB34ED",
                    "matching the active app updates only the menu and retains the base color");
                click("MenuSwatch4");
                Check(p.MenuFollowApp&&p.MenuColor=="#A9E4D5","base color stays editable while matching");
                match(false);
                Check(!p.MenuFollowApp&&menu==before+3&&plate()==p.MenuBackground&&p.MenuColor=="#A9E4D5",
                    "disabling matching restores the selected base color");
                appIcon.IsChecked=false;
                appIcon.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent,appIcon));
                Check(sampleIcon.Source==null&&((Viewbox)bar.FindName("WaveMark")).Visibility==Visibility.Visible,
                    "the appearance preview switches back to the wave immediately");
                Check(!p.MenuAppIcon&&!p.MenuFollowApp&&menu==before+4&&dock==0&&p.MenuColor=="#A9E4D5",
                    "turning off the app icon updates only the menu and keeps the base color");
                divider.IsChecked=true;
                divider.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent,divider));
                Check(p.MenuDivider&&!p.MenuFollowApp&&menu==before+5&&dock==0&&p.MenuColor=="#A9E4D5",
                    "the divider works independently of app matching and repaints only the menu");
                match(true);
                Check(p.MenuDivider&&p.MenuFollowApp&&!p.MenuAppIcon,"app matching preserves divider and icon preferences");
                click("EditSignals");
                Check(((RadioButton)w.FindName("NavItems")).IsChecked==true&&
                    ((TextBlock)w.FindName("LocationHint")).Text.Contains("顶部"),"display items link indicates the current status location");
                click("EditMenu");
                Check(nav.IsChecked==true,"display items links back to Menu Bar");
                var effects=(RadioButton)w.FindName("EffectsTab");
                var items=(RadioButton)w.FindName("NavItems");
                effects.IsChecked=true;
                items.IsChecked=true;
                nav.IsChecked=true;
                Check(effects.IsChecked==true&&button("ResetMotion").Visibility==Visibility.Visible,
                    "sidebar navigation remembers the effects tab");
                items.IsChecked=true;
                click("EditMenu");
                Check(nav.IsChecked==true&&((RadioButton)w.FindName("AppearanceTab")).IsChecked==true&&
                    ((StackPanel)w.FindName("MenuLocation")).Visibility==Visibility.Visible&&
                    button("ResetMenu").Visibility==Visibility.Visible,
                    "the display items shortcut opens status placement even after visiting effects");
                ((RadioButton)w.FindName("NavLook")).IsChecked=true;
                click("DockCustom");hex.Text="#001D42";click("ColorApply");
                Check(p.DockColor=="#001D42"&&p.MenuColor=="#A9E4D5"&&dock==1,"custom dock color is independent");
                click("DockAuto");
                Check(p.DockColor==""&&p.MenuColor=="#A9E4D5"&&p.MenuFollowApp&&dock==2,"dock follows Windows while menu stays custom");
                click("DockSwatch2");
                nav.IsChecked=true;
                opacity.Value=45;height.Value=31;
                before=menu;
                var inApps=(RadioButton)w.FindName("MenuAutoHide1");
                Check(((RadioButton)w.FindName("MenuAutoHide0")).IsChecked==true,"only full screen is selected by default");
                inApps.IsChecked=true;
                Check(p.MenuAutoHide==Preferences.InApps&&!p.ReserveTop&&menu==before+1&&dock==3,
                    "choosing overlay mode updates only the menu once");
                before=menu;
                click("ResetMenu");
                Check(p.MenuDesktopOpacity==0&&desktop.Value==0&&!button("ResetMenuDesktopOpacity").IsEnabled,
                    "menu appearance reset restores a transparent desktop");
                Check(p.MenuAppIcon&&appIcon.IsChecked==true,"menu appearance reset restores the active app icon");
                Check(!p.MenuFollowApp&&follow.IsChecked==false,"menu appearance reset switches matching off");
                Check(!p.MenuDivider&&divider.IsChecked==false,"menu appearance reset switches the divider off");
                Check(inApps.IsChecked==true&&p.MenuAutoHide==Preferences.InApps,"appearance reset preserves menu visibility policy");
                Check(menu==before+1&&dock==3&&p.MenuHeight==20&&p.MenuOpacity==100&&p.MenuColor==""&&
                    p.MenuBar&&!p.ShowVolume&&p.DockColor=="#C4DFFF","menu reset is atomic and preserves placement, toggles and dock color");
                click("MenuSwatch4");
                ((RadioButton)w.FindName("NavLook")).IsChecked=true;
                click("ResetLook");
                Check(p.MenuColor=="#A9E4D5"&&p.DockColor==""&&p.MenuBar,"dock reset preserves menu color and placement");
                nav.IsChecked=true;click("MenuAuto");
                before=menu;
                ((Action)w.Tag)();
                Check(menu==before&&plate()==ShellColors.Default(true,ShellColors.Dark)&&p.DockColor==""&&p.MenuColor=="",
                    "theme refresh uses automatic colors without changing preferences");
            }finally{w.Close();}
            var english=SamplePreferences();
            english.MenuDesktopOpacity=43;
            english.MenuAppIcon=false;
            english.Language="en";english.MenuFollowApp=true;english.MenuDivider=true;english.MenuColor="#354361";
            Ui.Initialize(english);
            w=Panel.CreateWithMenu(english,delegate{dock++;},delegate{},true,delegate{menu++;});
            try{
                compact(w,780);
                var appIcon=(CheckBox)w.FindName("MenuAppIcon");
                var follow=(CheckBox)w.FindName("MenuFollowApp");
                var divider=(CheckBox)w.FindName("MenuDivider");
                Check(appIcon.IsChecked==false&&(string)appIcon.Content=="Active app icon"&&labelFits(appIcon)&&
                    ((string)appIcon.ToolTip).Contains("TideDock wave"),"English app icon switch fits and restores its value");
                var desktop=(Slider)w.FindName("MenuDesktopOpacity");
                Check(desktop.Value==43&&System.Windows.Automation.AutomationProperties.GetName(desktop)=="Desktop opacity"&&
                    ((string)desktop.ToolTip).Contains("wallpaper")&&((string)((Button)w.FindName("ResetMenuDesktopOpacity")).ToolTip).Contains("0%"),
                    "English desktop opacity restores its value, label and reset target");
                Check(follow.IsChecked==true&&(string)follow.Content=="Match top edge"&&labelFits(follow)&&
                    ((ScrollViewer)w.FindName("Scroll")).ScrollableHeight==0&&
                    ((string)follow.ToolTip).Contains("base color")&&english.MenuColor=="#354361",
                    "English menu restores top edge matching and explains the fallback");
                Check(divider.IsChecked==true&&(string)divider.Content=="Bottom divider"&&labelFits(divider)&&
                    ((string)divider.ToolTip).Contains("thin line"),"English divider switch fits and restores its value");
            }finally{w.Close();Ui.Initialize(new Preferences{Language="zh"});}
            // At both display scales, none of the glyphs may touch the top or bottom edge.
            p.MenuColor="#FFFFFF";
            var m=new MenuBarWindow(p){Width=960};
            try{
                foreach(int h in new[]{18,20,34}){
                    p.MenuHeight=h;m.ApplyPreferences();
                    m.bar.Measure(new Size(960,h));m.bar.Arrange(new Rect(0,0,960,h));m.bar.UpdateLayout();
                    foreach(int scale in new[]{1,2}){
                        int width=960*scale,rows=h*scale;
                        var bmp=new RenderTargetBitmap(width,rows,96*scale,96*scale,PixelFormats.Pbgra32);
                        bmp.Render(m.bar);
                        byte[] pixels=new byte[width*rows*4];bmp.CopyPixels(pixels,width*4,0);
                        int first=rows,last=-1;
                        for(int i=0;i<width*rows;i++){
                            if(pixels[4*i+2]>160)continue;
                            first=Math.Min(first,i/width);last=Math.Max(last,i/width);
                        }
                        Check(first>0&&last<rows-1&&last>first&&Math.Abs(first+last-rows+1)<=4,
                            "centered menu glyphs clear both edges at "+h+" DIP and "+(100*scale)+"% scaling");
                    }
                }
            }finally{m.Detach();}
        }
    }
}
