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
                catch(Exception){Report("操作没有完成，请在原窗口中重试。");}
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
            Add(system,"菜单栏设置…","\uE713",()=>Settings());
            Add(system,"显示程序坞","\uE8A9",()=>RevealDock(),"Ctrl+Alt+Space");
            Add(system,"将状态移回底部","\uE74B",()=>MoveToDock());
            Rule(system);
            Add(system,"开始菜单","\uE80F",()=>Forms.SendKeys.SendWait("^{ESC}"));
            Add(system,"Windows 设置…","\uE115",()=>Process.Start(new ProcessStartInfo("ms-settings:"){UseShellExecute=true}));
            Add(system,"关于这台电脑","\uE946",()=>Process.Start(new ProcessStartInfo("ms-settings:about"){UseShellExecute=true}));
            Rule(system);
            Add(system,"退出并恢复任务栏","\uE7E8",()=>QuitDock(),"Ctrl+Alt+F12");
            Add(places,"此电脑","\uE7F8",()=>OpenShell("shell:MyComputerFolder"));
            Rule(places);
            Add(places,"桌面","\uE8FC",()=>OpenShell("shell:Desktop"));
            Add(places,"下载","\uE896",()=>OpenShell("shell:Downloads"));
            Add(places,"文档","\uE8A5",()=>OpenShell("shell:Personal"));
            Add(places,"图片","\uE91B",()=>OpenShell("shell:My Pictures"));
            Rule(places);
            Add(places,"回收站","\uE74D",()=>OpenShell("shell:RecycleBinFolder"));
            Add(help,"使用菜单栏","\uE897",()=>MessageBox.Show(
                "左上角的潮汐图标可打开设置或将状态移回底部。\n\n应用名下可切换同一应用的窗口。「窗口」列出所有应用窗口。支持的应用还会显示常用的文件与编辑命令。\n\n右侧可搜索、打开托盘、快捷设置和日历。全屏时在顶边稍作停留即可唤出菜单栏。启用全屏静默后，边缘唤出会暂停。\n\nCtrl + Alt + 空格    唤出程序坞\nCtrl + Alt + F12    退出并恢复任务栏",
                "TideDock · 菜单栏",MessageBoxButton.OK,MessageBoxImage.Information));
            Add(help,"菜单栏设置…","\uE713",()=>Settings());
        }
        void Shortcut(MenuItem menu,TaskItem owner,string name,string glyph,string key){
            Add(menu,name,glyph,delegate{
                if(owner.Handle!=prior||owner.ProcessId!=priorPid||!SameWindow(owner)||Tasks.Foreground()!=owner.Handle||Keyboard.Modifiers!=ModifierKeys.None){
                    Report("请先切回原窗口，再选择此命令。");return;
                }
                Forms.SendKeys.SendWait("^"+key);
            },"Ctrl+"+key.ToUpperInvariant());
        }
        void Shortcuts(TaskItem active){
            bool web=Browser(active.Key);
            Shortcut(file,active,web||active.Key=="explorer"?"新建窗口":"新建","\uE710","n");
            if(web||active.Key=="explorer")Shortcut(file,active,"新建标签页","\uE8A5","t");
            if(active.Key!="explorer"){
                Shortcut(file,active,"打开…","\uE8E5","o");
                Shortcut(file,active,web?"网页另存为…":"保存","\uE74E","s");
                if(web||active.Key=="winword"||active.Key=="excel"||active.Key=="powerpnt")
                    Shortcut(file,active,"打印…","\uE749","p");
            }
            if(web||active.Key=="explorer")Shortcut(file,active,"关闭标签页","","w");
            Shortcut(edit,active,"撤销","\uE7A7","z");
            Rule(edit);
            Shortcut(edit,active,"剪切","\uE8C6","x");
            Shortcut(edit,active,"复制","\uE8C8","c");
            Shortcut(edit,active,"粘贴","\uE77F","v");
            Shortcut(edit,active,"全选","\uE8B3","a");
            Rule(edit);
            Shortcut(edit,active,"查找…","\uE721","f");
        }
        void ListWindows(MenuItem parent,IEnumerable<TaskItem> list,TaskItem active){
            foreach(var task in list){
                Add(parent,task.Title,task==active?"\uE73E":"",delegate{
                    if(SameWindow(task))Tasks.Activate(task.Handle,false);
                    else Report("此窗口已关闭。");
                });
            }
        }
        internal void SetContext(TaskItem active,string name,List<TaskItem> list){
            if(system.Items.Count==0)CommonMenus();
            bool sameApp=target==null?active==null:active!=null&&target.Handle==active.Handle&&target.ProcessId==active.ProcessId;
            if(app.Items.Count>0&&sameApp&&
                title.Text==name&&tasks.Count==list.Count&&tasks.Zip(list,(a,b)=>a.Handle==b.Handle&&
                a.ProcessId==b.ProcessId&&a.Title==b.Title).All(same=>same)&&
                (active==null||lastMaximized==Native.IsZoomed(active.Handle))){tasks=list;return;}
            target=active;tasks=list;
            title.Text=name;
            app.Items.Clear(); file.Items.Clear(); edit.Items.Clear(); windows.Items.Clear();
            if(active!=null){
                lastMaximized=Native.IsZoomed(active.Handle);
                if(SupportsFiles(active.Key))Shortcuts(active);
                ListWindows(app,ordering.Ordered(list.Where(t=>t.Key==active.Key).ToList()),active);
                Rule(app);
                Add(app,"关闭当前窗口","\uE8BB",delegate{
                    if(!SameWindow(active)||!DockWindow.RequestWindowClose(active))Report("请在应用内关闭此窗口。");
                },"Alt+F4");
                Add(windows,"最小化","\uE921",delegate{if(SameWindow(active))ShowWindowAsync(active.Handle,6);});
                Add(windows,lastMaximized?"还原":"最大化",lastMaximized?"\uE923":"\uE922",delegate{
                    if(SameWindow(active))ShowWindowAsync(active.Handle,Native.IsZoomed(active.Handle)?9:3);
                });
                Rule(windows);
            }else{
                if(name=="TideDock")Add(app,"菜单栏设置…","\uE713",()=>Settings());
                Add(app,"打开文件资源管理器","\uE8B7",()=>OpenShell("shell:MyComputerFolder"));
                Add(app,"个性化设置…","\uE771",()=>Process.Start(new ProcessStartInfo("ms-settings:personalization"){UseShellExecute=true}));
            }
            Add(windows,"显示桌面","\uE7F4",()=>Status(4),"Win+D");
            if(list.Count>0){Rule(windows);ListWindows(windows,ordering.Ordered(list),active);}
            Fit(Width);
        }
        bool lastMaximized;
    }
}
