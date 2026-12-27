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
            var sunset=new ThemeScenery{Theme=4};
            foreach(int width in new[]{560,940}){
                sunset.Measure(new Size(width,168));
                sunset.Arrange(new Rect(0,0,width,168));
                sunset.UpdateLayout();
                var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap(width,168,96,96,PixelFormats.Pbgra32);
                bitmap.Render(sunset);
                int[] horizon=new int[width];
                bitmap.CopyPixels(new Int32Rect(0,84,width,1),horizon,width*4,0);
                // The warm foreground glow slightly tints the solar disc.
                int diameter=horizon.Count(pixel=>((pixel>>8)&255)>220);
                Check(Math.Abs(diameter-58)<=2,"sun keeps its diameter at preview width "+width+" ("+diameter+" px)");
            }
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
                var host=(Grid)scroll.Content;
                var previewDelay=(Slider)w.FindName("PreviewDelay");
                foreach(string page in new[]{"Input","Menu","Styles","Look","System","Items","Input","Themes"}){
                    ((RadioButton)w.FindName("Nav"+page)).IsChecked=true;
                    Check(host.Children.Count==1&&host.Children[0]==w.FindName(page+"Page")&&
                        host.Children[0].Visibility==Visibility.Visible,
                        "only the selected settings page is mounted: "+page);
                }
                Check(previewDelay==w.FindName("PreviewDelay")&&previewDelay.Value==p.PreviewDelay&&
                    saves==0&&initial==Snapshot(p),"page switches preserve slider state without saving");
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
                var card=(RadioButton)w.FindName("Theme0");
                var surface=(Grid)card.Template.FindName("LiftSurface",card);
                var edge=new Point(card.ActualWidth/2,card.ActualHeight-1);
                var hitArea=(Grid)VisualTreeHelper.GetChild(card,0);
                surface.RenderTransform=new TranslateTransform(0,-2);
                Check(hitArea.Background!=null&&hitArea.IsHitTestVisible&&
                    new Rect(hitArea.RenderSize).Contains(card.TranslatePoint(edge,hitArea))&&
                    card.RenderTransform.Value.IsIdentity&&!surface.IsHitTestVisible,
                    "hover lift keeps the bottom edge of the theme card clickable");
                surface.RenderTransform=Transform.Identity;
                var wide=new Size(1440,900);
                root.Measure(wide);root.Arrange(new Rect(wide));root.UpdateLayout();
                var heading=(TextBlock)w.FindName("Heading");
                var apply=(Button)w.FindName("ApplyTheme");
                double left=scene.TranslatePoint(new Point(),root).X;
                Check(Math.Abs(heading.TranslatePoint(new Point(),root).X-left)<2&&
                    Math.Abs(apply.TranslatePoint(new Point(apply.ActualWidth,0),root).X-left-scene.ActualWidth)<2,
                    "wide settings align the title and action row with the preview");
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
