using System;
using System.IO;
using System.Windows;
using System.Xml.Serialization;

namespace TideDock {
    internal sealed partial class DockWindow {
        static void TestMenuVisibility(){
            var p=SamplePreferences();
            var r=new MenuVisibility();
            var bounds=new Rect(0,0,1440,20);
            var edge=new Point(330,0);
            var away=new Point(330,300);
            var inside=new Point(330,19);
            var corner=new Point(1410,0);
            Func<Point,double,bool> full=(pt,t)=>r.Show(p,false,true,false,false,pt,bounds,t);
            Func<Point,double,bool> app=(pt,t)=>r.Show(p,false,false,false,false,pt,bounds,t);
            Func<Point,double,bool> desktop=(pt,t)=>r.Show(p,true,false,false,false,pt,bounds,t);
            Check(p.MenuAutoHide==Preferences.FullScreenOnly&&p.ReserveTop&&desktop(away,0)&&app(away,1),
                "default desktop and maximized windows share a reserved menu bar");
            Check(!full(edge,10)&&r.Pending&&!full(edge,95)&&full(edge,130)&&!r.Pending,
                "full screen menu waits at top edge");
            Check(full(inside,350)&&full(inside,1800)&&full(away,1900)&&!full(away,2120),
                "full screen menu stays under pointer then hides");
            p.Quiet=true;
            Check(!full(edge,2200)&&!full(edge,2400)&&r.Show(p,false,true,true,false,edge,bounds,2500),
                "quiet full screen never wakes on edge alone");
            Check(app(away,2600),"leaving full screen restores bar");
            p.MenuAutoHide=Preferences.InApps;
            Check(!p.ReserveTop&&desktop(away,2700)&&!app(away,2750)&&!app(inside,2760),
                "in-app mode keeps desktop visible without leaving a gap in applications");
            Check(!app(edge,2800)&&!app(edge,2920)&&app(edge,2980),
                "quiet full screen does not suppress the regular in-app gesture");
            Check(r.Show(p,false,false,true,false,away,bounds,4000)&&app(away,4100)&&!app(away,4300),
                "popup holds bar until dismissed, with grace when crossing the gap");
            Check(!app(corner,4400)&&!app(corner,4740)&&app(corner,4840),
                "title bar close button gets a longer dwell");
            r.Reset(true);
            Check(!app(edge,4900)&&!app(edge,5900)&&!r.Pending&&!app(away,5920)&&!app(edge,5950)&&app(edge,6150),
                "changing apps under a stationary edge pointer needs a fresh approach");
            r.Reset();
            Check(!r.Show(p,false,false,false,true,edge,bounds,6200)&&!r.Pending&&!app(edge,6500),
                "dragging to snap does not arm the top edge");
            Check(!app(new Point(-1,0),6800)&&!app(new Point(1440,0),7000)&&!app(new Point(90,-1),7300)&&!r.Pending,
                "another monitor cannot trigger the menu");
            p.MenuAutoHide=Preferences.AlwaysHide;
            Check(!p.ReserveTop&&!desktop(away,7400)&&!desktop(edge,7500)&&desktop(edge,7700),
                "always hide also covers the desktop");
            p.MenuAutoHide=Preferences.NeverHide;
            Check(p.ReserveTop&&full(away,7800)&&!r.Pending,"never hide takes priority over edge suppression");
            var serializer=new XmlSerializer(typeof(Preferences));
            var xml=new StringWriter();
            serializer.Serialize(xml,p);
            var restored=(Preferences)serializer.Deserialize(new StringReader(xml.ToString()));
            Check(restored.MenuAutoHide==Preferences.NeverHide,"menu mode survives a preferences round trip");
            var legacy=(Preferences)serializer.Deserialize(new StringReader("<Preferences><MenuBar>true</MenuBar></Preferences>"));
            Check(legacy.MenuBar&&legacy.MenuAutoHide==0&&legacy.ReserveTop,"legacy settings keep the previous menu behavior");
            p.MenuAutoHide=-1;
            Check(p.MenuAutoHide==0,"invalid menu mode falls back safely");
        }
    }
}
