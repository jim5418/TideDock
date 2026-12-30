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
            return Tasks.Foreground()==hwnd&&SameOwner(hwnd,pid);
        }
        static bool SameOwner(IntPtr hwnd,uint pid){
            uint actual;
            return hwnd!=IntPtr.Zero&&Native.GetWindowThreadProcessId(hwnd,out actual)!=0&&actual==pid;
        }

        internal struct Edge {
            public IntPtr Window;
            public uint Pid;
            public Native.Box Bounds;
            public bool Desktop;
            public bool Same(Edge other){
                return Window==other.Window&&Pid==other.Pid&&Desktop==other.Desktop&&SameFrame(Bounds,other.Bounds);
            }
        }
        static IntPtr RootAt(int x,int y){
            var hit=WindowFromPoint(new Native.XY{X=x,Y=y});
            return hit==IntPtr.Zero?hit:GetAncestor(hit,2); // GA_ROOT, including browser child surfaces
        }
        // The left menu follows focus. The background follows visible coverage
        // along the strip immediately below the bar, even behind a dialog.
        internal static IntPtr Widest(IntPtr[] roots){
            IntPtr winner=IntPtr.Zero;
            int best=0,center=roots.Length/2;
            for(int i=0;i<roots.Length;i++){
                int j=center+(i%2==0?i/2:-(i+1)/2);
                IntPtr root=roots[j];
                if(root==IntPtr.Zero)continue;
                int n=0;
                foreach(var h in roots)if(h==root)n++;
                if(n>best){winner=root;best=n;}
                if(best>roots.Length/2)break;
            }
            return winner;
        }
        internal static Edge TopEdge(double dpi,int barBottom){
            int width=Native.GetSystemMetrics(0),y=barBottom+(int)Math.Round(4*dpi);
            if(width<=0||y<0||y>=Native.GetSystemMetrics(1))return new Edge();
            var roots=new IntPtr[17];
            for(int i=0;i<roots.Length;i++)roots[i]=RootAt((int)((i+.5)*width/roots.Length),y);
            var window=Widest(roots);
            uint pid;
            Native.Box box;
            if(window==IntPtr.Zero||Native.GetWindowThreadProcessId(window,out pid)==0||
                !Tasks.IsWindowVisible(window)||Tasks.IsIconic(window)||Tasks.Cloaked(window)||
                !Frame(window,out box))return new Edge();
            string cls=Native.Class(window);
            if(Fullscreen.Transient(cls))return new Edge();
            return new Edge{Window=window,Pid=pid,Bounds=box,Desktop=Fullscreen.Desktop(cls)};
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
        // Wallpaper needs a readable foreground, not a uniform title color.
        // The median ignores a few bright desktop icons on a dark scene.
        internal static Color? Median(Color[] samples,int count){
            if(count<4)return null;
            Array.Sort(samples,0,count,System.Collections.Generic.Comparer<Color>.Create((a,b)=>
                (a.R*2126+a.G*7152+a.B*722).CompareTo(b.R*2126+b.G*7152+b.B*722)));
            return samples[count/2];
        }
        internal static bool ExpandBand(Native.Box frame,int screenWidth,double dpi,ref Native.Box band){
            // A centered floating window may hide almost all of the preferred
            // middle band. Stay on the same title rows and avoid caption buttons.
            int left=Math.Max(0,frame.Left+(int)Math.Ceiling(44*dpi));
            int right=Math.Min(screenWidth,frame.Right-(int)Math.Ceiling(138*dpi));
            if(right-left<=band.Right-band.Left)return false;
            band.Left=left;
            band.Right=right;
            return true;
        }
        internal static Color? Read(Edge edge,double dpi,int barBottom){
            var hwnd=edge.Window;
            uint affinity;
            if(!SameOwner(hwnd,edge.Pid)||(GetWindowDisplayAffinity(hwnd,out affinity)&&affinity!=0)||
               (!edge.Desktop&&Native.FullScreen(hwnd)))return null;
            Native.Box band,after;
            int screen=Native.GetSystemMetrics(0);
            if(edge.Desktop){
                int y=barBottom+(int)Math.Round(4*dpi);
                band=new Native.Box{Left=0,Right=screen,Top=y,Bottom=y};
            }else if(!TitleBand(edge.Bounds,dpi,screen,Native.GetSystemMetrics(1),barBottom,out band))return null;
            int[] rows=edge.Desktop?new[]{band.Top}:new[]{(band.Top+band.Bottom)/2,band.Top,band.Bottom};
            var samples=new Color[points*rows.Length];
            int count=SampleRows(hwnd,band,rows,samples);
            if(!edge.Desktop&&count<samples.Length/3&&ExpandBand(edge.Bounds,screen,dpi,ref band))
                count=SampleRows(hwnd,band,rows,samples);
            if(!SameOwner(hwnd,edge.Pid)||!Frame(hwnd,out after)||!SameFrame(edge.Bounds,after))return null;
            return edge.Desktop?Median(samples,count):Dominant(samples,count);
        }
        const int points=17;
        static int SampleRows(IntPtr hwnd,Native.Box band,int[] rows,Color[] samples){
            int width=band.Right-band.Left;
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
                        if(RootAt(band.Left+x,rows[r])!=hwnd)continue;
                        var c=strip.GetPixel(x,r);
                        samples[count++]=Color.FromRgb(c.R,c.G,c.B);
                    }
                }
            }
            return count;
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
        double screenScale=1,nextCheck,nextProbe;
        readonly TintSchedule tintSchedule=new TintSchedule();
        AppTint.Edge lastEdge;
        uint lastProbeInput;
        int sampleEpoch;
        IntPtr sampleWindow;
        bool sampling;

        internal void ResetSampling(){
            sampleEpoch++;
            sampleWindow=IntPtr.Zero;
            lastEdge=new AppTint.Edge();
            tintSchedule.Reset();
            nextCheck=nextProbe=0;
        }
        void ObserveTint(IntPtr window,double now,bool desktop){
            if(sampleWindow!=window){
                ResetSampling();
                sampleWindow=window;
            }
            if(sampling||now<nextCheck)return;
            nextCheck=now+250;
            Native.Box frame;
            uint pid;
            if(!Native.GetWindowRect(window,out frame)||Native.GetWindowThreadProcessId(window,out pid)==0)return;
            uint input=AppTint.InputTick();
            bool due=tintSchedule.Due(now,frame,input);
            // A window behind a floating app can move or close without a
            // foreground change. When idle, check only ownership, never pixels.
            if(!due&&now<nextProbe&&input==lastProbeInput)return;
            lastProbeInput=input;
            nextProbe=now+1800;
            var previous=lastEdge;
            bool follow=pref.MenuFollowApp,checkWallpaper=pref.MenuDesktopOpacity<100;
            int epoch=sampleEpoch;
            double scale=screenScale;
            int barBottom=(int)Math.Round((Top+Height)*scale);
            sampling=true;
            ThreadPool.QueueUserWorkItem(delegate{
                var edge=new AppTint.Edge();
                Color? result=null;
                bool read=false;
                try{
                    if(AppTint.Current(window,pid)){
                        edge=AppTint.TopEdge(scale,barBottom);
                        read=edge.Window!=IntPtr.Zero&&(edge.Desktop?checkWallpaper:follow);
                        if(read&&(due||!edge.Same(previous)))result=AppTint.Read(edge,scale,barBottom);
                    }
                }
                catch(System.ComponentModel.Win32Exception){}
                catch(ExternalException){}
                catch(ArgumentException){}
                if(Dispatcher.HasShutdownStarted)return;
                Dispatcher.BeginInvoke(DispatcherPriority.Background,(Action)delegate{
                    sampling=false;
                    if(disposing||epoch!=sampleEpoch||!IsVisible||MenuOpen||
                        !AppTint.Current(window,pid))return;
                    bool changed=!edge.Same(previous);
                    if(!due&&!changed)return;
                    if(changed){
                        lastEdge=edge;
                        tintSchedule.Reset();
                        tintSchedule.Due(now,frame,input);
                    }
                    bool wallpaper=edge.Window==IntPtr.Zero?desktop:edge.Desktop;
                    bool valid=edge.Window!=IntPtr.Zero&&(!read||result.HasValue);
                    bool settled=tintSchedule.Complete(now,valid);
                    if(settled||changed||wallpaper!=desktopSurface)
                        PaintMenu(wallpaper?null:result,false,wallpaper,wallpaper?result:null);
                });
            });
        }
    }
}
