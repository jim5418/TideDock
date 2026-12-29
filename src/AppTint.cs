using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Media;
using System.Windows.Threading;
using Drawing=System.Drawing;

namespace TideDock {
    internal static class AppTint {
        [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(IntPtr hwnd,int attr,out Native.Box frame,int size);
        [DllImport("user32")] static extern bool GetWindowDisplayAffinity(IntPtr hwnd,out uint affinity);
        [DllImport("user32")] static extern IntPtr WindowFromPoint(Native.XY pt);
        [DllImport("user32")] static extern IntPtr GetAncestor(IntPtr hwnd,uint flag);

        internal static Color Mix(Color baseColor,Color tone,double amount){
            return Color.FromArgb(baseColor.A,
                (byte)Math.Round(baseColor.R+(tone.R-baseColor.R)*amount),
                (byte)Math.Round(baseColor.G+(tone.G-baseColor.G)*amount),
                (byte)Math.Round(baseColor.B+(tone.B-baseColor.B)*amount));
        }

        // Find a coherent patch, ignoring title glyphs, tabs and button pixels.
        // Don't average two different themes or follow a picture with no clear tone.
        internal static Color? Dominant(Color[] samples,int count){
            if(count<7)return null;
            int best=0;
            Color? result=null;
            for(int i=0;i<count;i++){
                Color anchor=samples[i];
                int n=0,r=0,g=0,b=0;
                for(int j=0;j<count;j++){
                    Color c=samples[j];
                    if(Math.Abs(c.R-anchor.R)>12||Math.Abs(c.G-anchor.G)>12||Math.Abs(c.B-anchor.B)>12)continue;
                    n++;r+=c.R;g+=c.G;b+=c.B;
                }
                if(n<=best||n*5<count*2)continue;
                best=n;
                result=Color.FromRgb((byte)((r+n/2)/n),(byte)((g+n/2)/n),(byte)((b+n/2)/n));
            }
            return result;
        }

        internal static bool Current(IntPtr hwnd,uint pid){
            uint actual;
            return hwnd!=IntPtr.Zero&&Tasks.Foreground()==hwnd&&
                Native.GetWindowThreadProcessId(hwnd,out actual)!=0&&actual==pid;
        }

        // Read just one scanline, not a window image. Keep the bitmap local to
        // this call and reject samples belonging to the bar, popups or other apps.
        internal static Color? Read(IntPtr hwnd,uint pid,double dpi){
            uint affinity;
            if(!Current(hwnd,pid)||!Tasks.IsWindowVisible(hwnd)||Tasks.IsIconic(hwnd)||Tasks.Cloaked(hwnd)||
               (GetWindowDisplayAffinity(hwnd,out affinity)&&affinity!=0))return null;
            Native.Box box;
            if(DwmGetWindowAttribute(hwnd,9,out box,16)!=0&&!Native.GetWindowRect(hwnd,out box))return null;
            int y=box.Top+(int)Math.Round(8*dpi);
            int left=Math.Max(0,box.Left+(int)(36*dpi));
            int right=Math.Min(Native.GetSystemMetrics(0),box.Right-(int)(112*dpi));
            int width=right-left;
            if(box.Top<0||y>=Native.GetSystemMetrics(1)||y>=box.Bottom||width<72*dpi)return null;
            const int points=23;
            var samples=new Color[points];
            int count=0;
            using(var strip=new Drawing.Bitmap(width,1)){
                using(var g=Drawing.Graphics.FromImage(strip))
                    g.CopyFromScreen(left,y,0,0,strip.Size,Drawing.CopyPixelOperation.SourceCopy);
                for(int i=0;i<points;i++){
                    int x=(int)((i+.5)*width/points);
                    var hit=WindowFromPoint(new Native.XY{X=left+x,Y=y});
                    if(hit!=hwnd&&GetAncestor(hit,2)!=hwnd)continue;
                    var c=strip.GetPixel(x,0);
                    samples[count++]=Color.FromRgb(c.R,c.G,c.B);
                }
            }
            return count>points/2&&Current(hwnd,pid)?Dominant(samples,count):null;
        }
    }

    internal sealed partial class MenuBarWindow {
        double screenScale=1,nextSample;
        int sampleEpoch,sampleCount;
        IntPtr sampleWindow;
        bool sampling;

        void ResetSampling(){
            sampleEpoch++;
            sampleWindow=IntPtr.Zero;
            sampleCount=0;
            nextSample=0;
        }
        // Reuse the foreground checks. One read at focus change and one when
        // the new window has settled. No periodic screen reads while idle.
        void ObserveTint(IntPtr window,double now){
            if(sampleWindow!=window){
                ResetSampling();
                sampleWindow=window;
            }
            if(sampling||sampleCount>=2||now<nextSample)return;
            uint pid;
            if(Native.GetWindowThreadProcessId(window,out pid)==0)return;
            int epoch=sampleEpoch;
            double scale=screenScale;
            nextSample=now+650;
            sampling=true;
            ThreadPool.QueueUserWorkItem(delegate{
                Color? result=null;
                try{result=AppTint.Read(window,pid,scale);}
                catch(System.ComponentModel.Win32Exception){}
                catch(ExternalException){}
                catch(ArgumentException){}
                if(Dispatcher.HasShutdownStarted)return;
                Dispatcher.BeginInvoke(DispatcherPriority.Background,(Action)delegate{
                    sampling=false;
                    if(disposing||epoch!=sampleEpoch||!pref.MenuFollowApp||!IsVisible||MenuOpen||
                        !AppTint.Current(window,pid))return;
                    sampleCount++;
                    PaintMenu(result);
                });
            });
        }
    }
}
