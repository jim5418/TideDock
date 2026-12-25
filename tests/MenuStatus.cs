using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Serialization;

namespace TideDock {
    internal sealed partial class DockWindow {
        static void TestMenuStatus(){
            // Test every independent combination, including an empty area. Positions
            // are relative to an offset rectangle so a screen/local mix-up fails.
            for(int mask=0;mask<64;mask++){
                var p=new Preferences {
                    ShowTray=(mask&1)!=0, ShowNetwork=(mask&2)!=0, ShowVolume=(mask&4)!=0,
                    ShowBattery=(mask&8)!=0, ShowTime=(mask&16)!=0, ShowDate=(mask&32)!=0
                };
                for(int mode=0;mode<2;mode++){
                    bool top=p.MenuBar=mode==1;
                    double tray=p.ShowTray?(top?30:26):0;
                    double quick=((p.ShowNetwork?1:0)+(p.ShowVolume?1:0))*(top?30:25)
                        +(p.ShowBattery?(top?68:58):0);
                    double clock=p.ShowDate?(p.ShowTime?(top?150:70):(top?102:76)):(p.ShowTime?54:0);
                    double width=tray+quick+clock;
                    var area=new Rect(127,11,width,top?p.MenuHeight:48);
                    Func<Point,int> hit=pt=>top?StatusArea.MenuHit(area,pt,p):StatusArea.Hit(area,pt,p);
                    bool valid=StatusArea.WidthFor(p)==(top?0:width)&&(!top||StatusArea.MenuWidth(p)==width)
                        &&hit(new Point(area.Left-1,26))==-1&&hit(new Point(area.Right+1,26))==-1
                        &&hit(new Point(area.Left,area.Top-1))==-1&&hit(new Point(area.Right,area.Bottom+1))==-1;
                    if(width==0)valid&=hit(new Point(area.Left,26))==-1;
                    if(p.ShowTray){
                        double x=top?StatusArea.MenuTrayCenter(area):StatusArea.TrayCenter(area);
                        valid&=x==area.Left+tray/2&&hit(new Point(x,26))==0;
                    }
                    for(int x=0;x<width;x++){
                        int part=x<tray?0:x<tray+quick?1:2;
                        valid&=hit(new Point(area.Left+x,26))==part;
                    }
                    if(!valid)throw new Exception("Incorrect status layout, mask "+mask+", top="+top);
                }
            }
            Check(true,"all 64 visibility masks preserve tray, quick settings and calendar hit regions in both layouts");

            // Render the real status icons without showing any HWND. Verify the
            // ink adapts to the background, and hover covers the selected group.
            var display=new Preferences {MenuBar=true};
            int w=(int)StatusArea.MenuWidth(display),h=(int)display.MenuHeight;
            foreach(bool dark in new[]{false,true}){
                display.MenuColor=dark?"#212634":"#FFFFFF";
                display.DockColor=dark?"#FFFFFF":"#212634";
                for(int hover=-1;hover<=2;hover++){
                    var v=new DrawingVisual();
                    using(var dc=v.RenderOpen())
                        StatusArea.DrawMenu(dc,new Rect(0,0,w,h),display,hover);
                    var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
                    bmp.Render(v);
                    var pixels=new byte[w*h*4];
                    bmp.CopyPixels(pixels,w*4,0);
                    int red=0,alpha=0;
                    for(int n=0;n<pixels.Length;n+=4){red+=pixels[n+2];alpha+=pixels[n+3];}
                    if(hover<0)Check(alpha>0&&(dark?red>alpha*.65:red<alpha*.35),
                        (dark?"dark":"light")+" menu shows contrasting status icons and clock");
                    // This row is above glyphs but within the rounded highlight.
                    int[] centers={15,94,233};
                    for(int group=0;group<centers.Length;group++){
                        bool filled=pixels[(3*w+centers[group])*4+3]!=0;
                        if(filled!=(group==hover))throw new Exception("Status hover painted the wrong menu group");
                    }
                }
            }
            Check(true,"hover wash follows only the selected menu group in both themes");

            var xml=new XmlSerializer(typeof(Preferences));
            Func<string,Preferences> parse=text=>{
                using(var stream=new StringReader(text))return (Preferences)xml.Deserialize(stream);
            };
            var legacy=parse("<Preferences><DockStyle>2</DockStyle><ShowTime>false</ShowTime>"+
                "<ShowNetwork>false</ShowNetwork><ShowTray>true</ShowTray></Preferences>");
            Check(!legacy.MenuBar&&legacy.DockStyle==2&&!legacy.ShowTime&&!legacy.ShowNetwork&&legacy.ShowTray,
                "pre-menu XML defaults to the bottom dock and retains individual status options");

            // Use only in-memory settings. The callback records exactly what the
            // running app would receive, including unrelated choices and pins.
            var options=SamplePreferences();
            options.ShowTime=false; options.ShowNetwork=false; options.DockStyle=2;
            options.FavoriteStyle=new StyleOptions{DockStyle=1,LineIndicators=true};
            var expected=parse(Snapshot(options));
            int calls=0;
            bool reject=false;
            string saved=null;
            var window=Panel.Create(options,delegate{
                calls++;
                if(reject)options.MenuBar=false;
                saved=Snapshot(options);
            },delegate{},true);
            try{
                ((RadioButton)window.FindName("NavMenu")).IsChecked=true;
                var top=(RadioButton)window.FindName("StatusTop");
                var bottom=(RadioButton)window.FindName("StatusBottom");
                Check(top.IsEnabled&&bottom.IsEnabled&&top.IsChecked==false&&bottom.IsChecked==true&&calls==0,
                    "settings open with bottom selected and no automatic save");
                expected.MenuBar=true;
                top.IsChecked=true;
                top.IsChecked=true;
                Check(calls==1&&saved==Snapshot(expected)&&Snapshot(parse(saved))==saved&&
                    top.IsChecked==true&&bottom.IsChecked==false,"choosing the menu saves once and survives XML round trip");
                ((RadioButton)window.FindName("NavLook")).IsChecked=true;
                ((RadioButton)window.FindName("NavMenu")).IsChecked=true;
                Check(calls==1&&top.IsChecked==true&&bottom.IsChecked==false,"visiting other settings retains the menu selection");
                expected.MenuBar=false;
                bottom.IsChecked=true;
                Check(calls==2&&saved==Snapshot(expected)&&top.IsChecked==false&&bottom.IsChecked==true,
                    "returning to the dock saves once and preserves all unrelated choices");
                reject=true;
                top.IsChecked=true;
                Check(calls==3&&saved==Snapshot(expected)&&top.IsChecked==false&&bottom.IsChecked==true,
                    "failed menu activation restores the dock radio without triggering another save");
            }finally{window.Close();}
        }
    }
}
