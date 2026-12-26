using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Diagnostics;

[assembly: AssemblyTitle("TideDock")]
[assembly: AssemblyProduct("TideDock")]
[assembly: AssemblyDescription("潮汐程序坞")]
[assembly: AssemblyVersion("1.9.0.0")]

namespace TideDock {
    static class Native {
        [DllImport("wtsapi32.dll")] public static extern bool WTSRegisterSessionNotification(IntPtr hwnd,uint flags);
        [DllImport("wtsapi32.dll")] public static extern bool WTSUnRegisterSessionNotification(IntPtr hwnd);
        [StructLayout(LayoutKind.Sequential)] public struct XY {public int X,Y;}
        [StructLayout(LayoutKind.Sequential)] public struct Box {public int Left,Top,Right,Bottom;}
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out XY pos);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h,out Box b);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h,out uint id);
        static uint lastPid;
        static bool wasStart;
        public static bool IsStart(IntPtr fg){
            uint id;
            if(fg==IntPtr.Zero||GetWindowThreadProcessId(fg,out id)==0)return false;
            if(id!=lastPid){
                lastPid=id;wasStart=false;
                try{using(var process=Process.GetProcessById((int)id)){
                    var n=process.ProcessName;
                    wasStart=n=="StartMenuExperienceHost"||n=="SearchHost";
                }}catch{}
            }
            return wasStart;
        }
        [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll")] public static extern int GetSystemMetrics(int id);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h,int n);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h,int n,int value);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h,int id);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern int GetClassName(IntPtr hwnd,StringBuilder s,int cap);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hwnd,IntPtr z,int x,int y,int w,int h,uint flags);
        [DllImport("user32.dll")] public static extern IntPtr CreatePopupMenu();
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern bool AppendMenu(IntPtr menu,uint flag,UIntPtr id,string label);
        [DllImport("user32.dll")] public static extern uint TrackPopupMenuEx(IntPtr menu,uint flags,int x,int y,IntPtr hwnd,IntPtr rect);
        [DllImport("user32.dll")] public static extern bool DestroyMenu(IntPtr menu);
        public static string Class(IntPtr h){var s=new StringBuilder(192); GetClassName(h,s,s.Capacity);return s.ToString();}
        public static bool FullScreen(IntPtr h){
            Box b;
            if(h==IntPtr.Zero||!GetWindowRect(h,out b)||b.Left>0||b.Top>0||b.Right<GetSystemMetrics(0)||b.Bottom<GetSystemMetrics(1))return false;
            string cls=Class(h);
            if(cls=="Progman"||cls=="WorkerW"||cls=="Shell_TrayWnd"||cls=="Windows.UI.Core.CoreWindow"||cls=="Windows.UI.Composition.DesktopWindowContentBridge")return false;
            if(IsZoomed(h)&&(GetWindowLong(h,-16)&0xc00000)!=0)return false;
            return true;
        }
    }
    static class Program {
        const string name=@"Local\TideDock.v1.";
        public static EventWaitHandle ExitEvent,SettingsEvent,RevealEvent;
        public static void Error(Exception e) {
            try{
                var f=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TideDock");Directory.CreateDirectory(f);
                File.AppendAllText(Path.Combine(f,"errors.log"),DateTime.Now+" "+e+Environment.NewLine);
            }catch{}
        }
        [STAThread] public static void Main(string[] args){
            if(Taskbar.HandleArgs(args))return;
            if(args.Length==2&&args[0]=="--preview"){string file=Path.GetFullPath(args[1]);if(LocalPaths.IsLocal(file))Preview(file);return;}
            bool owned;
            using(var single=new Mutex(true,name+"Instance",out owned)){
                if(!owned){
                    string id=args.Contains("--restore")||args.Contains("--exit")?"Exit":args.Contains("--show")?"Reveal":"Settings";
                    if(!args.Contains("--quiet"))for(int i=0;i<20;i++){
                        try{using(var e=EventWaitHandle.OpenExisting(name+id)){e.Set();break;}}catch(WaitHandleCannotBeOpenedException){Thread.Sleep(50);}
                    }
                    return;
                }
                if(args.Contains("--restore")||args.Contains("--exit")){Taskbar.Restore();return;}
                try{
                    ExitEvent=new EventWaitHandle(false,EventResetMode.AutoReset,name+"Exit");
                    SettingsEvent=new EventWaitHandle(false,EventResetMode.AutoReset,name+"Settings");
                    RevealEvent=new EventWaitHandle(false,EventResetMode.AutoReset,name+"Reveal");
                    var app=new Application(){ShutdownMode=ShutdownMode.OnExplicitShutdown};
                    var main=new DockWindow();
                    app.MainWindow=main;
                    app.DispatcherUnhandledException+=delegate(object o,DispatcherUnhandledExceptionEventArgs ev){
                        Error(ev.Exception);ev.Handled=true;main.Quit();
                    };
                    app.SessionEnding+=delegate{main.Quit();};
                    app.Exit+=delegate{main.Cleanup();};
                    main.Begin(args);
                    app.Run();
                }catch(Exception ex){Error(ex);Taskbar.Stop();MessageBox.Show(Ui.T("潮汐程序坞启动失败。","TideDock couldn't start.")+Environment.NewLine+ex.Message,"TideDock");}
                finally{Taskbar.Stop();single.ReleaseMutex();}
            }
        }
        static void Preview(string path){
            var p=Preferences.Read();
            Ui.Initialize(p);
            var c=new Catalog(p);c.Rebuild(Tasks.Scan());
            var s=new Shelf(c);
            StatusArea.PreparePreview(p);
            double width=SystemParameters.PrimaryScreenWidth;
            s.Measure(new Size(width,242));s.Arrange(new Rect(0,0,width,242));s.Reset(width);
            int k=c.Items.FindIndex(x=>x.Key=="chatgpt");if(k<0)k=c.Items.Count/2;
            s.Step(1000,4000,true,0,k,true); s.UpdateLayout();
            var bmp=new RenderTargetBitmap((int)width*2,484,192,192,PixelFormats.Pbgra32);bmp.Render(s);
            var png=new PngBitmapEncoder();
            int w=(int)Math.Min(bmp.PixelWidth,Math.Ceiling(s.Total*2+72));
            png.Frames.Add(BitmapFrame.Create(new CroppedBitmap(bmp,new Int32Rect(Math.Max(0,Math.Min(bmp.PixelWidth-w,(int)Math.Round(s.LeftEdge*2)-36)),112,w,372))));
            using(var fs=File.Create(path))png.Save(fs);
        }
    }
}
