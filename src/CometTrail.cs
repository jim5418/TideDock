using System;
using System.Windows;
using System.Windows.Media;

namespace TideDock
{
    // One tapered arc, driven by the existing click clock on each surface.
    internal static class CometTrail
    {
        static Point At(double left, double span, double y, double arc, double t)
        {
            return new Point(left + span*t, y - 4*arc*t*(1-t));
        }

        internal static void Draw(DrawingContext dc, double left, double right, double y, double arc,
            double radius, double phase, double strength, Brush color, Brush glow)
        {
            if (phase <= 0 || phase >= 1 || right <= left || strength <= 0) return;
            double span = right-left;
            double t = phase*(2-phase);
            double start = Math.Max(0, t-.46*(1-phase*phase));
            double light = Math.Min(1, Math.Min(phase*7, (1-phase)*3));
            Point tip = At(left,span,y,arc,t);
            Point tail = At(left,span,y,arc,start);
            Point control = At(left,span,y,arc,(t+start)*.5);
            control.Y -= arc*(t-start)*(t-start);
            double r = radius * (.6 + .4*light);
            var trail = new StreamGeometry();
            using (var path = trail.Open())
            {
                path.BeginFigure(tail,true,true);
                path.QuadraticBezierTo(control,new Point(tip.X,tip.Y-r*.72),false,false);
                path.LineTo(new Point(tip.X,tip.Y+r*.72),false,false);
                path.QuadraticBezierTo(control,tail,false,false);
            }
            trail.Freeze();
            dc.PushOpacity(light*strength);
            dc.DrawGeometry(color,null,trail);
            dc.DrawEllipse(glow,null,tip,3.2*r,2.6*r);
            dc.DrawEllipse(color,null,tip,r,r);
            dc.DrawEllipse(Brushes.White,null,tip,.56*r,.56*r);
            dc.Pop();
        }
    }
}
