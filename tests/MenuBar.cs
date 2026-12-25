using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TideDock {
    internal sealed partial class DockWindow {
        static void TestMenuBar(){
            var pref=SamplePreferences();
            pref.MenuBar=true;
            var order=new WindowOrder();
            var m=new MenuBarWindow(pref,order);
            try{
                var grid=m.bar;
                Func<string,MenuItem> heading=id=>(MenuItem)grid.FindName(id+"Menu");
                var fake=new TaskItem{Name="Google Chrome",Title="TideDock",Key="chrome",Handle=(IntPtr)11,ProcessId=152};
                var second=new TaskItem{Name="Google Chrome",Key="chrome",Title="Second",Handle=(IntPtr)12,ProcessId=152};
                var list=new List<TaskItem>{second,fake};
                order.Observe(list);
                m.SetContext(fake,fake.Name,list);
                Check(heading("Active").Items.Count==4&&heading("File").Items.Count>=3&&
                      heading("Edit").Items.Count>=5,"browser menu has both windows and supported commands");
                Func<int,string> label=i=>((TextBlock)((MenuItem)heading("Active").Items[i]).Header).Text;
                Check(label(0)=="TideDock"&&label(1)=="Second","application menu lists newer window last");
                list=new List<TaskItem>{fake,second};
                order.Observe(list);m.SetContext(second,second.Name,list);
                Check(label(0)=="TideDock"&&label(1)=="Second","application menu order survives focus switches");
                foreach(double width in new[]{1440,960,768,640,540,440,360}){
                    m.Width=width;m.ApplyPreferences();
                    grid.Measure(new Size(width,pref.MenuHeight));grid.Arrange(new Rect(0,0,width,pref.MenuHeight));grid.UpdateLayout();
                    var heads=(Menu)grid.FindName("Headings");
                    double end=heads.TranslatePoint(new Point(heads.ActualWidth,0),grid).X;
                    double right=m.signals.TranslatePoint(new Point(),grid).X;
                    Check(end<=right&&heading("System").ActualWidth>20&&m.signals.ActualWidth>0,
                        "menu groups fit without overlapping at "+width);
                    var bmp=new RenderTargetBitmap((int)width,(int)pref.MenuHeight,96,96,PixelFormats.Pbgra32);
                    bmp.Render(grid);
                }
                m.Width=1440;m.ApplyPreferences();
                m.SetContext(null,"桌面",list);
                Check(heading("File").Visibility==Visibility.Collapsed&&heading("Edit").Visibility==Visibility.Collapsed&&
                    heading("Windows").Items.Count==4,"desktop menu hides inapp shortcuts, retains window list");
                Check(m.signals.Hit(new Point(15,pref.MenuHeight/2))==MenuSignals.Search,"search has its own hit area");
                var pt=new Point(330,0);
                Check(m.ShouldShow(false,false,pt,1)&&!m.ShouldShow(true,false,pt,10)&&m.ShouldShow(true,false,pt,130),
                    "full screen menu waits at top edge");
                Check(m.ShouldShow(true,false,new Point(330,pref.MenuHeight-1),350)&&!m.ShouldShow(true,false,new Point(330,350),750),
                    "full screen menu stays under pointer then hides");
                pref.Quiet=true;
                Check(!m.ShouldShow(true,false,pt,800)&&!m.ShouldShow(true,false,pt,1000)&&m.ShouldShow(true,true,pt,1100),
                    "quiet full screen never wakes on edge alone");
                Check(m.ShouldShow(false,false,pt,1200),"leaving full screen restores bar");
                var scene=new Catalog(pref);
                scene.Rebuild(SampleWindows());
                var view=new Shelf(scene);
                view.Reset(1440);
                double noStatus=view.BaseWidth;
                pref.MenuBar=false;
                view.Reset(1440);
                Check(view.BaseWidth>noStatus&&view.StatusRect.Width>0,"restoring the status area expands dock");
                pref.MenuBar=true;
                view.Reset(1440);
                Check(view.BaseWidth==noStatus&&view.StatusRect.IsEmpty&&!view.InStatusColumn(700),
                    "menu position frees all status space and hit targets in the dock");
            }finally{m.Detach();}
        }
    }
}
