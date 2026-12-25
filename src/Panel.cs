using System;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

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
            if (w.Height < 540) ((StackPanel)w.FindName("KeyHint")).Visibility = Visibility.Collapsed;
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
            string[] pages = { "Look", "Styles", "Input", "Items", "System" };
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
                    var styleVisibility = page == "Styles" ? Visibility.Visible : Visibility.Collapsed;
                    ((StackPanel)w.FindName("StyleTools")).Visibility = styleVisibility;
                    ((TextBlock)w.FindName("TryHint")).Visibility = styleVisibility;
                    scroll.ScrollToTop();
                };
            }

            var scene = (Grid)w.FindName("Scene");
            var waves = (Grid)w.FindName("Seascape");
            waves.SizeChanged += delegate {
                waves.Clip = new RectangleGeometry(new Rect(waves.RenderSize), 13, 13);
            };
            var demo = new StylePreview(pref, w.Icon);
            scene.Children.Add(demo);
            var styleScene = (Grid)w.FindName("StylesScene");
            var dusk = (Grid)w.FindName("Dusk");
            dusk.SizeChanged += delegate { dusk.Clip = new RectangleGeometry(new Rect(dusk.RenderSize), 13, 13); };
            var styleDemo = new StylePreview(pref, w.Icon);
            styleScene.Children.Add(styleDemo);
            Action syncStyles = null;
            Action dependencies = delegate {
                // Keep each reset button independent of the feature it adjusts.
                Enable(w, "Zoom", pref.Magnify);
                Enable(w, "Delay", pref.Hide);
                Enable(w, "PreviewDelay", pref.Previews);
                ((CheckBox)w.FindName("WindowPeek")).IsEnabled = pref.Previews;
                ((CheckBox)w.FindName("FreeSpace")).IsEnabled = pref.Hide && pref.DesktopRow;
                ((CheckBox)w.FindName("ReverseWheel")).IsEnabled = pref.Wheel;
                ((CheckBox)w.FindName("Manage")).IsChecked = pref.Manage;
                SyncStatusLocation(w, pref);
                if (syncStyles != null) syncStyles();
                demo.Refresh();
                styleDemo.Refresh();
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
            syncStyles = StylePanel.Bind(w, pref, save);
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
            var statusTop = (RadioButton)w.FindName("StatusTop");
            var statusBottom = (RadioButton)w.FindName("StatusBottom");
            RoutedEventHandler moveStatus = delegate(object sender, RoutedEventArgs e) {
                bool top = sender == statusTop;
                if (top == pref.MenuBar) return;
                pref.MenuBar = top;
                save();
            };
            statusTop.Checked += moveStatus;
            statusBottom.Checked += moveStatus;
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

        // The shell may decline a top edge reservation. Reflect the effective
        // placement without a second apply or changing the individual switches.
        internal static void SyncStatusLocation(Window w, Preferences pref)
        {
            ((RadioButton)w.FindName(pref.MenuBar ? "StatusTop" : "StatusBottom")).IsChecked = true;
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

    }
}
