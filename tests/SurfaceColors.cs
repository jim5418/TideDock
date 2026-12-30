using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Serialization;

namespace TideDock {
    internal sealed partial class DockWindow {
        static void TestSurfaceColors(){
            var xml=new XmlSerializer(typeof(Preferences));
            Func<string,Preferences> parse=text=>{
                using(var stream=new StringReader(text))return (Preferences)xml.Deserialize(stream);
            };
            var pref=new Preferences();
            Check(!pref.MenuFollowApp&&!parse("<Preferences/>").MenuFollowApp,
                "existing and new profiles keep their color until app matching is enabled");
            Check(!pref.MenuDivider&&!parse("<Preferences><MenuFollowApp>true</MenuFollowApp></Preferences>").MenuDivider,
                "updating an existing profile removes the simulated edge shadow by default");
            var adaptive=new Preferences{MenuFollowApp=true,MenuDivider=true,MenuColor="#212634",DockColor="#352958"};
            var restored=parse(Snapshot(adaptive));
            Check(restored.MenuFollowApp&&restored.MenuDivider&&restored.MenuColor=="#212634"&&restored.DockColor=="#352958",
                "app matching persists independently of both base colors");
            var upgrade=parse("<Preferences><MenuFollowApp>true</MenuFollowApp><MenuOpacity>67</MenuOpacity></Preferences>");
            Check(upgrade.MenuDesktopOpacity==0&&upgrade.MenuOpacity==67&&upgrade.MenuFollowApp,
                "a previous profile gets a transparent desktop and keeps its window opacity and matching choice");
            upgrade.MenuDesktopOpacity=28;
            var saved=parse(Snapshot(upgrade));
            Check(saved.MenuDesktopOpacity==28&&saved.MenuOpacity==67,"the two menu opacity values persist separately");
            var blue=Color.FromRgb(26,71,124);
            var wall=(IntPtr)1;var browser=(IntPtr)2;var dialog=(IntPtr)3;
            Check(AppTint.Widest(new[]{browser,browser,dialog,dialog,dialog,browser,browser})==browser,
                "a small centered foreground dialog cannot recolor the browser behind it");
            Check(AppTint.Widest(new[]{wall,wall,dialog,wall,wall})==wall&&
                AppTint.Widest(new[]{dialog,dialog,dialog,browser,browser})==dialog,
                "a floating app leaves desktop mode only when a window covers the top edge");
            Check(AppTint.Widest(new[]{browser,browser,wall,wall})==wall&&
                AppTint.Widest(new[]{IntPtr.Zero,dialog,IntPtr.Zero})==dialog&&
                AppTint.Widest(new IntPtr[5])==IntPtr.Zero,
                "split-screen ties choose the center and ignore unknown hit targets");
            Check(AppTint.Median(new[]{Colors.White,Colors.White,blue,blue,blue},5)==blue&&
                !AppTint.Median(new[]{blue,blue},2).HasValue,
                "wallpaper contrast ignores bright outliers and sparse samples");
            var row=new[]{Colors.Black,blue,Colors.White,Color.FromRgb(27,71,124),blue,Colors.Red,
                Color.FromRgb(25,71,124),blue,blue,Colors.White,Colors.White};
            Check(AppTint.Dominant(row,row.Length)==blue,"title text and button pixels do not pollute a coherent color");
            Check(AppTint.Dominant(row,4)==null&&AppTint.Dominant(new[]{Colors.Black,Colors.White,
                Colors.Red,Colors.Green,Colors.Blue,Colors.Pink,Colors.Brown},7)==null,
                "insufficient or unstructured samples fall back to base color");
            var frame=new Native.Box{Left=0,Top=36,Right=2880,Bottom=1800};
            Native.Box band;
            Check(AppTint.TitleBand(frame,2,2880,1800,36,out band)&&band.Left>=720&&band.Right<=2220&&
                band.Top==44&&band.Bottom==62,"200% title sampling excludes side panels, chrome buttons and the document");
            Check(AppTint.ExpandBand(frame,2880,2,ref band)&&band.Top==44&&band.Bottom==62&&
                band.Left<720&&band.Right>2220&&band.Right<=2880-276,
                "an occluded title can use visible side patches without reaching controls or page content");
            var stripe=Enumerable.Repeat(Colors.Black,17).Concat(Enumerable.Repeat(blue,34)).ToArray();
            Check(AppTint.Dominant(stripe,stripe.Length)==blue,"one noisy scanline cannot win over two consistent title rows");
            var narrow=new Native.Box{Left=100,Right=450,Top=0,Bottom=280};
            Check(AppTint.TitleBand(narrow,1,1920,1080,0,out band)&&band.Right<=340&&
                !AppTint.TitleBand(narrow,1,1920,1080,18,out band),
                "narrow captions bypass close controls and never sample the menu bar itself");
            var plan=new TintSchedule();
            Check(plan.Due(1,frame,3)&&plan.Complete(1,true)&&!plan.Due(320,frame,3)&&
                plan.Due(600,frame,3)&&plan.Complete(600,true)&&!plan.Due(60000,frame,3),
                "a focus change settles once with no further pixel reads on an idle desktop");
            Check(plan.Due(60001,frame,4)&&plan.Complete(60001,true)&&!plan.Due(60300,frame,5),
                "same-window theme changes can refresh at a limited rate after user activity");
            Check(plan.Due(60310,narrow,5)&&!plan.Complete(60310,false)&&plan.Due(60700,narrow,5)&&
                !plan.Complete(60700,false)&&plan.Due(61100,narrow,5)&&plan.Complete(61100,false)&&
                !plan.Due(99999,narrow,5),"geometry changes trigger sampling and transient failures have bounded retries");
            plan.Reset();
            Check(plan.Due(100000,narrow,5),"system theme notifications invalidate a settled window");
            Check(pref.MenuHeight==20&&pref.MenuOpacity==100&&pref.BarOpacity==42,
                "slim opaque menu does not change default dock opacity");
            Check(pref.DockColor==""&&pref.MenuColor==""&&pref.Dark==ShellColors.Dark&&
                pref.MenuDark==ShellColors.Dark&&pref.DockBackground==ShellColors.Default(false,ShellColors.Dark)&&
                pref.MenuBackground==ShellColors.Default(true,ShellColors.Dark),
                "both surfaces derive their default colors from the current Windows theme");

            var old=parse("<Preferences><Dark>true</Dark><BarOpacity>57</BarOpacity><MenuBar>true</MenuBar></Preferences>");
            Check(old.Dark&&old.DockColor!=""&&old.MenuColor==""&&old.MenuDark==ShellColors.Dark&&
                old.MenuBar&&old.BarOpacity==57&&old.MenuOpacity==100&&old.MenuHeight==20,
                "legacy dark plate migrates to the dock alone and preserves status placement");
            string migrated=Snapshot(old);
            Check(!migrated.Contains("<Dark>")&&Snapshot(parse(migrated))==migrated&&
                parse("<Preferences><Dark>false</Dark></Preferences>").DockColor=="",
                "legacy theme migrates only once and default users follow Windows");

            pref.DockColor="  abcDEF ";
            pref.MenuColor="#0a1B2c";
            Check(pref.DockColor=="#ABCDEF"&&pref.DockBackground==Color.FromRgb(171,205,239)&&
                pref.MenuColor=="#0A1B2C"&&pref.MenuBackground==Color.FromRgb(10,27,44),
                "six-digit RGB values normalize with or without a hash");
            Check(!pref.Dark&&pref.MenuDark,"light dock and dark menu choose independent text contrast");
            pref.DockColor="#0A1B2C";pref.MenuColor="abcdef";
            Check(pref.Dark&&!pref.MenuDark,"dark dock and light menu reverse the two foreground colors");
            foreach(string bad in new[]{null,"","#fff","11223Z","#AABBCCDD","##ABCDEF","red"}){
                pref.DockColor="#121212";pref.MenuColor="#DDEEFF";
                pref.DockColor=bad;
                if(pref.DockColor!=""||pref.Dark!=ShellColors.Dark||pref.MenuColor!="#DDEEFF")
                    throw new Exception("bad dock RGB changed the other surface");
                pref.MenuColor=bad;
                if(pref.MenuColor!=""||pref.MenuDark!=ShellColors.Dark)
                    throw new Exception("bad menu RGB did not return to automatic color");
            }
            Check(true,"invalid custom colors independently fall back to Windows");

            pref.MenuHeight=17;pref.MenuOpacity=-1;
            Check(pref.MenuHeight==20&&pref.MenuOpacity==100,"menu values below the range fall back to defaults");
            pref.MenuHeight=35;pref.MenuOpacity=101;
            Check(pref.MenuHeight==20&&pref.MenuOpacity==100,"menu values above the range fall back to defaults");
            pref.MenuHeight=Double.NaN;pref.MenuOpacity=Double.PositiveInfinity;
            Check(pref.MenuHeight==20&&pref.MenuOpacity==100,"non-finite menu values cannot reach the renderer");
            foreach(string dock in new[]{"","#303D4C"})
            foreach(string menu in new[]{"","#FFDEDD"})
            foreach(bool enabled in new[]{false,true})
            foreach(int height in new[]{18,26,34}){
                int opacity=height==18?0:height==34?100:63;
                pref.DockColor=dock;pref.MenuColor=menu;pref.BarOpacity=37;
                pref.MenuBar=enabled;pref.MenuHeight=height;pref.MenuOpacity=opacity;
                string serialized=Snapshot(pref);
                var loaded=parse(serialized);
                if(loaded.DockColor!=dock||loaded.MenuColor!=menu||loaded.MenuBar!=enabled||
                    loaded.MenuHeight!=height||loaded.MenuOpacity!=opacity||loaded.BarOpacity!=37||
                    Snapshot(loaded)!=serialized)
                    throw new Exception("independent surface options did not survive XML round trip");
            }
            Check(true,"menu height and opacity endpoints persist with either surface following Windows");

            // Use one real shelf for all frames to exercise its brush cache.
            // Sample the plate inside the left inset, clear of the icon and rim.
            pref.MenuBar=true;pref.Size=48;pref.BarOpacity=95;
            var catalog=new Catalog(pref);
            catalog.Items.Add(new Entry(new Pin("Start","","#start"),0,false));
            var shelf=new Shelf(catalog);
            const int width=360,heightDip=128;
            shelf.Measure(new Size(width,heightDip));
            shelf.Arrange(new Rect(0,0,width,heightDip));
            shelf.Reset(width);
            shelf.Step(5000,5000,true,0,-1,false);
            Func<byte[]> sample=()=>{
                shelf.InvalidateVisual();
                shelf.UpdateLayout();
                var image=new RenderTargetBitmap(width,heightDip,96,96,PixelFormats.Pbgra32);
                image.Render(shelf);
                var bytes=new byte[4];
                image.CopyPixels(new Int32Rect((int)shelf.LeftEdge+6,heightDip-43,1,1),bytes,4,0);
                return bytes;
            };
            pref.DockColor="#FFE0BD";
            var warm=sample();
            bool warmDark=pref.Dark;
            pref.DockColor="#AFE8FF";
            var cool=sample();
            Check(!warmDark&&!pref.Dark&&warm[3]>225&&cool[3]>225&&warm[2]>warm[0]+42&&
                cool[0]>cool[2]+52&&warm[1]>190&&cool[1]>190,
                "changing between two light RGB choices repaints the existing shelf");
            pref.MenuColor="#051625";pref.MenuOpacity=0;pref.MenuHeight=22;
            Check(sample().SequenceEqual(cool),"menu color, opacity and height leave rendered dock pixels unchanged");
            pref.BarOpacity=28;
            Check(sample()[3]<100&&pref.MenuOpacity==0,"dock opacity changes the plate independently");
        }
    }
}
