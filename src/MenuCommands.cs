using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

namespace TideDock {
    internal sealed partial class MenuBarWindow {
        [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr hwnd,int command);

        static bool SameWindow(TaskItem item){
            uint pid;
            return item!=null&&item.Handle!=IntPtr.Zero&&item.ProcessId!=0&&
                Native.GetWindowThreadProcessId(item.Handle,out pid)!=0&&pid==item.ProcessId&&
                Tasks.IsWindowVisible(item.Handle)&&!Tasks.Cloaked(item.Handle);
        }
        static bool Browser(string key){
            return key=="chrome"||key=="msedge"||key=="firefox"||key=="brave"||key=="vivaldi";
        }
        static bool SupportsFiles(string key){
            return Browser(key)||key=="explorer"||key=="notepad"||key=="winword"||key=="excel"||
                key=="powerpnt"||key=="code"||key=="cursor";
        }
        void Run(Action action){
            // WPF closes the popup before the command runs. Never deliver
            // an edit shortcut to an app that gained focus in the meantime.
            Dispatcher.BeginInvoke(DispatcherPriority.Background,(Action)delegate{
                if(disposing)return;
                RestoreFocus();
                try{action();}
                catch(Exception){Report(Ui.T("操作没有完成，请在原窗口中重试。","The command failed. Try again in the original window."));}
            });
        }
        MenuItem Add(MenuItem parent,string label,string glyph,Action action,string shortcut=""){
            var text=new TextBlock{Text=label,MaxWidth=Math.Min(360,Math.Max(120,Width-128)),
                TextTrimming=TextTrimming.CharacterEllipsis};
            var item=new MenuItem {Header=text,Tag=glyph,InputGestureText=shortcut,
                Style=(Style)bar.Resources["Entry"],IsEnabled=action!=null};
            System.Windows.Automation.AutomationProperties.SetName(item,label);
            if(action!=null)item.Click+=delegate{Run(action);};
            parent.Items.Add(item);
            return item;
        }
        void Rule(MenuItem parent){
            var line=new Border{Height=1,Margin=new Thickness(7,4,7,4)};
            line.SetResourceReference(Border.BackgroundProperty,"Line");
            parent.Items.Add(new MenuItem{Header=line,IsEnabled=false,Focusable=false,
                Template=(ControlTemplate)bar.Resources["Rule"]});
        }
        static void OpenShell(string location){
            Process.Start(new ProcessStartInfo("explorer.exe","\""+location+"\""){UseShellExecute=true});
        }
        void CommonMenus(){
            Add(system,Ui.T("菜单栏设置…","Menu Bar Settings…"),"\uE713",()=>Settings());
            Add(system,Ui.T("显示程序坞","Show Dock"),"\uE8A9",()=>RevealDock(),"Ctrl+Alt+Space");
            Add(system,Ui.T("将状态移回底部","Move Status Icons to Dock"),"\uE74B",()=>MoveToDock());
            Rule(system);
            Add(system,Ui.T("开始菜单","Start Menu"),"\uE80F",()=>Forms.SendKeys.SendWait("^{ESC}"));
            Add(system,Ui.T("Windows 设置…","Windows Settings…"),"\uE115",()=>Process.Start(new ProcessStartInfo("ms-settings:"){UseShellExecute=true}));
            Add(system,Ui.T("关于这台电脑","About This PC"),"\uE946",()=>Process.Start(new ProcessStartInfo("ms-settings:about"){UseShellExecute=true}));
            Rule(system);
            Add(system,Ui.T("退出并恢复任务栏","Quit and Restore Taskbar"),"\uE7E8",()=>QuitDock(),"Ctrl+Alt+F12");
            Add(places,Ui.T("此电脑","This PC"),"\uE7F8",()=>OpenShell("shell:MyComputerFolder"));
            Rule(places);
            Add(places,Ui.T("桌面","Desktop"),"\uE8FC",()=>OpenShell("shell:Desktop"));
            Add(places,Ui.T("下载","Downloads"),"\uE896",()=>OpenShell("shell:Downloads"));
            Add(places,Ui.T("文档","Documents"),"\uE8A5",()=>OpenShell("shell:Personal"));
            Add(places,Ui.T("图片","Pictures"),"\uE91B",()=>OpenShell("shell:My Pictures"));
            Rule(places);
            Add(places,Ui.T("回收站","Recycle Bin"),"\uE74D",()=>OpenShell("shell:RecycleBinFolder"));
            Add(help,Ui.T("使用菜单栏","Using the Menu Bar"),"\uE897",()=>MessageBox.Show(Ui.T(
                "点左上角图标可打开设置或将状态移回底部。\n\n应用名下可切换同一应用的窗口。「窗口」列出所有应用窗口。支持的应用还会显示常用的文件与编辑命令。\n\n右侧可搜索、打开托盘、快捷设置和日历。全屏时在顶边稍作停留即可唤出菜单栏。启用全屏静默后，边缘唤出会暂停。\n\nCtrl + Alt + 空格    唤出程序坞\nCtrl + Alt + F12    退出并恢复任务栏",
                "Click the icon at the top left to open settings or move status icons back to the Dock.\n\n"+
                "Click the app name to switch between its windows. The Window menu lists all open windows. Supported apps also offer File and Edit commands.\n\n"+
                "Use the right side for Search, the system tray, Quick Settings, and the calendar. In full screen, pause at the top edge to show the menu bar. Quiet mode disables this shortcut.\n\n"+
                "Ctrl + Alt + Space    Show Dock\nCtrl + Alt + F12    Quit and restore the taskbar"),
                Ui.T("TideDock · 菜单栏","TideDock · Menu Bar"),MessageBoxButton.OK,MessageBoxImage.Information));
            Add(help,Ui.T("菜单栏设置…","Menu Bar Settings…"),"\uE713",()=>Settings());
        }
        void Shortcut(MenuItem menu,TaskItem owner,string name,string glyph,string key){
            Add(menu,name,glyph,delegate{
                if(owner.Handle!=prior||owner.ProcessId!=priorPid||!SameWindow(owner)||Tasks.Foreground()!=owner.Handle||Keyboard.Modifiers!=ModifierKeys.None){
                    Report(Ui.T("请先切回原窗口，再选择此命令。","Switch back to the original window before choosing this command."));return;
                }
                Forms.SendKeys.SendWait("^"+key);
            },"Ctrl+"+key.ToUpperInvariant());
        }
        void Shortcuts(TaskItem active){
            bool web=Browser(active.Key);
            Shortcut(file,active,web||active.Key=="explorer"?Ui.T("新建窗口","New Window"):Ui.T("新建","New"),"\uE710","n");
            if(web||active.Key=="explorer")Shortcut(file,active,Ui.T("新建标签页","New Tab"),"\uE8A5","t");
            if(active.Key!="explorer"){
                Shortcut(file,active,Ui.T("打开…","Open…"),"\uE8E5","o");
                Shortcut(file,active,web?Ui.T("网页另存为…","Save Page As…"):Ui.T("保存","Save"),"\uE74E","s");
                if(web||active.Key=="winword"||active.Key=="excel"||active.Key=="powerpnt")
                    Shortcut(file,active,Ui.T("打印…","Print…"),"\uE749","p");
            }
            if(web||active.Key=="explorer")Shortcut(file,active,Ui.T("关闭标签页","Close Tab"),"","w");
            Shortcut(edit,active,Ui.T("撤销","Undo"),"\uE7A7","z");
            Rule(edit);
            Shortcut(edit,active,Ui.T("剪切","Cut"),"\uE8C6","x");
            Shortcut(edit,active,Ui.T("复制","Copy"),"\uE8C8","c");
            Shortcut(edit,active,Ui.T("粘贴","Paste"),"\uE77F","v");
            Shortcut(edit,active,Ui.T("全选","Select All"),"\uE8B3","a");
            Rule(edit);
            Shortcut(edit,active,Ui.T("查找…","Find…"),"\uE721","f");
        }
        // Separate installations can share an executable basename. Never use a
        // document title to distinguish two unrelated single-window programs.
        static string AppGroup(TaskItem task){
            if(!String.IsNullOrEmpty(task.Path))return task.Path;
            return task.ProcessId!=0?"pid:"+task.ProcessId:"key:"+task.Key;
        }
        static bool SameApp(TaskItem a,TaskItem b){
            return String.Equals(AppGroup(a),AppGroup(b),StringComparison.OrdinalIgnoreCase);
        }
        bool SameWindowList(List<TaskItem> list){
            if(tasks.Count!=list.Count)return false;
            for(int i=0;i<list.Count;i++){
                var a=tasks[i];var b=list[i];
                if(a.Handle!=b.Handle||a.ProcessId!=b.ProcessId||a.Key!=b.Key||
                   a.AppLabel!=b.AppLabel||!SameApp(a,b))return false;
                // A single window's changing caption is not drawn anywhere in
                // these menus. Avoid re-creating all WPF commands for each edit.
                if(a.Title!=b.Title&&list.Any(t=>t.Handle!=b.Handle&&SameApp(t,b)))return false;
            }
            return true;
        }
        void ListWindows(MenuItem parent,List<TaskItem> list){
            var byApp=list.ToLookup(AppGroup,StringComparer.OrdinalIgnoreCase);
            foreach(var task in list){
                // Only show individual titles when they distinguish multiple windows.
                string label=byApp[AppGroup(task)].Count()>1?task.Title:task.AppLabel;
                Add(parent,label??task.AppLabel??"Windows","",delegate{
                    if(SameWindow(task))Tasks.Activate(task.Handle,false);
                    else Report(Ui.T("此窗口已关闭。","This window has closed."));
                });
            }
        }
        void WindowActions(MenuItem parent,TaskItem active){
            Add(parent,Ui.T("最小化","Minimize"),"\uE921",delegate{if(SameWindow(active))ShowWindowAsync(active.Handle,6);});
            Add(parent,lastMaximized?Ui.T("还原","Restore"):Ui.T("最大化","Maximize"),lastMaximized?"\uE923":"\uE922",delegate{
                if(SameWindow(active))ShowWindowAsync(active.Handle,Native.IsZoomed(active.Handle)?9:3);
            });
        }
        internal void SetContext(TaskItem active,string name,List<TaskItem> list,TaskItem owner=null){
            if(system.Items.Count==0)CommonMenus();
            var identity=active??owner;
            SyncIcon(identity);
            if(identity!=null)name=identity.AppLabel??name;
            bool sameApp=target==null?active==null:active!=null&&target.Handle==active.Handle&&target.ProcessId==active.ProcessId;
            bool sameMode=(dialogOwner==null)==(owner==null);
            bool reuse=app.Items.Count>0&&sameApp&&sameMode&&
                title.Text==name&&SameWindowList(list)&&(active==null||lastMaximized==Native.IsZoomed(active.Handle));
            target=active;dialogOwner=owner;tasks=list;
            if(reuse)return;
            title.Text=name;
            app.Items.Clear(); file.Items.Clear(); edit.Items.Clear(); windows.Items.Clear();
            if(active!=null){
                lastMaximized=Native.IsZoomed(active.Handle);
                if(SupportsFiles(active.Key))Shortcuts(active);
                var siblings=list.Where(t=>SameApp(t,active)).ToList();
                if(siblings.Count>1)ListWindows(app,ordering.Ordered(siblings));
                else WindowActions(app,active);
                Rule(app);
                Add(app,Ui.T("关闭当前窗口","Close Current Window"),"\uE8BB",delegate{
                    if(!SameWindow(active)||!DockWindow.RequestWindowClose(active))Report(Ui.T("请在应用内关闭此窗口。","Close this window in the app."));
                },"Alt+F4");
                WindowActions(windows,active);
                Rule(windows);
            }else if(owner!=null){
                // Keep focus on the dialog. Commands for the document behind it
                // (including Close, Save and Paste) must not be offered here.
                Add(app,Ui.T("返回对话框","Return to Dialog"),"\uE72B",RestoreFocus);
            }else{
                if(name=="TideDock")Add(app,Ui.T("菜单栏设置…","Menu Bar Settings…"),"\uE713",()=>Settings());
                Add(app,Ui.T("打开文件资源管理器","Open File Explorer"),"\uE8B7",()=>OpenShell("shell:MyComputerFolder"));
                Add(app,Ui.T("个性化设置…","Personalization…"),"\uE771",()=>Process.Start(new ProcessStartInfo("ms-settings:personalization"){UseShellExecute=true}));
            }
            Add(windows,Ui.T("显示桌面","Show Desktop"),"\uE7F4",()=>Status(4),"Win+D");
            if(list.Count>0){Rule(windows);ListWindows(windows,ordering.Ordered(list));}
            Fit(Width);
        }
        bool lastMaximized;
    }
}
