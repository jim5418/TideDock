#if LOGO
using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
class Logo {
    [STAThread] static void Main() {
        int[] sizes={16,24,32,48,64,128,256};
        using(var f=new BinaryWriter(File.Create(@"src\TideDock.ico"))){
            f.Write((short)0); f.Write((short)1); f.Write((short)sizes.Length);
            int off=6+16*sizes.Length;
            foreach(int s in sizes) {
                DrawingVisual v=new DrawingVisual();
                using(var d=v.RenderOpen()){
                    d.PushTransform(new ScaleTransform(s/100.0,s/100.0));
                    var b=new LinearGradientBrush(Color.FromRgb(52,206,250),Color.FromRgb(29,60,204),75);
                    d.DrawRoundedRectangle(b,null,new Rect(2,2,96,96),24,24);
                    d.DrawGeometry(new SolidColorBrush(Color.FromArgb(75,255,255,255)),null,
                        Geometry.Parse("M2 58 Q27 27 54 44 Q78 57 98 29 L98 64 Q57 94 2 68Z"));
                    d.DrawGeometry(Brushes.White,null,Geometry.Parse("M10 64 Q28 43 51 56 Q74 69 91 48 Q81 83 49 69 Q28 58 10 72Z"));
                    d.DrawEllipse(Brushes.White,null,new Point(56,30),10,10);
                    d.Pop();
                }
                var bmp=new RenderTargetBitmap(s,s,96,96,PixelFormats.Pbgra32); bmp.Render(v);
                var png=new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bmp)); var m=new MemoryStream();png.Save(m);
                f.Write((byte)s); f.Write((byte)s); f.Write((short)0); f.Write((short)1); f.Write((short)32);f.Write((int)m.Length); f.Write(off);
                long pos=f.BaseStream.Position; f.BaseStream.Position=off; f.Write(m.ToArray()); off+=(int)m.Length; f.BaseStream.Position=pos;
            }
        }
    }
}
#endif
