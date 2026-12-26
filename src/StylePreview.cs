using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TideDock
{
    // A presentation-only shelf. The sample owns its entries, has no launch
    // targets or window handles, and never scans the desktop or saves settings.
    internal sealed class StylePreview : Grid
    {
        const int Middle = 2;
        readonly Preferences source;
        readonly Preferences sample = new Preferences {
            Manage = false, ShowTray = false, ShowNetwork = false, ShowVolume = false,
            ShowBattery = false, ShowTime = false, ShowDate = false
        };
        readonly Catalog scene;
        readonly Shelf shelf;
        Size arranged;
        bool pending, hovering, listening, playPending;
        double pointer, previousFrame, requestedSize;

        static double Now { get { return Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency; } }

        public StylePreview(Preferences pref, ImageSource logo)
        {
            source = pref;
            Background = Brushes.Transparent;
            ClipToBounds = true;
            Cursor = Cursors.Hand;
            scene = Scene(logo);
            shelf = new Shelf(scene) {
                IsHitTestVisible = false, Focusable = false, NoLabel = true
            };
            shelf.SetActive(scene.Items[Middle].Key);
            Children.Add(shelf);
            IsVisibleChanged += delegate {
                if (!IsVisible) Suspend();
                else Refresh();
            };
            Unloaded += delegate { Suspend(); };
            Refresh();
        }

        static BitmapSource Bitmap(ImageSource source)
        {
            var bitmap = source as BitmapSource;
            if (bitmap != null || source == null) return bitmap;
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen()) dc.DrawImage(source, new Rect(0, 0, 128, 128));
            var image = new RenderTargetBitmap(128, 128, 96, 96, PixelFormats.Pbgra32);
            image.Render(visual);
            image.Freeze();
            return image;
        }

        Catalog Scene(ImageSource logo)
        {
            var scene = new Catalog(sample);
            var entries = scene.Items;
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var pin in source.Pins ?? new List<Pin>())
            {
                if (entries.Count == 3) break;
                if (pin == null || String.IsNullOrWhiteSpace(pin.Key) || pin.Key.StartsWith("#") ||
                    String.IsNullOrWhiteSpace(pin.Path) || keys.Contains(pin.Key)) continue;
                if (!LocalPaths.IsShellItem(pin.Path) && !LocalPaths.Available(pin.Path)) continue;
                var icon = AppIcons.Load(pin.Path, IntPtr.Zero);
                if (icon == null) continue;
                keys.Add(pin.Key);
                string name = String.IsNullOrWhiteSpace(pin.Name) ? Ui.T("应用","App") : pin.Name;
                entries.Add(new Entry(new Pin(name, "", pin.Key), 0, true) { Icon = icon });
            }
            if (entries.Count < 3 && !keys.Contains("explorer"))
            {
                var icon = AppIcons.Load(Environment.ExpandEnvironmentVariables(@"%windir%\explorer.exe"), IntPtr.Zero);
                entries.Add(new Entry(new Pin(Ui.T("文件资源管理器","File Explorer"), "", "explorer"), 0, true) { Icon = icon });
            }
            if (entries.Count < 3) entries.Insert(0, new Entry(new Pin(Ui.T("开始菜单","Start Menu"), "", "#start"), 0, false));
            if (entries.Count < 3) entries.Add(new Entry(new Pin(Ui.T("显示桌面","Show Desktop"), "", "#desktop"), 0, false));

            entries.Insert(Middle, new Entry(new Pin("TideDock", "", "#sample"), 1, false) { Icon = Bitmap(logo) });
            entries[3].Fixed = false;
            entries[3].Section = 1;
            entries.Add(new Entry(new Pin(Ui.T("下载","Downloads"), "", "#down"), 2, false) {
                Icon = AppIcons.Load("shell:Downloads", IntPtr.Zero)
            });
            entries[1].Windows.Add(new TaskItem());
            entries[Middle].Windows.Add(new TaskItem());
            if (entries[3].Key != "#desktop") {
                entries[3].Windows.Add(new TaskItem());
                entries[3].Windows.Add(new TaskItem());
            }
            return scene;
        }

        public void Refresh()
        {
            sample.DockColor = source.DockColor;
            sample.BarOpacity = source.BarOpacity;
            requestedSize = source.Size;
            sample.Zoom = source.Zoom;
            sample.Magnify = source.Magnify;
            sample.Labels = source.Labels;
            sample.Indicators = source.Indicators;
            sample.CopyStyle(source);
            pending = true;
            InvalidateArrange();
        }

        protected override Size ArrangeOverride(Size size)
        {
            Size result = base.ArrangeOverride(size);
            if (result.Width <= 0 || result.Height <= 0 || (!pending && result == arranged)) return result;
            pending = false;
            arranged = result;
            StopFrames();
            // Allow for the icon lift, baseline and click animation on a short
            // landscape. Shelf.Reset handles narrow displays and group gaps.
            double zoom = sample.Magnify ? sample.Zoom : 1;
            double room = result.Height - 36;
            sample.Size = Math.Max(4, Math.Min(requestedSize * .9, room / (zoom + .135 * (zoom - 1))));
            shelf.Reset(shelf.ActualWidth);
            // Seed the first visible frame during layout, including direct
            // Measure/Arrange + RenderTargetBitmap without a Loaded event.
            shelf.Step(Now, 2000, true, pointer, hovering ? -1 : Middle, true);
            shelf.Arrange(new Rect(result));
            if (playPending) PlayEffect();
            return result;
        }

        internal void PlayEffect()
        {
            // A settings change may have queued a Reset for the next layout.
            // Wait until it has seeded the new scene before starting the click.
            playPending = false;
            if (!IsVisible || !IsLoaded || !SystemParameters.ClientAreaAnimation ||
                source.ClickEffect == StyleOptions.Still) return;
            if (sample.ClickEffect != source.ClickEffect) Refresh();
            if (pending || arranged.Width <= 0) { playPending = true; return; }
            shelf.SetActive(scene.Items[Middle].Key);
            shelf.Bounce(Middle, Now);
            StartFrames();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            double x = e.GetPosition(this).X;
            if (hovering && x == pointer) return;
            pointer = x;
            hovering = true;
            StartFrames();
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            hovering = false;
            StartFrames();
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (arranged.Width <= 0) return;
            pointer = e.GetPosition(this).X;
            hovering = true;
            int index = shelf.Closest(pointer);
            var item = scene.Items[index];
            if (item.Windows.Count > 0) shelf.SetActive(item.Key);
            shelf.Bounce(index, Now);
            StartFrames();
            e.Handled = true;
        }

        void StartFrames()
        {
            if (listening || !IsLoaded || !IsVisible || arranged.Width <= 0) return;
            previousFrame = Now;
            listening = true;
            CompositionTarget.Rendering += Advance;
        }
        void Advance(object sender, EventArgs e)
        {
            if (!IsLoaded || !IsVisible) { Suspend(); return; }
            double now = Now;
            double dt = now - previousFrame;
            if (dt <= 0) return;
            previousFrame = now;
            if (!shelf.Step(now, Math.Min(dt, 50), true, pointer, hovering ? -1 : Middle, true))
                StopFrames();
        }
        void StopFrames()
        {
            if (!listening) return;
            CompositionTarget.Rendering -= Advance;
            listening = false;
        }
        void Suspend()
        {
            StopFrames();
            playPending = false;
            hovering = false;
        }
    }
}
