using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Xml.Serialization;

namespace TideDock {
    internal sealed partial class DockWindow {
        static void TestGallery(){
            var p=SamplePreferences();
            p.MenuBar=true;
            p.MenuOpacity=68;
            p.MenuHeight=18;
            p.BarOpacity=37;
            p.MenuColor="#183945";
            p.TitlesBelow=true;
            p.ActiveMarker=false;
            p.FavoriteStyle=new StyleOptions{DockStyle=3,Accent=9,ClickEffect=3,ActiveMarker=false};
            int saves=0;
            var initial=Snapshot(p);
            var w=Panel.Create(p,delegate{saves++;},delegate{},true);
            try{
                Func<string,Button> button=id=>(Button)w.FindName(id);
                Action<string> click=id=>button(id).RaiseEvent(new RoutedEventArgs(Button.ClickEvent,button(id)));
                Action<int> pick=i=>((RadioButton)w.FindName("Theme"+i)).IsChecked=true;
                var root=(Grid)w.Content;
                var scroll=(ScrollViewer)w.FindName("Scroll");
                var match=(CheckBox)w.FindName("ThemeMenu");
                var scene=(Grid)w.FindName("ThemeScene");
                var art=scene.Children.OfType<ThemeScenery>().Single();
                var strip=(Grid)scene.Children[scene.Children.Count-1];
                Func<Color> ink=()=>((SolidColorBrush)w.Resources["Blue"]).Color;
                var originalInk=ink();
                Check(!button("UndoTheme").IsEnabled&&!button("ApplyTheme").IsEnabled&&
                    ((RadioButton)w.FindName("NavThemes")).IsChecked==true,"gallery opens without replacing custom settings");
                foreach(int width in new[]{842,680}){
                    ((ColumnDefinition)w.FindName("SidebarWidth")).Width=new GridLength(width==842?199:180);
                    var size=new Size(width,672);
                    root.Measure(size);root.Arrange(new Rect(size));root.UpdateLayout();
                    Check(scroll.ExtentHeight<=scroll.ViewportHeight&&
                        ((RadioButton)w.FindName("Theme0")).ActualWidth>120,"all six themes fit without a scrollbar at "+width);
                }
                for(int i=0;i<TideThemes.All.Length;i++){
                    pick(i);root.UpdateLayout();
                    var theme=TideThemes.All[i];
                    Color sample=((SolidColorBrush)strip.Resources["Surface"]).Color;
                    Check(saves==0&&button("ApplyTheme").IsEnabled&&art.Theme==i&&initial==Snapshot(p)&&
                        ShellColors.Hex(sample)==theme.MenuColor&&strip.Height==p.MenuHeight&&sample.A==173,
                        "theme "+i+" preview changes both sample surfaces without writing preferences");
                }
                click("CompareTheme");
                Check(!button("ApplyTheme").IsEnabled&&ink()==originalInk&&saves==0&&art.Theme==5,
                    "comparison keeps the same landscape and restores the current accent");
                click("CompareTheme");
                Check(button("ApplyTheme").IsEnabled&&ink()!=originalInk&&initial==Snapshot(p),"return to pending theme");
                ((RadioButton)w.FindName("NavMenu")).IsChecked=true;
                Check(ink()==originalInk&&saves==0&&initial==Snapshot(p),"leaving an unapplied theme resets preview colors");
                ((RadioButton)w.FindName("NavThemes")).IsChecked=true;
                pick(3);click("ApplyTheme");
                Check(saves==1&&TideThemes.All[3].Matches(p,true)&&p.MenuBar&&p.MenuHeight==18&&p.MenuOpacity==68&&
                    p.BarOpacity==37&&p.TitlesBelow&&!p.ActiveMarker&&p.FavoriteStyle.Accent==9&&
                    !button("ApplyTheme").IsEnabled&&button("UndoTheme").IsEnabled,"applying once preserves geometry, layout and favorite");
                click("UndoTheme");
                Check(saves==2&&initial==Snapshot(p)&&!button("UndoTheme").IsEnabled,"undo restores the full original snapshot once");
                pick(1);
                match.IsChecked=false;
                match.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                click("ApplyTheme");
                Check(saves==3&&p.MenuColor=="#183945"&&p.PreviousTheme.MenuColor==null&&
                    TideThemes.All[1].Matches(p,false),"dock theme can preserve the menu's custom background");
                var xml=new XmlSerializer(typeof(Preferences));
                using(var reader=new StringReader(Snapshot(p))){
                    var restored=(Preferences)xml.Deserialize(reader);
                    var reopened=Panel.Create(restored,delegate{throw new Exception("Unexpected write");},delegate{},true);
                    try{
                        Check(((CheckBox)reopened.FindName("ThemeMenu")).IsChecked==false&&
                            ((RadioButton)reopened.FindName("Theme1")).IsChecked==true&&
                            ((Button)reopened.FindName("UndoTheme")).IsEnabled,
                            "reopened gallery identifies the dock-only theme and offers undo");
                    }finally{reopened.Close();}
                    restored.MenuColor="#DCF4FF";
                    restored.PreviousTheme.Apply(restored,true);
                    Check(restored.MenuColor=="#DCF4FF"&&restored.DockColor==""&&restored.Accent==0&&
                        restored.FavoriteStyle.ClickEffect==3&&!restored.FavoriteStyle.ActiveMarker,
                        "undo after restart respects excluded menu color and favorite");
                }
                pick(4);click("ApplyTheme");click("UndoTheme");
                Check(TideThemes.All[1].Matches(p,false)&&p.PreviousTheme==null&&saves==5,
                    "applying twice keeps exactly one undo point");
                ((RadioButton)w.FindName("NavStyles")).IsChecked=true;
                var marker=(CheckBox)w.FindName("ActiveMarker");
                marker.IsChecked=true;marker.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Check(p.ActiveMarker&&saves==6,"foreground highlighting can be enabled without changing the theme");
                for(int i=0;i<TidePalette.Count;i++){
                    ((RadioButton)w.FindName("Hue"+i)).IsChecked=true;
                    if(!ShellColors.LightInk(ink())||p.Accent!=i||
                        (i==10?SelectionBrushes.For(i,true).Hover.Color.R==0:
                        SelectionBrushes.For(i,true).Hover.Color.R!=TidePalette.Accent(i).R))
                        throw new Exception("incorrect accent "+i);
                }
                Check(TidePalette.Count==12,"twelve accents coordinate selection feedback and readable settings controls");
            }finally{w.Close();}
        }
    }
}
