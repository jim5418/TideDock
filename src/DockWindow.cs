using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;

namespace TideDock {
    internal sealed partial class DockWindow:Window {
        readonly Stopwatch clock=Stopwatch.StartNew();
        readonly Preferences p=Preferences.Read();
        readonly Catalog catalog;
        readonly WindowOrder windowOrder = new WindowOrder();
        List<TaskItem> layoutWindows = new List<TaskItem>();
        bool clearBelow;
        readonly Shelf shelf;
        Attention notices;
        string peekKey;
        double peekUntil;
        bool redrawNotices;
        readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Input);
        Forms.NotifyIcon tray;
        Forms.ToolStripItem traySettings,trayReveal,trayQuit;
        Drawing.Icon trayIcon;
        Window panel;
        WindowState panelRestoreState;
        IntPtr hwnd,previous,lastContext;
        double scanAfter;
        bool retracting;
        double dpi,baseY,until,block,lastTime,edgeSince=-1,leaveAt=-1000,lastScan,checkAt;
        double Now {get{return clock.Elapsed.TotalMilliseconds;}}
        int selected=-1,pressed=-1,wheel;
        Point anchor,down,motionPoint;
        double lastActivity, saveAfter;
        bool visibleByKey,hotkey,exiting,cleaned,rendering,busy,taken,fullscreen,waitAway,desktop,startOpen;
        double lastWheel;
        public DockWindow(){
            WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;
            AllowsTransparency=true;Background=Brushes.Transparent;ShowActivated=false;
            Topmost=true;Title="TideDock";Width=SystemParameters.PrimaryScreenWidth;Height=242;
            Left=0;Top=SystemParameters.PrimaryScreenHeight-Height;
            catalog=new Catalog(p);shelf=new Shelf(catalog);
            Content=shelf;AllowDrop=true;
            PreviewKeyDown+=OnKey;
            Deactivated+=delegate{if(visibleByKey&&!busy)Dismiss(false);};
            MouseLeftButtonDown+=Press;MouseLeftButtonUp+=Release;
            shelf.LostMouseCapture+=delegate{if(pressed>=0)EndDrag();};
            MouseRightButtonUp+=delegate{if(shelf.StatusAt(CursorPoint())>=0)ShowTray();else Menu();};
            MouseDown+=delegate(object sender,MouseButtonEventArgs ev){
                if(ev.ChangedButton==MouseButton.Middle&&shelf.Selected>=0&&!shelf.InStatusColumn(CursorPoint().X))Open(shelf.Selected,true);
            };
            DragEnter+=OnDrag;DragOver+=OnDrag;DragLeave+=delegate{EndFileDrag();};Drop+=OnDrop;
            Closing+=delegate { Cleanup();if(!exiting)Application.Current.Shutdown(); };
        }
        public void Begin(string[] args) {
            Ui.Initialize(p);
            LoginStartup.OnLaunch(p,args);
            hwnd=new WindowInteropHelper(this).EnsureHandle();
            Native.SetWindowLong(hwnd,-20,(Native.GetWindowLong(hwnd,-20)|0x80)&~0x40000);
            HwndSource.FromHwnd(hwnd).AddHook(Message);
            Native.WTSRegisterSessionNotification(hwnd,0);
            hotkey=Native.RegisterHotKey(hwnd,1,0x4003,0x20);
            Native.RegisterHotKey(hwnd,2,0x4003,0x7B);
            trayIcon=Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);
            tray=new Forms.NotifyIcon{Icon=trayIcon};
            var menu=new Forms.ContextMenuStrip(){ShowImageMargin=false,Font=new Drawing.Font("Microsoft YaHei UI",10)};
            traySettings=menu.Items.Add("",null,delegate{Settings();});
            trayReveal=menu.Items.Add("",null,delegate{Reveal();});
            menu.Items.Add(new Forms.ToolStripSeparator());
            trayQuit=menu.Items.Add("",null,delegate{Quit();});
            tray.ContextMenuStrip=menu;
            RefreshLanguage();
            tray.Visible=true;
            tray.MouseClick+=delegate(object o,Forms.MouseEventArgs e){if(e.Button==Forms.MouseButtons.Left)Settings();};
            notices=new Attention(hwnd);
            shelf.Badge=BadgeFor;
            notices.Arrived+=Arrived;
            Refresh();
            if(!p.Manage)Taskbar.Restore();
            Configure();
            lastScan=Now;
            lastActivity=Now;motionPoint=CursorPoint();
            timer.Interval=TimeSpan.FromMilliseconds(30);
            timer.Tick+=Tick;timer.Start();
            if(args.Contains("--settings"))Dispatcher.BeginInvoke((Action)Settings);
            if(args.Contains("--show"))Dispatcher.BeginInvoke((Action)Reveal);
            UpdateFrame();
        }
        private void RefreshLanguage(){
            Title=Ui.T("TideDock · 程序坞","TideDock · Dock");
            if(tray!=null){
                tray.Text=Ui.T("TideDock  ·  潮汐程序坞","TideDock");
                traySettings.Text=Ui.T("程序坞设置…","Dock Settings…");
                trayReveal.Text=Ui.T("显示程序坞","Show Dock");
                trayQuit.Text=Ui.T("退出并恢复 Windows 任务栏","Quit and Restore Windows Taskbar");
            }
            if(catalog.Items.Count>0){
                ClosePicker();
                catalog.Rebuild();
                shelf.RefreshLabels();
            }
        }
        void LayoutScreen() {
            if(pressed>=0)EndDrag();
            ClosePicker();
            var src=HwndSource.FromHwnd(hwnd);
            dpi=src.CompositionTarget.TransformToDevice.M11;
            Width=Native.GetSystemMetrics(0)/dpi;
            Left=0;
            AlignDock();
            ConfigureMenuBar();
            shelf.Reset(Width);
        }
        void AlignDock(){
            baseY=DockSpace.Bottom(Native.GetSystemMetrics(1)/dpi,SystemParameters.WorkArea.Bottom,taken,fullscreen);
            Top=baseY-Height;
        }
        void Configure(){
            if(p.Manage!=taken){
                if(p.Manage){
                    taken=Taskbar.Start();
                    if(!taken) {
                        p.Manage=false;
                        tray.ShowBalloonTip(4000,"TideDock",Ui.T("Windows 任务栏保持原设置。程序坞已切换为并存模式。",
                            "TideDock will run alongside the Windows taskbar. Your taskbar settings have not changed."),Forms.ToolTipIcon.Info);
                    }
                }else{Taskbar.Stop();taken=false;}
            }
            LayoutScreen();
        }
        void TrackSettingsWindow(){
            if(exiting||cleaned)return;
            if(pressed>=0)EndDrag();
            ClosePicker();
            selected=-1;shelf.Peek=-1;
            if(panel==null)catalog.SettingsWindow=null;
            else{
                var handle=new WindowInteropHelper(panel).Handle;
                uint pid;
                Native.GetWindowThreadProcessId(handle,out pid);
                catalog.SettingsWindow=new TaskItem{
                    Handle=handle,ProcessId=pid,Key="#settings",Title=panel.Title,
                    Name=Ui.T("程序坞设置","Dock Settings"),Path=System.Reflection.Assembly.GetExecutingAssembly().Location
                };
            }
            catalog.Rebuild();
            shelf.Reset(Width);
            checkAt=0;
        }
        void Settings(){
            if(exiting)return;
            ClosePicker();
            if(panel==null){
                panel=Panel.CreateWithMenu(p,delegate{
                    EndDrag();ClosePicker();selected=-1;wheel=0;
                    shelf.Peek=-1;peekKey=null;peekUntil=0;
                    if(!p.Badges&&!p.PeekAlerts){appCounts.Clear();acknowledged.Clear();}
                    catalog.Rebuild();
                    Configure();saveAfter=Now+230;
                    until=Now+1200;checkAt=0;block=0;waitAway=false;
                },Quit,hotkey,delegate{ConfigureMenuBar();saveAfter=Now+230;},SwitchLanguage);
                panelRestoreState=WindowState.Normal;
                panel.StateChanged+=delegate{
                    if(panel!=null&&panel.WindowState!=WindowState.Minimized)panelRestoreState=panel.WindowState;
                };
                panel.Closed+=delegate{panel=null;TrackSettingsWindow();until=0;FlushChanges();};
                panel.Show();
                if(panel==null)return;
                TrackSettingsWindow();
            }
            if(!panel.IsVisible)panel.Show();
            if(panel.WindowState==WindowState.Minimized)panel.WindowState=panelRestoreState;
            panel.Activate();
            until=Now+1500;
        }
        void FlushChanges(){
            if(saveAfter<=0)return;
            saveAfter=0;
            try{p.Save();}
            catch(Exception ex){
                Program.Error(ex);
                MessageBox.Show(Ui.T("无法保存偏好。当前会话的修改仍然有效。",
                    "TideDock couldn't save your settings. Your changes will last until you quit."),"TideDock",MessageBoxButton.OK,MessageBoxImage.Warning);
            }
        }
        void Arrived(string key){
            redrawNotices=true;
            if(p.PeekAlerts&&!desktop&&!startOpen&&!visibleByKey&&p.Hide&&(!IsVisible||shelf.Peek>=0)
                &&!Native.FullScreen(Tasks.Foreground())){
                peekKey=key;peekUntil=Now+1750;
            }
        }
        void Refresh(){
            var old=catalog.Items;
            var windows=Tasks.Scan();
            layoutWindows=windows;
            windowOrder.Observe(windows);
            catalog.Rebuild(windows,previewIndex);lastScan=Now;scanAfter=0;
            if(notices!=null&&(p.Badges||p.PeekAlerts)){
                IntPtr fg=Tasks.Foreground();
                notices.Update(windows,fg);
                var active=windows.FirstOrDefault(w=>w.Handle==fg);
                if(active!=null&&appCounts.ContainsKey(active.Key))acknowledged[active.Key]=appCounts[active.Key];
            }
            if(IsVisible)shelf.InvalidateVisual();
            if(old!=catalog.Items&&!old.Select(x=>x.Key).SequenceEqual(catalog.Items.Select(x=>x.Key))){
                ClosePicker();selected=-1; shelf.Reset(Width);
            } else if(picker!=null&&previewIndex>=0&&previewIndex<catalog.Items.Count){
                var windowsForPreview=catalog.Items[previewIndex].Windows;
                if(windowsForPreview.Count==0)ClosePicker();
                else if(!picker.UpdateTitles(windowOrder.Ordered(windowsForPreview)))ShowPicker(previewIndex,windowsForPreview);
            }
        }
        void Tick(object sender,EventArgs args){
            if(exiting||creatingPicker||animating)return;
            if(Program.ExitEvent.WaitOne(0)){Quit();return;}
            if(saveAfter>0&&Now>=saveAfter)FlushChanges();
            if(taken&&!Taskbar.KeepHidden()){taken=p.Manage=false;LayoutScreen();}
            if(busy)return;
            if(Program.SettingsEvent.WaitOne(0))Settings();
            if(Program.RevealEvent.WaitOne(0))Reveal();
            ReadCounts();
            if(IsVisible&&!shelf.StatusRect.IsEmpty&&Now>=nextStatus){nextStatus=Now+2600;shelf.InvalidateVisual();}
            if(redrawNotices&&IsVisible){shelf.InvalidateVisual();redrawNotices=false;}
            bool due=Now-lastScan>(IsVisible?1800:4300)||(scanAfter>0&&Now>=scanAfter);
            if(due&&pressed<0&&!fileDrag&&(!rendering||Now-lastActivity>300)&&!visibleByKey&&selected<0)Refresh();
            if(!rendering||Now-lastTime>=58)UpdateFrame();
            int pace=rendering||(menuBar!=null&&menuBar.PendingReveal)||(edgeSince>=0&&!IsVisible)||picker!=null&&Now-lastActivity<400?30:(Now-lastActivity>1800?90:48);
            if(timer.Interval.TotalMilliseconds!=pace)timer.Interval=TimeSpan.FromMilliseconds(pace);
        }
        void Animate(object sender,EventArgs args){
            if(busy||exiting||creatingPicker||animating)return;
            animating=true;
            try{UpdateFrame();}finally{animating=false;}
        }
        void Frames(bool yes) {
            if(yes==rendering)return;
            rendering=yes;
            if(yes)CompositionTarget.Rendering+=Animate;
            else CompositionTarget.Rendering-=Animate;
        }
        Point CursorPoint(){
            Native.XY pt;
            if(!Native.GetCursorPos(out pt))return new Point(-1,-1);
            return new Point(pt.X/dpi,baseY-pt.Y/dpi);
        }
        void UpdateFrame(){UpdateFrame(CursorPoint(),Now);}
        void ChangeContext(IntPtr fg,bool next,bool full,ref Point pt,double now){
            bool switched=fg!=lastContext;
            lastContext=fg;
            if(switched){
                // A newly opened app should not wait for the idle catalog scan.
                bool unknown=!next&&(catalog.SettingsWindow==null||catalog.SettingsWindow.Handle!=fg)
                    &&!layoutWindows.Any(w=>w.Handle==fg);
                scanAfter=unknown?now+160:0;
            }
            if(full==fullscreen&&!(full&&switched))return;
            if(full!=fullscreen){
                double bottom=baseY;
                fullscreen=full;
                AlignDock();
                pt.Y+=baseY-bottom;
            }
            if(pressed<0&&!visibleByKey){
                ClosePicker();
                edgeSince=-1;leaveAt=-1000;until=0;selected=-1;
                retracting=full&&IsVisible;
                block=full?now+120:0;
                waitAway=full&&pt.Y>=0&&pt.Y<=2;
                motionPoint=pt;
            }
            peekKey=null;peekUntil=0;
        }
        void UpdateFrame(Point pt,double now){
            double dt=Math.Max(.01,Math.Min(45,now-lastTime));lastTime=now;
            if(now>=checkAt) {
                checkAt=now+90;
                IntPtr fg=Tasks.Foreground();
                statusOpen=SystemPanelVisible(fg,now);
                bool menuActive=(statusOpen&&menuBar==null)||(fg==hwnd?startOpen:Native.IsStart(fg));
                if(menuActive!=startOpen&&pressed<0){
                    ClosePicker();
                    startOpen=menuActive;shelf.Compact=startOpen;shelf.Reset(Width);
                    if(startOpen){
                        block=0;waitAway=false;until=0;
                        Native.SetWindowPos(hwnd,new IntPtr(-1),0,0,0,0,0x13);
                    }else{leaveAt=-1000;}
                }
                if(statusOpen)AlignOverflow();
                string surface=fg==IntPtr.Zero?"":Native.Class(fg);
                bool hold=fg==hwnd||menuActive||statusOpen||Fullscreen.Transient(surface);
                bool transient=hold||(menuBar!=null&&menuBar.OwnsFocus(fg));
                bool next=transient?desktop:Fullscreen.Desktop(surface);
                // Keep the application context while our own menus, keyboard
                // switcher and Windows flyouts temporarily own the foreground.
                if(!transient)ChangeContext(fg,next,!next&&Native.FullScreen(fg),ref pt,now);
                // Shell panels and keyboard navigation temporarily take focus.
                // Keep the last application until a real window or the desktop wins.
                if(p.ActiveMarker&&p.Indicators&&!transient){
                    string key=null;
                    if(!next)foreach(var task in layoutWindows){
                        if(task.Handle!=fg)continue;
                        uint pid;
                        if(Native.GetWindowThreadProcessId(fg,out pid)!=0&&pid==task.ProcessId)key=task.Key;
                        break;
                    }
                    if(catalog.SettingsWindow!=null&&catalog.SettingsWindow.Handle==fg)key="#settings";
                    shelf.SetActive(key);
                }
                if(menuBar!=null){
                    ObserveMenu(fg,next,hold,pt,now);
                    if(menuBar.PendingReveal)checkAt=now+30;
                }
                if(desktop!=next&&pressed<0){
                    desktop=next;
                    if(!visibleByKey&&!fullscreen){
                        until=0;leaveAt=-1000;edgeSince=-1;selected=-1;
                        if(!desktop&&!startOpen&&shelf.Progress<.12)block=now+170;
                        else{block=0;waitAway=false;}
                    }
                }
                if(!transient)clearBelow=!desktop&&!fullscreen&&p.DesktopRow&&p.Hide&&p.FreeSpace&&
                    DockSpace.Clear(fg,hwnd,layoutWindows,Width,baseY,dpi,shelf.BaseWidth,shelf.BaseHeight,catalog.SettingsWindow);
            }
            bool parked=startOpen||(!fullscreen&&(desktop?p.DesktopRow:!p.Hide||clearBelow));
            double range=Math.Min(Width*.5-16,Math.Max(Width*.25,shelf.BaseWidth*.5+55));
            double x=Math.Abs(pt.X-Width/2);
            bool edge=x<range&&pt.Y>=0&&pt.Y<=2;
            bool moved=(pt-motionPoint).Length>=2;
            if(!edge||moved)waitAway=false;
            if(moved||pressed>=0){lastActivity=now;motionPoint=pt;}
            bool win=(Native.GetAsyncKeyState(0x5B)&0x8000)!=0||(Native.GetAsyncKeyState(0x5C)&0x8000)!=0;
            if(!IsVisible||!fullscreen||visibleByKey||startOpen||fileDrag)retracting=false;
            bool blocked=!startOpen&&(now<block||win||waitAway||retracting||(fullscreen&&p.Quiet));
            if(edge&&!blocked){
                if(edgeSince<0)edgeSince=now;
            }else edgeSince=-1;
            bool over=shelf.Peek<0&&shelf.Progress>.12&&pt.X>=shelf.LeftEdge-7&&pt.X<=shelf.LeftEdge+shelf.Total+7&&pt.Y>=-2&&pt.Y<shelf.HitHeight;
            if(!blocked||picker!=null)TrackPicker(pt,now,over);
            if(pressed>=0){
                TrackReorder(pt);
                // Give WPF the pending mouse-up even after a long drag.
                if((Native.GetAsyncKeyState(1)&0x8000)!=0)releasedSince=-1;
                else if(releasedSince<0)releasedSince=now;
                else if(now-releasedSince>180)EndDrag();
            }
            if(visibleByKey&&over&&(pt-anchor).Length>6){visibleByKey=false;selected=-1;}
            if(!visibleByKey&&selected>=0&&((pt-anchor).Length>5||!over))selected=-1;
            if((over||edgeSince>=0&&now-edgeSince>=(fullscreen?105:32))&&!blocked)leaveAt=now;
            bool want=fileDrag||picker!=null||visibleByKey||pressed>=0||(!blocked&&(parked||now<until||now-leaveAt<=p.Delay));
            if(pressed>=0&&shelf.Peek>=0)want=false;
            if(want){peekUntil=0;peekKey=null;}
            int peek=-1;
            if(!want&&!fullscreen&&p.PeekAlerts&&peekKey!=null&&now<peekUntil&&notices!=null&&BadgeFor(peekKey)!=0)
                peek=catalog.Items.FindIndex(i=>i.Key==peekKey);
            if(peek>=0)want=true;
            if(want&&shelf.Peek!=peek){shelf.Peek=peek;shelf.InvalidateVisual();}

            if(want&&WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
            if(want&&!IsVisible){
                if(now-lastScan>4000&&peek<0&&notices!=null&&selected<0)Refresh();
                Show();UpdateLayout();
                Native.SetWindowPos(hwnd,new IntPtr(-1),0,0,0,0,0x13);
            }
            if(!want&&!IsVisible){Frames(false);return;}
            bool hover=over&&!shelf.InStatusColumn(pt.X)||selected>=0||pressed>=0;
            int selection=selected;
            if(picker!=null){hover=true;selection=previewIndex;}
            if(want&&!hover&&!over&&now<until&&panel==null){selection=catalog.Items.Count/2;hover=true;}
            if(shelf.Drag<0)shelf.HoldStatus(startOpen||over&&shelf.InStatusColumn(pt.X)&&selection<0);
            bool moving=shelf.Step(now,dt,want,pt.X,selection,hover,picker!=null?(double?)previewOrigin.X:null);
            if(!want&&shelf.Progress==0){Frames(false);shelf.Peek=-1;Hide();return;}
            Frames(moving||pressed>=0||(over&&hover&&now-lastActivity<250));
        }
        void Reveal(){
            if(pressed>=0)EndDrag();
            ClosePicker();
            if(visibleByKey){Dismiss(true);return;}
            previous=Tasks.Foreground();
            visibleByKey=true;waitAway=false;until=block=0;lastActivity=Now;
            Refresh();selected=Math.Max(0,catalog.Items.FindIndex(e=>e.Windows.Any(w=>w.Handle==previous)));
            anchor=CursorPoint();UpdateFrame();
            Native.SetForegroundWindow(hwnd);Activate();shelf.Focus();Keyboard.Focus(shelf);
        }
        void Dismiss(bool restore){
            ClosePicker();
            CancelPanelRequest();
            bool wasKey=visibleByKey;
            visibleByKey=false;selected=-1;until=0;leaveAt=-1000;block=Now+280;
            waitAway=true;edgeSince=-1;motionPoint=CursorPoint();
            if(wasKey&&restore&&previous!=hwnd&&Native.IsWindow(previous))Native.SetForegroundWindow(previous);
        }
        void MoveSelection(int delta){
            if(selected<0)selected=shelf.Closest(CursorPoint().X);
            selected=(selected+delta+catalog.Items.Count)%catalog.Items.Count;
            anchor=CursorPoint();Frames(true);
        }
        void OnKey(object sender,KeyEventArgs e){
            if(!visibleByKey)return;
            switch(e.Key){
                case Key.Home: selected=0; break;
                case Key.End: selected=catalog.Items.Count-1; break;
                case Key.Left:case Key.Up: MoveSelection(-1);break;
                case Key.Right:case Key.Down: MoveSelection(1);break;
                case Key.Enter:case Key.Space: Open(selected,(Keyboard.Modifiers&ModifierKeys.Shift)!=0);break;
                case Key.Escape: Dismiss(true);break;
                case Key.Apps: Menu();break;
                default:return;
            } e.Handled=true;
        }
        bool themePending;
        void RefreshTheme(){
            themePending=false;
            if(exiting||cleaned)return;
            if(menuBar!=null&&p.MenuFollowApp)menuBar.ResetSampling();
            if(!ShellColors.Refresh())return;
            ClosePicker();
            shelf.InvalidateVisual();
            if(menuBar!=null)menuBar.ApplyPreferences();
            if(panel!=null&&panel.Tag is Action)((Action)panel.Tag)();
        }
        IntPtr Message(IntPtr h,int m,IntPtr w,IntPtr l,ref bool handled) {
            if(notices!=null&&(p.Badges||p.PeekAlerts))notices.Message(m,w,l);
            if(m==0x200&&IsVisible&&!busy&&!exiting){
                lastActivity=Now;Frames(true);
            }
            if(m==0x21&&!visibleByKey){handled=true;return (IntPtr)3;}
            if(m==0x312){
                handled=true;
                if(w.ToInt32()==1)Reveal();else if(w.ToInt32()==2)Quit();
            }
            if((m==0x20A||m==0x20E)&&IsVisible&&!busy&&pressed<0&&p.Wheel&&shelf.Peek<0){
                int delta=(short)((w.ToInt64()>>16)&0xffff);
                if(p.ReverseWheel)delta=-delta;
                if(Now-lastWheel>250)wheel=0;
                lastActivity=lastWheel=Now;wheel+=m==0x20A?-delta:delta;
                if(Math.Abs(wheel)>=100)ClosePicker();
                while(Math.Abs(wheel)>=100){int step=Math.Sign(wheel);MoveSelection(step);wheel-=step*120;}
                handled=true;
            }
            if(m==0x2B1 && (w.ToInt32()==7||w.ToInt32()==8)){
                Dismiss(false);lastActivity=Now;checkAt=0;
            }
            if(!themePending&&(m==0x31A||m==0x320||(m==0x1A&&w.ToInt64()!=47))){
                themePending=true;
                Dispatcher.BeginInvoke((Action)RefreshTheme);
            }
            if(m==0x7E||m==0x1A&&w.ToInt64()==47){
                Dispatcher.BeginInvoke((Action)delegate{if(!exiting)LayoutScreen();});
            }
            return IntPtr.Zero;
        }
        public void Cleanup(){
            if(cleaned)return;cleaned=true;
            CancelPanelRequest();timer.Stop();Frames(false);ClosePicker();RemoveMenuBar();Taskbar.Stop();
            FlushChanges();
            if(notices!=null)notices.Dispose();
            Native.WTSUnRegisterSessionNotification(hwnd);Native.UnregisterHotKey(hwnd,1); Native.UnregisterHotKey(hwnd,2);
            if(tray!=null){tray.Visible=false;tray.Dispose();}
            if(trayIcon!=null)trayIcon.Dispose();
        }
        public void Quit(){
            if(exiting)return;exiting=true;Cleanup();Application.Current.Shutdown();
        }
    }
}
