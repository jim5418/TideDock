using System;
using System.Globalization;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using Forms = System.Windows.Forms;

namespace TideDock {
    internal static class StatusArea {
        const int NetworkBit = 1, VolumeBit = 2, BatteryBit = 4;
        const double MenuTrayWidth = 30;

        // The same boundaries drive sizing, drawing and hit-testing during animation.
        struct Layout {
            public readonly double TrayEnd, NetworkEnd, VolumeEnd, QuickEnd, Width;
            public readonly int Signals, Key;
            public readonly bool Menu, Dark;
            public Layout(Preferences p, bool menu = false, bool? menuDark = null) {
                Menu = menu;
                Dark = menu ? (menuDark ?? p.MenuDark) : p.Dark;
                double signalWidth = menu ? 30 : 25;
                TrayEnd = p.ShowTray ? (menu ? MenuTrayWidth : 26) : 0;
                NetworkEnd = TrayEnd + (p.ShowNetwork ? signalWidth : 0);
                VolumeEnd = NetworkEnd + (p.ShowVolume ? signalWidth : 0);
                QuickEnd = VolumeEnd + (p.ShowBattery ? (menu ? 68 : 58) : 0);
                double clockWidth = menu
                    ? (p.ShowDate ? (p.ShowTime ? 150 : 102) : p.ShowTime ? 54 : 0)
                    : (p.ShowDate ? (p.ShowTime ? 70 : 76) : p.ShowTime ? 54 : 0);
                Width = QuickEnd + clockWidth;
                Signals = (p.ShowNetwork ? NetworkBit : 0) | (p.ShowVolume ? VolumeBit : 0) |
                    (p.ShowBattery ? BatteryBit : 0);
                Key = Signals | (p.ShowTray ? 8 : 0) | (p.ShowTime ? 16 : 0) |
                    (p.ShowDate ? 32 : 0) | (Dark ? 64 : 0) | (menu ? 256 : 0) | (Ui.English ? 512 : 0);
            }
            // Project shared edges once in the same direction for both hit tests
            // and highlights. Narrow menus can place an edge between two DIPs.
            public double Edge(Rect area, int boundary) {
                if (boundary == 0) return area.Left;
                if (boundary == 3) return area.Right;
                double x = boundary == 1 ? TrayEnd : QuickEnd;
                return x == Width ? area.Right : area.Left + area.Width*x/Width;
            }
            public Rect Bounds(Rect area, int part) {
                if (part < 0 || part > 2 || Width <= 0 || area.Width <= 0 || area.Height <= 0) return Rect.Empty;
                double left = Edge(area,part), right = Edge(area,part+1);
                return right > left ? new Rect(left,area.Top,right-left,area.Height) : Rect.Empty;
            }
        }

        internal static double TrayCenter(Rect rect) { return rect.X+13; }
        internal static double WidthFor(Preferences pref) { return pref.MenuBar ? 0 : new Layout(pref).Width; }
        public static double MenuWidth(Preferences p) { return new Layout(p,true).Width; }
        public static double MenuTrayCenter(Rect area) { return area.X + MenuTrayWidth / 2; }
        public static int MenuHit(Rect area, Point pt, Preferences p) {
            return Hit(area,pt,new Layout(p,true));
        }
        internal static Rect MenuBounds(Rect area, int part, Preferences p) {
            return new Layout(p,true).Bounds(area,part);
        }
        internal static int Hit(Rect rect, Point pt, Preferences pref) {
            return Hit(rect,pt,new Layout(pref));
        }
        static int Hit(Rect rect, Point pt, Layout layout) {
            if (rect.Width <= 0 || rect.Height <= 0 || !rect.Contains(pt)) return -1;
            if (layout.Width <= 0) return -1;
            if (layout.Width > layout.QuickEnd && pt.X >= layout.Edge(rect,2)) return 2;
            if (layout.Signals != 0 && pt.X >= layout.Edge(rect,1)) return 1;
            return 0;
        }

        // Only the two getters on the default render endpoint are invoked.
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        class AudioDevices {}
        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDevices {
            void SkipEnumerate();
            void GetDefaultAudioEndpoint(int flow, int role, out IDevice endpoint);
        }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDevice {
            void Activate(ref Guid iid, int context, IntPtr parameters, out IVolume volume);
        }
        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IVolume {
            void Skip1(); void Skip2(); void Skip3(); void Skip4(); void Skip5(); void Skip6();
            void GetMasterVolumeLevelScalar(out float level);
            void Skip8(); void Skip9(); void Skip10(); void Skip11(); void Skip12();
            void GetMute(out int mute);
        }
        static int Sound() {
            IDevices devices = null;
            IDevice output = null;
            IVolume volume = null;
            try {
                devices = (IDevices)new AudioDevices();
                devices.GetDefaultAudioEndpoint(0, 0, out output);
                Guid id = typeof(IVolume).GUID;
                output.Activate(ref id, 23, IntPtr.Zero, out volume);
                int mute;
                volume.GetMute(out mute);
                if (mute != 0) return 0;
                float fraction;
                volume.GetMasterVolumeLevelScalar(out fraction);
                return fraction <= 0 ? 0 : fraction < .5 ? 1 : 2;
            } finally {
                if (volume != null) Marshal.ReleaseComObject(volume);
                if (output != null) Marshal.ReleaseComObject(output);
                if (devices != null) Marshal.ReleaseComObject(devices);
            }
        }

        sealed class Readings {
            public int Network = -1, Volume = -1, Percent = -1;
            public bool Charging;
            public void ReadPower() {
                try {
                    var power = Forms.SystemInformation.PowerStatus;
                    var status = power.BatteryChargeStatus;
                    float p = power.BatteryLifePercent;
                    if (status != Forms.BatteryChargeStatus.Unknown &&
                        (status & Forms.BatteryChargeStatus.NoSystemBattery) == 0 && p >= 0 && p <= 1) {
                        Percent = (int)Math.Round(p*100);
                        Charging = (status & Forms.BatteryChargeStatus.Charging) != 0;
                    }
                } catch {}
            }
        }
        static volatile Readings current = new Readings();
        static volatile bool busy;
        static int sampledAt, sampledSignals;
        // The export process exits after a single frame, before a background
        // reading could be drawn. Collect local device state for this frame only.
        internal static void PreparePreview(Preferences pref) {
            var data=new Readings();
            if(pref.ShowBattery)data.ReadPower();
            if(pref.ShowVolume)try{data.Volume=Sound();}catch{}
            if(pref.ShowNetwork)try{data.Network=NetworkInterface.GetIsNetworkAvailable()?1:0;}catch{}
            current=data;sampledAt=Environment.TickCount;sampledSignals=new Layout(pref).Signals;
        }
        static void Refresh(int signals) {
            if (signals == 0 || busy) return;
            int now = Environment.TickCount;
            if (sampledSignals == signals && unchecked((uint)(now - sampledAt)) < 2200) return;
            sampledSignals = signals;
            sampledAt = now;
            busy = true;
            // Work is scheduled only while drawing. No timer wakes up a hidden Dock.
            ThreadPool.QueueUserWorkItem(delegate {
                try {
                    var next = new Readings();
                    if ((signals & BatteryBit) != 0) next.ReadPower();
                    if ((signals & NetworkBit) != 0)
                        try { next.Network = NetworkInterface.GetIsNetworkAvailable() ? 1 : 0; } catch {}
                    if ((signals & VolumeBit) != 0)
                        try { next.Volume = Sound(); } catch {}
                    var old = current;
                    if (next.Network != old.Network || next.Volume != old.Volume ||
                        next.Percent != old.Percent || next.Charging != old.Charging) current = next;
                } finally { busy = false; }
            });
        }

        static Brush Ink(string hex) {
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#" + hex));
        }
        static Pen Stroke(Brush brush, double width) {
            return new Pen(brush, width) {StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round};
        }
        static readonly Typeface Semi = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        static readonly Typeface Plain = new Typeface("Segoe UI");
        static readonly Typeface MenuText = new Typeface("Microsoft YaHei UI");
        static readonly double Dpi = VisualTreeHelper.GetDpi(new DrawingVisual()).PixelsPerDip;
        static void Label(DrawingContext d, string value, double x, double y, double size, Brush brush, bool strong) {
            var text = new FormattedText(value, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                strong ? Semi : Plain, size, brush, Dpi);
            d.DrawText(text, new Point(x - text.Width / 2, y - text.Height / 2));
        }
        static void MenuClock(DrawingContext d, DateTime now, Preferences p, Layout layout, Brush ink) {
            string value = "";
            if (p.ShowDate) {
                value = Ui.English ? now.ToString("ddd, MMM d",CultureInfo.InvariantCulture) :
                    now.ToString("M月d日",CultureInfo.InvariantCulture) + " 周" + "日一二三四五六"[(int)now.DayOfWeek];
                if (p.ShowTime) value += "  ";
            }
            if (p.ShowTime) value += now.ToString("HH:mm",CultureInfo.InvariantCulture);
            var text = new FormattedText(value,CultureInfo.GetCultureInfo(Ui.T("zh-CN","en-US")),FlowDirection.LeftToRight,
                Ui.English?Plain:MenuText,12.5,ink,Dpi);
            d.DrawText(text,new Point((layout.QuickEnd + layout.Width - text.Width) / 2,-text.Height / 2));
        }
        static DrawingGroup Build(Readings s, DateTime now, Preferences p, Layout layout, bool compact) {
            var drawing = new DrawingGroup();
            var ink = Ink(layout.Dark ? "FFFFFF" : "101928");
            var muted = Ink(layout.Dark ? "F0F4FC" : "1C2B42");
            var line = Stroke(ink, layout.Menu ? 1.4 : 1.55);
            using (var d = drawing.Open()) {
                if (p.ShowTray)
                    d.DrawGeometry(null, Stroke(ink, layout.Menu ? 1.45 : 1.8), Geometry.Parse(layout.Menu
                        ? "M10.5,-2 L15,2.5 19.5,-2" : "M8,2 L13,-3 18,2"));

                // Local connectivity only. No remote requests or signal-strength estimates.
                if (p.ShowNetwork) {
                    d.PushTransform(new TranslateTransform((layout.TrayEnd + layout.NetworkEnd) / 2,0));
                    if (layout.Menu) d.PushTransform(new ScaleTransform(.92,.92));
                    if (s.Network == 0) {
                        d.DrawEllipse(null, Stroke(ink, 1.35), new Point(0,0), 7,7);
                        d.DrawGeometry(null, Stroke(ink, 1.3), Geometry.Parse("M-5,-5 L5,5"));
                    } else {
                        var wifi = Stroke(s.Network < 0 ? muted : ink, layout.Menu ? 1.65 : 1.85);
                        d.DrawGeometry(null,wifi,Geometry.Parse("M-7.5,-2.6 Q0,-9.1 7.5,-2.6 M-5,.3 Q0,-4.1 5,.3 M-2.5,3.1 Q0,.8 2.5,3.1"));
                        d.DrawEllipse(ink,null,new Point(0,5.7),1.25,1.25);
                    }
                    if (layout.Menu) d.Pop();
                    d.Pop();
                }
                if (p.ShowVolume) {
                    d.PushTransform(new TranslateTransform(layout.NetworkEnd + (layout.Menu ? 2.5 : 0),0));
                    if (layout.Menu) d.PushTransform(new ScaleTransform(.9,.9,12.5,0));
                    d.DrawGeometry(ink, Stroke(ink,1.1), Geometry.Parse("M5,-2.5 L8,-2.5 12,-6.1 12,6.1 8,2.5 5,2.5 Z"));
                    if (s.Volume == 0)
                        d.DrawGeometry(null,line,Geometry.Parse("M15.5,-2.5 L20.5,2.5 M15.5,2.5 L20.5,-2.5"));
                    if (s.Volume >= 1) d.DrawGeometry(null,line,Geometry.Parse("M15.2,-3.2 Q18.2,0 15.2,3.2"));
                    if (s.Volume >= 2) d.DrawGeometry(null,line,Geometry.Parse("M18,-5.6 Q23,0 18,5.6"));
                    if (layout.Menu) d.Pop();
                    d.Pop();
                }
                if (p.ShowBattery) {
                    d.PushTransform(new TranslateTransform(layout.VolumeEnd + (layout.Menu ? 5 : 0),0));
                    var fill = s.Charging ? Ink(layout.Dark ? "52E7AF" : "05714C") :
                        s.Percent >= 0 && s.Percent <= 15 ? Ink(layout.Dark ? "FF958B" : "B22D2B") : ink;
                    d.DrawRoundedRectangle(null,Stroke(muted,layout.Menu ? 1 : 1.25),new Rect(3.5,-5.1,17.8,10.2),2.5,2.5);
                    d.DrawRoundedRectangle(muted,null,new Rect(22.6,-2.05,1.55,4.1),.75,.75);
                    if (s.Percent > 0)
                        d.DrawRoundedRectangle(fill,null,new Rect(4.9,-3.7,Math.Max(1,15*s.Percent/100.0),7.4),1.35,1.35);
                    if (s.Charging)
                        d.DrawGeometry(Brushes.White,Stroke(Ink("047250"),.85),Geometry.Parse("M14.4,-6.5 L9.1,.7 12,.7 10.7,6.5 16,-.9 13,-.9 Z"));
                    Label(d, s.Percent < 0 ? "—" : s.Percent + "%", 41, -.3, 12, ink, !layout.Menu);
                    d.Pop();
                }

                if (layout.Menu && (p.ShowTime || p.ShowDate)) {
                    MenuClock(d, now, p, layout, ink);
                } else if (p.ShowTime || p.ShowDate) {
                    if (layout.QuickEnd > 0) {
                        double h = compact ? 10 : 12, x = layout.QuickEnd + .5;
                        d.DrawLine(Stroke(Ink(layout.Dark ? "45FFFFFF" : "40233757"),1),new Point(x,-h),new Point(x,h));
                    }
                    double center = (layout.Width + layout.QuickEnd) * .5;
                    double offset = p.ShowTime && p.ShowDate ? (compact ? 7.5 : 8.5) : 0;
                    if (p.ShowTime)
                        Label(d,now.ToString("HH:mm",CultureInfo.InvariantCulture),center,-offset,compact ? 13.5 : 14.5,ink,true);
                    if (p.ShowDate)
                        Label(d,now.ToString(Ui.T("yyyy/MM/dd","MM/dd/yyyy"),CultureInfo.InvariantCulture),center,offset,p.ShowTime ? 11.5 : 12.5,muted,!p.ShowTime);
                }
            }
            drawing.Freeze();
            return drawing;
        }

        static DrawingGroup graphic;
        static Readings shown;
        static long clock;
        static int cacheKey;
        public static void DrawMenu(DrawingContext d, Rect area, Preferences p, int hover, bool? dark = null) {
            Draw(d,area,p,new Layout(p,true,dark),hover);
        }
        internal static void Draw(DrawingContext d, Rect rect, Preferences pref) {
            Draw(d,rect,pref,new Layout(pref),-1);
        }
        static void Draw(DrawingContext d, Rect rect, Preferences pref, Layout layout, int hover) {
            if (rect.Width <= 0 || rect.Height <= 0) return;
            if (layout.Width <= 0) return;
            Refresh(layout.Signals);
            var s = current;
            var now = pref.ShowTime || pref.ShowDate ? DateTime.Now : DateTime.MinValue;
            long m = now.Ticks / (pref.ShowTime ? TimeSpan.TicksPerMinute : TimeSpan.TicksPerDay);
            bool compact = rect.Height < 45;
            int key = layout.Key | (compact ? 128 : 0);
            if (graphic == null || s != shown || clock != m || cacheKey != key) {
                graphic = Build(s,now,pref,layout,compact);
                shown = s; clock = m; cacheKey = key;
            }
            d.PushTransform(new TranslateTransform(rect.X, rect.Y + rect.Height*.5));
            if (rect.Width != layout.Width) d.PushTransform(new ScaleTransform(rect.Width/layout.Width,1));
            // Keep the hover wash outside the cached drawing so moving the pointer
            // doesn't reformat the clock or rebuild any device icons.
            if (layout.Menu && hover >= 0 && hover <= 2 && rect.Height > 6) {
                Rect bounds = layout.Bounds(new Rect(0,-rect.Height/2,layout.Width,rect.Height),hover);
                if (bounds.Width > 2) {
                    bounds.Inflate(-1,-1);
                    d.DrawRoundedRectangle(SelectionBrushes.For(pref.MenuTint,layout.Dark).Hover, null,bounds,4,4);
                }
            }
            d.DrawDrawing(graphic);
            if (rect.Width != layout.Width) d.Pop();
            d.Pop();
        }
    }
}
