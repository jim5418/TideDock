using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TideDock {
    // Render real controls with fixture titles. No desktop capture or reservation.
    class MenuDemo {
        const int W=960,H=412;
        static Color ColorOf(string hex){return (Color)ColorConverter.ConvertFromString("#"+hex);}
        static LinearGradientBrush Fade(string a,string b,double degrees){
            return new LinearGradientBrush(ColorOf(a),ColorOf(b),degrees);
        }
        static void Sky(DrawingContext dc){
            var sky=new RadialGradientBrush{Center=new Point(.75,.61),GradientOrigin=new Point(.75,.61),RadiusX=.72,RadiusY=.85};
            sky.GradientStops.Add(new GradientStop(ColorOf("FFE3A0"),0));
            sky.GradientStops.Add(new GradientStop(ColorOf("FBA6A0"),.22));
            sky.GradientStops.Add(new GradientStop(ColorOf("8882E6"),.53));
            sky.GradientStops.Add(new GradientStop(ColorOf("364BA4"),.82));
            sky.GradientStops.Add(new GradientStop(ColorOf("212E70"),1));
            dc.DrawRectangle(sky,null,new Rect(0,0,W,H));
            var random=new Random(63);
            for(int i=0;i<73;i++){
                double size=.35+.65*random.NextDouble();
                dc.DrawEllipse(new SolidColorBrush(ColorOf("93F6FCFF")),null,new Point(random.Next(W),random.Next(30,180)),size,size);
            }
            dc.DrawEllipse(Fade("FFF9D6","FFCF8E",90),null,new Point(740,194),43,43);
            dc.DrawGeometry(Fade("605DBB","CB8DBF",18),null,Geometry.Parse("M0,175 Q88,200 169,167 L277,114 L346,167 L420,159 L498,215 L574,205 L632,192 L707,222 L756,218 L846,177 L921,195 L960,169 V412 H0 Z"));
            dc.DrawGeometry(Fade("344998","A989D3",0),null,Geometry.Parse("M0,134 L66,119 L128,161 L190,140 L273,203 L340,193 L453,231 L536,194 L607,219 L690,241 L808,204 L856,212 L960,166 V412 H0 Z"));
            dc.DrawGeometry(Fade("293A85","6654A8",0),null,Geometry.Parse("M0,168 Q90,149 186,212 T389,244 Q441,225 534,248 L618,262 L727,246 Q791,209 856,219 L960,196 V412 H0 Z"));
            dc.DrawRectangle(Fade("A98CCF","454894",90),null,new Rect(0,259,W,153));
            var water=new RadialGradientBrush(ColorOf("DCFFC59D"),ColorOf("00FFB5B2")){Center=new Point(.76,0),GradientOrigin=new Point(.76,0),RadiusX=.42,RadiusY=1.1};
            dc.DrawRectangle(water,null,new Rect(0,259,W,150));
            for(int i=0;i<120;i++){
                double y=random.Next(0,100);
                double len=random.Next(2,30);
                double x=737+(random.NextDouble()-.5)*(70+2.6*y);
                dc.DrawRoundedRectangle(new SolidColorBrush(ColorOf("74FFF5C8")),null,new Rect(x-len/2,259+y,len,1.1),.5,.5);
            }
            dc.DrawGeometry(Fade("1A2960","38498B",26),null,Geometry.Parse("M0,196 Q100,220 150,247 T368,281 L507,322 L0,360Z"));
            dc.DrawGeometry(Fade("303876","1E2758",15),null,Geometry.Parse("M960,225 L905,235 L856,253 Q806,279 650,306 L960,350Z"));
            dc.DrawGeometry(Fade("101F4D","293679",0),null,Geometry.Parse("M0,272 Q157,300 277,322 T663,331 Q827,322 960,275 V412 H0Z"));
        }
        [STAThread] static void Main(string[] args){
            var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            var p=Preferences.Defaults();p.MenuBar=true;p.Size=42;p.Manage=false;
            var sample=new TaskItem{Key="chrome",Name="Google Chrome",Title="TideDock"};
            var list=new List<TaskItem>{sample,new TaskItem{Key="explorer",Name="文件资源管理器",Title="下载"}};
            StatusArea.PreparePreview(p);
            var m=new MenuBarWindow(p){Width=W};
            var scene=new Catalog(p);scene.Rebuild(list);
            var shelf=new Shelf(scene);
            shelf.Measure(new Size(W,H));shelf.Arrange(new Rect(0,0,W,H));shelf.Reset(W);
            shelf.Step(0,5000,true,0,-1,false);shelf.UpdateLayout();
            m.SetContext(sample,sample.Name,list);
            double height=p.MenuHeight;
            m.bar.Measure(new Size(W,height));m.bar.Arrange(new Rect(0,0,W,height));m.bar.UpdateLayout();
            var heading=(MenuItem)m.bar.FindName("PlacesMenu");
            var pos=heading.TranslatePoint(new Point(),m.bar);
            var popup=(Popup)heading.Template.FindName("PART_Popup",heading);
            var sheet=(FrameworkElement)popup.Child;
            sheet.Measure(new Size(W,H));sheet.Arrange(new Rect(sheet.DesiredSize));sheet.UpdateLayout();
            var visual=new DrawingVisual();
            using(var dc=visual.RenderOpen()){
                Sky(dc);
            }
            var bmp=new RenderTargetBitmap(W*2,H*2,192,192,PixelFormats.Pbgra32);
            bmp.Render(visual);bmp.Render(m.bar);bmp.Render(shelf);
            var above=new DrawingVisual();
            using(var dc=above.RenderOpen()){
                dc.DrawRoundedRectangle((Brush)m.bar.Resources["Hover"],null,new Rect(pos.X+1,1,heading.ActualWidth-2,height-2),4,4);
                var panel=new RenderTargetBitmap((int)Math.Ceiling(sheet.DesiredSize.Width*2),(int)Math.Ceiling(sheet.DesiredSize.Height*2),192,192,PixelFormats.Pbgra32);
                panel.Render(sheet);
                dc.DrawImage(panel,new Rect(new Point(pos.X+popup.HorizontalOffset,height+popup.VerticalOffset),sheet.DesiredSize));
            }
            bmp.Render(above);
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
            using(var stream=File.Create(args[0]))png.Save(stream);
            m.Detach();app.Shutdown();
        }
    }
}
