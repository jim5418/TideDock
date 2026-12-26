using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TideDock {
    // The live Menu Bar visual tree, measured offscreen with fixture data.
    // No shell attachment, active-window query, device readings or real clicks.
    internal static class MenuEffectsDemo {
        const int Width=500, Row=82, Height=26, Gap=6, Scale=2;
        const int Frames=174, Rate=30;
        static readonly int[] Themes={0,3,2};
        static readonly string[] Hover={"滑块","光轨","柔光"};
        static readonly string[] HoverEn={"Sliding highlight","Light trail","Soft glow"};
        static readonly string[] Press={"涟漪   Ripple","星芒   Sparkle","无   None"};
        static readonly Geometry Pointer=Geometry.Parse("M0,0 L.8,13 3.9,10 6.3,15 8.6,14 6.2,9 10.7,8.8 Z");
        static readonly Pen Edge=new Pen(Brushes.White,.95){LineJoin=PenLineJoin.Round};

        static RenderTargetBitmap Render(Visual visual,int width,int height){
            var bitmap=new RenderTargetBitmap(width*Scale,height*Scale,96*Scale,96*Scale,PixelFormats.Pbgra32);
            bitmap.Render(visual);
            return bitmap;
        }
        static void Layout(FrameworkElement child,int height){
            child.Measure(new Size(Width,height));
            child.Arrange(new Rect(0,0,Width,height));
            child.UpdateLayout();
        }
        static FormattedText Label(string text,double size,bool bold){
            var face=new Typeface(new FontFamily("Segoe UI, Microsoft YaHei UI"),FontStyles.Normal,
                bold?FontWeights.SemiBold:FontWeights.Normal,FontStretches.Normal);
            return new FormattedText(text,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
                face,size,Brushes.White,Scale);
        }
        static RenderTargetBitmap Backdrop(int row){
            var art=new ThemeScenery{Theme=Themes[row]};
            Layout(art,150);
            var visual=new DrawingVisual();
            using(var d=visual.RenderOpen()){
                // Crop the landscape without stretching it into the narrow band.
                d.DrawImage(Render(art,Width,150),new Rect(0,row==1?-4:-38,Width,150));
                var shade=new LinearGradientBrush{EndPoint=new Point(1,0)};
                shade.GradientStops.Add(new GradientStop(Color.FromArgb(200,8,18,45),0));
                shade.GradientStops.Add(new GradientStop(Color.FromArgb(155,8,18,45),.22));
                shade.GradientStops.Add(new GradientStop(Colors.Transparent,.55));
                d.DrawRectangle(shade,null,new Rect(0,Height,Width,Row-Height));
                double center=(Row+Height)*.5;
                var name=Label(Hover[row],14,true);
                var english=Label(HoverEn[row],10.5,false);
                d.DrawText(name,new Point(14,center-name.Height/2));
                d.DrawText(english,new Point(21+name.Width,center-english.Height/2+1));
                var press=Label(Press[row],9.5,true);
                var tag=new Rect(Width-98,center-10,86,20);
                d.DrawRoundedRectangle(TidePalette.Ink(Color.FromArgb(180,12,23,49)),null,tag,10,10);
                d.DrawText(press,new Point(tag.X+(tag.Width-press.Width)/2,center-press.Height/2));
            }
            return Render(visual,Width,Row);
        }
        static double Ease(double t){
            t=Math.Max(0,Math.Min(1,t));
            return t*t*(3-2*t);
        }
        sealed class Sample {
            readonly MenuBarWindow menu;
            readonly RenderTargetBitmap sky;
            readonly double start,middle,search;
            Rect previous=Rect.Empty;

            internal Sample(int row){
                var p=new Preferences{Manage=false,MenuBar=true,MenuHeight=Height,
                    ShowNetwork=false,ShowBattery=false,ShowVolume=false,ShowTime=false,ShowDate=false,
                    MenuEffects=true,MenuHover=row,MenuClick=row,MenuStrength=100};
                TideThemes.All[Themes[row]].Apply(p,true);
                sky=Backdrop(row);
                menu=new MenuBarWindow(p){Width=Width};
                var sample=new TaskItem{Key="notepad",Name="Notepad",Title="TideDock"};
                menu.SetContext(sample,sample.Name,new List<TaskItem>{sample});
                menu.ApplyPreferences();
                Layout(menu.bar,Height);
                start=Center("ActiveMenu");
                middle=Center("PlacesMenu");
                Rect bounds=menu.signals.BoundsFor(MenuSignals.Search);
                search=menu.signals.TranslatePoint(new Point(bounds.X+bounds.Width/2,0),menu.bar).X;
                if(start<=0||middle<=start||search<=middle||search>Width)
                    throw new InvalidOperationException("The demo needs visible menu headings and search.");
            }
            double Center(string id){
                var item=(MenuItem)menu.bar.FindName(id);
                return item.TranslatePoint(new Point(item.ActualWidth/2,0),menu.bar).X;
            }
            internal void Detach(){menu.Detach();}
            internal void Draw(DrawingContext d,int frame){
                double t=(double)frame/Rate,clock=t*1000;
                double x=start+(middle-start)*Ease((t-.36)/1.1)
                    +(search-middle)*Ease((t-2.08)/1.15)+(start-search)*Ease((t-4)/1.36);
                double y=Height*.67;
                bool heading;
                var box=menu.PreviewBounds(new Point(x,y),out heading);
                bool pulse=frame==49||frame==104;
                if(frame==0)menu.motion.Target(box,false,false,-200);
                if(box!=previous||pulse)menu.motion.Target(box,pulse,false,clock);
                else menu.motion.Advance(clock);
                previous=box;
                menu.bar.UpdateLayout();
                d.PushClip(new RectangleGeometry(new Rect(0,0,Width,Row),8,8));
                d.DrawImage(sky,new Rect(0,0,Width,Row));
                d.DrawImage(Render(menu.bar,Width,Height),new Rect(0,0,Width,Height));
                double scale=1-.19*(Ease((frame-47)/2.0)-Ease((frame-49)/3.0)
                    +Ease((frame-102)/2.0)-Ease((frame-104)/3.0));
                d.PushTransform(new MatrixTransform(scale,0,0,scale,x,y));
                d.DrawGeometry(Brushes.Black,Edge,Pointer);
                d.Pop();d.Pop();
            }
        }

        [STAThread] public static void Main(string[] args){
            if(!SystemParameters.ClientAreaAnimation)
                throw new InvalidOperationException("Menu motion is disabled by the Windows animation setting.");
            var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            var samples=new Sample[3];
            try{
                for(int i=0;i<samples.Length;i++)samples[i]=new Sample(i);
                const int w=Width+Gap*2,h=Row*3+Gap*4;
                var background=TidePalette.Ink(Color.FromRgb(239,243,249));
                for(int frame=0;frame<Frames;frame++){
                    var visual=new DrawingVisual();
                    using(var d=visual.RenderOpen()){
                        d.DrawRectangle(background,null,new Rect(0,0,w,h));
                        for(int i=0;i<samples.Length;i++){
                            d.PushTransform(new TranslateTransform(Gap,Gap+i*(Row+Gap)));
                            samples[i].Draw(d,frame);
                            d.Pop();
                        }
                    }
                    var png=new PngBitmapEncoder();
                    png.Frames.Add(BitmapFrame.Create(Render(visual,w,h)));
                    using(var file=File.Create(Path.Combine(args[0],frame.ToString("D3",CultureInfo.InvariantCulture)+".png")))
                        png.Save(file);
                }
            }finally{
                foreach(var sample in samples)if(sample!=null)sample.Detach();
                app.Shutdown();
            }
        }
    }
}
