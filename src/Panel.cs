using System;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace TideDock
{
    internal static partial class Panel
    {
        public static Window Create(Preferences pref, Action apply, Action quit, bool hotkey)
        {
            return CreateWithMenu(pref, apply, quit, hotkey, apply);
        }

        internal static Window CreateWithMenu(Preferences pref, Action apply, Action quit, bool hotkey, Action updateMenu, Action languageChanged=null)
        {
            var assembly = Assembly.GetExecutingAssembly();
            Window w;
            using (var source = assembly.GetManifestResourceStream("Panel.xaml"))
            {
                if (Ui.English) {
                    using (var reader = new System.IO.StreamReader(source))
                        w = (Window)XamlReader.Parse(EnglishPanel.Translate(reader.ReadToEnd()));
                } else w = (Window)XamlReader.Load(source);
            }
            w.Icon = AppIcons.Load(assembly.Location, IntPtr.Zero);
            var chinese=(RadioButton)w.FindName("Chinese");
            var english=(RadioButton)w.FindName("English");
            (Ui.English ? english : chinese).IsChecked=true;
            RoutedEventHandler setLanguage=delegate(object sender,RoutedEventArgs e){
                pref.Language=sender==english?"en":"zh";
                Ui.Initialize(pref);
                if(languageChanged!=null)languageChanged();else apply();
            };
            chinese.Checked+=setLanguage;english.Checked+=setLanguage;
            ((Button)w.FindName("Done")).Click += delegate { w.Close(); };
            ((Button)w.FindName("Exit")).Click += delegate { quit(); };
            var picker = new SurfacePicker(w);
            w.PreviewKeyDown += delegate(object sender, KeyEventArgs e) {
                if (picker.HandleKey(e.Key)) e.Handled = true;
                else if (e.Key == Key.Escape) { e.Handled = true; w.Close(); }
            };
            ((Button)w.FindName("EditSignals")).Click += delegate { ((RadioButton)w.FindName("NavItems")).IsChecked = true; };
            ((Button)w.FindName("EditMenu")).Click += delegate {
                // The Display Items shortcut leads to the status location controls.
                ((RadioButton)w.FindName("AppearanceTab")).IsChecked = true;
                ((RadioButton)w.FindName("NavMenu")).IsChecked = true;
            };
            if (!hotkey)
            {
                ((TextBlock)w.FindName("Keys")).Text = Ui.T("移到屏幕底边中央","Move to the bottom edge");
                ((TextBlock)w.FindName("Shortcut")).Text = Ui.T("Ctrl + Alt + 空格 暂不可用","Shortcut unavailable");
            }
            string[] pages = { "Themes", "Look", "Menu", "Styles", "Input", "Items", "System" };
            var reset = (Button)w.FindName("ResetLook");
            var resetMenu = (Button)w.FindName("ResetMenu");
            var scroll = (ScrollViewer)w.FindName("Scroll");
            var pageHost = (Grid)scroll.Content;
            RadioButton previousPage = null;
            Action tabs=BindMenuTabs(w,scroll);
            foreach (string page in pages)
            {
                var nav = (RadioButton)w.FindName("Nav" + page);
                nav.Checked += delegate {
                    MovePageMarker(previousPage,nav);
                    previousPage=nav;
                    // Reuse each page and its bindings, but keep inactive controls
                    // out of layout, keyboard traversal and UI Automation queries.
                    var next = (StackPanel)w.FindName(page + "Page");
                    foreach (UIElement child in pageHost.Children)
                        child.Visibility = Visibility.Collapsed;
                    pageHost.Children.Clear();
                    pageHost.Children.Add(next);
                    next.Visibility = Visibility.Visible;
                    ((TextBlock)w.FindName("Heading")).Text = nav.Content.ToString();
                    reset.Visibility = page == "Look" ? Visibility.Visible : Visibility.Collapsed;
                    tabs();
                    bool themes = page == "Themes";
                    ((Grid)w.FindName("ThemeTools")).Visibility = themes ? Visibility.Visible : Visibility.Collapsed;
                    ((CheckBox)w.FindName("DockThemeSwitch")).Visibility = themes ? Visibility.Visible : Visibility.Collapsed;
                    ((Button)w.FindName("Done")).Visibility = themes ? Visibility.Collapsed : Visibility.Visible;
                    var styleVisibility = page == "Styles" ? Visibility.Visible : Visibility.Collapsed;
                    ((StackPanel)w.FindName("StyleTools")).Visibility = styleVisibility;
                    scroll.ScrollToTop();
                };
            }

            Func<Grid,ThemeScenery> landscape = host => {
                var art = new ThemeScenery();
                host.Children.Add(art);
                host.SizeChanged += delegate { host.Clip = new RectangleGeometry(new Rect(host.RenderSize), 13, 13); };
                return art;
            };
            var scene = (Grid)w.FindName("Scene");
            var dockArt = landscape(scene);
            var demo = new StylePreview(pref, w.Icon);
            scene.Children.Add(demo);
            var styleScene = (Grid)w.FindName("StylesScene");
            var styleArt = landscape(styleScene);
            var styleDemo = new StylePreview(pref, w.Icon);
            styleScene.Children.Add(styleDemo);
            var menuScene = (Grid)w.FindName("MenuScene");
            var menuArt = landscape(menuScene);
            var menuStrip = new MenuStripPreview(w,menuScene,pref);
            Action refreshMenu = menuStrip.Refresh;
            ThemeGallery gallery = null;
            Action refreshAppearance = delegate {
                int art = Array.FindIndex(TideThemes.All, t => t.DockColor == pref.DockColor);
                dockArt.Theme = art < 0 ? 0 : art;
                styleArt.Theme = art < 0 ? 3 : art;
                menuArt.Theme = art < 0 ? 1 : art;
                TidePalette.Apply(w, pref.Accent);
                picker.Refresh();
                if (gallery != null) gallery.Refresh();
                refreshMenu();
                demo.Refresh();
                styleDemo.Refresh();
            };
            w.Tag = refreshAppearance;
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
                refreshAppearance();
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
            gallery = new ThemeGallery(w, pref, save);
            syncStyles = StylePanel.Bind(w, pref, save);
            for (int i=0; i<TideThemes.Clicks.Length; ++i) {
                var effect = (RadioButton)w.FindName("ClickFx"+i);
                effect.Click += delegate { styleDemo.PlayEffect(); };
            }
            var defaults = new Preferences();
            SliderFor(w, "IconSize", pref.Size, defaults.Size, "0' px'", v => { pref.Size = v; save(); });
            SliderFor(w, "BarOpacity", pref.BarOpacity, defaults.BarOpacity, "0'%'", v => { pref.BarOpacity = v; save(); });
            SliderFor(w, "Zoom", pref.Zoom, defaults.Zoom, "0.00' ×'", v => { pref.Zoom = v; save(); });
            SliderFor(w, "Delay", pref.Delay, defaults.Delay, "0' ms'", v => { pref.Delay = v; save(); });
            SliderFor(w, "PreviewDelay", pref.PreviewDelay, defaults.PreviewDelay, "0' ms'", v => { pref.PreviewDelay = v; save(); });
            Action saveMenu = delegate {
                if (sync) return;
                updateMenu();
                refreshMenu();
                picker.Refresh();
            };
            picker.Bind("Dock", () => pref.DockColor, () => pref.DockBackground, hex => { pref.DockColor = hex; save(); });
            picker.Bind("Menu", () => pref.MenuColor, () => pref.MenuBackground, hex => { pref.MenuColor = hex; saveMenu(); });
            var appIcon = (CheckBox)w.FindName("MenuAppIcon");
            appIcon.IsChecked = pref.MenuAppIcon;
            appIcon.Click += delegate {
                pref.MenuAppIcon = appIcon.IsChecked == true;
                saveMenu();
            };
            var followApp = (CheckBox)w.FindName("MenuFollowApp");
            followApp.IsChecked = pref.MenuFollowApp;
            followApp.Click += delegate {
                pref.MenuFollowApp = followApp.IsChecked == true;
                saveMenu();
            };
            var divider = (CheckBox)w.FindName("MenuDivider");
            divider.IsChecked = pref.MenuDivider;
            divider.Click += delegate {
                pref.MenuDivider = divider.IsChecked == true;
                saveMenu();
            };
            picker.BindCustom("Hue",(StackPanel)w.FindName("HueStrip"),()=>pref.Accent,v=>{pref.Accent=v;save();});
            for(int i=0;i<4;i++){
                int mode=i;
                var choice=(RadioButton)w.FindName("MenuAutoHide"+mode);
                choice.IsChecked=pref.MenuAutoHide==mode;
                choice.Checked+=delegate{
                    if(pref.MenuAutoHide==mode)return;
                    pref.MenuAutoHide=mode;
                    saveMenu();
                };
            }
            BindMotion(w,pref,saveMenu,picker,menuStrip);
            WindowControls(w);
            SliderFor(w, "MenuOpacity", pref.MenuOpacity, defaults.MenuOpacity, "0'%'", v => { pref.MenuOpacity = v; saveMenu(); });
            SliderFor(w, "MenuDesktopOpacity", pref.MenuDesktopOpacity, defaults.MenuDesktopOpacity, "0'%'", v => {
                pref.MenuDesktopOpacity = v;
                saveMenu();
            });
            // Preview the wallpaper while adjusting this row, including a drag
            // that leaves the track or a reset performed with the keyboard.
            var desktopRow = (DockPanel)w.FindName("DesktopOpacityRow");
            Action previewDesktop = () => menuStrip.PreviewDesktop(desktopRow.IsVisible &&
                (desktopRow.IsMouseOver || desktopRow.IsMouseCaptureWithin ||
                 (desktopRow.IsKeyboardFocusWithin && InputManager.Current.MostRecentInputDevice is KeyboardDevice)));
            desktopRow.MouseEnter += delegate { previewDesktop(); };
            desktopRow.MouseLeave += delegate { previewDesktop(); };
            desktopRow.IsMouseCaptureWithinChanged += delegate { previewDesktop(); };
            desktopRow.IsKeyboardFocusWithinChanged += delegate { previewDesktop(); };
            desktopRow.IsVisibleChanged += delegate { previewDesktop(); };
            desktopRow.PreviewKeyDown += delegate { menuStrip.PreviewDesktop(true); };
            // Resizing an appbar reflows every maximized window. During a drag,
            // update the scene only, then reserve the final height on release.
            var height = (Slider)w.FindName("MenuHeight");
            bool dragging = false;
            double initialHeight = pref.MenuHeight;
            height.AddHandler(Thumb.DragStartedEvent, new DragStartedEventHandler(delegate {
                dragging = true;
                initialHeight = pref.MenuHeight;
            }), true);
            height.AddHandler(Thumb.DragCompletedEvent, new DragCompletedEventHandler(delegate {
                dragging = false;
                if (initialHeight != pref.MenuHeight) saveMenu();
            }), true);
            SliderFor(w, "MenuHeight", pref.MenuHeight, defaults.MenuHeight, "0' px'", v => {
                pref.MenuHeight = v;
                if (dragging) refreshMenu();
                else saveMenu();
            });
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
                    pref.DockColor = defaults.DockColor;
                    ((CheckBox)w.FindName("Magnify")).IsChecked = pref.Magnify = defaults.Magnify;
                    ((CheckBox)w.FindName("Labels")).IsChecked = pref.Labels = defaults.Labels;
                    ((Slider)w.FindName("IconSize")).Value = pref.Size = defaults.Size;
                    ((Slider)w.FindName("Zoom")).Value = pref.Zoom = defaults.Zoom;
                    ((Slider)w.FindName("BarOpacity")).Value = pref.BarOpacity = defaults.BarOpacity;
                }
                finally { sync = false; }
                save();
            };

            resetMenu.Click += delegate {
                sync = true;
                try
                {
                    pref.MenuColor = defaults.MenuColor;
                    appIcon.IsChecked = pref.MenuAppIcon = defaults.MenuAppIcon;
                    followApp.IsChecked = pref.MenuFollowApp = defaults.MenuFollowApp;
                    divider.IsChecked = pref.MenuDivider = defaults.MenuDivider;
                    ((Slider)w.FindName("MenuHeight")).Value = pref.MenuHeight = defaults.MenuHeight;
                    ((Slider)w.FindName("MenuOpacity")).Value = pref.MenuOpacity = defaults.MenuOpacity;
                    ((Slider)w.FindName("MenuDesktopOpacity")).Value = pref.MenuDesktopOpacity = defaults.MenuDesktopOpacity;
                }
                finally { sync = false; }
                saveMenu();
            };

            var startup = (CheckBox)w.FindName("Startup");
            try { startup.IsChecked = LoginStartup.Current.Registered; }
            catch (Exception) {
                startup.IsEnabled = false;
                startup.Content = Ui.T("当前无法读取登录启动设置","Startup settings unavailable");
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
                    string hint=ex is System.IO.PathTooLongException ? ex.Message : Ui.T("无法更改登录启动设置，请检查当前用户的权限。","Could not change startup settings. Check your account permissions.");
                    MessageBox.Show(w, hint, "TideDock",
                                    MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                save();
            };
            ((RadioButton)w.FindName("NavThemes")).IsChecked = true;
            return w;
        }

        static void MovePageMarker(RadioButton previous, RadioButton next)
        {
            if (previous == null || !next.IsLoaded || !previous.IsLoaded ||
                !SystemParameters.ClientAreaAnimation) return;
            var marker = next.Template.FindName("Active", next) as Border;
            if (marker == null) return;
            double offset = previous.TranslatePoint(new Point(), next).Y;
            var old = previous.Template.FindName("Active", previous) as Border;
            if (old != null) offset += old.RenderTransform.Value.OffsetY;
            var slide = new TranslateTransform();
            marker.RenderTransform = slide;
            slide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(
                offset, 0, TimeSpan.FromMilliseconds(140)) {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                FillBehavior = FillBehavior.Stop
            });
        }

        // The shell may decline a top edge reservation. Reflect the effective
        // placement without a second apply or changing the individual switches.
        internal static void SyncStatusLocation(Window w, Preferences pref)
        {
            ((TextBlock)w.FindName("LocationHint")).Text = pref.MenuBar ? Ui.T("系统状态显示在顶部菜单栏","Status icons appear in the menu bar") : Ui.T("系统状态显示在底部程序坞","Status icons appear in the Dock");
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
            reset.ToolTip = Ui.T("将" + label + "恢复为 " + target, "Reset " + label + " to " + target);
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
