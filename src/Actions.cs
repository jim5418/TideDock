using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Input;
using Forms=System.Windows.Forms;

namespace TideDock {
    internal sealed partial class DockWindow {
        double releasedSince=-1;
        void TrackReorder(Point pt){
            if(pressed<0||shelf.Peek>=0)return;
            if(shelf.Drag<0){
                if(Math.Abs(pt.X-down.X)<=6||!catalog.SameSection(pressed,pressed))return;
                ClosePicker();
                selected=-1;visibleByKey=false;
                shelf.Drag=pressed;
            }
            int destination=shelf.Closest(pt.X);
            bool valid=pt.Y>=-2&&pt.Y<=shelf.HitHeight+8&&pt.X>=shelf.LeftEdge-7&&
                pt.X<=shelf.LeftEdge+shelf.Total+7&&!shelf.InStatusColumn(pt.X)&&
                catalog.SameSection(pressed,destination);
            shelf.DragX=pt.X;
            shelf.DropIndex=valid?destination:-1;
        }
        bool FinishReorder(Point pt){
            // A quick flick can finish between two animation frames.
            TrackReorder(pt);
            int from=pressed,to=shelf.DropIndex;
            bool dragged=shelf.Drag>=0;
            EndDrag();
            if(dragged&&catalog.MoveWithinSection(from,to)){
                // The slot count and separators are unchanged. Keep the current
                // magnification and let the normal frame loop settle in place.
                saveAfter=Now+120;
                shelf.InvalidateVisual();
                Frames(true);
            }
            return dragged;
        }
        int Choice(){
            if(shelf.Peek>=0&&shelf.Peek<catalog.Items.Count)return shelf.Peek;
            int idx=selected>=0?selected:shelf.Closest(CursorPoint().X);
            return Math.Min(catalog.Items.Count-1,idx);
        }
        void Press(object o,MouseButtonEventArgs e){
            if(busy)return;
            int status=shelf.StatusAt(CursorPoint());
            if(status>=0){e.Handled=true;StatusClick(status);return;}
            if(shelf.Peek<0&&shelf.InStatusColumn(CursorPoint().X))return;
            CancelPanelRequest();
            down=CursorPoint();pressed=Choice();releasedSince=-1;
            if(!Mouse.Capture(shelf))EndDrag();
            e.Handled=true;
        }
        void EndDrag(){
            pressed=-1;shelf.ClearDrag();
            if(Mouse.Captured==shelf)Mouse.Capture(null);
            shelf.InvalidateVisual();
        }
        void Release(object o,MouseButtonEventArgs e){
            if(pressed<0)return;
            int idx=pressed;
            Point pt=CursorPoint();
            if(!FinishReorder(pt)&&(pt-down).Length<12)Open(idx,(Keyboard.Modifiers&ModifierKeys.Shift)!=0);
            e.Handled=true;
        }
        void Updated(){
            ClosePicker();selected=-1;shelf.Reset(Width);until=Now+900;Frames(true);
        }
        bool fileDrag,canRecycle,dragAtBin;
        string[] dragFiles;
        bool AtBin(Point pt){
            if(shelf.Progress<.65||shelf.Peek>=0||shelf.InStatusColumn(pt.X)||pt.X<shelf.LeftEdge||
                pt.X>shelf.LeftEdge+shelf.Total||pt.Y<0||pt.Y>shelf.HitHeight)return false;
            int i=shelf.Closest(pt.X);
            return i>=0&&i<catalog.Items.Count&&catalog.Items[i].Key=="#bin";
        }
        void EndFileDrag(){
            if(!fileDrag)return;
            fileDrag=false;dragFiles=null;
            shelf.FileHint=null;shelf.InvalidateVisual();
        }
        void OnDrag(object sender,DragEventArgs e){
            e.Handled=true;e.Effects=DragDropEffects.None;
            if(!fileDrag){
                if(!e.Data.GetDataPresent(DataFormats.FileDrop))return;
                dragFiles=e.Data.GetData(DataFormats.FileDrop) as string[];
                if(dragFiles==null||dragFiles.Length==0)return;
                fileDrag=true;ClosePicker();selected=-1;visibleByKey=false;
                canRecycle=Recycle.CanMove(dragFiles);
            }
            Point pt=CursorPoint();
            bool bin=dragAtBin=AtBin(pt);
            bool canPin=!shelf.InStatusColumn(pt.X)&&shelf.Peek<0;
            string hint=null;
            if(bin){
                bool ok=canRecycle&&(e.AllowedEffects&DragDropEffects.Move)!=0;
                if(ok)e.Effects=DragDropEffects.Move;
                hint=ok?Ui.T("松开后确认移到回收站","Drop to confirm recycling"):
                    Ui.T("仅支持可回收的本机文件","Only recyclable local files");
            }else if(canPin){
                e.Effects=DragDropEffects.Link&e.AllowedEffects;
                hint=Ui.T("固定到程序坞","Pin to Dock");
            }
            if(hint!=shelf.FileHint){shelf.FileHint=hint;shelf.InvalidateVisual();}
            lastActivity=Now;Frames(true);
        }
        void OnDrop(object sender,DragEventArgs e){
            e.Handled=true;e.Effects=DragDropEffects.None;
            if(!fileDrag)return;
            var paths=dragFiles;
            Point pt=CursorPoint();
            bool bin=AtBin(pt);
            bool recycleIntent=dragAtBin;
            EndFileDrag();
            if(bin||recycleIntent){
                if(!bin||!recycleIntent||!canRecycle||(e.AllowedEffects&DragDropEffects.Move)==0)return;
                // Finish the source's OLE drag first. Explorer must not do its own deletion.
                Dispatcher.BeginInvoke((Action)delegate{
                    if(exiting)return;
                    busy=true;
                    try{Recycle.Move(hwnd,paths);}
                    finally{busy=false;lastScan=0;checkAt=0;}
                });
                return;
            }
            if(!shelf.InStatusColumn(pt.X)&&shelf.Peek<0&&(e.AllowedEffects&DragDropEffects.Link)!=0){
                e.Effects=DragDropEffects.Link;
                PinFiles(paths);
            }
        }
        void PinFiles(IEnumerable<string> files){
            foreach(string file in files){
                if(!LocalPaths.Available(file))continue;
                var pin=Pin.FromPath(file);
                if(!string.IsNullOrWhiteSpace(pin.Name))catalog.SetPin(pin,p.Pins.Count);
            }
            Updated();
        }
        void AddApp(){
            busy=true;
            try{
                var dlg=new Microsoft.Win32.OpenFileDialog{Title=Ui.T("固定到程序坞","Pin to Dock"),Multiselect=true,DereferenceLinks=false,
                    Filter=Ui.T("应用与快捷方式","Apps and Shortcuts")+"|*.exe;*.lnk;*.url|"+Ui.T("所有文件","All Files")+"|*.*"};
                if(dlg.ShowDialog()==true)PinFiles(dlg.FileNames);
            }finally{busy=false;}
        }
        void Open(int idx,bool force){
            if(idx<0||idx>=catalog.Items.Count)return;
            var icon=catalog.Items[idx];
            if(icon.Key=="#settings"){Dismiss(false);Settings();return;}
            var scanned=Tasks.Scan();
            windowOrder.Observe(scanned);
            var active=scanned.Where(t=>t.Key==icon.Key).ToList();
            if(!force&&active.Count>1){
                if(visibleByKey||!p.Previews)WindowList(idx,windowOrder.Ordered(active));
                else {
                    ShowPicker(idx,active);
                    shelf.Bounce(idx,Now);Frames(true);
                }
                return;
            }
            ClosePicker();
            Acknowledge(icon.Key);
            peekUntil=0;
            bool keyboard=visibleByKey;
            visibleByKey=false;selected=-1;
            shelf.Bounce(idx,Now);Frames(true);
            try{
                if(icon.Key=="#start"){
                    Dismiss(false);
                    Forms.SendKeys.SendWait("^{ESC}");return;
                }
                if(icon.Key=="#desktop"){
                    Dismiss(false);
                    if(startOpen)Native.SetForegroundWindow(hwnd);
                    dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
                    try{shell.ToggleDesktop();}
                    finally{System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);}
                    checkAt=0;
                    return;
                }
                if(!force&&active.Count>0){
                    Tasks.Activate(active[0].Handle,!keyboard);
                }else{
                    string target=icon.Pin.Path;
                    if(LocalPaths.IsShellItem(target))
                        Process.Start(new ProcessStartInfo("explorer.exe","\""+target+"\""){UseShellExecute=true});
                    else {
                        if(!LocalPaths.IsLocal(target))throw new IOException(Ui.T("请固定本机的文件或快捷方式。","Pin a file or shortcut stored on this PC."));
                        var start=new ProcessStartInfo(target){UseShellExecute=true};
                        if(target.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))start.WorkingDirectory=System.IO.Path.GetDirectoryName(target);
                        Process.Start(start);
                    }
                }
                if(keyboard)Dismiss(false);
                lastScan=Now-900;
            }catch(Exception ex){tray.ShowBalloonTip(3500,Ui.T("无法打开 ","Couldn't open ")+icon.DisplayName,ex.Message,Forms.ToolTipIcon.Warning);}
        }
        void WindowList(int index,List<TaskItem> windows){
            ClosePicker();busy=true;
            var menu=Native.CreatePopupMenu();
            string key=catalog.Items[index].Key;
            uint cmd=0;
            try{
                for(int j=0;j<windows.Count;j++){
                    string title=Ui.ShortLabel(windows[j].Title,60);
                    Native.AppendMenu(menu,0,(UIntPtr)(uint)(j+1),title.Replace("&","&&"));
                }
                if(key=="chrome"){
                    Native.AppendMenu(menu,0x800,UIntPtr.Zero,null);
                    Native.AppendMenu(menu,0,(UIntPtr)(uint)(windows.Count+1),Ui.T("搜索标签页","Search Tabs"));
                }
                Native.SetForegroundWindow(hwnd);
                cmd=Native.TrackPopupMenuEx(menu,0x100|0x20|4,(int)(shelf.Center(index)*dpi),(int)((baseY-shelf.PreviewOffset)*dpi),hwnd,IntPtr.Zero);
            }finally{Native.DestroyMenu(menu);busy=false;}
            if(cmd>0&&cmd<=windows.Count)ChooseWindow(key,windows[(int)cmd-1].Handle,false);
            else if(cmd>0&&key=="chrome")ChooseWindow(key,windows[0].Handle,true);
            else if(visibleByKey)Dismiss(true);
        }
        static string WindowMenuLabel(Entry entry,TaskItem task){
            string label=entry.Windows.Count>1?task.Title:task.AppLabel;
            return Ui.ShortLabel(String.IsNullOrWhiteSpace(label)?entry.DisplayName:label,42);
        }
        void Menu(){
            if(busy||pressed>=0)return;
            ClosePicker();
            busy=true;
            int idx=Choice();
            var item=catalog.Items[idx];
            var actions=new List<Action>();var menu=Native.CreatePopupMenu();
            Action<string,Action> add=delegate(string label,Action action){
                actions.Add(action);Native.AppendMenu(menu,0,(UIntPtr)(uint)actions.Count,label.Replace("&","&&"));
            };
            Action gap=delegate{Native.AppendMenu(menu,0x800,UIntPtr.Zero,null);};
            if(item.Key=="#settings"){
                add(Ui.T("显示程序坞设置","Show Dock Settings"),Settings);
                if(item.Fixed)add(Ui.T("取消固定","Unpin from Dock"),delegate{catalog.SetPin(item.Pin,-1);Updated();});
                if(panel!=null)add(Ui.T("关闭设置窗口","Close Settings Window"),delegate{if(panel!=null)panel.Close();});
            }else if(item.Windows.Count>0) {
                foreach(var w in windowOrder.Ordered(item.Windows)){
                    var a=w;
                    add(WindowMenuLabel(item,a),delegate{ChooseWindow(item.Key,a.Handle,false);});
                }
                gap();
            }
            if(item.Key!="#settings"){
                add(item.Key=="#desktop"?Ui.T("显示桌面 / 还原窗口","Show Desktop / Restore Windows"):
                    item.Windows.Count==0?Ui.T("打开 ","Open ")+item.DisplayName:Ui.T("新开窗口","New Window"),delegate{Open(idx,true);});
                if(p.Badges&&BadgeFor(item.Key)!=0)add(Ui.T("清除程序坞提醒","Clear Dock Badge"),delegate{Acknowledge(item.Key);});
                if(item.Key=="chrome"&&item.Windows.Count>0)add(Ui.T("搜索标签页","Search Tabs"),delegate{ChooseWindow("chrome",item.Windows[0].Handle,true);});
                if(item.Fixed) add(Ui.T("取消固定","Unpin from Dock"),delegate{catalog.SetPin(item.Pin,-1);Updated();});
                else if(item.Section==1&&!string.IsNullOrEmpty(item.Pin.Path))add(Ui.T("固定到程序坞","Pin to Dock"),delegate{catalog.SetPin(item.Pin,p.Pins.Count);Updated();});
            }
            gap();
            add(Ui.T("添加应用或快捷方式…","Add App or Shortcut…"),AddApp);
            add(Ui.T("系统托盘","System Tray"),ShowTray);
            if(item.Key!="#settings")add(Ui.T("程序坞设置…","Dock Settings…"),Settings);
            gap();
            add(Ui.T("退出并恢复 Windows 任务栏","Quit and Restore Windows Taskbar"),Quit);
            uint cmd=0;
            try{
                Native.XY pt;Native.GetCursorPos(out pt);
                if(visibleByKey){pt.X=(int)(shelf.Center(idx)*dpi);pt.Y=(int)((baseY-shelf.PreviewOffset)*dpi);}
                Native.SetForegroundWindow(hwnd);
                cmd=Native.TrackPopupMenuEx(menu,0x100|0x20|0x2,pt.X,pt.Y,hwnd,IntPtr.Zero);
            }finally{Native.DestroyMenu(menu);busy=false;lastActivity=Now;}
            if(cmd>0&&cmd<=actions.Count)actions[(int)cmd-1]();
            if(visibleByKey&&Tasks.Foreground()!=hwnd)Dismiss(false);
        }
    }
}
