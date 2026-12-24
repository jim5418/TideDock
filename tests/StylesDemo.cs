using System;
using System.IO;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TideDock {
    // An offline recording of the same sample shelf as the settings panel.
    class StylesDemo {
        const int Width=476, Height=197, Margin=8, SceneHeight=137;
        const int W=Width*2+Margin*3, H=Height*2+Margin*3;
        static double Smooth(double t) { t=Math.Max(0,Math.Min(t,1));return t*t*(3-2*t); }
        static Brush Solid(string hex) { return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+hex)); }
        static void Title(DrawingContext d,string text,bool english,double x,double y) {
            var face=new Typeface(new FontFamily(english?"Segoe UI":"Microsoft YaHei UI"),FontStyles.Normal,
                english?FontWeights.Medium:FontWeights.Bold,FontStretches.Normal);
            d.DrawText(new FormattedText(text,CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,
                face,english?14:20,english?Solid("D8E5FF"):Brushes.White,1.0),new Point(x,y));
        }
        static DrawingVisual Landscape() {
            var view=new DrawingVisual();
            var labels=new[]{"经典玻璃","分段胶囊","极光渐变","悬浮图标"};
            var english=new[]{"Classic glass","Segmented capsules","Aurora gradient","Floating icons"};
            using(var d=view.RenderOpen()){
                d.DrawRectangle(Solid("101931"),null,new Rect(0,0,W,H));
                var sky=new RadialGradientBrush{Center=new Point(.89,.54),GradientOrigin=new Point(.89,.54),RadiusX=.80,RadiusY=.92};
                sky.GradientStops.Add(new GradientStop(Color.FromRgb(255,194,142),0));
                sky.GradientStops.Add(new GradientStop(Color.FromRgb(239,137,158),.21));
                sky.GradientStops.Add(new GradientStop(Color.FromRgb(104,100,191),.49));
                sky.GradientStops.Add(new GradientStop(Color.FromRgb(37,60,121),.85));
                sky.GradientStops.Add(new GradientStop(Color.FromRgb(29,47,101),1));
                for(int i=0;i<4;i++){
                    d.PushTransform(new TranslateTransform(Margin+i%2*(Width+Margin),Margin+i/2*(Height+Margin)));
                    d.PushClip(new RectangleGeometry(new Rect(0,0,Width,Height),15,15));
                    d.DrawRectangle(sky,null,new Rect(0,0,Width,Height));
                    var stars=new Random(73);
                    for(int k=0;k<25;k++){
                        double r=.45+stars.NextDouble()*.7;
                        d.DrawEllipse(Solid("BBE7F3FF"),null,new Point(stars.Next(251,467),stars.Next(9,77)),r,r);
                    }
                    d.DrawEllipse(Solid("FFF5D2"),null,new Point(412,78),23,23);
                    d.DrawGeometry(Solid("7067AF"),null,Geometry.Parse("M0 119 L60 92 L98 108 L176 88 L246 105 Q330 91 366 99 L402 84 L432 94 L476 76 V197 H0Z"));
                    d.DrawGeometry(Solid("444889"),null,Geometry.Parse("M0 105 Q80 97 164 122 T340 121 Q393 99 476 92 V197 H0Z"));
                    d.DrawGeometry(Solid("27346E"),null,Geometry.Parse("M0 118 Q74 116 168 147 Q281 128 335 138 Q425 101 476 114 V197 H0Z"));
                    d.DrawGeometry(Solid("192957"),null,Geometry.Parse("M0 142 Q114 161 206 159 T476 144 V197 H0Z"));
                    Title(d,labels[i],false,22,15);
                    Title(d,english[i],true,115,21);
                    d.Pop();d.Pop();
                }
            }
            return view;
        }
        [STAThread] public static void Main(string[] args){
            var logo=AppIcons.Load(System.Reflection.Assembly.GetExecutingAssembly().Location,IntPtr.Zero);
            var examples=new StylePreview[4];
            var shelves=new Shelf[4];
            var size=new Size(Width,SceneHeight);
            for(int i=0;i<4;i++){
                var p=Preferences.Defaults();
                p.Size=50;p.Zoom=1.78;p.BarOpacity=47;p.DockStyle=i;p.Accent=new[]{0,2,1,3}[i];
                p.HoverGlow=i==1||i==2;p.ClickEffect=i==1||i==2?StyleOptions.Ripple:StyleOptions.Spring;
                p.LineIndicators=i>0;
                var preview=examples[i]=new StylePreview(p,logo);
                preview.Measure(size);preview.Arrange(new Rect(size));preview.UpdateLayout();
                shelves[i]=(Shelf)preview.Children[0];
                shelves[i].Step(0,2000,true,0,-1,false);
            }
            var backdrop=Landscape();
            var pointer=Geometry.Parse("M0 0 L0.7 21 L5.65 16 L9.4 24 L13.3 22 L9.5 14.3 L16.7 13.7 Z");
            var pen=new Pen(Brushes.White,1.5){LineJoin=PenLineJoin.Round};
            for(int frame=0;frame<144;frame++){
                double t=frame/30.0;
                double x=74+164*Smooth((t-.42)/1.15)+164*Smooth((t-2.1)/1.05)-328*Smooth((t-3.16)/1.05);
                double y=67+82*Smooth((t-.24)/.36)-82*Smooth((t-3.83)/.36);
                bool on=t>=.46&&t<4;
                double alpha=Smooth((t-.18)/.25)-Smooth((t-4.0)/.28);
                var visual=new DrawingVisual();
                using(var d=visual.RenderOpen()){
                    for(int i=0;i<4;i++){
                        var shelf=shelves[i];
                        if(frame==50)shelf.Bounce(shelf.Closest(x),1000*t);
                        shelf.Step(1000*t,1000.0/30,true,x,-1,on);
                        shelf.UpdateLayout();
                        var pane=new RenderTargetBitmap(Width,SceneHeight,96,96,PixelFormats.Pbgra32);
                        pane.Render(shelf);
                        d.PushTransform(new TranslateTransform(Margin+i%2*(Width+Margin),Margin+i/2*(Height+Margin)));
                        d.DrawImage(pane,new Rect(0,Height-SceneHeight-7,Width,SceneHeight));
                        d.PushOpacity(alpha);
                        d.PushTransform(new TranslateTransform(x,y));
                        if(frame>=50&&frame<54)d.PushTransform(new ScaleTransform(.8,.8));
                        d.DrawGeometry(Brushes.Black,pen,pointer);
                        if(frame>=50&&frame<54)d.Pop();
                        d.Pop();d.Pop();d.Pop();
                    }
                }
                var bmp=new RenderTargetBitmap(W,H,96,96,PixelFormats.Pbgra32);
                bmp.Render(backdrop);bmp.Render(visual);
                var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
                using(var stream=File.Create(Path.Combine(args[0],frame.ToString("D3")+".png")))png.Save(stream);
            }
        }
    }
}
