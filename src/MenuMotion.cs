using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Xml.Serialization;

namespace TideDock {
    public partial class Preferences {
        public bool MenuEffects=true;
        int hover,press,open,accent=-1;
        double strength=75;
        static int Choice(int v){return v>=0&&v<=2?v:0;}
        public int MenuHover {get{return hover;}set{hover=Choice(value);}}
        public int MenuClick {get{return press;}set{press=value==MenuMotion.Comet?value:Choice(value);}}
        public int MenuOpenEffect {get{return open;}set{open=Choice(value);}}
        public int MenuAccent {get{return accent;}set{accent=TidePalette.IsValid(value)?value:-1;}}
        public double MenuStrength {
            get{return strength;}
            set{strength=value>=20&&value<=100?Math.Round(value):75;}
        }
        [XmlIgnore] public int MenuTint {get{return MenuAccent<0?Accent:MenuAccent;}}
        [XmlIgnore] public bool AnimateMenu {get{return MenuEffects&&SystemParameters.ClientAreaAnimation;}}
        internal void CopyMenuEffects(Preferences p){
            MenuEffects=p.MenuEffects;MenuHover=p.MenuHover;MenuClick=p.MenuClick;
            MenuOpenEffect=p.MenuOpenEffect;MenuAccent=p.MenuAccent;MenuStrength=p.MenuStrength;
        }
    }

    // A single non-interactive layer below the live glyphs. Never moves a hit target.
    internal sealed class MenuMotion : FrameworkElement {
        internal const int Comet=3;
        readonly Preferences p;
        Rect from=Rect.Empty,goal=Rect.Empty,shown=Rect.Empty,click=Rect.Empty;
        double started,pressed,opacity,initial,phase=-1;
        bool tracking,leaving,opened,dark;
        Brush accent,gradient,shine,glow;
        Pen stroke;
        static readonly Geometry star=Geometry.Parse("M0,-1 Q.14,-.12 1,0 Q.14,.12 0,1 Q-.14,.12 -1,0 Q-.14,-.12 0,-1Z");
        static double Clock {get{return Stopwatch.GetTimestamp()*1000.0/Stopwatch.Frequency;}}
        internal bool Running {get{return tracking;}}
        internal Rect Current {get{return shown;}}
        internal MenuMotion(Preferences pref){
            p=pref;IsHitTestVisible=false;Focusable=false;ClipToBounds=true;
            IsVisibleChanged+=delegate{if(!IsVisible)Reset();};
            Unloaded+=delegate{Reset();};
            Configure();
        }
        internal void Configure(){
            Reset();
            SetContrast(p.MenuDark);
        }
        internal void SetContrast(bool useDark){
            dark=useDark;
            Color first=TidePalette.Accent(p.MenuTint),second=TidePalette.Pair(p.MenuTint);
            if(dark){
                first=Mix(first,Colors.White,.30);
                second=Mix(second,Colors.White,.18);
            }
            else if(first.R>210&&first.G>210&&first.B>210){
                first=Mix(first,Colors.Black,.34);
                second=Mix(second,Colors.Black,.23);
            }
            accent=TidePalette.Ink(first);
            stroke=new Pen(accent,1.3);stroke.Freeze();
            gradient=new LinearGradientBrush(first,second,5);gradient.Freeze();
            var halo=new RadialGradientBrush(first,Color.FromArgb(0,second.R,second.G,second.B));
            halo.GradientStops.Insert(1,new GradientStop(Color.FromArgb(125,second.R,second.G,second.B),.56));
            halo.Freeze();glow=halo;
            var line=new LinearGradientBrush{EndPoint=new Point(1,0)};
            line.GradientStops.Add(new GradientStop(Color.FromArgb(0,first.R,first.G,first.B),0));
            line.GradientStops.Add(new GradientStop(first,.25));
            line.GradientStops.Add(new GradientStop(second,.70));
            line.GradientStops.Add(new GradientStop(Color.FromArgb(0,second.R,second.G,second.B),1));
            line.Freeze();shine=line;
        }
        static Color Mix(Color a,Color b,double t){
            return Color.FromRgb((byte)(a.R+(b.R-a.R)*t),(byte)(a.G+(b.G-a.G)*t),(byte)(a.B+(b.B-a.B)*t));
        }
        internal void Reset(){
            Stop();
            from=goal=shown=click=Rect.Empty;
            phase=-1;opacity=initial=0;leaving=opened=false;
            InvalidateVisual();
        }
        internal void Aim(Rect dest,bool pulse=false,bool open=false){
            if(!pulse&&dest==goal&&opened==open&&!leaving)return;
            if(dest.IsEmpty&&(leaving||goal.IsEmpty))return;
            if(Target(dest,pulse,open,Clock)&&IsLoaded&&IsVisible&&!tracking){
                CompositionTarget.Rendering+=Frame;
                tracking=true;
            }
        }
        void Stop(){
            if(tracking){CompositionTarget.Rendering-=Frame;tracking=false;}
        }
        void Frame(object sender,EventArgs e){if(!Advance(Clock))Stop();}
        internal bool Target(Rect dest,bool pulse,bool open,double now){
            if(!dest.IsEmpty&&(dest.Width<3||dest.Height<5))dest=Rect.Empty;
            bool move=dest!=goal||leaving;
            opened=open;
            if(dest.IsEmpty){
                if(goal.IsEmpty)return false;
                leaving=true;
                initial=opacity;started=now;
            }else{
                if(move){
                    // Jump the blank center instead of sweeping over an entire display.
                    bool near=!shown.IsEmpty&&opacity>.02&&Math.Abs(dest.X-shown.X)<Math.Max(185,shown.Width+dest.Width+30);
                    from=near?shown:dest;
                    initial=near?opacity:0;
                    goal=dest;leaving=false;started=now;
                }
                if(pulse&&p.MenuClick!=2&&p.AnimateMenu){pressed=now;click=dest;}
            }
            return Advance(now);
        }
        internal bool Advance(double now){
            bool animate=p.AnimateMenu;
            double amount=animate?Math.Min(1,Math.Max(0,(now-started)/(leaving?115:145))):1;
            double k=1-Math.Pow(1-amount,3);
            if(leaving){
                opacity=initial*(1-k);
                if(amount>=1){goal=shown=Rect.Empty;leaving=false;}
            }else if(!goal.IsEmpty){
                shown=amount>=1?goal:new Rect(from.X+(goal.X-from.X)*k,goal.Y,
                    from.Width+(goal.Width-from.Width)*k,goal.Height);
                opacity=initial+(1-initial)*k;
            }
            phase=-1;
            if(!click.IsEmpty){
                double u=(now-pressed)/(p.MenuClick==0?330:410);
                if(animate&&p.MenuClick!=2&&u>=0&&u<1)phase=u;
                else click=Rect.Empty;
            }
            InvalidateVisual();
            return (!goal.IsEmpty&&amount<1)||phase>=0;
        }
        protected override void OnRender(DrawingContext d){
            bool animate=p.AnimateMenu;
            double strength=p.MenuStrength/100;
            if(!shown.IsEmpty&&opacity>0){
                Rect box=shown;
                box.Inflate(-1,-1);
                if(!animate){
                    var colors=SelectionBrushes.For(p.MenuTint,dark);
                    d.DrawRoundedRectangle(opened?colors.Pressed:colors.Hover,null,box,4,4);
                    return;
                }
                double a=strength*opacity;
                double cx=box.X+box.Width/2,cy=box.Y+box.Height/2;
                d.PushOpacity(a*(opened?.35:.22));
                if(p.MenuHover!=2)d.DrawRoundedRectangle(p.MenuHover==1?accent:gradient,null,box,5,5);
                d.Pop();
                if(p.MenuHover==0){
                    d.PushOpacity(a*(opened?.66:.37));
                    d.DrawRoundedRectangle(null,stroke,box,5,5);
                    d.Pop();
                }else if(p.MenuHover==1){
                    d.PushOpacity(a);
                    double span=Math.Min(box.Width*.84,88);
                    d.DrawRoundedRectangle(shine,null,new Rect(cx-span/2,box.Bottom-1.6,span,2),1,1);
                    d.DrawEllipse(glow,null,new Point(cx,box.Bottom),span*.62,3);
                    d.Pop();
                }else{
                    d.PushOpacity(a*(opened?.69:.50));
                    d.DrawEllipse(glow,null,new Point(cx,cy),box.Width*.8,box.Height*.9);
                    d.Pop();
                }
            }
            if(phase<0||!animate)return;
            double x=click.X+click.Width/2,y=click.Y+click.Height/2;
            if(p.MenuClick==0){
                double t=1-(1-phase)*(1-phase);
                double r=(click.Width*.55+5)*(.15+.85*t);
                d.PushOpacity(strength*(1-phase)*.88);
                d.DrawEllipse(glow,stroke,new Point(x,y),r,click.Height*(.14+.48*t));
                d.Pop();
            }else if(p.MenuClick==Comet){
                CometTrail.Draw(d,click.Left+3,click.Right-3,click.Bottom-2.6,1.1,
                    1.75,phase,strength,gradient,glow);
            }else{
                Star(d,click.Left+3,y+2,phase,1,strength);
                Star(d,click.Right-4,y-2,phase-.12,-1,strength);
                Star(d,click.Right+2,y+5,phase-.23,1,strength*.78);
            }
        }
        void Star(DrawingContext d,double x,double y,double t,int dir,double strength){
            if(t<=0||t>=.74)return;
            t/=.74;
            double f=Math.Sin(Math.PI*t),r=Math.Min(6,click.Height*.28)*f;
            d.PushOpacity(f*strength);
            d.PushTransform(new MatrixTransform(r,0,0,r*1.16,x-dir*5*t,y-3*t));
            d.DrawEllipse(glow,null,new Point(),1.35,1.35);
            d.DrawGeometry(accent,null,star);
            d.PushTransform(new ScaleTransform(.52,.52));
            d.DrawGeometry(Brushes.White,null,star);
            d.Pop();d.Pop();d.Pop();
        }
    }
}
