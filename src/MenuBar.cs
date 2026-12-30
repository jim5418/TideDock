using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace TideDock {
    // The picker follows the Dock, which can use the opposite theme to the menu.
    // Keep one set per theme so pointer movement needs no brush allocations.
    internal sealed class SelectionBrushes {
        static readonly SelectionBrushes[] cache=new SelectionBrushes[2];
        readonly int index;
        public readonly SolidColorBrush Hover,Pressed,Glyph;
        public static SelectionBrushes For(int index,bool dark){
            int slot=dark?1:0;
            var current=cache[slot];
            if(current==null||current.index!=index)
                cache[slot]=current=new SelectionBrushes(index,dark);
            return current;
        }
        SelectionBrushes(int index,bool dark){
            this.index=index;
            Color hue=TidePalette.Accent(index);
            if(!dark&&Math.Min(hue.R,Math.Min(hue.B,hue.G))>212)hue=Color.FromRgb(100,106,118);
            if(dark&&Math.Max(hue.R,Math.Max(hue.B,hue.G))<46)hue=Color.FromRgb(152,158,170);
            Hover=Brush(hue,dark?58:32);
            Pressed=Brush(hue,dark?86:50);
            // Keep small strokes readable even with gold or violet selected.
            Func<byte,byte> tone=c=>(byte)Math.Round(c*.56+(dark?255*.44:0));
            Glyph=Brush(Color.FromRgb(tone(hue.R),tone(hue.G),tone(hue.B)),255);
        }
        static SolidColorBrush Brush(Color color,int alpha){
            color.A=(byte)alpha;
            return TidePalette.Ink(color);
        }
    }

    internal sealed class MenuSignals : FrameworkElement {
        static readonly Pen darkSearch=SearchPen("FFFFFF"),lightSearch=SearchPen("101928");
        string[] tips;
        internal void ReloadLanguage(){
            tips=Ui.English?new[]{"Hidden icons","Quick settings","Notifications and calendar","Search Windows"}
                           :new[]{"隐藏的图标","快捷设置","通知与日历","搜索 Windows"};
            ResetHover();
        }
        const double SearchWidth=30;
        readonly Preferences pref;
        readonly Action<int> invoke;
        int hover=-1;
        internal bool Dark;
        internal Brush HitFill=Brushes.Transparent;
        Action<Rect,bool> interaction;
        internal event Action<Rect,bool> Interaction {
            add {interaction+=value;if(hover>=0)InvalidateVisual();}
            remove {interaction-=value;if(hover>=0)InvalidateVisual();}
        }
        public const int Search=3;
        static Pen SearchPen(string hex){
            var pen=new Pen(MenuBarWindow.BrushOf(hex),1.4){EndLineCap=PenLineCap.Round};
            pen.Freeze();
            return pen;
        }
        public MenuSignals(Preferences p,Action<int> onClick){
            pref=p; Dark=p.MenuDark; invoke=onClick; ReloadLanguage();
            HorizontalAlignment=HorizontalAlignment.Right;
            Margin=new Thickness(0,0,9,0);
            MouseEnter+=TrackPointer;
            MouseMove+=TrackPointer;
            MouseLeave+=delegate{ResetHover();};
            MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
                int part=Hit(e.GetPosition(this));
                if(part<0)return;
                e.Handled=true;
                Highlight(part,true);
                invoke(part);
            };
        }
        public Rect Area {get{return new Rect(SearchWidth,0,Math.Max(0,ActualWidth-SearchWidth),ActualHeight);}}
        internal Rect BoundsFor(int part){
            if(ActualWidth<=0||ActualHeight<=0)return Rect.Empty;
            if(part==Search)return new Rect(0,0,Math.Min(SearchWidth,ActualWidth),ActualHeight);
            return StatusArea.MenuBounds(Area,part,pref);
        }
        public int Hit(Point pt){
            if(ActualWidth<=0||ActualHeight<=0||!new Rect(RenderSize).Contains(pt))return -1;
            return pt.X<SearchWidth||ActualWidth<=SearchWidth ? Search : StatusArea.MenuHit(Area,pt,pref);
        }
        void TrackPointer(object sender,MouseEventArgs e){Highlight(Hit(e.GetPosition(this)),false);}
        internal void ResetHover(){Highlight(-1,false);}
        void Highlight(int part,bool click){
            if(hover==part&&!click)return;
            if(hover!=part){
                hover=part;
                ToolTip=part<0?null:tips[part];
                if(interaction==null)InvalidateVisual();
            }
            if(interaction!=null)interaction(part<0?Rect.Empty:BoundsFor(part),click);
        }
        protected override void OnRender(DrawingContext d){
            d.DrawRectangle(HitFill,null,new Rect(RenderSize));
            if(ActualHeight<=4)return;
            double y=ActualHeight*.5;
            int localHover=interaction==null?hover:-1;
            if(localHover==Search&&ActualWidth>2){
                var box=BoundsFor(Search);
                box.Inflate(-1,-1);
                d.DrawRoundedRectangle(SelectionBrushes.For(pref.MenuTint,Dark).Hover,null,box,4,4);
            }
            var line=Dark?darkSearch:lightSearch;
            d.DrawEllipse(null,line,new Point(13.65,y-1.35),5,5);
            d.DrawLine(line,new Point(17.25,y+2.25),new Point(21.25,y+6.25));
            StatusArea.DrawMenu(d,Area,pref,localHover,Dark);
        }
    }

    internal sealed partial class MenuBarWindow : Window {
        readonly Preferences pref;
        internal readonly Grid bar;
        internal readonly MenuSignals signals;
        internal readonly MenuMotion motion;
        readonly Menu headings;
        readonly TextBlock title;
        readonly MenuItem system,app,file,edit,places,windows,help;
        MenuBarReservation reservation;
        IntPtr handle,prior;
        uint priorPid;
        readonly WindowOrder ordering;
        TaskItem target,dialogOwner;
        List<TaskItem> lastSnapshot;
        List<TaskItem> tasks=new List<TaskItem>();
        bool disposing,positioning;
        double lastClock;
        readonly MenuVisibility reveal=new MenuVisibility();
        bool observed,wasFull,wasDesktop;
        int observedMode=-1;
        IntPtr lastApp;
        internal bool PendingReveal {get{return reveal.Pending;}}
        internal bool OwnsFocus(IntPtr fg){return fg==handle&&handle!=IntPtr.Zero||MenuOpen;}
        public Action Settings, QuitDock, RevealDock, MoveToDock, Failed;
        public Action<string> Report;
        public Action<int> Status;
        internal MenuBarWindow(Preferences p,WindowOrder order=null,Catalog catalog=null){
            pref=p;
            iconCatalog=catalog;
            ordering=order??new WindowOrder();
            ShowInTaskbar=false; WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.NoResize;
            ShowActivated=false; Topmost=true; AllowsTransparency=true; Background=Brushes.Transparent;
            WindowStartupLocation=WindowStartupLocation.Manual;
            Left=Top=0; Height=pref.MenuHeight;Width=SystemParameters.PrimaryScreenWidth;
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("MenuBar.xaml"))
                Content=bar=(Grid)XamlReader.Load(stream);
            bar.Loaded+=delegate{bar.Resources["MenuEdgeHeight"]=1/VisualTreeHelper.GetDpi(bar).DpiScaleY;};
            motion=new MenuMotion(p);
            bar.Children.Insert(0,motion);
            signals=new MenuSignals(p,i=>{if(Status!=null)Status(i);});
            signals.Interaction+=(bounds,pulse)=>motion.Aim(SignalBounds(bounds),pulse);
            bar.Children.Add(signals);
            headings=(Menu)bar.FindName("Headings");
            title=(TextBlock)bar.FindName("ApplicationName");
            applicationIcon=(Image)bar.FindName("ApplicationIcon");
            iconInk=(Border)bar.FindName("IconInk");
            waveMark=(Viewbox)bar.FindName("WaveMark");
            system=Heading("System");app=Heading("Active");file=Heading("File");edit=Heading("Edit");
            places=Heading("Places");windows=Heading("Windows");help=Heading("Help");
            SourceInitialized+=delegate{
                handle=new WindowInteropHelper(this).Handle;
                Native.SetWindowLong(handle,-20,(Native.GetWindowLong(handle,-20)|0x80)&~0x40000);
                HwndSource.FromHwnd(handle).AddHook(OnMessage);
            };
            Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs args){
                if(!disposing){args.Cancel=true;Dispatcher.BeginInvoke((Action)delegate{if(!disposing)MoveToDock();});}
            };
            PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
                if(e.Key==Key.Escape)ReturnWhenClosed();
            };
            ApplyPreferences();
            ReloadLanguage();
        }
        internal void ReloadLanguage(){
            Title=Ui.T("TideDock · 菜单栏","TideDock · Menu Bar");
            signals.ReloadLanguage();
            signals.InvalidateVisual();
            motion.Reset();
            system.Items.Clear();places.Items.Clear();help.Items.Clear();app.Items.Clear();
            file.Header=Ui.T("文件","File");edit.Header=Ui.T("编辑","Edit");
            places.Header=Ui.T("前往","Go");windows.Header=Ui.T("窗口","Window");help.Header=Ui.T("帮助","Help");
            prior=IntPtr.Zero;priorPid=0;lastSnapshot=null;
            SetContext(null,Ui.T("桌面","Desktop"),new List<TaskItem>());
        }
        Rect SignalBounds(Rect r){
            if(!r.IsEmpty)r.Location=signals.TranslatePoint(r.Location,bar);
            return r;
        }
        Rect HeadingBounds(MenuItem item){
            if(item.Visibility!=Visibility.Visible||item.ActualWidth<1||item.ActualHeight<1)return Rect.Empty;
            return new Rect(item.TranslatePoint(new Point(),bar),item.RenderSize);
        }
        internal Rect PreviewBounds(Point pt,out bool heading){
            heading=false;
            int part=signals.Hit(bar.TranslatePoint(pt,signals));
            if(part>=0)return SignalBounds(signals.BoundsFor(part));
            foreach(MenuItem item in headings.Items){
                Rect r=HeadingBounds(item);
                if(r.Contains(pt)){heading=true;return r;}
            }
            return Rect.Empty;
        }
        internal void AnimateSheet(UIElement sheet){
            if(!pref.AnimateMenu||pref.MenuOpenEffect==2)return;
            var length=TimeSpan.FromMilliseconds(110);
            if(pref.MenuOpenEffect==0){
                var shift=new TranslateTransform();
                sheet.RenderTransform=shift;
                shift.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(-4,0,length){
                    EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop
                });
            }
            sheet.BeginAnimation(OpacityProperty,new DoubleAnimation(.66,1,length){FillBehavior=FillBehavior.Stop});
        }
        MenuItem Heading(string id){
            var item=(MenuItem)bar.FindName(id+"Menu");
            Action highlight=delegate{
                if(!disposing)motion.Aim(HeadingBounds(item),false,item.IsSubmenuOpen);
            };
            Action leave=delegate{
                if(!disposing&&!item.IsSubmenuOpen&&!item.IsMouseOver&&!item.IsKeyboardFocused&&!MenuOpen)
                    motion.Aim(Rect.Empty);
            };
            item.MouseEnter+=delegate{highlight();};
            item.MouseLeave+=delegate{leave();};
            item.GotKeyboardFocus+=delegate{if(item.IsKeyboardFocused)highlight();};
            item.LostKeyboardFocus+=delegate{leave();};
            item.SubmenuOpened+=delegate{
                motion.Aim(HeadingBounds(item),true,true);
                if(item.Template==null)return;
                var popup=item.Template.FindName("PART_Popup",item) as System.Windows.Controls.Primitives.Popup;
                if(popup!=null&&popup.Child!=null)AnimateSheet(popup.Child);
            };
            item.SubmenuClosed+=delegate{
                if(item.IsMouseOver)highlight();else leave();
                ReturnWhenClosed();
            };
            return item;
        }
        public bool MenuOpen {get{return headings.Items.OfType<MenuItem>().Any(m=>m.IsSubmenuOpen);}}
        void ReturnWhenClosed(){
            Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle,(Action)delegate{
                if(!disposing&&!MenuOpen)RestoreFocus();
            });
        }
        void RestoreFocus(){
            uint id;
            if(Tasks.Foreground()==handle&&priorPid!=0&&Native.GetWindowThreadProcessId(prior,out id)!=0&&
                id==priorPid&&Tasks.IsWindowVisible(prior)&&!Tasks.IsIconic(prior)&&!Tasks.Cloaked(prior))
                Native.SetForegroundWindow(prior);
        }
        internal static TaskItem FindDialogOwner(IntPtr fg,uint pid,List<TaskItem> list,
                                                Func<IntPtr,uint,IntPtr> visibleOwner){
            // Nested dialogs can have intermediate owners missing from Scan.
            // A bounded walk also handles ownership changing mid-query.
            IntPtr window=fg;
            for(int depth=0;depth<12;depth++){
                window=visibleOwner(window,pid);
                if(window==IntPtr.Zero||window==fg)break;
                foreach(var item in list)
                    if(item.Handle==window&&item.ProcessId==pid)return item;
            }
            return null;
        }
        // Keep the command recipient tied to the window that owned focus on
        // mouse-down, even if the user switched apps between two timer ticks.
        void SyncTarget(IntPtr fg,List<TaskItem> list,bool desktop,bool ownPanel){
            if(fg==IntPtr.Zero||fg==handle)return;
            uint pid;
            if(Native.GetWindowThreadProcessId(fg,out pid)==0)return;
            var active=list.FirstOrDefault(t=>t.Handle==fg&&t.ProcessId==pid);
            TaskItem owner=null;
            if(active==null&&!ownPanel&&!desktop){
                owner=FindDialogOwner(fg,pid,list,Tasks.VisibleOwner);
                if(owner==null&&(fg!=prior||pid!=priorPid)){
                    var fresh=Tasks.Scan();
                    active=fresh.FirstOrDefault(t=>t.Handle==fg&&t.ProcessId==pid);
                    if(active==null)owner=FindDialogOwner(fg,pid,fresh,Tasks.VisibleOwner);
                    if(active!=null||owner!=null)list=fresh;
                }
            }
            prior=fg; priorPid=pid;
            SetContext(active,ownPanel?"TideDock":desktop?Ui.T("桌面","Desktop"):"Windows",list,owner);
        }
        IntPtr OnMessage(IntPtr hwnd,int msg,IntPtr w,IntPtr l,ref bool handled){
            if(msg==0x21){ // WM_MOUSEACTIVATE: allow keyboard traversal of menus, not status clicks.
                Native.XY pt;
                if(Native.GetCursorPos(out pt)){
                    var local=PointFromScreen(new Point(pt.X,pt.Y));
                    if(local.X>headings.ActualWidth+6||local.X<6){
                        handled=true;return (IntPtr)3;
                    }
                    IntPtr fg=Tasks.Foreground();
                    uint pid;
                    if(fg!=IntPtr.Zero&&fg!=handle&&Native.GetWindowThreadProcessId(fg,out pid)!=0&&
                        (fg!=prior||pid!=priorPid)){
                        string cls=Native.Class(fg);
                        SyncTarget(fg,tasks,cls=="Progman"||cls=="WorkerW",false);
                    }
                }
            }
            return IntPtr.Zero;
        }
        internal static SolidColorBrush BrushOf(string hex){
            var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+hex));b.Freeze();return b;
        }
        public void ApplyPreferences(){
            // A mounted window takes its final height from the negotiated pixel
            // bounds, while a detached preview can size itself immediately.
            if(reservation==null)Height=pref.MenuHeight;
            bar.Resources["BarHeight"]=pref.MenuHeight;
            bar.Resources["MenuEdgeHeight"]=1/VisualTreeHelper.GetDpi(bar).DpiScaleY;
            SyncIcon(target??dialogOwner);
            signals.ResetHover();
            motion.Reset();
            ResetSampling();
            PaintMenu(pref.MenuFollowApp?matchedColor:null,true,desktopSurface,wallpaperTone);
            Fit(Width);
        }
        Color? matchedColor,wallpaperTone;
        bool desktopSurface;
        static readonly Brush hitFill=BrushOf("01000000");
        internal void PaintMenu(Color? match,bool force=false,bool desktop=false,Color? wallpaper=null){
            if(desktop)match=null;
            if(!force&&matchedColor==match&&desktop==desktopSurface&&wallpaper==wallpaperTone)return;
            matchedColor=match;
            desktopSurface=desktop;
            wallpaperTone=wallpaper;
            double opacity=desktop?pref.MenuDesktopOpacity:pref.MenuOpacity;
            Color color=match??pref.MenuBackground;
            // Keep the user's color when a desktop tint is requested. Wallpaper
            // brightness only informs contrast after compositing the surface.
            var visible=desktop&&wallpaper.HasValue?AppTint.Mix(wallpaper.Value,color,opacity/100):color;
            bool dark=ShellColors.LightInk(visible);
            bool transition=!force&&IsVisible&&pref.AnimateMenu&&dark==signals.Dark;
            signals.Dark=dark;
            // Win32 passes clicks through zero-alpha layered-window pixels.
            // Only the controls need a hit surface, never the empty desktop span.
            signals.HitFill=desktop&&opacity==0?hitFill:Brushes.Transparent;
            headings.Background=signals.HitFill;
            signals.InvalidateVisual();
            motion.SetContrast(dark);
            var selected=SelectionBrushes.For(pref.MenuTint,dark);
            bar.Resources["Ink"]=BrushOf(dark?"FFFFFF":"101928");
            bar.Resources["Hover"]=selected.Hover;
            bar.Resources["ActiveWash"]=selected.Pressed;
            bar.Resources["GlyphAccent"]=selected.Glyph;
            bar.Resources["Line"]=BrushOf(dark?"21FFFFFF":"1B21354C");
            var sheet=BrushOf(dark?"FA252B39":"FBF8FAFF").Color;
            var shadow=BrushOf("000B22").Color;
            if(match.HasValue){
                sheet=AppTint.Mix(sheet,color,.16);
                shadow=AppTint.Mix(Colors.Black,color,.34);
            }
            // Draw the optional hairline inside the bar. Neither the AppBar
            // reservation nor the shadow around a popup depends on this setting.
            Color divider=dark?Colors.White:shadow;
            divider.A=(byte)Math.Round(opacity*(dark ? .36 : .30));
            var effect=new System.Windows.Media.Effects.DropShadowEffect{
                Color=shadow,BlurRadius=12,ShadowDepth=2,Opacity=match.HasValue&&dark?.28:.17
            };
            effect.Freeze();
            bar.Resources["MenuShadow"]=effect;
            bar.Resources["MenuEdge"]=pref.MenuDivider?TidePalette.Ink(divider):Brushes.Transparent;
            bar.Resources["Sheet"]=TidePalette.Ink(sheet);
            color.A=(byte)Math.Max(desktop?0:1,Math.Round(255*opacity/100));
            var surface=new SolidColorBrush(color);
            if(transition){
                Color start=((SolidColorBrush)bar.Resources["Surface"]).Color;
                surface.BeginAnimation(SolidColorBrush.ColorProperty,new ColorAnimation(start,color,TimeSpan.FromMilliseconds(145)){
                    FillBehavior=FillBehavior.Stop,EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}
                });
            }else surface.Freeze();
            bar.Resources["Surface"]=surface;
        }
        void Fit(double width){
            double menuWidth=StatusArea.MenuWidth(pref);
            signals.Width=30+Math.Min(menuWidth,Math.Max(0,width-110));
            signals.InvalidateVisual();
            // At the smallest settings width the preview still has room for
            // both the icon and TideDock. Trim the gutters before dropping text.
            bool compact=width-signals.Width<132;
            double space=Math.Max(0,width-signals.Width-(compact?16:22));
            system.Padding=new Thickness(compact?4:7,0,compact?4:7,0);
            app.Padding=new Thickness(compact?3:8,0,compact?3:8,0);
            headings.MaxWidth=space;

            // Remove optional headings before the two groups could overlap.
            bool shortcuts=target!=null&&SupportsFiles(target.Key);
            file.Visibility=edit.Visibility=shortcuts&&space>=366?Visibility.Visible:Visibility.Collapsed;
            help.Visibility=space>=(shortcuts&&space>=366?366:265)?Visibility.Visible:Visibility.Collapsed;
            places.Visibility=space>=210?Visibility.Visible:Visibility.Collapsed;
            windows.Visibility=space>=158?Visibility.Visible:Visibility.Collapsed;
            app.Visibility=space>=(compact?72:98)?Visibility.Visible:Visibility.Collapsed;
            // Save room for the headings actually present, including narrow preview strips.
            double reserved=(compact?32:50)+(file.Visibility==Visibility.Visible?88:0)
                +(help.Visibility==Visibility.Visible?47:0)+(places.Visibility==Visibility.Visible?44:0)
                +(windows.Visibility==Visibility.Visible?(Ui.English?65:44):0);
            // Restoring normal padding at 132 DIPs leaves 60 for the title.
            title.MaxWidth=Math.Min(compact?60:178,Math.Max(36,space-reserved));
        }
        public bool Attach(double dpi){
            screenScale=dpi;
            bar.Resources["MenuEdgeHeight"]=1/dpi;
            if(!pref.ReserveTop){
                // Overlay modes never resize other applications, even when the
                // desktop is active. Give back any work area reserved previously.
                if(reservation!=null){reservation.Dispose();reservation=null;}
                if(handle==IntPtr.Zero)new WindowInteropHelper(this).EnsureHandle();
                Left=Top=0;Height=pref.MenuHeight;Width=Native.GetSystemMetrics(0)/dpi;
                Fit(Width);
                return true;
            }
            if(reservation==null){
                if(!IsVisible)Show();
                reservation=new MenuBarReservation(this,delegate{
                    if(disposing)return;
                    if(reservation.Bounds.IsEmpty)Failed();
                    else Position();
                });
            }
            if(!reservation.Reserve(Native.GetSystemMetrics(0),(int)Math.Round(pref.MenuHeight*dpi)))return false;
            Position();
            return true;
        }
        void Position(){
            if(positioning||disposing)return;
            positioning=true;
            try{
                var bounds=reservation.Bounds;
                var toDip=HwndSource.FromHwnd(handle).CompositionTarget.TransformFromDevice;
                Left=bounds.X*toDip.M11; Top=bounds.Y*toDip.M22;
                Width=bounds.Width*toDip.M11; Height=bounds.Height*toDip.M22;
                Fit(Width);
            }finally{positioning=false;}
        }
        public double TrayX {
            get{
                var origin=signals.TranslatePoint(new Point(),bar);
                var area=signals.Area;
                double center=StatusArea.MenuTrayCenter(area)-area.Left;
                return Left+origin.X+area.Left+center*area.Width/Math.Max(1,StatusArea.MenuWidth(pref));
            }
        }
        public void Detach(){
            if(disposing)return;
            disposing=true;
            ResetSampling();
            motion.Reset();
            if(reservation!=null)reservation.Dispose();
            Close();
        }
        void Display(bool animate){
            if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
            if(!IsVisible){
                if(animate&&pref.AnimateMenu){
                    var slide=new TranslateTransform();
                    bar.RenderTransform=slide;
                    slide.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(-Height,0,
                        TimeSpan.FromMilliseconds(125)){
                        EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop
                    });
                }
                Show();
            }
            Native.SetWindowPos(handle,new IntPtr(-1),0,0,0,0,0x13);
        }
        public void Observe(IntPtr fg,List<TaskItem> list,bool desktop,bool ownPanel,bool hold,bool fullScreen,Point cursor,double now,bool dragging=false){
            if(disposing)return;
            bool own=OwnsFocus(fg);
            bool context=fg!=IntPtr.Zero&&!hold&&!own;
            bool transition=observed&&(fullScreen!=wasFull||desktop!=wasDesktop||pref.MenuAutoHide!=observedMode||
                (context&&fg!=lastApp&&lastApp!=IntPtr.Zero));
            if(transition)reveal.Reset(true);
            if(context)lastApp=fg;
            bool restore=wasFull&&!fullScreen;
            wasFull=fullScreen;wasDesktop=desktop;observedMode=pref.MenuAutoHide;observed=true;
            // If the previous app closed while a command ran, focus can remain
            // on this HWND. Only an open menu or flyout should keep it pinned.
            bool show=reveal.Show(pref,desktop,fullScreen,MenuOpen||hold&&IsVisible,dragging,
                cursor,new Rect(Left,Top,Width,Height),now);
            if(!show||fullScreen){
                if(sampleWindow!=IntPtr.Zero)ResetSampling();
                PaintMenu(null);
            }else if(context&&!dragging){
                if(desktop&&!desktopSurface&&sampleWindow!=fg)PaintMenu(null,false,true);
                ObserveTint(fg,now,desktop);
            }
            if(!show){
                if(IsVisible){signals.ResetHover();motion.Reset();Hide();}
                return;
            }
            if(context&&(fg!=prior||list!=lastSnapshot||
                (target!=null&&Native.IsZoomed(fg)!=lastMaximized))){
                lastSnapshot=list;
                SyncTarget(fg,list,desktop,ownPanel);
            }
            if(!IsVisible||restore||WindowState==WindowState.Minimized||
                (transition&&fullScreen&&pref.MenuAutoHide==Preferences.NeverHide))
                Display(pref.HideTop(desktop,fullScreen));
            if(now>=lastClock){signals.InvalidateVisual();lastClock=now+2200;}
        }
    }
}
