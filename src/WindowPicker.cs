using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;

namespace TideDock
{
    internal sealed class WindowPicker : Window
    {
        readonly List<TaskItem> items;
        readonly Action<IntPtr> choose;
        internal Action<IntPtr> RequestClose;
        readonly Brush ink, muted, hover, accent;
        readonly string[] titles;
        readonly Canvas tiles = new Canvas();
        readonly List<IntPtr> thumbnails = new List<IntPtr>();
        readonly List<Border> targets = new List<Border>();
        readonly int columns, capacity, pages;
        readonly double tileWidth, tileHeight;
        readonly TextBlock counter;
        int page, wheel;
        IntPtr destination;
        const double Gap = 6, Pad = 8;

        public WindowPicker(List<TaskItem> items, string name, double anchorX, double bottomY,
                            bool dark, Action<IntPtr> choose, Action findTabs)
        {
            this.items = new List<TaskItem>(items);
            this.choose = choose;
            titles = WindowTitles(items, name);
            bool single = items.Count == 1;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.Manual;
            ShowActivated = ShowInTaskbar = Focusable = AllowsTransparency = false;
            Topmost = UseLayoutRounding = true;
            Title = name + " · 窗口预览";
            FontFamily = new FontFamily("Segoe UI, Microsoft YaHei UI");
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.Grayscale);
            Background = Paint(dark ? 0x20242D : 0xFAFBFC);
            ink = Paint(dark ? 0xF7F9FD : 0x152438);
            muted = Paint(dark ? 0xBBC6D7 : 0x546379);
            hover = Paint(dark ? 0x304565 : 0xDFEEFF);
            accent = Paint(dark ? 0x91C6FF : 0x3878B3);

            // Page instead of scrolling a clipped DWM visual over the heading.
            double screen = SystemParameters.PrimaryScreenWidth;
            double usable = screen - 2 * (Pad + 12);
            double available = Math.Max(90, bottomY - 12 - Pad - 36);
            int count = Math.Max(1, items.Count);
            int maxCols = Math.Max(1, Math.Min(4, (int)((usable + Gap) / (196 + Gap))));
            int maxRows = Math.Max(1, Math.Min(3, (int)((available + Gap) / (138 + Gap))));
            int rows = Math.Min(maxRows, (count + maxCols - 1) / maxCols);
            columns = Math.Min(maxCols, (count + rows - 1) / rows);
            capacity = columns * rows;
            pages = (count + capacity - 1) / capacity;
            tileWidth = Math.Floor(Math.Min(columns == 1 ? 257 : 224, (usable + Gap) / columns - Gap));
            tileHeight = Math.Floor(Math.Min(single ? 148 : 157, (available + Gap) / rows - Gap));
            // The tile labels already identify each window. Reserve a heading only
            // for the single title, tab search or multiple-page navigation.
            double header = single || findTabs != null || pages > 1 ? 36 : 3;
            Width = Pad * 2 + columns * (tileWidth + Gap) - Gap;
            Height = header + Pad + rows * (tileHeight + Gap) - Gap;
            Left = Math.Round(Math.Max(12, Math.Min(anchorX - Width / 2, screen - Width - 12)));
            Top = bottomY - Height;
            var body = new DockPanel { Margin = new Thickness(Pad, 0, Pad, Pad) };
            var head = new DockPanel { Height = header };
            DockPanel.SetDock(head, Dock.Top);
            body.Children.Add(head);
            body.Children.Add(tiles);
            Content = body;

            if (single) AddClose(head,items[0]);
            if (findTabs != null)
            {
                var search = new StackPanel { Orientation = Orientation.Horizontal };
                search.Children.Add(new Path {
                    Data = Geometry.Parse("M 10,5 A 5,5 0 1 1 0,5 A 5,5 0 1 1 10,5 M 8.6,8.6 L 13,13"),
                    Stroke = accent, StrokeThickness = 1.5, StrokeEndLineCap = PenLineCap.Round,
                    VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0,0,6,0)
                });
                search.Children.Add(Label("搜索标签页", 12.5, accent));
                AddControl(head, search, findTabs);
            }
            if (pages > 1)
            {
                AddControl(head, Label("›", 19, accent), delegate { Turn(1); });
                counter = Label("", 12, muted);
                counter.Margin = new Thickness(4,0,2,0);
                DockPanel.SetDock(counter, Dock.Right);
                head.Children.Add(counter);
                AddControl(head, Label("‹", 19, accent), delegate { Turn(-1); });
                PreviewMouseWheel += delegate(object sender, MouseWheelEventArgs e)
                {
                    e.Handled = true;
                    wheel += e.Delta;
                    if (Math.Abs(wheel) >= 120) { Turn(-Math.Sign(wheel)); wheel = 0; }
                };
            }
            if (single)
            {
                var heading = Label(titles[0], 13, ink);
                heading.Margin = new Thickness(4, 0, 2, 0);
                heading.FontWeight = FontWeights.Medium;
                head.Children.Add(Interactive(heading, delegate { choose(this.items[0].Handle); }));
            }
            else if (findTabs != null || pages > 1)
            {
                var total = Label(items.Count + " 个窗口", 12.5, muted);
                total.Margin = new Thickness(4,0,0,0);
                head.Children.Add(total);
            }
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

        static string[] WindowTitles(List<TaskItem> windows, string name)
        {
            var labels = new string[windows.Count];
            var counts = new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < windows.Count; i++)
            {
                var task = windows[i];
                string text = (task.Title ?? "").Replace('\r',' ').Replace('\n',' ').Trim();
                // Keep the document, conversation or tab name, omitting the
                // application suffix only when it is an exact match.
                foreach (string app in new[] { name, task.Name })
                {
                    if (String.IsNullOrWhiteSpace(app)) continue;
                    foreach (string sep in new[] { " - ", " — ", " – ", " | ", " · " })
                    {
                        string suffix = sep + app;
                        if (text.Length > suffix.Length && text.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                            text = text.Substring(0,text.Length - suffix.Length).TrimEnd();
                    }
                }
                if (text.Length == 0) text = String.IsNullOrWhiteSpace(name) ? "窗口" : name;
                labels[i] = text;
                int count;
                counts.TryGetValue(text, out count);
                counts[text] = count + 1;
            }
            for (int i = 0; i < labels.Length; ++i)
                if (counts[labels[i]] > 1) labels[i] = (i + 1) + "  " + labels[i];
            return labels;
        }

        Border Interactive(UIElement content, Action action)
        {
            var b = new Border {
                Child = content, Background = Brushes.Transparent,
                CornerRadius = new CornerRadius(6), Cursor = Cursors.Hand, Focusable = false
            };
            b.MouseEnter += delegate { b.Background = hover; };
            b.MouseLeave += delegate { b.Background = Brushes.Transparent; };
            b.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                e.Handled = true;
                b.CaptureMouse();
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
            var close=Interactive(cross,delegate{ if(RequestClose!=null)RequestClose(item.Handle); });
            close.Width=28;close.Height=26;close.Margin=new Thickness(3,0,0,0);
            close.VerticalAlignment=VerticalAlignment.Center;
            close.ToolTip="关闭此窗口";
            System.Windows.Automation.AutomationProperties.SetName(close,"关闭此窗口");
            close.MouseEnter+=delegate{close.Background=Paint(0xC73541);cross.Stroke=Brushes.White;};
            close.MouseLeave+=delegate{cross.Stroke=muted;};
            DockPanel.SetDock(close,Dock.Right);
            caption.Children.Add(close);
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
            tiles.Children.Clear();
            if (counter != null) counter.Text = (page + 1) + " / " + pages;
            int first = page * capacity;
            int length = Math.Min(capacity, items.Count - first);
            for (int i = 0; i < length; ++i)
            {
                TaskItem item = items[first + i];
                string title = titles[first + i];
                var stack = new DockPanel();
                if (items.Count > 1)
                {
                    var caption = Label(title, 12.5, ink);
                    caption.Margin = new Thickness(2,1,2,2);
                    var rowHeader=new DockPanel { Height=29 };
                    AddClose(rowHeader,item);
                    rowHeader.Children.Add(caption);
                    DockPanel.SetDock(rowHeader,Dock.Top);
                    stack.Children.Add(rowHeader);
                }
                // The title is always visible once. Failed DWM registrations
                // leave a simple action instead of another label or card.
                var fallback = Label("点击打开窗口", 12, muted);
                fallback.HorizontalAlignment = HorizontalAlignment.Center;
                var target = new Border { Child = fallback };
                targets.Add(target);
                stack.Children.Add(target);
                var tile = Interactive(stack, delegate { choose(item.Handle); });
                System.Windows.Automation.AutomationProperties.SetName(tile, item.Title ?? title);
                tile.Width = tileWidth;
                tile.Height = tileHeight;
                tile.Padding = new Thickness(3,1,3,3);
                int row = i / columns;
                int count = Math.Min(columns, length - row * columns);
                Canvas.SetLeft(tile, (i % columns + (columns - count) / 2.0) * (tileWidth + Gap));
                Canvas.SetTop(tile, row * (tileHeight + Gap));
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
                NativeRect client;
                bool clientOnly = GetClientRect(hwnd, out client) && client.Right > 1 && client.Bottom > 1;
                if (clientOnly) { size.Width = client.Right; size.Height = client.Bottom; }
                // Layout is expressed in DIPs. DWM consumes destination client pixels.
                Point origin = pixels.Transform(target.TranslatePoint(new Point(), this));
                double width = target.ActualWidth * pixels.M11, height = target.ActualHeight * pixels.M22;
                double scale = Math.Min(width / size.Width, height / size.Height);
                if (scale <= 0) continue;
                int w = Math.Max(1, (int)Math.Floor(size.Width * scale));
                int h = Math.Max(1, (int)Math.Floor(size.Height * scale));
                int x = (int)Math.Round(origin.X + (width - w) / 2);
                int y = (int)Math.Round(origin.Y + (height - h) / 2);
                var props = new ThumbnailProperties {
                    Flags = 1 | 8 | 16, Visible = 1, ClientOnly = clientOnly ? 1 : 0,
                    Destination = new NativeRect { Left=x, Top=y, Right=x+w, Bottom=y+h }
                };
                if (DwmUpdateThumbnailProperties(thumbnail, ref props) == 0)
                    target.Child.Visibility = Visibility.Hidden;
            }
        }

        void ReleasePreviews()
        {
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
        [DllImport("user32")] static extern bool GetClientRect(IntPtr hwnd, out NativeRect rect);
        [DllImport("user32")] static extern int SetWindowLong(IntPtr hwnd, int index, int value);
        [DllImport("dwmapi")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
        [DllImport("dwmapi")] static extern int DwmRegisterThumbnail(IntPtr target, IntPtr source, out IntPtr thumbnail);
        [DllImport("dwmapi")] static extern int DwmQueryThumbnailSourceSize(IntPtr thumbnail, out NativeSize size);
        [DllImport("dwmapi")] static extern int DwmUpdateThumbnailProperties(IntPtr thumbnail, ref ThumbnailProperties properties);
        [DllImport("dwmapi")] static extern int DwmUnregisterThumbnail(IntPtr thumbnail);
    }
}
