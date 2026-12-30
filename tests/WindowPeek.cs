using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Controls;

namespace TideDock
{
    internal sealed partial class WindowPicker
    {
        internal IntPtr TestHost { get { return previewHost; } }
        internal TaskItem TestTarget { get { return candidate; } }
        internal void NextTestPage() { Turn(1); }
        internal bool MatchesCaption(int index, string expected)
        {
            var block=captions[index];
            return block.Text==expected && (string)block.ToolTip==expected &&
                System.Windows.Automation.AutomationProperties.GetName(tiles.Children[index])==expected;
        }
        internal bool TitleAndCloseClearImage(bool below)
        {
            foreach (var area in targets)
            {
                var stack=(DockPanel)area.Parent;
                var row=(DockPanel)stack.Children[0];
                var close=(Border)row.Children[0];
                var rowBox=row.TransformToAncestor(stack).TransformBounds(new Rect(row.RenderSize));
                var imageBox=area.TransformToAncestor(stack).TransformBounds(new Rect(area.RenderSize));
                var closeBox=close.TransformToAncestor(stack).TransformBounds(new Rect(close.RenderSize));
                if (imageBox.Height<1 || closeBox.Height<1 || !rowBox.Contains(closeBox)) return false;
                if (below ? rowBox.Top < imageBox.Bottom-.01 : rowBox.Bottom > imageBox.Top+.01) return false;
            }
            return targets.Count>0;
        }
        internal Point TilePoint(int index)
        {
            var tile = (FrameworkElement)tiles.Children[index];
            return tile.TranslatePoint(new Point(tile.ActualWidth / 2, tile.ActualHeight / 2), this);
        }
        internal Point CaptionActionPoint(int index, int action)
        {
            var row = (DockPanel)((DockPanel)targets[index].Parent).Children[0];
            var button = (Border)row.Children[action];
            return button.TranslatePoint(new Point(button.ActualWidth / 2, button.ActualHeight / 2), this);
        }
    }

    internal sealed partial class DockWindow
    {
        static void TestPagedCaptions()
        {
            // Without an HWND, CurrentTitle falls back to the scan snapshot.
            int count=3*Math.Max(1,(int)(SystemParameters.PrimaryScreenWidth/216))+1;
            var old=new List<TaskItem>();
            var fresh=new List<TaskItem>();
            for(int i=0;i<count;i++){
                old.Add(new TaskItem{ProcessId=(uint)i+1,Title="Before"});
                fresh.Add(new TaskItem{ProcessId=(uint)i+1,Title="After"});
            }
            var cards=new WindowPicker(old,"Test",200,640,false,delegate{},null,IntPtr.Zero,null);
            try {
                Check(cards.UpdateTitles(fresh)&&cards.MatchesCaption(0,"After")&&old[0].Title=="Before",
                    "caption refresh leaves the earlier scan untouched");
                cards.NextTestPage();
                Check(cards.MatchesCaption(0,"After")&&old[count-1].Title=="Before",
                    "a later page uses updated fallback titles");
            } finally { cards.Close(); }
        }
        void TestWindowPeek()
        {
            TestPagedCaptions();
            var fitted = WindowPicker.FitSource(2880, 1704, 400, 220, true);
            Check(fitted.Right - fitted.Left == 372 && fitted.Bottom - fitted.Top == 220, "minimized Chrome surface retains aspect ratio");
            var full = WindowPicker.FitSource(1260, 732, 2880, 1800, false);
            Check(full.Right - full.Left == 1260 && full.Bottom - full.Top == 732, "peek keeps normal window pixel dimensions");
            var portrait = WindowPicker.FitSource(1200, 2400, 2880, 1800, false);
            Check(portrait.Right - portrait.Left == 900 && portrait.Bottom - portrait.Top == 1800, "oversized vertical window fits without stretch");

            Frames(false);
            busy = true;
            var one = new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, Background = Brushes.SteelBlue,
                Width=460, Height=410, Left=-6200, Top=-6400, ShowActivated=false, ShowInTaskbar=false };
            var two = new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, Background = Brushes.SeaGreen,
                Width=640, Height=360, Left=-6200, Top=-6400, ShowActivated=false, ShowInTaskbar=false };
            try
            {
                one.Title=two.Title="百度网盘";
                one.Show(); two.Show();
                uint pid=(uint)Process.GetCurrentProcess().Id;
                var a = new TaskItem {Handle=new WindowInteropHelper(one).Handle,ProcessId=pid,Title="First"};
                var b = new TaskItem {Handle=new WindowInteropHelper(two).Handle,ProcessId=pid,Title="Second"};
                var scan = new List<TaskItem>{b,a};
                windowOrder.Observe(scan);
                ShowPicker(1,scan);
                picker.UpdateLayout();
                Check(picker.MatchesCaption(0,"百度网盘")&&picker.MatchesCaption(1,"百度网盘"),
                    "live Windows captions override stale scan data without numbering duplicates");
                Check(Math.Abs(picker.Width - 351) < 2 && Math.Abs(picker.Height - 158) < 1, "native variable-width two-window sizing");
                Check(picker.TitleAndCloseClearImage(false),"default title and close button above image");
                var left = picker.TilePoint(0); var right = picker.TilePoint(1);
                IntPtr fg = Tasks.Foreground();
                picker.TrackPeek(hwnd,left.X,left.Y,0);
                Check(picker.TestHost == IntPtr.Zero && picker.TestTarget == a, "first tile on left waits for hover");
                picker.TrackPeek(hwnd,left.X,left.Y,210);
                var host = picker.TestHost;
                Check(host != IntPtr.Zero && Native.IsWindow(host) && Tasks.Foreground() == fg, "hover shows preview without changing foreground");
                one.Title="微信图片 2 - 微信";
                two.Title="A & B · 03 | Google Chrome";
                var freshA=new TaskItem{Handle=a.Handle,ProcessId=pid,Title=Tasks.CurrentTitle(a),Name="微信"};
                var freshB=new TaskItem{Handle=b.Handle,ProcessId=pid,Title=Tasks.CurrentTitle(b),Name="Google Chrome"};
                Check(picker.UpdateTitles(new List<TaskItem>{freshA,freshB})&&picker.MatchesCaption(0,one.Title)&&
                    picker.MatchesCaption(1,two.Title)&&picker.TestHost==host&&picker.TestTarget==freshA,
                    "a live title change preserves numbers, suffixes, ampersands and active peek");
                Check(!picker.UpdateTitles(new List<TaskItem>{freshB,freshA})&&picker.MatchesCaption(0,one.Title),
                    "mismatched window identity cannot relabel a card");
                two.Title=new string('名',1125)+" - 微信";
                Check(Tasks.CurrentTitle(b)==two.Title,"long Windows titles survive the scan buffer limit");
                Check((Native.GetWindowLong(host,-20) & 0x08080020) == 0x08080020, "preview is non-activating and click-through");
                picker.TrackPeek(hwnd,left.X,left.Y,20000);
                Check(picker.TestHost == host, "steady hover keeps one preview host");
                var close = picker.CaptionActionPoint(0,0);
                picker.TrackPeek(hwnd,close.X,close.Y,20010);
                picker.TrackPeek(hwnd,close.X,close.Y,20210);
                Check(!Native.IsWindow(host) && picker.TestTarget==null && picker.TestHost==IntPtr.Zero && picker.IsVisible,
                    "hovering close dismisses the peek but keeps the picker open");
                picker.TrackPeek(hwnd,left.X,left.Y,20220);
                picker.TrackPeek(hwnd,left.X,left.Y,20420);
                host=picker.TestHost;
                Check(host!=IntPtr.Zero && picker.TestTarget==freshA,"returning to the thumbnail resumes peek");
                picker.TrackPeek(hwnd,right.X,right.Y,20430);
                Check(!Native.IsWindow(host) && picker.TestTarget == freshB, "crossing to the newer tile removes the old preview");
                picker.TrackPeek(hwnd,right.X,right.Y,20630);
                host = picker.TestHost;
                Check(host != IntPtr.Zero && Tasks.Foreground()==fg, "second thumbnail has a separate non-activating preview");
                picker.TrackPeek(hwnd,-2,-2,20640);
                Check(!Native.IsWindow(host) && picker.TestHost==IntPtr.Zero && Tasks.Foreground()==fg, "leaving a tile restores previous view");
                freshB.ProcessId=pid+1;
                picker.TrackPeek(hwnd,right.X,right.Y,21000);
                picker.TrackPeek(hwnd,right.X,right.Y,21400);
                Check(picker.TestHost==IntPtr.Zero, "peek rejects a stale owner");
                freshB.ProcessId=pid;
                picker.TrackPeek(hwnd,right.X,right.Y,21500);
                picker.TrackPeek(hwnd,right.X,right.Y,21900);
                host = picker.TestHost;
                freshB.ProcessId=pid+1;
                picker.TrackPeek(hwnd,right.X,right.Y,22200);
                Check(!Native.IsWindow(host)&&picker.TestHost==IntPtr.Zero,"active preview stops when its source is no longer valid");
                freshB.ProcessId=pid;
                picker.TrackPeek(hwnd,right.X,right.Y,22300);
                picker.TrackPeek(hwnd,right.X,right.Y,22600);
                host = picker.TestHost;
                ClosePicker();
                Check(host!=IntPtr.Zero && !Native.IsWindow(host), "closing a picker releases its preview");
                p.TitlesBelow=true;
                var pin=catalog.Items[1].Pin;
                string oldKey=pin.Key;
                try { pin.Key="chrome"; ShowPicker(1,scan); }
                finally { pin.Key=oldKey; }
                picker.UpdateLayout();
                Check(picker.TitleAndCloseClearImage(true)&&CountCloseButtons(picker)==2,
                    "bottom titles keep each close button clear of thumbnail");
                Check(picker.MatchesCaption(0,one.Title)&&picker.MatchesCaption(1,two.Title),
                    "bottom captions and full text retain the complete Windows names");
                Check(Math.Abs(picker.Width-351)<2 && Math.Abs(picker.Height-158)<1,
                    "bottom titles keep native preview sizes");
                picker.TrackPeek(hwnd,right.X,right.Y,23000);
                picker.TrackPeek(hwnd,right.X,right.Y,23300);
                Check(picker.TestHost!=IntPtr.Zero && picker.TestTarget==b,"bottom title preserves hover preview order");
                var search=picker.CaptionActionPoint(1,1);
                picker.TrackPeek(hwnd,search.X,search.Y,23400);
                picker.TrackPeek(hwnd,search.X,search.Y,23600);
                Check(picker.TestHost==IntPtr.Zero && picker.TestTarget==null && picker.IsVisible,
                    "bottom tab search button never triggers a window peek");
                close=picker.CaptionActionPoint(1,0);
                picker.TrackPeek(hwnd,close.X,close.Y,23700);
                picker.TrackPeek(hwnd,close.X,close.Y,24000);
                Check(picker.TestHost==IntPtr.Zero && picker.TestTarget==null && picker.IsVisible,
                    "bottom close button does not start a window peek");
            }
            finally { p.TitlesBelow=false; ClosePicker(); one.Close(); two.Close(); busy=false; }
        }
    }
}
