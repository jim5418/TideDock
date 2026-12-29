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
        [StructLayout(LayoutKind.Sequential)] struct LastInput {public uint Size,Tick;}
        [DllImport("user32")] static extern bool GetLastInputInfo(ref LastInput info);
        internal static uint InputTick(){
            var info=new LastInput{Size=8};
            return GetLastInputInfo(ref info)?info.Tick:0;
        }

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

        // Crop relative to the actual frame before clipping to this monitor.
        // Avoid the left navigation pane, side panel and window controls.
        internal static bool TitleBand(Native.Box box,double dpi,int screenWidth,int screenHeight,
            int barBottom,out Native.Box band){
            int width=box.Right-box.Left;
            band=new Native.Box{
                Left=Math.Max(0,box.Left+(int)Math.Round(width*.25)),
                Right=Math.Min(screenWidth,box.Right-(int)Math.Round(Math.Max(width*.23,110*dpi))),
                Top=box.Top+(int)Math.Round(4*dpi),
                Bottom=box.Top+(int)Math.Round(13*dpi)
            };
            return width>0&&box.Top>=0&&band.Top>=barBottom&&band.Bottom<Math.Min(screenHeight,box.Bottom)
                &&band.Right-band.Left>=Math.Max(52*dpi,width*.26);
        }
        static bool Frame(IntPtr hwnd,out Native.Box box){
            return DwmGetWindowAttribute(hwnd,9,out box,16)==0||Native.GetWindowRect(hwnd,out box);
        }
        // Only three one-pixel rows, with the middle sampled first. Never
        // retain window images or include pixels belonging to another window.
        internal static Color? Read(IntPtr hwnd,uint pid,double dpi,int barBottom){
            uint affinity;
            if(!Current(hwnd,pid)||!Tasks.IsWindowVisible(hwnd)||Tasks.IsIconic(hwnd)||Tasks.Cloaked(hwnd)||
               (GetWindowDisplayAffinity(hwnd,out affinity)&&affinity!=0)||Native.FullScreen(hwnd))return null;
            Native.Box box,band,after;
            if(!Frame(hwnd,out box)||!TitleBand(box,dpi,Native.GetSystemMetrics(0),Native.GetSystemMetrics(1),
                barBottom,out band))return null;
            int width=band.Right-band.Left;
            int[] rows={(band.Top+band.Bottom)/2,band.Top,band.Bottom};
            const int points=17;
            var samples=new Color[points*rows.Length];
            int count=0;
            using(var strip=new Drawing.Bitmap(width,rows.Length)){
                using(var g=Drawing.Graphics.FromImage(strip)){
                    for(int r=0;r<rows.Length;r++)
                        g.CopyFromScreen(band.Left,rows[r],0,r,new Drawing.Size(width,1),Drawing.CopyPixelOperation.SourceCopy);
                }
                for(int r=0;r<rows.Length;r++){
                    for(int i=0;i<points;i++){
                        // Tie-break between equal-size patches from the center out.
                        int slot=points/2+(i%2==0?i/2:-(i+1)/2);
                        int x=(int)((slot+.5)*width/points);
                        var hit=WindowFromPoint(new Native.XY{X=band.Left+x,Y=rows[r]});
                        if(hit!=hwnd&&GetAncestor(hit,2)!=hwnd)continue;
                        var c=strip.GetPixel(x,r);
                        samples[count++]=Color.FromRgb(c.R,c.G,c.B);
                    }
                }
            }
            if(count<=samples.Length/2||!Current(hwnd,pid)||!Frame(hwnd,out after)||!SameFrame(box,after))return null;
            return Dominant(samples,count);
        }
        internal static bool SameFrame(Native.Box a,Native.Box b){
            return a.Left==b.Left&&a.Top==b.Top&&a.Right==b.Right&&a.Bottom==b.Bottom;
        }
    }

    // Reuse the existing foreground check. A stable idle window only needs a
    // geometry check, not repeated screen reads. The input timestamp is enough
    // to detect activity; no key, text, or mouse history is inspected.
    internal sealed class TintSchedule {
        Native.Box bounds;
        uint lastInput;
        int reads,misses;
        double due;
        internal void Reset(){reads=misses=0;due=0;}
        internal bool Due(double now,Native.Box frame,uint input){
            if(!AppTint.SameFrame(frame,bounds)){
                bounds=frame;
                Reset();
            }
            if(now<due||((reads>=2&&misses==0||misses>=3)&&input==lastInput))return false;
            lastInput=input;
            return true;
        }
        internal bool Complete(double now,bool valid){
            ++reads;
            misses=valid?0:misses+1;
            due=now+(misses>0&&misses<3?350:reads==1?550:5000);
            // Don't flash back to the base color for a single occluded frame.
            return valid||misses>=3;
        }
    }

    internal sealed partial class MenuBarWindow {
        double screenScale=1,nextCheck;
        readonly TintSchedule tintSchedule=new TintSchedule();
        int sampleEpoch;
        IntPtr sampleWindow;
        bool sampling;

        internal void ResetSampling(){
            sampleEpoch++;
            sampleWindow=IntPtr.Zero;
            tintSchedule.Reset();
            nextCheck=0;
        }
        void ObserveTint(IntPtr window,double now){
            if(sampleWindow!=window){
                ResetSampling();
                sampleWindow=window;
            }
            if(sampling||now<nextCheck)return;
            nextCheck=now+250;
            Native.Box frame;
            uint pid;
            if(!Native.GetWindowRect(window,out frame)||Native.GetWindowThreadProcessId(window,out pid)==0||
               !tintSchedule.Due(now,frame,AppTint.InputTick()))return;
            int epoch=sampleEpoch;
            double scale=screenScale;
            int barBottom=(int)Math.Round((Top+Height)*scale);
            sampling=true;
            ThreadPool.QueueUserWorkItem(delegate{
                Color? result=null;
                try{result=AppTint.Read(window,pid,scale,barBottom);}
                catch(System.ComponentModel.Win32Exception){}
                catch(ExternalException){}
                catch(ArgumentException){}
                if(Dispatcher.HasShutdownStarted)return;
                Dispatcher.BeginInvoke(DispatcherPriority.Background,(Action)delegate{
                    sampling=false;
                    if(disposing||epoch!=sampleEpoch||!pref.MenuFollowApp||!IsVisible||MenuOpen||
                        !AppTint.Current(window,pid))return;
                    if(tintSchedule.Complete(now,result.HasValue))PaintMenu(result);
                });
            });
        }
    }
}
