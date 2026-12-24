using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace TideDock {
    class Demo {
        static double Smooth(double t) {t=Math.Max(0,Math.Min(t,1));return t*t*(3-2*t);}
        static Brush Gradient(string a,string b,double angle){
            return new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#"+a),(Color)ColorConverter.ConvertFromString("#"+b),angle);
        }
        [STAThread] public static void Main(string[] args) {
            const int W=940,H=214;
            // Build a sample layout without enumerating live windows or showing device status.
            var p=Preferences.Defaults();p.ShowTasks=false;p.Size=44;
            p.ShowTray=p.ShowTime=p.ShowDate=p.ShowVolume=p.ShowNetwork=p.ShowBattery=false;
            var examples=new[]{"explorer","chrome","chrome","winword","excel"}.Select(key=>new TaskItem{Key=key}).ToList();
            var c=new Catalog(p);c.Rebuild(examples);var shelf=new Shelf(c);
            shelf.Measure(new Size(W,H));shelf.Arrange(new Rect(0,0,W,H));shelf.Reset(W);
            var backdrop=new DrawingVisual();
            using(var d=backdrop.RenderOpen()){
                d.DrawRectangle(Gradient("243268","569EC7",15),null,new Rect(0,0,W,H));
                d.DrawGeometry(Gradient("779BD7","6278BE",24),null,Geometry.Parse("M0,71 Q198,162 496,63 C730,-23 873,27 940,19 L940,214 L0,214Z"));
                d.DrawGeometry(Gradient("4A70B2","B5C6E7",10),null,Geometry.Parse("M0,75 C351,178 408,6 660,52 Q817,85 940,39 L940,214 L0,214Z"));
                d.DrawGeometry(Gradient("234478","769FCA",0),null,Geometry.Parse("M0,115 Q155,55 353,121 T940,48 L940,214 L0,214Z"));
                d.DrawGeometry(Gradient("1E3467","466EB0",10),null,Geometry.Parse("M0,158 Q205,105 457,175 T940,107 L940,214 L0,214Z"));
            }
            var pointer=Geometry.Parse("M0 0 L0.7 21 L5.65 16 L9.4 24 L13.3 22 L9.5 14.3 L16.7 13.7 Z");
            var pen=new Pen(Brushes.White,1.5);pen.LineJoin=PenLineJoin.Round;
            int f=0;
            for(int i=0;i<336;i++){
                double t=i/60.0;
                double x=345-66*Smooth(t/.48)+322*Smooth((t-1.18)/1.78)-234*Smooth((t-3.10)/1.02)-22*Smooth((t-4.38)/.91);
                double y=43+168*Smooth(t/.5)-43*Smooth((t-.62)/.45)-125*Smooth((t-4.27)/.43);
                bool on=t>=.53&&t<4.8;
                shelf.Step(t*1000,1000.0/60,on,x,-1,on&&t<4.52);
                if(i%2!=0)continue;
                shelf.UpdateLayout();
                var bmp=new RenderTargetBitmap(W,H,96,96,PixelFormats.Pbgra32);
                bmp.Render(backdrop);bmp.Render(shelf);
                var cursor=new DrawingVisual();
                using(var d=cursor.RenderOpen()){
                    d.PushTransform(new TranslateTransform(x+1,y+2));d.DrawGeometry(new SolidColorBrush(Color.FromArgb(106,0,0,0)),null,pointer);d.Pop();
                    d.PushTransform(new TranslateTransform(x,y));d.DrawGeometry(Brushes.Black,pen,pointer);d.Pop();
                }
                bmp.Render(cursor);
                var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
                using(var stream=File.Create(Path.Combine(args[0],(f++).ToString("D3")+".png")))png.Save(stream);
            }
        }
    }
}
