using System;
using System.Windows;

namespace TideDock {
    public partial class Preferences {
        public const int FullScreenOnly=0, InApps=1, AlwaysHide=2, NeverHide=3;
        int menuAutoHide;
        public int MenuAutoHide {
            get{return menuAutoHide;}
            set{menuAutoHide=value>=FullScreenOnly&&value<=NeverHide?value:FullScreenOnly;}
        }
        internal bool ReserveTop {get{return MenuAutoHide==FullScreenOnly||MenuAutoHide==NeverHide;}}
        internal bool HideTop(bool desktop,bool full){
            switch(MenuAutoHide){
                case InApps: return !desktop;
                case AlwaysHide: return true;
                case NeverHide: return false;
                default: return full;
            }
        }
    }

    // The top edge is a gesture, not a permanently active transparent window.
    // Dwell is measured only on the edge. Once revealed, the full bar holds it.
    internal sealed class MenuVisibility {
        double since=-1,until;
        bool revealed,awaitLeave;
        public void Reset(bool requireLeave=false){
            since=-1;until=0;revealed=false;awaitLeave=requireLeave;
        }
        internal bool Pending {get{return since>=0&&!revealed;}}
        internal bool Show(Preferences p,bool desktop,bool full,bool holding,bool dragging,
                           Point pt,Rect bounds,double now){
            if(!p.HideTop(desktop,full)){
                Reset();
                return true;
            }
            bool inside=pt.X>=bounds.Left&&pt.X<bounds.Right&&pt.Y>=bounds.Top;
            bool edge=inside&&pt.Y<bounds.Top+2;
            if(!edge)awaitLeave=false;
            if(holding){
                revealed=true;until=now+250;since=-1;
                return true;
            }
            if(full&&p.Quiet){Reset();return false;}
            if(revealed){
                if(inside&&pt.Y<bounds.Bottom+3)until=now+250;
                if(now<until)return true;
                revealed=false;
            }
            // Don't steal a drag-to-snap or an application's title bar buttons.
            if(dragging||!edge||awaitLeave){since=-1;return false;}
            if(since<0)since=now;
            double delay=full?110:pt.X>bounds.Right-150?420:175;
            if(now-since<delay)return false;
            revealed=true;until=now+250;since=-1;
            return true;
        }
    }
}
