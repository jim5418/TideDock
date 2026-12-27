// Optional live Shell test. No application startup, taskbar takeover or preference writes.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using System.Windows.Interop;
namespace TideDock{
 internal sealed partial class DockWindow{
  DockWindow(Preferences sample):this(){p=sample;catalog.Pref=p;}
  void Smoke(){
    hwnd=new WindowInteropHelper(this).EnsureHandle();
    HwndSource.FromHwnd(hwnd).AddHook(Message);
    catalog.Rebuild(new List<TaskItem>());
    LayoutScreen();
    panel=Panel.CreateWithMenu(p,Configure,delegate{},true,ConfigureMenuBar);
    ((RadioButton)panel.FindName("NavMenu")).IsChecked=true;
    var top=(RadioButton)panel.FindName("StatusTop");
    var bottom=(RadioButton)panel.FindName("StatusBottom");
    int y=MenuWorkspace.Top();
    int expected=y+(int)Math.Round(dpi*p.MenuHeight);
    try{
       for(int i=0;i<2;i++){
         top.IsChecked=true;
         MenuWorkspace.UntilTop(expected);
         MenuWorkspace.Assert(menuBar!=null&&shelf.StatusRect.IsEmpty&&MenuWorkspace.Top()==expected,"top with no status at bottom");
         if(i==0){
            var height=(Slider)panel.FindName("MenuHeight");
            var reset=(Button)panel.FindName("ResetMenuHeight");
            height.Value=18;
            MenuWorkspace.UntilTop(y+(int)Math.Round(dpi*p.MenuHeight));
            MenuWorkspace.Assert(p.MenuHeight==18&&reset.IsEnabled&&MenuWorkspace.Top()==y+(int)Math.Round(dpi*18),
                "adjusting live menu height shrinks the reserved area");
            reset.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,reset));
            MenuWorkspace.UntilTop(y+(int)Math.Round(dpi*p.MenuHeight));
            MenuWorkspace.Assert(p.MenuHeight==Preferences.DefaultMenuHeight&&height.Value==p.MenuHeight&&
                !reset.IsEnabled&&MenuWorkspace.Top()==expected,"reset restores menu height and reserved area");
            MenuWorkspace.Maximized(expected);
         }
         var origin=menuBar.PointToScreen(new Point());
         MenuWorkspace.Assert(origin.Y==y&&Math.Abs(menuBar.Width-Width)<1,"top aligned");
         var menu=(MenuItem)menuBar.bar.FindName("SystemMenu");
         menu.IsSubmenuOpen=true;
         MenuWorkspace.Wait(100);
         MenuWorkspace.Assert(menu.IsSubmenuOpen,"popup open");
         menu.IsSubmenuOpen=false;
         if(i==0){
            var action=(MenuItem)menu.Items[2];
            action.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent,action));
         }else{bottom.IsChecked=true;}
         MenuWorkspace.UntilTop(y);
         MenuWorkspace.Assert(menuBar==null&&!p.MenuBar&&!shelf.StatusRect.IsEmpty&&bottom.IsChecked==true&&top.IsChecked==false&&MenuWorkspace.Top()==y,"return to bottom in sync");
       }
       top.IsChecked=true;MenuWorkspace.UntilTop(expected);
       MenuWorkspace.Assert(MenuWorkspace.Top()==expected&&menuBar!=null,"top on");
       foreach(int mode in new[]{1,2,0,1,3}){
            ((RadioButton)panel.FindName("MenuAutoHide"+mode)).IsChecked=true;
            int topY=mode==1||mode==2?y:expected;
            MenuWorkspace.UntilTop(topY);
            MenuWorkspace.Assert(p.MenuAutoHide==mode&&menuBar!=null&&MenuWorkspace.Top()==topY,
                "switching menu policy adjusts the work area once, mode "+mode);
            if(mode==1){
                var windows=new List<TaskItem>();
                var cursor=new Point(80,140);
                menuBar.Observe(IntPtr.Zero,windows,false,false,false,false,cursor,100);
                MenuWorkspace.Assert(!menuBar.IsVisible,"overlay hides on application focus");
                menuBar.Observe(IntPtr.Zero,windows,true,false,false,false,cursor,200);
                MenuWorkspace.Assert(menuBar.IsVisible&&MenuWorkspace.Top()==y,"desktop overlay does not move app windows");
            }
       }
    }finally{
       saveAfter=0;
       if(panel!=null)panel.Close();
       Cleanup();MenuWorkspace.UntilTop(y);
       MenuWorkspace.Assert(MenuWorkspace.Top()==y,"cleanup restores work area");
    }
  }
  internal static void TestBar(){var w=new DockWindow(new Preferences{Manage=false});w.Smoke();}
 }
 class MenuWorkspace{
  [DllImport("user32")]static extern bool SystemParametersInfo(int a,int b,out Native.Box box,int d);
  internal static int Top(){Native.Box b; SystemParametersInfo(48,0,out b,0);return b.Top;}
  internal static void Assert(bool value,string name){if(!value)throw new Exception(name);Console.WriteLine("PASS "+name);}
  internal static void UntilTop(int expected){
   for(int i=0;i<40;i++){
    Wait(50);
    if(Top()==expected&&i>=2)break;
   }
   Console.WriteLine("work area top {0} / expected {1}",Top(),expected);
  }
  internal static void Wait(int ms){
   var f=new DispatcherFrame();
   var t=new DispatcherTimer(){Interval=TimeSpan.FromMilliseconds(ms)};
   t.Tick+=delegate{t.Stop();f.Continue=false;}; t.Start();Dispatcher.PushFrame(f);
  }
  [DllImport("dwmapi")]static extern int DwmGetWindowAttribute(IntPtr hwnd,int attribute,out Native.Box box,int size);
  internal static void Maximized(int y){
   var probe=new Window{Top=120,Left=120,Width=380,Height=200,ShowInTaskbar=false,Opacity=0,ShowActivated=false};
   try{
    probe.Show();
    var h=new WindowInteropHelper(probe).Handle;
    Native.SetWindowLong(h,-20,Native.GetWindowLong(h,-20)|0x20);
    probe.WindowState=WindowState.Maximized;Wait(150);
    Native.Box rect;
    int hr=DwmGetWindowAttribute(h,9,out rect,16);
    Console.WriteLine("maximized top {0} / expected {1}, hr {2}",rect.Top,y,hr);
    Assert(hr==0&&Math.Abs(rect.Top-y)<=2,"maximized frame avoids the menu bar");
   }finally{probe.Close();}
  }
  [STAThread]static int Main(string[] args){
     var app=new Application(){ShutdownMode=ShutdownMode.OnExplicitShutdown};
     try{DockWindow.TestBar();return 0;}catch(Exception e){Console.WriteLine(e);return 1;}finally{app.Shutdown();}
  }
 }
}
