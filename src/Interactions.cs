using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using System.Threading;
using Forms=System.Windows.Forms;

namespace TideDock{
    internal sealed partial class DockWindow {
        WindowPicker picker;
        int previewIndex=-1, dwellIndex=-1;
        double previewTime,dwellAt,nextStatus,nextBadges;
        Point previewOrigin,previewPathStart,previewLast;
        bool checkingBadges;
        Dictionary<string,int> appCounts=new Dictionary<string,int>();
        Dictionary<string,int> acknowledged=new Dictionary<string,int>();
        int BadgeFor(string key){
            int n,last;
            if(appCounts.TryGetValue(key,out n)&&(!acknowledged.TryGetValue(key,out last)||last!=n))return n;
            return notices==null?0:notices.Badge(key);
        }
        void Acknowledge(string key){
            int count;
            if(appCounts.TryGetValue(key,out count))acknowledged[key]=count;
            if(notices!=null)notices.Clear(key);
            peekUntil=0;shelf.InvalidateVisual();
        }
        void ReadCounts(){
            if((!p.Badges&&!p.PeekAlerts)||checkingBadges||Now<nextBadges||!taken)return;
            checkingBadges=true;nextBadges=Now+(IsVisible?4400:8900);
            ThreadPool.QueueUserWorkItem(delegate{
                Dictionary<string,int> data=null;
                try{data=TaskbarBadges.Read();}catch{}
                if(exiting)return;
                Dispatcher.BeginInvoke((Action)delegate{
                    checkingBadges=false;if(exiting||data==null||(!p.Badges&&!p.PeekAlerts))return;
                    foreach(string key in acknowledged.Keys.ToArray()){
                        int a;
                        if(!data.TryGetValue(key,out a)||a!=acknowledged[key])acknowledged.Remove(key);
                    }
                    var prior=appCounts;
                    appCounts=data;
                    IntPtr fg=Tasks.Foreground();
                    foreach(var kv in data){
                        int old;
                        if(catalog.Items.Any(i=>i.Key==kv.Key&&i.Windows.Any(t=>t.Handle==fg)))acknowledged[kv.Key]=kv.Value;
                        else if(!prior.TryGetValue(kv.Key,out old)||kv.Value>old)Arrived(kv.Key);
                    }
                    if(prior.Count!=0||data.Count!=0)shelf.InvalidateVisual();
                });
            });
        }
        bool creatingPicker,previewQueued,animating;
        int previewEpoch;
        void ClosePicker(){
            previewEpoch++;previewQueued=false;
            var w=picker;picker=null;previewIndex=-1;dwellIndex=-1;
            if(w!=null){shelf.NoLabel=false;shelf.InvalidateVisual();try{w.Close();}catch(InvalidOperationException ex){Program.Error(ex);}}
        }
        void ChooseWindow(string key,IntPtr target,bool search){
            ClosePicker();Dismiss(false);
            if(!Native.IsWindow(target))return;
            if(key=="#settings"){Settings();return;}
            Acknowledge(key);
            Tasks.Activate(target,false);
            if(search){
                var t=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(135)};
                int retry=0;
                t.Tick+=delegate{
                    if(Tasks.Foreground()==target){
                        t.Stop();
                        try{Forms.SendKeys.SendWait("^+a");}catch{}
                    }else if(++retry>=5)t.Stop();
                };t.Start();
            }
        }
        [DllImport("user32.dll",SetLastError=true)] static extern bool PostMessage(IntPtr h,uint m,IntPtr w,IntPtr l);
        double nextClose;
        internal static bool RequestWindowClose(TaskItem task){
            uint pid;
            return task!=null&&task.ProcessId!=0&&Native.GetWindowThreadProcessId(task.Handle,out pid)!=0&&
                pid==task.ProcessId&&PostMessage(task.Handle,0x0010,IntPtr.Zero,IntPtr.Zero); // WM_CLOSE, never terminate
        }
        void CloseFromPreview(WindowPicker source,List<TaskItem> windows,IntPtr target){
            if(picker!=source||Now<nextClose)return;
            var task=windows.FirstOrDefault(t=>t.Handle==target);
            if(!RequestWindowClose(task)){
                if(Native.IsWindow(target)&&tray!=null)
                    tray.ShowBalloonTip(2600,"TideDock",Ui.T("无法关闭此窗口，请在应用内关闭。",
                        "TideDock couldn't close this window. Close it in the app."),Forms.ToolTipIcon.Warning);
                ClosePicker();lastScan=-10000;return;
            }
            nextClose=Now+330;
            if(windows.Count==1)ClosePicker();
            var refresh=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(175)};
            refresh.Tick+=delegate{
                refresh.Stop();if(exiting||busy||pressed>=0||fileDrag)return;
                if(picker==source&&Native.IsWindow(target)&&Tasks.Foreground()!=target&&
                   !windows.Any(t=>t.Handle==Tasks.Foreground()))ClosePicker();
                Refresh();
            };refresh.Start();
        }
        void ShowPicker(int index,List<TaskItem> windows,Point? pointer=null){
            if(creatingPicker||exiting||windows.Count==0||index<0||index>=catalog.Items.Count)return;
            if(animating){
                if(previewQueued)return;
                int epoch=previewEpoch;
                previewQueued=true;
                Dispatcher.BeginInvoke(DispatcherPriority.Input,(Action)delegate{
                    if(epoch!=previewEpoch)return;
                    previewQueued=false;
                    if(!IsVisible||!p.Previews||startOpen||busy||pressed>=0||fileDrag||visibleByKey||selected>=0||
                       exiting||index>=catalog.Items.Count||dwellIndex!=index||shelf.Peek>=0)return;
                    Point pt=CursorPoint();
                    if(pt.Y<0||pt.Y>=shelf.HitHeight||shelf.InStatusColumn(pt.X)||shelf.Closest(pt.X)!=index||
                       pt.X<shelf.LeftEdge-7||pt.X>shelf.LeftEdge+shelf.Total+7)return;
                    ShowPicker(index,catalog.Items[index].Windows,pt);
                });
                return;
            }
            IntPtr activeWindow=windows[0].Handle;
            windows=windowOrder.Ordered(windows);
            if(picker!=null&&previewIndex==index&&picker.UpdateTitles(windows)){previewTime=Now;return;}
            // Preserve the original hover position across a live window-list refresh.
            bool refreshing=picker!=null&&previewIndex==index&&!pointer.HasValue;
            Point origin=pointer??(refreshing?previewOrigin:CursorPoint());
            ClosePicker();
            string key=catalog.Items[index].Key;
            Action search=null;
            if(key=="chrome")search=delegate{ChooseWindow(key,activeWindow,true);};
            double y=baseY-(shelf.Compact?54:Math.Min(205,p.Size*(p.Magnify?p.Zoom:1)+33));
            int generation=previewEpoch;
            WindowPicker w=null;
            creatingPicker=true;
            try{
                w=new WindowPicker(windows,catalog.Items[index].DisplayName,shelf.Center(index),y,p.Dark,
                    delegate(IntPtr target){ChooseWindow(key,target,false);},search,hwnd,catalog.Items[index].Icon,p.TitlesBelow,p.Accent);
                w.RequestClose=delegate(IntPtr target){CloseFromPreview(w,windows,target);};
                // Show may pump nested WPF messages. Only publish a fully created HWND.
                w.Show();
                if(generation!=previewEpoch||exiting||!w.IsVisible){w.Close();return;}
                picker=w;previewIndex=index;previewTime=Now;
                previewOrigin=origin;
                if(!refreshing)previewPathStart=previewLast=origin;
                shelf.NoLabel=true;shelf.InvalidateVisual();
            }catch(Exception ex){
                Program.Error(ex);
                if(w!=null)try{w.Close();}catch{}
                shelf.NoLabel=false;dwellIndex=index;dwellAt=Now+1200;
            }finally{creatingPicker=false;}
        }
        void TrackPicker(Point pt,double now,bool over){
            if(!p.Previews||startOpen||busy||pressed>=0||fileDrag||shelf.Peek>=0){
                if(!p.Previews||startOpen)ClosePicker();
                return;
            }
            int idx=over?shelf.Closest(pt.X):-1;
            if(shelf.InStatusColumn(pt.X)||shelf.Progress<.95||selected>=0||visibleByKey)idx=-1;
            if(picker!=null){
                if(previewIndex<0||previewIndex>=catalog.Items.Count){ClosePicker();return;}
                bool inside=picker.ContainsPoint(pt.X,baseY-pt.Y);
                if(inside && p.WindowPeek)picker.TrackPeek(hwnd,pt.X-picker.Left,baseY-pt.Y-picker.Top,now);
                else picker.StopPeek();
                // Dock Y grows upwards. The magnified row still counts as "over"
                // long after a pointer has left the face of an icon. Protect the
                // whole path to the actual (possibly screen-clamped) card row.
                double bottom=baseY-picker.Top-picker.Height;
                // Moving down within the source icon starts a new route, but
                // keep magnification anchored to the original hover position.
                if(idx==previewIndex&&pt.Y<=previewPathStart.Y)previewPathStart=pt;
                double rise=pt.Y-previewPathStart.Y;
                double progress=Math.Min(1,Math.Max(0,rise/Math.Max(1,bottom-previewPathStart.Y)));
                double left=previewPathStart.X+(picker.Left-previewPathStart.X)*progress;
                double right=left+picker.Width*progress;
                bool toward=rise>=2&&pt.Y<=bottom+6&&pt.X>=left-24&&pt.X<=right+24;
                bool gap=pt.Y>=Math.Min(shelf.HitHeight-8,bottom-12)&&pt.Y<=bottom+6&&
                    pt.X>=picker.Left-10&&pt.X<=picker.Left+picker.Width+10;
                bool advancing=pt.Y>previewLast.Y;
                previewLast=pt;
                if(inside||gap||idx==previewIndex||(pt-previewPathStart).LengthSquared<36||
                   (toward&&advancing)){
                    previewTime=now;dwellIndex=-1;return;
                }
                // Ignore a few pixels of vertical drift on lateral sweeps, but
                // still allow pauses inside the route to a wide, offset picker.
                if((!over||toward||rise>=4)&&now-previewTime<420)return;
                ClosePicker();
            }
            if(idx!=dwellIndex){dwellIndex=idx;dwellAt=now;return;}
            if(idx<0||idx>=catalog.Items.Count||now-dwellAt<p.PreviewDelay)return;
            var entry=catalog.Items[idx];
            if(entry.Windows.Count>0){
                dwellAt=now;
                ShowPicker(idx,entry.Windows,pt);
            }
        }

        bool statusOpen;
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int value,int size);
        static bool IsPanelVisible(IntPtr h){
            int flags;
            return h!=IntPtr.Zero&&IsWindowVisible(h)&&(DwmGetWindowAttribute(h,14,out flags,4)!=0||flags==0);
        }
        // The pending interval covers the gap between Explorer closing one flyout
        // and the next one becoming visible. Only the latest request may invoke UIA.
        double pendingPanel, trayDeadline;
        volatile int panelRequest;
        IntPtr lastShellFocus, overflow;
        bool focusIsPanel;
        void CancelPanelRequest(){
            ++panelRequest; pendingPanel=trayDeadline=0;
        }
        int HoldForPanel(){
            CancelPanelRequest();
            ClosePicker();
            visibleByKey=false;selected=-1;block=until=0;waitAway=false;
            if(!p.MenuBar)shelf.HoldStatus(true);
            pendingPanel=Now+1150;checkAt=0;
            return panelRequest;
        }
        static IntPtr OverflowWindow(){
            var h=FindWindow("TopLevelWindowForOverflowXamlIsland",null);
            if(!IsPanelVisible(h))h=FindWindow("NotifyIconOverflowWindow",null);
            if(!IsPanelVisible(h))return IntPtr.Zero;
            uint pid,shell;
            return Native.GetWindowThreadProcessId(h,out pid)!=0&&
                Native.GetWindowThreadProcessId(FindWindow("Shell_TrayWnd",null),out shell)!=0&&pid==shell?h:IntPtr.Zero;
        }
        void AlignOverflow(){
            if(overflow==IntPtr.Zero||!p.ShowTray||!taken||(menuBar==null&&shelf.StatusRect.IsEmpty))return;
            Native.Box b;
            if(!Native.GetWindowRect(overflow,out b)||b.Right<=b.Left||b.Left<0||b.Left>=Width*dpi)return;
            int span=b.Right-b.Left, max=Native.GetSystemMetrics(0)-span;
            double center=menuBar!=null?menuBar.TrayX:StatusArea.TrayCenter(shelf.StatusRect);
            int x=Math.Max(0,Math.Min(max,(int)Math.Round(center*dpi-span*.5)));
            // Explorer can anchor to either the old tray (48 DIP) or the auto-hide
            // strip (1 px). Reserve the same clearance over the compact shelf.
            int bottom=(int)Math.Round((baseY-48)*dpi);
            int y=menuBar!=null?(int)Math.Round((menuBar.Top+menuBar.Height+4)*dpi):
                Math.Max(0,Math.Min(b.Top,bottom-(b.Bottom-b.Top)));
            if(x!=b.Left||y!=b.Top)
                Native.SetWindowPos(overflow,IntPtr.Zero,x,y,0,0,0x4015); // async, no resize/activation/Z order
        }
        bool SystemPanelVisible(IntPtr fg,double now){
            if(fg!=lastShellFocus){
                lastShellFocus=fg;focusIsPanel=false;
                uint pid;
                if(fg!=IntPtr.Zero&&Native.GetWindowThreadProcessId(fg,out pid)!=0){
                    string cls=Native.Class(fg);
                    try{using(var proc=Process.GetProcessById((int)pid)){
                        var n=proc.ProcessName;
                        focusIsPanel=n=="ShellExperienceHost"||n=="ShellHost"||
                            cls=="ControlCenterWindow"||
                            (n=="explorer"&&(cls=="Windows.UI.Core.CoreWindow"||cls=="XamlExplorerHostIslandWindow"));
                    }}catch{}
                }
            }
            overflow=OverflowWindow();
            bool opened=(focusIsPanel&&IsPanelVisible(fg))||overflow!=IntPtr.Zero;
            if(opened)pendingPanel=Math.Min(pendingPanel,now+180);
            return opened||now<pendingPanel;
        }
        [DllImport("user32.dll")]static extern void keybd_event(byte code,byte scan,uint flags,UIntPtr extra);
        void ShellKeys(byte key){
            HoldForPanel();
            keybd_event(0x5B,0,0,UIntPtr.Zero);
            try{keybd_event(key,0,0,UIntPtr.Zero);keybd_event(key,0,2,UIntPtr.Zero);}
            finally{keybd_event(0x5B,0,2,UIntPtr.Zero);}
        }
        void StatusClick(int which){
            if(which==0)ShowTray();
            if(which==1)ShellKeys(0x41);
            if(which==2)ShellKeys(0x4E);
            if(which==MenuSignals.Search)ShellKeys(0x53);
            if(which==4)ShellKeys(0x44);
        }
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string cls,string title);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        void ShowTray(){
            if(Now<trayDeadline)return;
            int token=HoldForPanel();
            double deadline=trayDeadline=pendingPanel;
            Thread worker=new Thread(new ThreadStart(delegate{
                bool ok=TrayAccess.InvokeOverflow(delegate{return token==panelRequest&&Now<deadline;});
                if(token!=panelRequest||Dispatcher.HasShutdownStarted)return;
                Dispatcher.BeginInvoke((Action)delegate{
                    if(token!=panelRequest||exiting)return;
                    trayDeadline=0;checkAt=0;
                    if(!ok&&OverflowWindow()==IntPtr.Zero&&tray!=null)
                tray.ShowBalloonTip(2600,"TideDock",Ui.T("Windows 暂时没有提供隐藏图标菜单。",
                    "The Windows hidden icons menu is currently unavailable."),Forms.ToolTipIcon.Info);
                });
            }));
            worker.IsBackground=true;worker.SetApartmentState(ApartmentState.STA);worker.Start();
        }
    }
}
