using System;
using System.Windows;
using System.Windows.Media;

namespace TideDock
{
    internal sealed partial class Shelf
    {
        int tintIndex;
        Brush accent, halo, spectrum, shimmer, marker, markerLeft, markerRight;
        Pen ring, rim;
        double lightX, lightLevel, clickPhase = -1;
        string activeKey;
        int activeIndex = -1, markerIndex = -1;
        double markerX, markerOrigin, markerProgress, markerLevel;
        bool markerMultiple;

        // Positions change as the shelf magnifies or items are reordered.
        // Resolve the actual foreground app by key in Place, never by hover.
        internal void SetActive(string key) { activeKey = key; }

        void PrepareStyle()
        {
            int id = P.Accent;
            if (tintIndex == id && accent != null) return;
            tintIndex = id;
            Color tint = TidePalette.Accent(id);
            Color second = TidePalette.Pair(id);
            accent = new SolidColorBrush(tint);
            accent.Freeze();
            marker = new LinearGradientBrush(tint, second, 0);
            marker.Freeze();
            // Continue the same gradient across a two-window marker's gap.
            markerLeft = new LinearGradientBrush(tint,second,new Point(0,0),new Point(2,0));
            markerRight = new LinearGradientBrush(tint,second,new Point(-1,0),new Point(1,0));
            markerLeft.Freeze(); markerRight.Freeze();
            var glow = new RadialGradientBrush();
            glow.GradientStops.Add(new GradientStop(tint, 0));
            glow.GradientStops.Add(new GradientStop(Color.FromArgb(145,tint.R,tint.G,tint.B), .48));
            glow.GradientStops.Add(new GradientStop(Color.FromArgb(0,tint.R,tint.G,tint.B), 1));
            glow.Freeze(); halo = glow;
            var fill = new LinearGradientBrush { StartPoint = new Point(0,.15), EndPoint = new Point(1,.85) };
            fill.GradientStops.Add(new GradientStop(second,0));
            fill.GradientStops.Add(new GradientStop(tint,.39));
            fill.GradientStops.Add(new GradientStop(second,.8));
            fill.GradientStops.Add(new GradientStop(tint,1));
            fill.Freeze(); spectrum = fill;
            var edge = new LinearGradientBrush { StartPoint = new Point(0,0), EndPoint = new Point(1,0) };
            edge.GradientStops.Add(new GradientStop(Colors.White,0));
            edge.GradientStops.Add(new GradientStop(second,.23));
            edge.GradientStops.Add(new GradientStop(Colors.White,.5));
            edge.GradientStops.Add(new GradientStop(tint,.85));
            edge.GradientStops.Add(new GradientStop(Colors.White,1));
            edge.Freeze(); shimmer = edge;
            ring = new Pen(accent,2); ring.Freeze();
            rim = new Pen(shimmer,1); rim.Freeze();
        }

        bool StepMarker(double dt, bool motion, bool visible)
        {
            int target = P.ActiveMarker && P.Indicators ? activeIndex : -1;
            double oldX = markerX, oldLevel = markerLevel;
            bool wasMultiple = markerMultiple;
            if (target != markerIndex)
            {
                markerOrigin = markerX;
                markerProgress = markerIndex >= 0 && markerLevel > 0 ? 0 : 1;
                markerIndex = target;
            }
            if (target >= 0)
            {
                markerMultiple = catalog.Items[target].Windows.Count > 1;
                // Only ease app switches. Otherwise track the moving icon exactly.
                markerProgress = motion && visible ? Math.Min(1,markerProgress + dt/180) : 1;
                double t = 1 - markerProgress;
                double x = centers[target];
                markerX = x + (markerOrigin - x)*t*t*t;
            }
            double level = target >= 0 ? 1 : 0;
            markerLevel = motion && visible && P.ActiveMarker && P.Indicators ?
                Follow(markerLevel,level,dt,32) : level;
            return markerX != oldX || markerLevel != oldLevel || markerMultiple != wasMultiple;
        }

        bool StepEffects(double now, double dt, int index, bool visible)
        {
            bool motion = SystemParameters.ClientAreaAnimation;
            bool changed = StepMarker(dt,motion,visible);
            double goal = P.HoverGlow && index >= 0 && index < Count && !Compact ? 1 : 0;
            if (goal > 0)
            {
                double next = !motion || lightLevel < .01 ? centers[index] : Follow(lightX,centers[index],dt,43);
                if (next != lightX) { lightX = next; changed = true; }
            }
            if (goal != lightLevel) {
                lightLevel = motion ? Follow(lightLevel,goal,dt,goal > 0 ? 52 : 65) : goal;
                changed = true;
            }
            double time = (now - kickAt) / (P.ClickEffect == StyleOptions.Ripple ? 380 : 420);
            if (!motion || time >= 1 || P.ClickEffect == StyleOptions.Still) kick = -1;
            double phase = kick >= 0 && time >= 0 ? time : -1;
            if (clickPhase != phase) { clickPhase = phase; changed = true; }
            double lift = phase >= 0 && P.ClickEffect == StyleOptions.Spring ?
                Math.Sin(phase*Math.PI)*Math.Exp(-2*phase)*19 : 0;
            if (bounce != lift) { bounce = lift; changed = true; }
            return changed;
        }

        void Glass(DrawingContext d, Rect rect, double radius)
        {
            if (rect.Width <= 3 || rect.Height <= 3) return;
            Shade(d,rect,radius,false);
            d.DrawRoundedRectangle(plate,null,rect,radius,radius);
            Round(d,rect,radius,null,lastDark?"63FFFFFF/22C3D4E8/45FFFFFF":"CEFFFFFF/70F5F8FF/88FFFFFF",.75);
            Round(d,Grow(rect,-1,0),radius-1,null,lastDark?"16FFFFFF/09FFFFFF/1510192E":"34FFFFFF/05FFFFFF/1853627F",.85);
        }

        void DrawSurface(DrawingContext d, Rect bar, double radius)
        {
            PrepareStyle();
            if (P.DockStyle == StyleOptions.Floating)
            {
                // Keep the clock and controls legible over a busy desktop.
                if (statusWidth > 0) Glass(d,Grow(StatusRect,4,0),Math.Min(17,bar.Height*.31));
            }
            else if (P.DockStyle == StyleOptions.Islands)
            {
                double start=bar.Left;
                double halfGap=Math.Min(4,group*.32);
                for (int i=1; i<Count; i++)
                {
                    if (!breaks[i]) continue;
                    double mid=centers[i]-sizes[i]*.5-(group+gap)*.5;
                    if (mid-halfGap>start+3) Glass(d,new Rect(start,bar.Top,mid-halfGap-start,bar.Height),radius);
                    start=mid+halfGap;
                }
                if (bar.Right>start+3) Glass(d,new Rect(start,bar.Top,bar.Right-start,bar.Height),radius);
            }
            else if (P.DockStyle == StyleOptions.Aurora)
            {
                Glass(d,bar,radius);
                d.PushOpacity(.12+.38*P.BarOpacity/100);
                d.DrawRoundedRectangle(spectrum,null,bar,radius,radius);
                d.Pop();
                d.PushOpacity(.8);
                d.DrawRoundedRectangle(null,rim,bar,radius,radius);
                d.Pop();
            }
            else Glass(d,bar,radius);

            if (lightLevel > 0 && Drag < 0)
            {
                d.PushOpacity(.74*lightLevel);
                d.DrawEllipse(halo,null,new Point(lightX,bar.Top+bar.Height*.52),unit*1.65,unit*1.20);
                d.Pop();
                d.PushOpacity(.9*lightLevel);
                d.DrawEllipse(halo,null,new Point(lightX,bar.Bottom-2.5),unit*.9,5);
                d.Pop();
            }
        }

        void DrawIndicators(DrawingContext d, double y)
        {
            bool active = markerLevel > 0 && P.ActiveMarker;
            double x = markerX;
            if (Drag >= 0 && active) {
                active = activeIndex >= 0 && !(Drag == activeIndex && DropIndex >= 0);
                if (active) x = centers[activeIndex] + slide[activeIndex];
            }
            double w = unit*.65;
            double span = Math.Min(11,unit*.31);
            double dot = Math.Min(unit*.17,Compact?1.65:2.12);
            for (int i=0;i<Count;i++) {
                int windows = catalog.Items[i].Windows.Count;
                if (windows == 0 || (Drag == i && DropIndex >= 0)) continue;
                double cx = centers[i] + slide[i];
                double level = 1;
                if (active) {
                    // Fade small indicators out of the path of the moving pill.
                    // At rest the focused app has just one mark on this row.
                    double radius = P.LineIndicators ? span*.5 : windows>1 ? dot*2.55 : dot;
                    double clearance = Math.Abs(cx-x) - w*.5 - radius - 1;
                    if (clearance < unit*.15)
                        level = 1 - markerLevel*(1-Math.Max(0,clearance/(unit*.15)));
                }
                if (level <= 0) continue;
                if (level < 1) d.PushOpacity(level);
                if (P.LineIndicators)
                    DrawPill(d,cx,y,span,Compact?1.9:2.2,windows>1,false);
                else {
                    var color=B(lastDark?"F6F7FC":"DA1D273C");
                    if (windows>1) {
                        d.DrawEllipse(color,null,new Point(cx-dot*1.55,y),dot,dot);
                        d.DrawEllipse(color,null,new Point(cx+dot*1.55,y),dot,dot);
                    } else d.DrawEllipse(color,null,new Point(cx,y),dot,dot);
                }
                if (level < 1) d.Pop();
            }
            if (!active) return;
            if (markerLevel < 1) d.PushOpacity(markerLevel);
            DrawPill(d,x,y,w,Compact?3.3:3.6,markerMultiple,true);
            if (markerLevel < 1) d.Pop();
        }

        void DrawPill(DrawingContext d, double x, double y, double w, double h, bool multiple, bool active)
        {
            if (!multiple) {
                d.DrawRoundedRectangle(active?marker:accent,markerEdge,new Rect(x-w/2,y-h/2,w,h),h/2,h/2);
                return;
            }
            double gapWidth = Math.Min(w*.35,2+(markerEdge==null?0:markerEdge.Thickness));
            double half = (w-gapWidth)/2;
            d.DrawRoundedRectangle(active?markerLeft:accent,markerEdge,new Rect(x-w/2,y-h/2,half,h),h/2,h/2);
            d.DrawRoundedRectangle(active?markerRight:accent,markerEdge,new Rect(x+gapWidth/2,y-h/2,half,h),h/2,h/2);
        }

        static readonly Geometry sparkle = CreateSparkle();
        static Geometry CreateSparkle()
        {
            var star = Geometry.Parse("M0,-1 Q.12,-.12 1,0 Q.12,.12 0,1 Q-.12,.12 -1,0 Q-.12,-.12 0,-1 Z");
            star.Freeze();
            return star;
        }

        void DrawStar(DrawingContext d, double x, double y, double size, double delay)
        {
            double t = (clickPhase - delay) / .72;
            if (t <= 0 || t >= 1) return;
            double alpha = Math.Sin(Math.PI*t);
            double r = size*alpha;
            y -= size*t*(2-t);
            d.PushOpacity(alpha);
            d.DrawEllipse(halo,null,new Point(x,y),r*1.45,r*1.45);
            d.PushTransform(new MatrixTransform(r,0,0,r*1.16,x,y));
            d.DrawGeometry(accent,null,sparkle);
            d.PushTransform(new ScaleTransform(.62,.62));
            d.DrawGeometry(Brushes.White,null,sparkle);
            d.Pop(); d.Pop(); d.Pop();
        }

        void DrawClick(DrawingContext d, Rect icon)
        {
            if (clickPhase < 0 || Drag >= 0) return;
            if (P.ClickEffect == StyleOptions.Comet)
            {
                double r = Math.Min(3.6, icon.Width*.08);
                CometTrail.Draw(d,icon.Left-r,icon.Right-r,icon.Top-r*.3,r*2,
                    r,clickPhase,1,marker,halo);
                return;
            }
            if (P.ClickEffect == StyleOptions.Sparkle)
            {
                // Draw underneath the icon and away from its top-right badge.
                double r = Math.Min(6,icon.Width*.15);
                DrawStar(d,icon.Left+icon.Width*.12,icon.Top-r*.55,r,0);
                DrawStar(d,icon.Left+icon.Width*.57,icon.Top-r*1.2,r*.7,.15);
                DrawStar(d,icon.Right+gap*.46,icon.Top+icon.Height*.65,Math.Min(gap*.4,r*.75),.28);
                return;
            }
            if (P.ClickEffect != StyleOptions.Ripple) return;
            double u=1-(1-clickPhase)*(1-clickPhase);
            double radius=icon.Width*(.42+.42*u);
            Point center=new Point(icon.X+icon.Width/2,icon.Y+icon.Height/2);
            d.PushOpacity((1-clickPhase)*.92);
            d.DrawEllipse(halo,ring,center,radius,radius);
            d.DrawEllipse(null,rim,center,radius*.92,radius*.92);
            d.Pop();
        }

    }
}
