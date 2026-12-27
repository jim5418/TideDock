using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Xml.Serialization;

namespace TideDock {
    internal sealed partial class DockWindow {
        static void TestStyles(){
            var xml=new XmlSerializer(typeof(Preferences));
            Func<string,Preferences> parse=text=>{
                using(var reader=new StringReader(text))return (Preferences)xml.Deserialize(reader);
            };
            var legacy=parse("<Preferences><Size>53</Size><Dark>true</Dark></Preferences>");
            Check(legacy.Size==53&&legacy.Dark&&legacy.FavoriteStyle==null&&
                legacy.DockStyle==0&&legacy.Accent==0&&legacy.ClickEffect==0&&
                !legacy.HoverGlow&&!legacy.LineIndicators&&!legacy.TitlesBelow,
                "older preferences keep existing values and start with classic styling");

            // Exercise the two in-place normalizations used by Preferences.Read, entirely in memory.
            var invalid=parse("<Preferences><DockStyle>-1</DockStyle><Accent>12</Accent>"+
                "<ClickEffect>-1</ClickEffect><HoverGlow>true</HoverGlow><FavoriteStyle>"+
                "<DockStyle>4</DockStyle><Accent>-1</Accent><ClickEffect>5</ClickEffect>"+
                "<TitlesBelow>true</TitlesBelow></FavoriteStyle></Preferences>");
            invalid.CopyStyle(invalid);
            invalid.FavoriteStyle.CopyStyle(invalid.FavoriteStyle);
            Check(invalid.SameStyle(new StyleOptions{HoverGlow=true})&&
                invalid.FavoriteStyle.SameStyle(new StyleOptions{TitlesBelow=true}),
                "invalid style, hue and effect indices reset independently for both combinations");

            var options=SamplePreferences();
            options.DockColor="#212634"; options.BarOpacity=66; options.Labels=false;
            options.StartupPromptSeen=true; options.BinFirst=true;
            options.RunningOrder.Add("running-b");
            var expected=parse(Snapshot(options));
            int saves=0;
            string lastSave=null;
            var w=Panel.Create(options,delegate{saves++;lastSave=Snapshot(options);},delegate{},true);
            try{
                Func<string,FrameworkElement> find=id=>(FrameworkElement)w.FindName(id);
                Func<string,bool> selected=id=>((ToggleButton)find(id)).IsChecked==true;
                string[] pages={"Themes","Look","Menu","Styles","Input","Items","System"};
                Action<string> visit=page=>{
                    int before=saves;
                    var nav=(RadioButton)find("Nav"+page);
                    nav.IsChecked=true;
                    Check(saves==before&&pages.All(id=>find(id+"Page").Visibility==
                        (page==id?Visibility.Visible:Visibility.Collapsed))&&
                        ((TextBlock)find("Heading")).Text==nav.Content.ToString()&&
                        find("ResetLook").Visibility==(page=="Look"?Visibility.Visible:Visibility.Collapsed)&&
                        find("ResetMenu").Visibility==(page=="Menu"?Visibility.Visible:Visibility.Collapsed)&&
                        find("StyleTools").Visibility==(page=="Styles"?Visibility.Visible:Visibility.Collapsed)&&
                        w.FindName("TryHint")==null&&w.FindName("ThemeHint")==null,
                        "settings navigation shows only "+page+" and its actions without saving");
                };
                // Check what the apply callback actually received, including unrelated preferences.
                Action<string> edit=id=>{
                    int before=saves;
                    var control=(ButtonBase)find(id);
                    if(!control.IsEnabled)throw new Exception("Unexpected disabled setting: "+id);
                    var radio=control as RadioButton;
                    if(radio!=null)radio.IsChecked=true;
                    else{
                        var box=control as CheckBox;
                        if(box!=null)box.IsChecked=box.IsChecked!=true;
                        control.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                    }
                    if(saves!=before+1||lastSave!=Snapshot(expected)||Snapshot(options)!=lastSave)
                        throw new Exception(id+" must apply the expected preferences exactly once");
                };
                Check(saves==0&&Snapshot(options)==Snapshot(expected)&&selected("NavThemes")&&
                    new[]{"Scene","StylesScene"}.All(id=>((Grid)find(id)).Children.OfType<StylePreview>().Count()==1),
                    "opening settings wires both examples without changing preferences");
                visit("Styles");
                var save=find("SaveStyle");
                var load=find("LoadStyle");
                Check(save.IsEnabled&&!load.IsEnabled&&selected("Skin0")&&selected("Hue0")&&
                    selected("ClickFx0")&&selected("Marker0")&&selected("TitleAt0")&&!selected("HoverGlow"),
                    "initial style controls reflect defaults and an empty favorite");
                foreach(int i in new[]{1,2,3,0,2}){expected.DockStyle=i;edit("Skin"+i);}
                foreach(int i in new[]{1,2,3,4,5,6,7,8,9,0,4}){expected.Accent=i;edit("Hue"+i);}
                foreach(int i in new[]{1,2,3,4,0,1}){expected.ClickEffect=i;edit("ClickFx"+i);}
                expected.HoverGlow=true;edit("HoverGlow");
                expected.LineIndicators=true;edit("Marker1");
                expected.TitlesBelow=true;edit("TitleAt1");
                Check(selected("Skin2")&&selected("Hue4")&&selected("ClickFx1")&&selected("HoverGlow")&&
                    selected("Marker1")&&selected("TitleAt1"),"all plates, colors and click effects apply independently");

                visit("Items");
                expected.Indicators=false;edit("Indicators");
                visit("Styles");
                Check(!find("MarkerGroup").IsEnabled&&selected("Marker1")&&find("TitleAtGroup").IsEnabled,
                    "hidden indicators preserve the marker choice while disabling it");
                visit("Items");
                expected.Indicators=true;edit("Indicators");
                visit("Input");visit("Themes");visit("System");visit("Menu");visit("Look");visit("Styles");
                Check(find("MarkerGroup").IsEnabled&&selected("Marker1"),"showing indicators restores marker choice");

                expected.FavoriteStyle=new StyleOptions{DockStyle=2,Accent=4,ClickEffect=1,
                    HoverGlow=true,LineIndicators=true,TitlesBelow=true};
                edit("SaveStyle");
                Check(!save.IsEnabled&&!load.IsEnabled,"current favorite needs no further save or reload");
                expected.HoverGlow=false;edit("HoverGlow");
                Check(save.IsEnabled&&load.IsEnabled,"changing glow alone keeps the stored favorite independent");
                expected.HoverGlow=true;edit("HoverGlow");
                expected.DockStyle=3;edit("Skin3");
                expected.Accent=2;edit("Hue2");
                expected.ClickEffect=2;edit("ClickFx2");
                expected.FavoriteStyle=new StyleOptions{DockStyle=3,Accent=2,ClickEffect=2,
                    HoverGlow=true,LineIndicators=true,TitlesBelow=true};
                edit("SaveStyle");
                Check(!save.IsEnabled&&!load.IsEnabled,"saving a second combination replaces the first");
                expected.LineIndicators=false;edit("Marker0");
                expected.TitlesBelow=false;edit("TitleAt0");
                var restored=parse(lastSave);
                Check(Snapshot(restored)==Snapshot(expected)&&!restored.SameStyle(restored.FavoriteStyle),
                    "XML preserves distinct active and favorite combinations");
                expected.LineIndicators=true;edit("Marker1");
                expected.TitlesBelow=true;edit("TitleAt1");
                expected.CopyStyle(new StyleOptions());
                edit("ResetStyle");
                Check(save.IsEnabled&&load.IsEnabled&&selected("Skin0")&&selected("Hue0")&&
                    selected("ClickFx0")&&!selected("HoverGlow")&&selected("Marker0")&&selected("TitleAt0"),
                    "reset changes only style fields and keeps the replacement favorite");
                expected.CopyStyle(expected.FavoriteStyle);
                edit("LoadStyle");
                Check(!save.IsEnabled&&!load.IsEnabled&&selected("Skin3")&&selected("Hue2")&&
                    selected("ClickFx2")&&selected("HoverGlow")&&selected("Marker1")&&selected("TitleAt1"),
                    "loading a favorite updates all choices with one save");
            }finally{w.Close();}
        }
    }
}
