using System;
using System.Windows;
using System.Windows.Media;

namespace TideDock
{
    internal sealed partial class Shelf
    {
        // Each color is paired with a second tint for the edges of Aurora.
        static readonly string[] colors = { "1976FF", "9256ED", "00A698", "F05276", "E98A18" };
        static readonly string[] pairs = { "00D6E7", "FF88B0", "71E48B", "FFBD64", "FE7476" };
        int tintIndex = -1;
        Brush accent, halo, spectrum, shimmer;
        Pen ring, rim;
        double lightX, lightLevel, ripple = -1;

        void PrepareStyle()
        {
            int id = P.Accent >= 0 && P.Accent < colors.Length ? P.Accent : 0;
            if (tintIndex == id) return;
            tintIndex = id;
            accent = B(colors[id]);
            Color tint = ((SolidColorBrush)accent).Color;
            Color second = ((SolidColorBrush)B(pairs[id])).Color;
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

        bool StepEffects(double now, double dt, int index)
        {
            bool changed = false;
            double goal = P.HoverGlow && index >= 0 && index < Count && !Compact ? 1 : 0;
            if (goal > 0)
            {
                double next = lightLevel < .01 ? centers[index] : Follow(lightX,centers[index],dt,43);
                if (next != lightX) { lightX = next; changed = true; }
            }
            if (goal != lightLevel) { lightLevel = Follow(lightLevel,goal,dt,goal > 0 ? 52 : 65); changed = true; }
            double time = (now - kickAt) / 380;
            double phase = P.ClickEffect == StyleOptions.Ripple && kick >= 0 && time >= 0 && time < 1 ? time : -1;
            if (ripple != phase) { ripple = phase; changed = true; }
            return changed;
        }

        void Glass(DrawingContext d, Rect rect, double radius)
        {
            if (rect.Width <= 3 || rect.Height <= 3) return;
            Shade(d,rect,radius,false);
            d.DrawRoundedRectangle(plate,null,rect,radius,radius);
            Round(d,rect,radius,null,P.Dark?"63FFFFFF/22C3D4E8/45FFFFFF":"CEFFFFFF/70F5F8FF/88FFFFFF",.75);
            Round(d,Grow(rect,-1,0),radius-1,null,P.Dark?"16FFFFFF/09FFFFFF/1510192E":"34FFFFFF/05FFFFFF/1853627F",.85);
        }

        void DrawSurface(DrawingContext d, Rect bar, double radius)
        {
            UpdateBrushes();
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

        void DrawRipple(DrawingContext d, Rect icon)
        {
            if (ripple < 0 || Drag >= 0) return;
            double u=1-(1-ripple)*(1-ripple);
            double radius=icon.Width*(.42+.42*u);
            Point center=new Point(icon.X+icon.Width/2,icon.Y+icon.Height/2);
            d.PushOpacity((1-ripple)*.92);
            d.DrawEllipse(halo,ring,center,radius,radius);
            d.DrawEllipse(null,rim,center,radius*.92,radius*.92);
            d.Pop();
        }

        void DrawIndicator(DrawingContext d, double x, double y, bool multiple)
        {
            if (P.LineIndicators)
            {
                double span=Math.Max(3,Math.Min(14,unit*.42));
                double h=Compact?2.3:2.8;
                if (multiple) {
                    double len=span*.48;
                    d.DrawRoundedRectangle(accent,null,new Rect(x-len-1.2,y-h/2,len,h),h/2,h/2);
                    d.DrawRoundedRectangle(accent,null,new Rect(x+1.2,y-h/2,len,h),h/2,h/2);
                } else d.DrawRoundedRectangle(accent,null,new Rect(x-span/2,y-h/2,span,h),h/2,h/2);
                return;
            }
            var color=B(P.Dark?"F6F7FC":"DA1D273C");
            double dot=Compact?1.65:2.12;
            if (multiple) {
                d.DrawEllipse(color,null,new Point(x-dot*1.55,y),dot,dot);
                d.DrawEllipse(color,null,new Point(x+dot*1.55,y),dot,dot);
            } else d.DrawEllipse(color,null,new Point(x,y),dot,dot);
        }
    }
}
