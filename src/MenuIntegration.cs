using System;
using System.Windows;
using System.Windows.Interop;
using Forms=System.Windows.Forms;

namespace TideDock {
    internal sealed partial class DockWindow {
        MenuBarWindow menuBar;
        void RemoveMenuBar(){
            var old=menuBar;
            menuBar=null;
            if(old!=null)old.Detach();
        }
        void MenuHint(string message){
            if(tray!=null)tray.ShowBalloonTip(3000,"TideDock",message,Forms.ToolTipIcon.Info);
        }
        void ReturnStatus(bool failed){
            if(exiting||cleaned)return;
            p.MenuBar=false;
            CancelPanelRequest();
            RemoveMenuBar();
            shelf.Reset(Width);
            if(panel!=null)Panel.SyncStatusLocation(panel,p);
            saveAfter=Now+230;
            if(failed)MenuHint(Ui.T("Windows 未能为菜单栏预留空间。系统状态已恢复到底部。",
                "Windows couldn't reserve space for the menu bar. Status icons are back in the Dock."));
        }
        void ConfigureMenuBar(){
            if(exiting||cleaned)return;
            if(!p.MenuBar){RemoveMenuBar();return;}
            try{
                if(menuBar==null){
                    menuBar=new MenuBarWindow(p,windowOrder,catalog){
                        Settings=delegate{
                            Settings();
                            if(panel!=null)((System.Windows.Controls.RadioButton)panel.FindName("NavMenu")).IsChecked=true;
                        },QuitDock=Quit,RevealDock=Reveal,Report=MenuHint,Status=StatusClick,
                        MoveToDock=delegate{ReturnStatus(false);},Failed=delegate{ReturnStatus(true);}
                    };
                }
                menuBar.ApplyPreferences();
                if(!menuBar.Attach(dpi))ReturnStatus(true);
                checkAt=0;
            }catch(Exception ex){
                Program.Error(ex);
                ReturnStatus(true);
            }
        }
        void ObserveMenu(IntPtr fg,bool onDesktop,bool hold,Point pt,double now){
            bool ownPanel=panel!=null&&new WindowInteropHelper(panel).Handle==fg;
            menuBar.Observe(fg,layoutWindows,onDesktop,ownPanel,hold,
                fullscreen,new Point(pt.X,baseY-pt.Y),now,(Native.GetAsyncKeyState(1)&0x8000)!=0);
        }
    }
}
