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
        static readonly int[] scenes={0,2,3,4};
        static DrawingVisual Landscape() {
            var view=new DrawingVisual();
            string[] english={"Classic glass","Segmented capsules","Aurora gradient","Floating icons"};
            string[] effects={"涟漪   Ripple","轻弹   Bounce","星芒   Sparkle","无   Off"};
            var shade=new LinearGradientBrush(Color.FromArgb(196,8,19,63),Colors.Transparent,90);
            using(var d=view.RenderOpen()){
                d.DrawRectangle(Solid("F1F5FB"),null,new Rect(0,0,W,H));
                for(int i=0;i<4;i++){
                    var art=new ThemeScenery{Theme=scenes[i]};
                    art.Measure(new Size(Width,Height));
                    art.Arrange(new Rect(0,0,Width,Height));art.UpdateLayout();
                    var sky=new RenderTargetBitmap(Width,Height,96,96,PixelFormats.Pbgra32);
                    sky.Render(art);
                    var rect=new Rect(0,0,Width,Height);
                    d.PushTransform(new TranslateTransform(Margin+i%2*(Width+Margin),Margin+i/2*(Height+Margin)));
                    d.PushClip(new RectangleGeometry(rect,14,14));
                    d.DrawImage(sky,rect);
                    d.DrawRectangle(shade,null,new Rect(0,0,Width,74));
                    Title(d,TideThemes.Styles[i],false,18,12);
                    Title(d,english[i],true,112,18);
                    d.DrawRoundedRectangle(Solid("AC101936"),null,new Rect(Width-131,13,114,29),14,14);
                    Title(d,effects[i],true,Width-(i==3?98:114),18);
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
                TideThemes.All[scenes[i]].Apply(p,true);
                p.Size=50;p.Zoom=1.78;p.BarOpacity=47;p.DockStyle=i;
                p.ClickEffect=new[]{StyleOptions.Ripple,StyleOptions.Spring,StyleOptions.Sparkle,StyleOptions.Still}[i];
                var preview=examples[i]=new StylePreview(p,logo);
                preview.Measure(size);preview.Arrange(new Rect(size));preview.UpdateLayout();
                shelves[i]=(Shelf)preview.Children[0];
                shelves[i].SetActive(p.Pins.Count>1?p.Pins[1].Key:null);
                shelves[i].Step(0,2000,true,0,-1,false);
            }
            var pins=Preferences.Defaults().Pins;
            string left=pins.Count>1?pins[1].Key:null;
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
                        if(frame==50){shelf.SetActive("#sample");shelf.Bounce(shelf.Closest(x),1000*t);}
                        if(frame==112)shelf.SetActive(left);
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
