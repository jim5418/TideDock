using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace TideDock
{
    internal static class Panel
    {
        public static Window Create(Preferences pref, Action apply, Action quit, bool hotkey)
        {
            var assembly = Assembly.GetExecutingAssembly();
            Window w;
            using (var source = assembly.GetManifestResourceStream("Panel.xaml"))
                w = (Window)XamlReader.Load(source);
            w.Icon = AppIcons.Load(assembly.Location, IntPtr.Zero);
            var area = SystemParameters.WorkArea;
            w.Width = Math.Min(w.Width, area.Width);
            w.Height = Math.Min(w.Height, area.Height);
            if (w.Width < 765) ((ColumnDefinition)w.FindName("SidebarWidth")).Width = new GridLength(180);
            if (w.Height < 510) ((StackPanel)w.FindName("KeyHint")).Visibility = Visibility.Collapsed;
            if (w.Width < 680)
            {
                // Use all available space on a small or portrait display.
                double scale = w.Width / 680;
                ((Grid)w.Content).LayoutTransform = new ScaleTransform(scale, scale);
            }
            foreach (string id in new [] { "Brand", "Header" })
                ((Grid)w.FindName(id)).MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
                {
                    if (e.LeftButton == MouseButtonState.Pressed) w.DragMove();
                };
            ((Button)w.FindName("Dismiss")).Click += delegate { w.Close(); };
            ((Button)w.FindName("Done")).Click += delegate { w.Close(); };
            ((Button)w.FindName("Exit")).Click += delegate { quit(); };
            w.PreviewKeyDown += delegate(object sender, KeyEventArgs e) {
                if (e.Key == Key.Escape) { e.Handled = true; w.Close(); }
            };
            if (!hotkey)
            {
                ((TextBlock)w.FindName("Keys")).Text = "移到屏幕底边中央";
                ((TextBlock)w.FindName("Shortcut")).Text = "Ctrl + Alt + 空格 暂不可用";
            }
            string[] pages = { "Look", "Input", "Items", "System" };
            var reset = (Button)w.FindName("ResetLook");
            var scroll = (ScrollViewer)w.FindName("Scroll");
            foreach (string page in pages)
            {
                var nav = (RadioButton)w.FindName("Nav" + page);
                nav.Checked += delegate {
                    foreach (string p in pages)
                        ((StackPanel)w.FindName(p + "Page")).Visibility = p == page ? Visibility.Visible : Visibility.Collapsed;
                    ((TextBlock)w.FindName("Heading")).Text = nav.Content.ToString();
                    reset.Visibility = page == "Look" ? Visibility.Visible : Visibility.Collapsed;
                    scroll.ScrollToTop();
                };
            }

            var scene = (Grid)w.FindName("Scene");
            var waves = (Grid)w.FindName("Seascape");
            waves.SizeChanged += delegate {
                waves.Clip = new RectangleGeometry(new Rect(waves.RenderSize), 13, 13);
            };
            var demo = new SampleDock(pref, w.Icon);
            scene.Children.Add(demo);
            Action dependencies = delegate {
                // Keep each reset button independent of the feature it adjusts.
                Enable(w, "Zoom", pref.Magnify);
                Enable(w, "Delay", pref.Hide);
                Enable(w, "PreviewDelay", pref.Previews);
                ((CheckBox)w.FindName("WindowPeek")).IsEnabled = pref.Previews;
                ((CheckBox)w.FindName("FreeSpace")).IsEnabled = pref.Hide && pref.DesktopRow;
                ((CheckBox)w.FindName("ReverseWheel")).IsEnabled = pref.Wheel;
                ((CheckBox)w.FindName("Manage")).IsChecked = pref.Manage;
                demo.InvalidateVisual();
            };
            bool sync = false;
            Action save = delegate {
                if (sync) return;
                apply();
                dependencies();
            };
            Action<string,bool,Action<bool>> toggle = (id, initial, write) => {
                var control = (CheckBox)w.FindName(id);
                control.IsChecked = initial;
                control.Click += delegate {
                    write(control.IsChecked == true);
                    save();
                };
            };
            var defaults = new Preferences();
            SliderFor(w, "IconSize", pref.Size, defaults.Size, "0' px'", v => { pref.Size = v; save(); });
            SliderFor(w, "BarOpacity", pref.BarOpacity, defaults.BarOpacity, "0'%'", v => { pref.BarOpacity = v; save(); });
            SliderFor(w, "Zoom", pref.Zoom, defaults.Zoom, "0.00' ×'", v => { pref.Zoom = v; save(); });
            SliderFor(w, "Delay", pref.Delay, defaults.Delay, "0' ms'", v => { pref.Delay = v; save(); });
            SliderFor(w, "PreviewDelay", pref.PreviewDelay, defaults.PreviewDelay, "0' ms'", v => { pref.PreviewDelay = v; save(); });
            toggle("Dark", pref.Dark, v => pref.Dark = v);
            toggle("Magnify", pref.Magnify, v => pref.Magnify = v);
            toggle("Labels", pref.Labels, v => pref.Labels = v);
            toggle("Hide", pref.Hide, v => pref.Hide = v);
            toggle("DesktopRow", pref.DesktopRow, v => pref.DesktopRow = v);
            toggle("FreeSpace", pref.FreeSpace, v => pref.FreeSpace = v);
            toggle("Quiet", pref.Quiet, v => pref.Quiet = v);
            toggle("Wheel", pref.Wheel, v => pref.Wheel = v);
            toggle("ReverseWheel", pref.ReverseWheel, v => pref.ReverseWheel = v);
            toggle("Previews", pref.Previews, v => pref.Previews = v);
            toggle("WindowPeek", pref.WindowPeek, v => pref.WindowPeek = v);
            toggle("ShowTasks", pref.ShowTasks, v => pref.ShowTasks = v);
            toggle("Indicators", pref.Indicators, v => pref.Indicators = v);
            toggle("ShowStart", pref.ShowStart, v => pref.ShowStart = v);
            toggle("ShowDesktop", pref.ShowDesktop, v => pref.ShowDesktop = v);
            toggle("ShowDownloads", pref.ShowDownloads, v => pref.ShowDownloads = v);
            toggle("ShowBin", pref.ShowBin, v => pref.ShowBin = v);
            toggle("ShowTray", pref.ShowTray, v => pref.ShowTray = v);
            toggle("ShowNetwork", pref.ShowNetwork, v => pref.ShowNetwork = v);
            toggle("ShowVolume", pref.ShowVolume, v => pref.ShowVolume = v);
            toggle("ShowBattery", pref.ShowBattery, v => pref.ShowBattery = v);
            toggle("ShowTime", pref.ShowTime, v => pref.ShowTime = v);
            toggle("ShowDate", pref.ShowDate, v => pref.ShowDate = v);
            toggle("Badges", pref.Badges, v => pref.Badges = v);
            toggle("PeekAlerts", pref.PeekAlerts, v => pref.PeekAlerts = v);
            toggle("Manage", pref.Manage, v => pref.Manage = v);
            dependencies();

            // Only this page gets reset. Never replace the user's Preferences instance.
            reset.Click += delegate {
                sync = true;
                try
                {
                    ((CheckBox)w.FindName("Dark")).IsChecked = pref.Dark = defaults.Dark;
                    ((CheckBox)w.FindName("Magnify")).IsChecked = pref.Magnify = defaults.Magnify;
                    ((CheckBox)w.FindName("Labels")).IsChecked = pref.Labels = defaults.Labels;
                    ((Slider)w.FindName("IconSize")).Value = pref.Size = defaults.Size;
                    ((Slider)w.FindName("Zoom")).Value = pref.Zoom = defaults.Zoom;
                    ((Slider)w.FindName("BarOpacity")).Value = pref.BarOpacity = defaults.BarOpacity;
                }
                finally { sync = false; }
                save();
            };

            var startup = (CheckBox)w.FindName("Startup");
            try { startup.IsChecked = LoginStartup.Current.Registered; }
            catch (Exception) {
                startup.IsEnabled = false;
                startup.Content = "当前无法读取登录启动设置";
            }
            startup.Click += delegate {
                bool next = startup.IsChecked == true;
                try {
                    LoginStartup.Current.SetEnabled(next);
                    pref.StartupPromptSeen = true;
                }
                catch (Exception ex) {
                    try { startup.IsChecked = LoginStartup.Current.Registered; }
                    catch { startup.IsChecked = !next; startup.IsEnabled=false; }
                    string hint=ex is System.IO.PathTooLongException ? ex.Message : "无法更改登录启动设置，请检查当前用户的权限。";
                    MessageBox.Show(w, hint, "TideDock",
                                    MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                save();
            };
            return w;
        }

        static void Enable(Window w, string id, bool enabled)
        {
            var element = (FrameworkElement)w.FindName(id);
            element.IsEnabled = enabled;
            element.Opacity = enabled ? 1 : .48;
        }

        static void SliderFor(Window window, string id, double initial, double standard, string format, Action<double> change)
        {
            var control = (Slider)window.FindName(id);
            var value = (TextBlock)window.FindName(id + "Value");
            var reset = (Button)window.FindName("Reset" + id);
            string label = System.Windows.Automation.AutomationProperties.GetName(control);
            string target = standard.ToString(format, CultureInfo.InvariantCulture);
            reset.ToolTip = "将" + label + "恢复为 " + target;
            System.Windows.Automation.AutomationProperties.SetName(reset, (string)reset.ToolTip);
            Action<double> display = number => {
                value.Text = number.ToString(format, CultureInfo.InvariantCulture);
                reset.IsEnabled = Math.Abs(number - standard) > 0.000001;
            };
            control.Value = initial;
            display(control.Value);
            control.ValueChanged += delegate {
                double next = Math.Round(control.Value, 2);
                display(next);
                change(next);
            };
            // Reuse the slider's change and persistence path for both mouse and keyboard.
            reset.Click += delegate { control.Value = standard; };
        }

        // Local illustration only. Hovering here never launches or activates an app.
        sealed class SampleDock : FrameworkElement
        {
            readonly Preferences pref;
            readonly List<ImageSource> icons = new List<ImageSource>();
            readonly List<string> names = new List<string>();
            static readonly DependencyProperty Pointer = DependencyProperty.Register(
                "PreviewIndex", typeof(double), typeof(SampleDock),
                new FrameworkPropertyMetadata(2.0, FrameworkPropertyMetadataOptions.AffectsRender));
            double target;
            void Follow(double next)
            {
                if (Math.Abs(next - target) < .01) return;
                target = next;
                var move = new DoubleAnimation((double)GetValue(Pointer), next,
                    new Duration(TimeSpan.FromMilliseconds(120))) {
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
                    FillBehavior = FillBehavior.Stop
                };
                SetValue(Pointer, next);
                BeginAnimation(Pointer, move);
            }
            public SampleDock(Preferences p, ImageSource logo)
            {
                pref = p;
                foreach (var pin in p.Pins)
                {
                    if (icons.Count >= 4) break;
                    if (String.IsNullOrEmpty(pin.Path) || pin.Path.StartsWith(@"\\")) continue;
                    Add(pin.Name, AppIcons.Load(pin.Path, IntPtr.Zero));
                }
                if (icons.Count < 4) Add("文件资源管理器", AppIcons.Load(Environment.ExpandEnvironmentVariables(@"%windir%\explorer.exe"), IntPtr.Zero));
                if (icons.Count < 4) Add("下载", AppIcons.Load("shell:Downloads", IntPtr.Zero));
                if (icons.Count < 4) Add("回收站", AppIcons.Load("shell:RecycleBinFolder", IntPtr.Zero));
                int middle = icons.Count / 2;
                icons.Insert(middle, logo);
                names.Insert(middle, "TideDock");
                SetValue(Pointer, target = middle);
                MouseMove += delegate(object sender, MouseEventArgs e) {
                    double x = e.GetPosition(this).X - ActualWidth * .5;
                    Follow(Math.Max(0, Math.Min(icons.Count - 1, middle + x / (pref.Size * 1.32))));
                };
                MouseEnter += delegate { InvalidateVisual(); };
                MouseLeave += delegate { Follow(middle); InvalidateVisual(); };
            }
            void Add(string name, ImageSource source)
            {
                if (source == null) return;
                icons.Add(source);
                names.Add(name);
            }
            protected override void OnRender(DrawingContext d)
            {
                if (ActualWidth <= 0 || ActualHeight <= 0) return;
                d.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
                double focus = (double)GetValue(Pointer);
                double unit = Math.Min(47, pref.Size * .85);
                double scale = pref.Magnify ? pref.Zoom - 1 : 0;
                double gap = unit * .21, width = gap * (icons.Count + 1);
                double[] sides = new double[icons.Count];
                for (int i = 0; i < icons.Count; i++)
                {
                    double z = i - focus;
                    sides[i] = unit * (1 + scale * Math.Exp(-.52 * z * z));
                    width += sides[i];
                }
                double fit = Math.Min(1, Math.Min((ActualWidth - 18) / width, 80 / (unit * (1 + scale))));
                double x = -width * .5;
                double h = unit + 18, radius = h * .34;
                d.PushTransform(new TranslateTransform(ActualWidth * .5, ActualHeight - 14));
                d.PushTransform(new ScaleTransform(fit, fit));
                var fill = new SolidColorBrush(pref.Dark ? Color.FromRgb(24,33,51) : Color.FromRgb(244,249,255));
                fill.Opacity = pref.BarOpacity / 100;
                var rim = new Pen(new SolidColorBrush(Color.FromArgb(pref.Dark ? (byte)80 : (byte)188,255,255,255)), .85);
                d.DrawRoundedRectangle(fill, rim, new Rect(x,-h,width,h), radius, radius);
                x += gap;
                for (int i = 0; i < icons.Count; ++i)
                {
                    double s = sides[i], r = s * .23;
                    double y = -11 - s - (s - unit) * .09;
                    var bounds = new Rect(x,y,s,s);
                    d.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(36,12,36,67)), null, new Rect(x,y+1.5,s,s), r,r);
                    d.PushClip(new RectangleGeometry(bounds,r,r));
                    var bitmap = icons[i];
                    if (bitmap != null)
                    {
                        bool full = names[i] == "TideDock" || names[i] == "微信" || names[i] == "Cursor";
                        if (!full) d.DrawRectangle(Brushes.White,null,bounds);
                        double q = s * (full ? 1 : .84) / Math.Max(bitmap.Width, bitmap.Height);
                        double iw = bitmap.Width * q, ih = bitmap.Height * q;
                        d.DrawImage(bitmap, new Rect(x + (s - iw)*.5,y + (s - ih)*.5,iw,ih));
                    }
                    else d.DrawRectangle(Brushes.DodgerBlue, null, bounds);
                    d.Pop();
                    if (pref.Indicators && (i == 0 || i == icons.Count / 2))
                        d.DrawEllipse(pref.Dark ? Brushes.White : Brushes.MidnightBlue, null, new Point(x+s*.5,-5),1.5,1.5);
                    if (IsMouseOver && pref.Labels && i == (int)Math.Round(focus))
                    {
                        var label = new FormattedText(names[i] ?? "", CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
                            new Typeface("Microsoft YaHei UI"), 11.5, Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip);
                        label.MaxTextWidth = 145;
                        label.MaxLineCount = 1;
                        label.Trimming = TextTrimming.CharacterEllipsis;
                        double left = x + (s - label.Width) * .5;
                        double top = Math.Max(y - 29, -(ActualHeight - 19) / fit);
                        d.DrawRoundedRectangle(new SolidColorBrush(Color.FromRgb(31,43,67)),null,
                            new Rect(left-8,top,label.Width+16,22),7,7);
                        d.DrawText(label, new Point(left,top+3));
                    }
                    x += s + gap;
                }
                d.Pop();
                d.Pop();
            }
        }
    }
}
