using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;

namespace TideDock
{
    internal sealed partial class WindowPicker : Window
    {
        readonly List<TaskItem> items;
        readonly Action<IntPtr> choose;
        internal Action<IntPtr> RequestClose;
        readonly Brush ink, muted;
        readonly SelectionBrushes selected;
        static readonly Brush CloseHover=Paint(0xC73541), ClosePressed=Paint(0xA12734);
        readonly List<TextBlock> captions = new List<TextBlock>();
        readonly Canvas tiles = new Canvas();
        readonly List<IntPtr> thumbnails = new List<IntPtr>();
        readonly List<Border> targets = new List<Border>();
        readonly List<Border> closeButtons = new List<Border>();
        Border searchButton;
        readonly int columns, capacity, pages;
        readonly double[] widths;
        readonly double tileHeight;
        readonly Action searchTabs;
        readonly ImageSource appIcon;
        readonly bool titlesBelow;
        readonly TextBlock counter;
        int page, wheel;
        IntPtr destination;
        const double Pad = 8, CaptionHeight = 40;
        const double MaxWidthDip = 200, MaxHeightDip = 110;

        public WindowPicker(List<TaskItem> items, string name, double anchorX, double bottomY,
                            bool dark, Action<IntPtr> choose, Action findTabs, IntPtr dock, ImageSource icon,
                            bool titlesBelow=false, int accentIndex=0)
        {
            this.items = new List<TaskItem>(items);
            this.choose = choose;
            searchTabs = findTabs;
            appIcon = icon;
            this.titlesBelow=titlesBelow;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.Manual;
            ShowActivated = ShowInTaskbar = Focusable = AllowsTransparency = false;
            Topmost = UseLayoutRounding = true;
            Title = name + Ui.T(" · 窗口预览"," · Window Preview");
            FontFamily = new FontFamily("Segoe UI, Microsoft YaHei UI");
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.Grayscale);
            Background = Paint(dark ? 0x20242D : 0xFAFBFC);
            ink = Paint(dark ? 0xF7F9FD : 0x152438);
            muted = Paint(dark ? 0xBBC6D7 : 0x546379);
            selected = SelectionBrushes.For(accentIndex,dark);

            // Windows 11 fits the full surface within 200 x 110 DIPs. The card
            // wraps that image, including for non-maximized and portrait windows.
            double screen = SystemParameters.PrimaryScreenWidth;
            double usable = Math.Max(100, screen - 24);
            double available = Math.Max(90, bottomY - 12);
            int count = items.Count;
            int maxCols = Math.Max(1, (int)(usable / (MaxWidthDip + 2 * Pad)));
            int maxRows = Math.Max(1, Math.Min(3, (int)((available - 32) / (MaxHeightDip + CaptionHeight + Pad))));
            int rows = Math.Min(maxRows, (count + maxCols - 1) / maxCols);
            columns = Math.Min(maxCols, (count + rows - 1) / rows);
            capacity = columns * rows;
            pages = (count + capacity - 1) / capacity;
            double header = pages > 1 ? 32 : 0;
            double maxHeight = Math.Max(1, Math.Min(MaxHeightDip, (available - header) / rows - CaptionHeight - Pad));
            double maxWidth = Math.Min(MaxWidthDip, usable / columns - 2 * Pad);
            widths = new double[count];
            double contentHeight = 0, rowWidth = 0, widest = 0;
            for (int i = 0; i < count; ++i)
            {
                NativeSize size = SourceSize(dock, items[i].Handle);
                double scale = Math.Min(maxWidth / size.Width, maxHeight / size.Height);
                double imageWidth = Math.Round(size.Width * scale * 2) / 2.0;
                widths[i] = Math.Min(maxWidth, Math.Max(searchTabs != null ? 124 : 100, imageWidth)) + 2 * Pad;
                contentHeight = Math.Max(contentHeight, Math.Round(size.Height * scale * 2) / 2.0);
                rowWidth += widths[i];
                widest = Math.Max(widest, rowWidth);
                if ((i + 1) % columns == 0) rowWidth = 0;
            }
            tileHeight = CaptionHeight + Pad + Math.Max(Math.Min(40, maxHeight), contentHeight);
            Width = widest;
            Height = header + rows * tileHeight;
            Left = Math.Round(Math.Max(12, Math.Min(anchorX - Width / 2, screen - Width - 12)));
            Top = bottomY - Height;
            var body = new DockPanel();
            var head = new DockPanel { Height = header, Margin = new Thickness(Pad, 0, Pad, 0) };
            DockPanel.SetDock(head, Dock.Top);
            body.Children.Add(head);
            body.Children.Add(tiles);
            Content = body;
            if (pages > 1)
            {
                AddControl(head, Label("›", 19, selected.Glyph), delegate { Turn(1); });
                counter = Label("", 12, muted);
                counter.Margin = new Thickness(4,0,2,0);
                DockPanel.SetDock(counter, Dock.Right);
                head.Children.Add(counter);
                AddControl(head, Label("‹", 19, selected.Glyph), delegate { Turn(-1); });
                PreviewMouseWheel += delegate(object sender, MouseWheelEventArgs e)
                {
                    e.Handled = true;
                    wheel += e.Delta;
                    if (Math.Abs(wheel) >= 120) { Turn(-Math.Sign(wheel)); wheel = 0; }
                };
            }
            if (pages > 1) head.Children.Add(Label(items.Count + Ui.T(" 个窗口"," windows"), 12.5, muted));
            RenderPage();
            SourceInitialized += delegate
            {
                destination = new WindowInteropHelper(this).Handle;
                if(destination==IntPtr.Zero)return;
                var source=HwndSource.FromHwnd(destination);
                if(source==null||source.IsDisposed)return;
                const int WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOOLWINDOW = 0x80;
                SetWindowLong(destination, -20, GetWindowLong(destination, -20) | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW);
                source.AddHook(PreventActivation);
                int round = 2, theme = dark ? 1 : 0;
                DwmSetWindowAttribute(destination, 33, ref round, sizeof(int));
                DwmSetWindowAttribute(destination, 20, ref theme, sizeof(int));
            };
            Loaded += delegate {
                try { AttachPreviews(); }
                catch (Exception ex) { ReleasePreviews();Program.Error(ex); }
            };
            Closing += delegate { ReleasePreviews(); };
            Closed += delegate { destination = IntPtr.Zero; };
        }

        static NativeSize SourceSize(IntPtr dock, IntPtr window)
        {
            IntPtr thumbnail;
            if (window != IntPtr.Zero && DwmRegisterThumbnail(dock, window, out thumbnail) == 0)
            {
                try
                {
                    NativeSize size;
                    if (DwmQueryThumbnailSourceSize(thumbnail, out size) == 0 && size.Width > 0 && size.Height > 0)
                        return size;
                }
                finally { DwmUnregisterThumbnail(thumbnail); }
            }
            return new NativeSize { Width = 16, Height = 9 };
        }

        public bool ContainsPoint(double x, double y)
        {
            return x >= Left && x < Left + Width && y >= Top && y < Top + Height;
        }

        static IntPtr PreventActivation(IntPtr hwnd, int msg, IntPtr w, IntPtr l, ref bool handled)
        {
            if (msg == 0x21) { handled = true; return (IntPtr)3; } // MA_NOACTIVATE
            return IntPtr.Zero;
        }

        static Brush Paint(int rgb)
        {
            var b = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
            b.Freeze();
            return b;
        }

        static TextBlock Label(string text, double size, Brush color)
        {
            return new TextBlock {
                Text = text, FontSize = size, Foreground = color, VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
        }

        // Window handles identify cards. Captions belong to the application:
        // two windows with identical text are still two independent targets.
        static void SetCaption(TextBlock caption, Border tile, string title)
        {
            caption.Text = title ?? "";
            caption.ToolTip = caption.Text;
            System.Windows.Automation.AutomationProperties.SetName(tile, caption.Text);
        }

        // Update text in place on a tab or document change. Keep hover, DWM
        // thumbnails and close buttons intact while the window list is stable.
        internal bool UpdateTitles(List<TaskItem> ordered)
        {
            if (ordered.Count != items.Count) return false;
            for (int i = 0; i < items.Count; i++)
                if (items[i].Handle != ordered[i].Handle || items[i].ProcessId != ordered[i].ProcessId)
                    return false;
            int first = page * capacity;
            for (int i = 0; i < items.Count; i++)
            {
                // Refresh off-page fallbacks too. Follow the same window across
                // snapshots without restarting its hover delay or DWM preview.
                if (candidate == items[i]) candidate = ordered[i];
                items[i] = ordered[i];
                int slot = i - first;
                if (slot >= 0 && slot < captions.Count && captions[slot].Text != ordered[i].Title)
                    SetCaption(captions[slot], (Border)tiles.Children[slot], ordered[i].Title);
            }
            return true;
        }

        Border Interactive(UIElement content, Action action, bool isClose=false)
        {
            var b = new Border {
                Child = content, Background = Brushes.Transparent,
                CornerRadius = new CornerRadius(6), Cursor = Cursors.Hand, Focusable = false
            };
            Brush hover = isClose ? CloseHover : selected.Hover;
            Brush pressed = isClose ? ClosePressed : selected.Pressed;
            b.MouseEnter += delegate { b.Background = b.IsMouseCaptured ? pressed : hover; };
            b.MouseLeave += delegate { b.Background = Brushes.Transparent; };
            b.LostMouseCapture += delegate {
                b.Background = b.IsMouseOver ? hover : Brushes.Transparent;
            };
            b.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                e.Handled = true;
                if (b.CaptureMouse()) b.Background = pressed;
            };
            b.MouseLeftButtonUp += delegate(object sender, MouseButtonEventArgs e)
            {
                e.Handled = true;
                if (!b.IsMouseCaptured) return;
                b.ReleaseMouseCapture();
                if (new Rect(b.RenderSize).Contains(e.GetPosition(b))) action();
            };
            return b;
        }

        void AddClose(DockPanel caption,TaskItem item)
        {
            var cross=new Path {
                Data=Geometry.Parse("M 1,1 L 10,10 M 10,1 L 1,10"),Stroke=muted,StrokeThickness=1.5,
                StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
                VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center
            };
            var close=Interactive(cross,delegate{ StopPeek(); if(RequestClose!=null)RequestClose(item.Handle); },true);
            close.Width=28;close.Height=26;close.Margin=new Thickness(3,0,0,0);
            close.VerticalAlignment=VerticalAlignment.Center;
            string closeLabel=Ui.T("关闭此窗口","Close window");
            close.ToolTip=closeLabel;
            System.Windows.Automation.AutomationProperties.SetName(close,closeLabel);
            close.MouseEnter+=delegate{cross.Stroke=Brushes.White;};
            close.MouseLeave+=delegate{cross.Stroke=muted;};
            DockPanel.SetDock(close,Dock.Right);
            caption.Children.Add(close);
            closeButtons.Add(close);
        }

        void AddControl(DockPanel head, UIElement content, Action action)
        {
            var b = Interactive(content, action);
            b.VerticalAlignment = VerticalAlignment.Center;
            b.Height = 28;
            b.Padding = new Thickness(6,0,5,0);
            b.Margin = new Thickness(5,0,0,0);
            DockPanel.SetDock(b, Dock.Right);
            head.Children.Add(b);
        }

        void Turn(int delta)
        {
            page = (page + pages + delta) % pages;
            ReleasePreviews();
            RenderPage();
            AttachPreviews();
        }

        void RenderPage()
        {
            targets.Clear();
            captions.Clear();
            closeButtons.Clear();
            searchButton = null;
            tiles.Children.Clear();
            if (counter != null) counter.Text = (page + 1) + " / " + pages;
            int first = page * capacity;
            int length = Math.Min(capacity, items.Count - first);
            for (int i = 0; i < length; ++i)
            {
                TaskItem item = items[first + i];
                var stack = new DockPanel();
                var caption = Label("", 14, ink);
                captions.Add(caption);
                caption.ToolTipOpening += delegate(object sender, ToolTipEventArgs args) {
                    var line = new FormattedText(caption.Text, System.Globalization.CultureInfo.CurrentUICulture,
                        caption.FlowDirection, new Typeface(caption.FontFamily, caption.FontStyle, caption.FontWeight,
                        caption.FontStretch), caption.FontSize, ink, VisualTreeHelper.GetDpi(caption).PixelsPerDip);
                    args.Handled = line.WidthIncludingTrailingWhitespace <= caption.ActualWidth && line.Height <= caption.ActualHeight + 1;
                };
                caption.Margin = new Thickness(0,0,1,0);
                var rowHeader = new DockPanel { Height = CaptionHeight };
                AddClose(rowHeader, item);
                if (searchTabs != null && i == length - 1)
                {
                    var search = new Path {
                        Data = Geometry.Parse("M 10,5 A 5,5 0 1 1 0,5 A 5,5 0 1 1 10,5 M 8.6,8.6 L 13,13"),
                        Stroke = selected.Glyph, StrokeThickness = 1.5, StrokeEndLineCap = PenLineCap.Round,
                        VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center
                    };
                    var find = Interactive(search, searchTabs);
                    string searchLabel=Ui.T("搜索标签页","Search Tabs");
                    find.ToolTip = searchLabel;
                    System.Windows.Automation.AutomationProperties.SetName(find, searchLabel);
                    find.Width = find.Height = 26;
                    DockPanel.SetDock(find, Dock.Right);
                    rowHeader.Children.Add(find);
                    searchButton = find;
                }
                if (appIcon != null)
                    rowHeader.Children.Add(new Image { Source=appIcon, Width=16, Height=16, Margin=new Thickness(0,0,7,0) });
                rowHeader.Children.Add(caption);
                DockPanel.SetDock(rowHeader, titlesBelow ? Dock.Bottom : Dock.Top);
                stack.Children.Add(rowHeader);
                // The title is always visible once. Failed DWM registrations
                // leave a simple action instead of another label or card.
                var fallback = Label(Ui.T("点击打开窗口","Open window"), 12, muted);
                fallback.HorizontalAlignment = HorizontalAlignment.Center;
                var target = new Border { Child = fallback };
                targets.Add(target);
                stack.Children.Add(target);
                var tile = Interactive(stack, delegate { choose(item.Handle); });
                tile.MouseLeave += delegate { StopPeek(); };
                SetCaption(caption, tile, Tasks.CurrentTitle(item));
                tile.Width = widths[first + i];
                tile.Height = tileHeight;
                tile.Padding = titlesBelow ? new Thickness(Pad,Pad,Pad,0) : new Thickness(Pad,0,Pad,Pad);
                int row = i / columns, start = row * columns;
                int count = Math.Min(columns, length - start);
                double rowWidth = widths.Skip(first + start).Take(count).Sum();
                double offset = widths.Skip(first + start).Take(i - start).Sum();
                Canvas.SetLeft(tile, (Width - rowWidth) / 2 + offset);
                Canvas.SetTop(tile, row * tileHeight);
                tiles.Children.Add(tile);
            }
        }

        void AttachPreviews()
        {
            if (destination == IntPtr.Zero || !IsVisible || thumbnails.Count > 0) return;
            UpdateLayout();
            if(destination==IntPtr.Zero||!IsVisible)return;
            var source = HwndSource.FromHwnd(destination);
            if (source == null || source.CompositionTarget == null) return;
            Matrix pixels = source.CompositionTarget.TransformToDevice;
            for (int i = 0; i < targets.Count; ++i)
            {
                IntPtr thumbnail;
                var target = targets[i];
                IntPtr hwnd = items[page * capacity + i].Handle;
                if (hwnd == IntPtr.Zero || DwmRegisterThumbnail(destination, hwnd, out thumbnail) != 0) continue;
                thumbnails.Add(thumbnail);
                NativeSize size;
                if (DwmQueryThumbnailSourceSize(thumbnail, out size) != 0 || size.Width < 1 || size.Height < 1) continue;
                // Always use the compositor's dimensions. A minimized Chrome window
                // can report a 288 x 37 client for a 2880 x 1704 thumbnail.
                // Layout is expressed in DIPs. DWM consumes destination client pixels.
                Point origin = pixels.Transform(target.TranslatePoint(new Point(), this));
                double width = target.ActualWidth * pixels.M11, height = target.ActualHeight * pixels.M22;
                if (width < 1 || height < 1) continue;
                var bounds = FitSource(size.Width, size.Height, (int)width, (int)height, true);
                if (Display(thumbnail, (int)Math.Round(origin.X) + bounds.Left, (int)Math.Round(origin.Y) + bounds.Top,
                            bounds.Right - bounds.Left, bounds.Bottom - bounds.Top))
                    target.Child.Visibility = Visibility.Hidden;
            }
        }

        void ReleasePreviews()
        {
            StopPeek();
            foreach (var handle in thumbnails) DwmUnregisterThumbnail(handle);
            thumbnails.Clear();
        }

        [StructLayout(LayoutKind.Sequential)] struct NativeSize { public int Width, Height; }
        [StructLayout(LayoutKind.Sequential)] struct NativeRect { public int Left, Top, Right, Bottom; }
        // dwmapi.h applies pshpack1.h, so fVisible starts at byte 37.
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        struct ThumbnailProperties
        {
            public uint Flags;
            public NativeRect Destination, Source;
            public byte Opacity;
            public int Visible, ClientOnly;
        }
        [DllImport("user32")] static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32")] static extern int SetWindowLong(IntPtr hwnd, int index, int value);
        [DllImport("dwmapi")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
        [DllImport("dwmapi")] static extern int DwmRegisterThumbnail(IntPtr target, IntPtr source, out IntPtr thumbnail);
        [DllImport("dwmapi")] static extern int DwmQueryThumbnailSourceSize(IntPtr thumbnail, out NativeSize size);
        [DllImport("dwmapi")] static extern int DwmUpdateThumbnailProperties(IntPtr thumbnail, ref ThumbnailProperties properties);
        [DllImport("dwmapi")] static extern int DwmUnregisterThumbnail(IntPtr thumbnail);
    }
}
