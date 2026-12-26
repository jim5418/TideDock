using System;
using System.Windows;

namespace TideDock {
    internal sealed partial class DockWindow {
        static void TestMenuSignalBounds(){
            var options=new Preferences{MenuBar=true};
            int commands=0;
            var signals=new MenuSignals(options,delegate{commands++;}){Margin=new Thickness(0)};
            Check(signals.BoundsFor(MenuSignals.Search).IsEmpty&&signals.Hit(new Point())==-1,
                "unarranged menu signals have no active area");
            for(int mask=0;mask<64;mask++){
                options.ShowTray=(mask&1)!=0; options.ShowNetwork=(mask&2)!=0;
                options.ShowVolume=(mask&4)!=0; options.ShowBattery=(mask&8)!=0;
                options.ShowTime=(mask&16)!=0; options.ShowDate=(mask&32)!=0;
                double tray=options.ShowTray?30:0;
                double quick=(options.ShowNetwork?30:0)+(options.ShowVolume?30:0)+(options.ShowBattery?68:0);
                double clock=options.ShowDate?(options.ShowTime?150:102):(options.ShowTime?54:0);
                double total=tray+quick+clock;
                foreach(double width in new[]{30+total,30+total*.617,30,18}){
                    double height=width<30?18:width<30+total?34:options.MenuHeight;
                    signals.Width=width;
                    signals.Height=height;
                    signals.Measure(new Size(width,height));
                    signals.Arrange(new Rect(0,0,width,height));
                    double scale=total>0?Math.Max(0,width-30)/total:0;
                    double[] sizes={tray*scale,quick*scale,clock*scale,Math.Min(30,width)};
                    double x=0;
                    foreach(int part in new[]{MenuSignals.Search,0,1,2}){
                        Rect bounds=signals.BoundsFor(part);
                        double size=sizes[part];
                        bool valid=size==0 ? bounds.IsEmpty :
                            !bounds.IsEmpty&&Math.Abs(bounds.Left-x)<.0001&&Math.Abs(bounds.Width-size)<.0001&&
                            bounds.Top==0&&bounds.Height==height&&
                            signals.Hit(bounds.TopLeft)==part&&
                            signals.Hit(new Point(bounds.Left+size/2,height/2))==part&&
                            signals.Hit(new Point(bounds.Right-.001,height-.001))==part;
                        if(!valid)throw new Exception("Wrong signal bounds for mask "+mask+", width "+width+", part "+part);
                        x+=size;
                    }
                    if(Math.Abs(x-width)>.0001||!signals.BoundsFor(-1).IsEmpty||!signals.BoundsFor(4).IsEmpty||
                        signals.Hit(new Point(-1,0))!=-1||signals.Hit(new Point(width+1,0))!=-1||
                        signals.Hit(new Point(1,-1))!=-1||signals.Hit(new Point(1,height+1))!=-1)
                        throw new Exception("Menu signals outside their local area for mask "+mask+", width "+width);
                }
            }
            Check(commands==0,"all 64 menu layouts align hit targets and highlights at normal and compressed widths");
        }
    }
}
