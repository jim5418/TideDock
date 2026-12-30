using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Controls;
using System.Threading;
using System.Diagnostics;

namespace TideDock {
    internal sealed partial class DockWindow {
        // Keep the production input wiring but replace both references to the
        // preferences before the first catalog build. Never call Begin or Save.
        DockWindow(Preferences sample) : this(){
            p=sample;
            catalog.Pref=sample;
        }
        const int PinCount=12;
        static readonly string FixtureIcon=System.IO.Path.Combine(Environment.SystemDirectory,"cmd.exe");
        static Preferences SamplePreferences(){
            var pref=new Preferences {
                Manage=false,Hide=true,DesktopRow=true,Quiet=false,Previews=false,PreviewDelay=325,
                Magnify=true,Wheel=true,ReverseWheel=false,Size=48,Zoom=1.78,Delay=260,
                ShowTasks=true,ShowStart=true,ShowDesktop=true,ShowDownloads=true,ShowBin=true,
                ShowTray=true,ShowNetwork=true,ShowVolume=true,ShowBattery=true,ShowTime=true,ShowDate=true
            };
            // All entries use a stock Windows icon. No application is launched.
            for(int i=0;i<PinCount;i++)pref.Pins.Add(new Pin("App "+i,FixtureIcon,"sample-"+i));
            return pref;
        }
        static List<TaskItem> SampleWindows(){
            return new List<TaskItem>{
                new TaskItem{Key="sample-0",Name="App 0",Path=FixtureIcon,Title="First"},
                new TaskItem{Key="sample-0",Name="App 0",Path=FixtureIcon,Title="Second"},
                new TaskItem{Key="running-a",Name="Running A",Path=FixtureIcon,Title="A"},
                new TaskItem{Key="running-b",Name="Running B",Path=FixtureIcon,Title="B"}
            };
        }
        static void TestPreviewClearance(){
            var pref=SamplePreferences();
            pref.Size=64;pref.Zoom=2.3;
            for(int i=0;i<16;i++)pref.Pins.Add(new Pin("Extra "+i,FixtureIcon,"extra-"+i));
            var scene=new Catalog(pref);
            scene.Rebuild(SampleWindows());
            var row=new Shelf(scene);
            foreach(double width in new[]{1280.0,3840.0}){
                var view=new Size(width,242);
                row.Measure(view);row.Arrange(new Rect(view));
                pref.Magnify=true;
                row.Reset(width);
                double unit=row.BaseHeight-31, peak=unit*pref.Zoom;
                double offset=row.PreviewOffset, top=22+peak+(peak-unit)*.135;
                Check((width==1280?unit<30:unit==64)&&offset-top>=10&&offset-top<=16,
                    "preview clears the fitted magnified icon at "+width+" DIPs");
                for(int frame=0;frame<60;frame++)row.Step(frame*16,16,true,0,frame<30?2:8,true);
                Check(row.PreviewOffset==offset&&row.HitHeight-32<=peak+.01,
                    "preview height stays fixed across a magnified icon change at "+width+" DIPs");
                pref.Magnify=false;
                row.Reset(width);
                Check(row.PreviewOffset>=row.BaseHeight+5&&row.PreviewOffset<=row.BaseHeight+7,
                    "preview rests just above the fitted plate without magnification at "+width+" DIPs");
            }
        }
        static void TestEffectsAtRest(){
            double width=0;
            for(int style=StyleOptions.Classic;style<=StyleOptions.Floating;style++){
                var pref=SamplePreferences();
                pref.DockStyle=style;
                pref.HoverGlow=true;
                pref.LineIndicators=true;
                var scene=new Catalog(pref);
                scene.Rebuild(SampleWindows());
                var shelf=new Shelf(scene);
                var view=new Size(1320,230);
                shelf.Measure(view);
                shelf.Arrange(new Rect(view));
                shelf.Reset(view.Width);
                double now=0;
                bool active=true;
                for(int frame=0;frame<100;frame++)active=shelf.Step(now+=16,16,true,500,-1,true);
                if(style==0)width=shelf.Total;
                Check(!active&&shelf.Selected>=0&&width==shelf.Total,"style "+style+" keeps hover targets and sleeps at rest");
                shelf.UpdateLayout();
                var canvas=new System.Windows.Media.Imaging.RenderTargetBitmap(1320,230,96,96,PixelFormats.Pbgra32);
                canvas.Render(shelf);
                var status=shelf.StatusRect;
                Check(!status.IsEmpty&&shelf.StatusAt(new Point(status.X+8,230-status.Y-status.Height/2))>=0,
                    "style "+style+" retains status target after rendering");
                for(int effect=0;effect<=StyleOptions.Comet;effect++){
                    pref.ClickEffect=effect;
                    shelf.Bounce(shelf.Selected,now);
                    active=shelf.Step(now+=16,16,true,500,-1,true);
                    Check(active==(effect!=StyleOptions.Still&&SystemParameters.ClientAreaAnimation),"style "+style+" click effect "+effect+" schedules only needed frames");
                    for(int frame=0;frame<40;frame++)active=shelf.Step(now+=16,16,true,500,-1,true);
                    Check(!active,"style "+style+" click effect "+effect+" goes idle");
                }
                for(int frame=0;frame<100;frame++)active=shelf.Step(now+=16,16,false,500,-1,false);
                Check(!active&&shelf.Progress==0&&shelf.Selected<0,"style "+style+" finishes fading and hiding");
            }
        }
        static void Check(bool valid,string name){
            if(!valid)throw new Exception(name);
            Console.WriteLine("PASS "+name);
        }
        [STAThread]
        static int Main(){
            var app=new Application(){ShutdownMode=ShutdownMode.OnExplicitShutdown};
            var w=new DockWindow(SamplePreferences());
            try{w.RunTests();return 0;}
            catch(Exception e){Console.WriteLine(e);return 1;}
            finally{w.Cleanup();app.Shutdown();}
        }
        static int CountCloseButtons(DependencyObject parent){
            int count=System.Windows.Automation.AutomationProperties.GetName(parent)==Ui.T("关闭此窗口","Close window")?1:0;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++)count+=CountCloseButtons(VisualTreeHelper.GetChild(parent,i));
            return count;
        }
        void TestClose(){
            // Pump just the test windows' close requests. Do not let delayed
            // refresh callbacks scan windows belonging to other applications.
            Frames(false);busy=true;
            var one=new Window{Title="A",Width=200,Height=100,Left=-6000,Top=-6200,ShowActivated=false,ShowInTaskbar=false};
            var two=new Window{Title="B",Width=200,Height=100,Left=-6000,Top=-6200,ShowActivated=false,ShowInTaskbar=false};
            one.Show();two.Show();
            uint pid=(uint)Process.GetCurrentProcess().Id;
            var a=new TaskItem{Handle=new WindowInteropHelper(one).Handle,ProcessId=pid,Title="A"};
            var b=new TaskItem{Handle=new WindowInteropHelper(two).Handle,ProcessId=pid,Title="B"};
            var windows=new List<TaskItem>{a,b};
            ShowPicker(1,windows);picker.UpdateLayout();
            Check(CountCloseButtons((DependencyObject)picker.Content)==2,"one close button per preview");
            b.ProcessId=pid+1;Check(!RequestWindowClose(b),"stale window owner rejected");b.ProcessId=pid;
            bool cancel=true,requested=false;
            two.Closing+=delegate(object s,System.ComponentModel.CancelEventArgs e){requested=true;e.Cancel=cancel;};
            Action pump=delegate{
                var frame=new System.Windows.Threading.DispatcherFrame();
                Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,(Action)delegate{frame.Continue=false;});
                System.Windows.Threading.Dispatcher.PushFrame(frame);
            };
            picker.RequestClose(b.Handle);pump();
            Check(requested&&one.IsVisible&&two.IsVisible,"window may cancel close for unsaved work");
            cancel=false;nextClose=0;
            Check(RequestWindowClose(b),"normal close request delivered");pump();
            Check(!two.IsVisible&&one.IsVisible,"only selected window closed");
            ClosePicker();ShowPicker(1,new List<TaskItem>{a});picker.UpdateLayout();
            Check(CountCloseButtons((DependencyObject)picker.Content)==1,"single preview close button");
            picker.RequestClose(a.Handle);pump();
            Check(!one.IsVisible&&picker==null,"single preview close delivered");
        }
        static bool PromptResult(string buttonName){
            var dialog=LoginStartup.CreatePrompt();
            dialog.WindowStartupLocation=WindowStartupLocation.Manual;
            dialog.Left=dialog.Top=-10000;
            dialog.ShowInTaskbar=dialog.ShowActivated=false;
            dialog.Opacity=0;
            dialog.Loaded+=delegate{
                dialog.Dispatcher.BeginInvoke((Action)delegate{
                    if(buttonName==null){dialog.Close();return;}
                    var button=(Button)dialog.FindName(buttonName);
                    typeof(Button).GetMethod("OnClick",System.Reflection.BindingFlags.Instance|
                        System.Reflection.BindingFlags.NonPublic).Invoke(button,null);
                    if(dialog.IsVisible)dialog.Close();
                });
            };
            return dialog.ShowDialog()==true;
        }
        static void TestLoginStartup(){
            // Model the user's Run entry in memory. Tests never change real startup behavior.
            string command=null;
            int asked=0,writes=0,saves=0;
            var login=new LoginStartup(@"C:\Apps\潮汐 Dock\TideDock.exe",()=>command,
                delegate(string value){command=value;writes++;});
            Func<bool> skip=delegate{asked++;return false;};
            Func<bool> allow=delegate{asked++;return true;};
            Action save=delegate{saves++;};
            var pref=new Preferences();
            string[] manual=new string[0];
            login.Offer(pref,new[]{"--quiet"},allow,save);
            Check(asked==0&&saves==0&&writes==0&&!pref.StartupPromptSeen,"quiet launch never requests or writes sign-in startup");
            login.Offer(pref,manual,skip,save);
            login.Offer(pref,manual,allow,save);
            Check(!login.Registered&&writes==0&&asked==1&&saves==1&&pref.StartupPromptSeen,"skip suppresses future prompts without registering");
            var xml=new System.Xml.Serialization.XmlSerializer(typeof(Preferences));
            using(var buffer=new System.IO.MemoryStream()){
                xml.Serialize(buffer,pref);buffer.Position=0;
                Check(((Preferences)xml.Deserialize(buffer)).StartupPromptSeen,"startup decision persists");
            }
            var approved=new Preferences();
            login.Offer(approved,manual,allow,save);
            Check(login.Registered&&command=="\"C:\\Apps\\潮汐 Dock\\TideDock.exe\" --quiet"&&writes==1,"allow sets quoted silent command for this copy");
            login.Offer(new Preferences(),manual,skip,save);
            Check(writes==1&&asked==2&&login.Registered,"preserve prior startup registration");
            login.SetEnabled(false);
            login.Offer(approved,manual,allow,save);
            Check(command==null&&writes==2&&asked==2,"disabled startup stays disabled");
            command="\"C:\\old\\TideDock.exe\" --quiet";
            login.Offer(new Preferences(),manual,skip,save);
            Check(!login.Registered&&writes==2&&command.Contains("old"),"other copy is not overwritten on skip");
            var denied=new LoginStartup("TideDock.exe",()=>null,delegate{});
            bool failed=false;
            try{denied.SetEnabled(true);}catch(System.IO.IOException){failed=true;}
            Check(failed&&!denied.Registered,"detect unconfirmed startup writes");
            Check(PromptResult("Allow"),"explicit Allow button grants startup");
            Check(!PromptResult("Skip")&&!PromptResult(null),"skip and window close grant nothing");
        }
        static string Snapshot(Preferences pref){
            var xml=new System.Xml.Serialization.XmlSerializer(typeof(Preferences));
            using(var writer=new System.IO.StringWriter()){
                xml.Serialize(writer,pref);
                return writer.ToString();
            }
        }
        static void TestValueReset(){
            var options=SamplePreferences();
            options.BarOpacity=62; options.Size=53; options.Zoom=2.1;
            options.Delay=470; options.PreviewDelay=750;
            options.Magnify=options.Hide=options.Previews=false;
            options.DockColor="#212634"; options.Labels=false; options.StartupPromptSeen=true;
            int saves=0;
            var w=Panel.Create(options,delegate{saves++;},delegate{},true);
            try{
                var defaults=new Preferences();
                foreach(string id in new[]{"BarOpacity","IconSize","Zoom","Delay","PreviewDelay"}){
                    bool timing=id=="Delay"||id=="PreviewDelay";
                    ((RadioButton)w.FindName(timing?"NavInput":"NavLook")).IsChecked=true;
                    var slider=(Slider)w.FindName(id);
                    var reset=(Button)w.FindName("Reset"+id);
                    var number=(TextBlock)w.FindName(id+"Value");
                    var field=typeof(Preferences).GetField(id=="IconSize"?"Size":id);
                    double target=(double)field.GetValue(defaults);
                    double old=(double)field.GetValue(options);
                    int before=saves;
                    string original=Snapshot(options);
                    field.SetValue(options,target);
                    string expected=Snapshot(options);
                    field.SetValue(options,old);
                    Check(reset.IsEnabled&&(!timing&&id!="Zoom"||!slider.IsEnabled),id+" independently resettable");
                    reset.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Check(Snapshot(options)==expected&&saves==before+1&&slider.Value==target,
                        id+" resets only its value and requests one save");
                    Check(!reset.IsEnabled&&((string)reset.ToolTip).Contains(number.Text),
                        id+" indicates default and displays expected unit");
                    slider.Value=old;
                    Check(reset.IsEnabled&&Snapshot(options)==original,id+" re-enables after an edit");
                }
                ((RadioButton)w.FindName("NavLook")).IsChecked=true;
                ((Button)w.FindName("ResetLook")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(options.Delay==470&&options.PreviewDelay==750&&!options.Previews&&!options.Hide&&
                    options.DockColor==""&&options.Magnify&&options.Labels&&
                    new[]{"IconSize","BarOpacity","Zoom"}.All(k=>!((Button)w.FindName("Reset"+k)).IsEnabled),
                    "reset appearance synchronizes individual buttons without touching interaction preferences");
                var space=(CheckBox)w.FindName("FreeSpace");
                Check(space.IsChecked==true&&!space.IsEnabled,"clear desktop space option depends on auto-hide");
                var peek=(CheckBox)w.FindName("WindowPeek");
                var previews=(CheckBox)w.FindName("Previews");
                Check(peek.IsChecked==true&&!peek.IsEnabled,"window peek defaults on and depends on thumbnail visibility");
                Action<CheckBox> toggle=box=>{box.IsChecked=box.IsChecked!=true;box.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));};
                var hide=(CheckBox)w.FindName("Hide");
                var row=(CheckBox)w.FindName("DesktopRow");
                toggle(hide);Check(space.IsEnabled,"auto-hide allows showing the dock in free space");
                toggle(row);Check(!space.IsEnabled&&options.FreeSpace,"desktop off disables free space without losing its value");
                toggle(row);toggle(space);Check(!options.FreeSpace&&options.Hide&&options.DesktopRow,"free space toggle works independently");
                toggle(previews); toggle(peek);
                Check(peek.IsEnabled&&options.Previews&&!options.WindowPeek,"window peek can be disabled independently");
                toggle(previews); toggle(previews);
                Check(!options.WindowPeek&&peek.IsChecked==false,"toggling thumbnails preserves peek selection");
            }finally{w.Close();}
        }
        static void TestDockSpace(){
            Check(DockSpace.Bottom(900,852,false,false)==852&&DockSpace.Bottom(900,852,false,true)==900&&
                DockSpace.Bottom(900,852,true,false)==900,"full screen edge uses physical bottom in coexist mode");
            var area=DockSpace.Footprint(1440,900,2,1120,71);
            Check(area.Left==320&&area.Right==2560&&area.Top==1658&&area.Bottom==1800,"dock footprint respects primary display scaling");
            var explorer=new Native.Box{Left=270,Top=305,Right=2636,Bottom=1493};
            Check(!DockSpace.Intersects(area,explorer),"desktop fits below a floating folder window");
            explorer.Bottom=area.Top;
            Check(!DockSpace.Intersects(area,explorer),"flush edge still fits the dock");
            explorer.Bottom++;
            Check(DockSpace.Intersects(area,explorer),"moving a window over the dock hides the row");
            explorer.Left=2565;explorer.Bottom=1800;
            Check(!DockSpace.Intersects(area,explorer),"bottom corner outside the resting dock stays clear");
            Check(DockSpace.Intersects(area,new Native.Box {Left=-12,Top=-12,Right=2892,Bottom=1812}),"maximized background window covers the dock");
            Check(!DockSpace.Intersects(area,new Native.Box {Left=-32000,Top=-32000,Right=-31686,Bottom=-31950}),"minimized offscreen bounds do not cover the dock");
        }
        void TestSectionDrag(){
            int a=catalog.Items.FindIndex(e=>e.Key=="running-a");
            int b=catalog.Items.FindIndex(e=>e.Key=="running-b");
            int bin=catalog.Items.FindIndex(e=>e.Key=="#bin");
            int downloads=catalog.Items.FindIndex(e=>e.Key=="#down");
            int pin=catalog.Items.FindIndex(e=>e.Fixed);
            Func<int,Point> at=i=>new Point(shelf.Center(i),25);
            Action<int> begin=i=>{pressed=i;down=at(i);releasedSince=-1;};
            var before=p.Pins.Select(t=>t.Key).ToArray();
            try{
                begin(a);
                TrackReorder(new Point(down.X+3,down.Y));
                Check(shelf.Drag<0&&!FinishReorder(down),"minor pointer movement remains a click");
                begin(a);
                var pt=at(b);
                TrackReorder(pt);
                for(int frame=0;frame<30;frame++)shelf.Step(Now,16,true,pt.X,-1,true);
                Check(shelf.Drag==a&&shelf.DropIndex==b&&at(b)==pt,"drag holds its target through magnification");
                Check(FinishReorder(pt)&&catalog.Items[b].Key=="running-a"&&saveAfter>0,
                    "drag commits the running slot and schedules one local save");
                saveAfter=0;
                begin(b);
                Check(FinishReorder(at(a))&&catalog.Items[a].Key=="running-a","quick reverse drag finishes without an intermediate frame");
                saveAfter=0;
                begin(a);TrackReorder(at(b));
                Check(FinishReorder(new Point(pt.X,shelf.HitHeight+40))&&catalog.Items[a].Key=="running-a"&&saveAfter==0,
                    "releasing above the dock cancels without activating or saving");
                begin(a);
                Check(FinishReorder(at(pin))&&catalog.Items[a].Key=="running-a"&&p.Pins.Select(t=>t.Key).SequenceEqual(before)&&saveAfter==0,
                    "dragging to another group never pins a running app");
                begin(downloads);
                Check(FinishReorder(at(bin))&&catalog.Items[bin].Key=="#down"&&AtBin(at(downloads))&&!AtBin(at(bin)),
                    "file recycle target follows the reordered icon only");
                saveAfter=0;
                begin(downloads);
                TrackReorder(new Point(StatusArea.TrayCenter(shelf.StatusRect),25));
                Check(shelf.DropIndex<0,"status controls reject shortcut drops");
                EndDrag();
                Check(pressed<0&&shelf.Drag<0&&shelf.DropIndex<0,"cancelled drag clears slot feedback");
                begin(bin);
                Check(FinishReorder(at(downloads))&&AtBin(at(bin))&&!AtBin(at(downloads)),"restore the original shortcut order");
                saveAfter=0;
                begin(pin);TrackReorder(at(pin+2));
                Check(FinishReorder(at(pin+2))&&p.Pins[2].Key==before[0],"pinned icons retain drag sorting");
                begin(pin+2);FinishReorder(at(pin));
                Check(p.Pins.Select(t=>t.Key).SequenceEqual(before),"restored pin order matches original");
            }finally{
                // This fixture never writes to the user's settings, including on assertion failure.
                saveAfter=0;
                EndDrag();
            }
        }
        void RunTests(){
            TestDockSpace();
            TestFullscreen();
            TestMenuVisibility();
            TestLoginStartup();
            TestValueReset();
            TestWindowOrder();
            TestSectionOrder();
            TestSettingsEntry();
            TestStyles();
            TestActiveMarker();
            TestGallery();
            TestThemeSwitch();
            TestMenuSignalBounds();
            TestPersonalization();
            TestMenuStatus();
            TestSurfaceColors();
            TestColorPanel();
            TestMenuBar();
            TestPreviewClearance();
            TestEffectsAtRest();
            hwnd=new WindowInteropHelper(this).EnsureHandle();
            catalog.Rebuild(SampleWindows());
            LayoutScreen();
            Console.WriteLine("DPI = "+dpi+"  apps = "+catalog.Items.Count+"  width = "+Width);
            Check(catalog.Items.Count==PinCount+6&&catalog.Items[1].Windows.Count==2&&
                catalog.Items.Count(e=>e.Section==1)==2,"group synthetic windows and list unpinned apps");
            Check(catalog.Items.All(x=>x.Icon!=null||x.Key=="#start"||x.Key=="#desktop"),"resolved app icons");
            Check(catalog.Items.Last().Key=="#desktop","desktop button at end");
            using(var alerts=new Attention(IntPtr.Zero)){
                var example=new TaskItem{Key="weixin",Handle=(IntPtr)222,Title="微信 (3)"};
                int received=0;alerts.Arrived+=delegate{received++;};
                var windows=new List<TaskItem>{example};
                alerts.Update(windows,IntPtr.Zero);
                Check(alerts.Badge("weixin")==3&&received==1,"message count");
                alerts.Update(windows,example.Handle);
                Check(alerts.Badge("weixin")==0,"badge acknowledged");
            }
            checkAt=9999999;
            // In WPF units the status column can cross the screen midpoint on
            // a narrow display. Sweep the resting app row, not the status icons.
            int bin=catalog.Items.FindIndex(e=>e.Key=="#bin");
            double focusX=shelf.Center(bin/2), pitch=shelf.Center(2)-shelf.Center(1);
            double sweepStart=shelf.Center(1), sweepEnd=shelf.Center(bin-1);
            double nearX=focusX+pitch*.75;
            double now=5000;
            Action<double,double,int> step=delegate(double xx,double yy,int frames) {
                for(int a=0;a<frames;a++){
                    now+=16.67;UpdateFrame(new Point(xx,yy),now);
                }
            };
            step(Width/2,200,10);Check(!IsVisible,"idle");
            step(Width-3,0,50);Check(!IsVisible,"no unintended corner trigger");
            step(Width/2,.5,28);Check(IsVisible&&shelf.Progress>.98,"edge to full reveal");
            step(focusX,25,32);
            UpdateLayout();
            Check(shelf.ActualHeight>0&&shelf.InputHitTest(new Point(focusX,Height-20))!=null,"hit test on icon");
            Check(shelf.InputHitTest(new Point(Width/2,Height-1))!=null,"hit test at bottom edge");
            Check(shelf.InputHitTest(new Point(2,10))==null,"transparent outer area");
            int i=shelf.Selected;Check(i>0&&i<catalog.Items.Count-1,"magnified selection");
            double last=shelf.Center(i);
            for(int q=0;q<300;q++){
                step(sweepStart+(sweepEnd-sweepStart)*q/299.0,30,1);
                for(int a=1;a<catalog.Items.Count;a++)
                    if(shelf.Center(a)-shelf.Center(a-1)<pitch-.01)throw new Exception("icon overlap");
            }
            Check(shelf.Selected>i&&Math.Abs(last-shelf.Center(i))>Math.Min(12,pitch*.5),"smooth sweep and repacking");
            bool handled=false;
            selected=shelf.Selected;
            Message(hwnd,0x20A,new IntPtr(-120*65536),IntPtr.Zero,ref handled);
            int wheelIndex=selected;
            Message(hwnd,0x20A,new IntPtr(-120*65536),IntPtr.Zero,ref handled);
            Check(handled&&wheelIndex>=0&&selected==(wheelIndex+1)%catalog.Items.Count,"mouse wheel advances");
            selected=-1;
            step(Width/2,350,50);
            Check(!IsVisible&&shelf.Progress==0,"auto hide");
            step(Width/2,.5,28);
            Check(IsVisible&&shelf.Progress>.98,"second reveal");
            step(Width/2,.5,170);Check(IsVisible,"stationary on edge");
            step(focusX,31,260);Check(IsVisible&&shelf.Selected>=0,"stationary while hovering");
            step(nearX,.5,30);Check(IsVisible,"edge motion re-arms");
            step(Width/2,180,60);Check(!IsVisible,"return to application");
            clearBelow=true;
            step(Width/2,350,185);Check(IsVisible&&shelf.Selected==-1,"resting row below a floating app");
            clearBelow=false;
            step(Width/2,350,55);Check(!IsVisible,"resting row hides under a covering app");
            desktop=true;
            step(Width/2,350,185);Check(IsVisible&&shelf.Selected==-1,"desktop remains compact");
            double idleWidth=shelf.Total;
            step(focusX,35,30);Check(shelf.Total>idleWidth+10&&shelf.Selected>=0,"desktop hover enlarges");
            step(focusX,35,165);Check(IsVisible&&shelf.Selected>=0,"no desktop hover timeout");
            step(Width/2,250,75);Check(IsVisible&&shelf.Selected<0&&shelf.Total<idleWidth+1,"desktop resting row");
            desktop=false;
            step(Width/2,250,45);Check(!IsVisible,"hide on return to app");
            startOpen=shelf.Compact=true;shelf.Reset(Width);
            step(Width/2,250,170);Check(IsVisible&&shelf.Progress==1&&shelf.HitHeight<=50,"compact row under Start");
            startOpen=shelf.Compact=false;shelf.Reset(Width);step(Width/2,250,50);
            step(Width/2,0,25);Check(IsVisible,"app edge enabled");
            var atEdge=new Point(Width/2,0);
            IntPtr appA=new IntPtr(501),appB=new IntPtr(502);
            ChangeContext(appA,false,true,ref atEdge,now);
            step(Width/2,0,45);Check(!IsVisible,"entering video clears a visible Dock even under an idle pointer");
            step(nearX,40,8);step(nearX,0,40);
            Check(IsVisible,"approaching the edge again reveals Dock over video");
            atEdge=new Point(nearX,0);
            ChangeContext(appB,false,true,ref atEdge,now);
            step(nearX,0,45);Check(!IsVisible,"switching between full screen windows dismisses the previous Dock");
            p.Quiet=true;
            step(Width/2,0,45);Check(!IsVisible,"optional fullscreen suppression");
            p.Quiet=false;p.Hide=false;clearBelow=true;
            step(Width/2,200,45);Check(!IsVisible,"full screen clears the normally permanent Dock");
            step(nearX,0,4);Check(!IsVisible,"brushing the full screen edge does not interrupt playback");
            step(nearX,0,32);Check(IsVisible,"fullscreen edge allowed by default");
            step(nearX,18,70);Check(IsVisible,"stationary in full screen Dock stays open");
            step(Width/2,200,45);Check(!IsVisible,"full screen hides Dock on leave even when normally permanent");
            fullscreen=false;
            step(Width/2,200,35);Check(IsVisible,"exiting full screen restores a permanent Dock");
            p.Hide=true;clearBelow=false;
            visibleByKey=true;selected=0;anchor=CursorPoint();
            int start=selected;
            var source=HwndSource.FromHwnd(hwnd);
            Action<Key> send=delegate(Key k){OnKey(this,new KeyEventArgs(Keyboard.PrimaryDevice,source,123,k){RoutedEvent=Keyboard.PreviewKeyDownEvent});};
            send(Key.Right);
            Check(visibleByKey&&selected==(start+1)%catalog.Items.Count,"keyboard next");
            send(Key.Left);Check(selected==start,"keyboard previous");
            previous=IntPtr.Zero;
            send(Key.Escape);Check(!visibleByKey&&selected==-1,"escape");
            step(Width/2,270,55);
            step(Width/2,.5,30);
            for(int k=0;k<catalog.Items.Count;k++){
                for(int t=0;t<40;t++)shelf.Step(now,16.67,true,0,-1,false);
                double x=shelf.Center(k);
                step(x,25,55);
                Check(shelf.Selected==k,"stationary target "+k);
            }
            var pos=shelf.StatusRect;double arrow=StatusArea.TrayCenter(pos);
            step(arrow,25,60);
            Check(Math.Abs(arrow-StatusArea.TrayCenter(shelf.StatusRect))<.02,"stable status controls");
            int token=HoldForPanel();
            checkAt=9999999;startOpen=shelf.Compact=true;shelf.Reset(Width);
            step(arrow,25,45);
            Check(shelf.StatusAt(new Point(arrow,24))==0&&shelf.StatusAt(new Point(pos.Right-20,24))==2&&
                Math.Abs(arrow-StatusArea.TrayCenter(shelf.StatusRect))<.02,"tray and clock stay aligned");
            HoldForPanel();
            Check(panelRequest!=token&&SystemPanelVisible(IntPtr.Zero,Now+120),"panel switch invalidates late request");
            CancelPanelRequest();checkAt=9999999;startOpen=shelf.Compact=false;shelf.HoldStatus(false);shelf.Reset(Width);
            step(Width/2,300,60);desktop=true;step(Width/2,280,70);
            Check(AtBin(new Point(shelf.Center(bin),25))&&!AtBin(new Point(StatusArea.TrayCenter(shelf.StatusRect),25))&&!AtBin(new Point(shelf.Center(bin-1),25)),"drag/drop routing");
            TestSectionDrag();
            int item=2; p.Previews=true;
            catalog.Items[item].Windows=new List<TaskItem>{new TaskItem{Title="Test",Handle=IntPtr.Zero}};
            var cx=shelf.Center(item);
            step(cx,30,80);
            Check(picker!=null&&previewIndex==item,"single window hover preview");
            Check(Math.Abs(baseY-picker.Top-picker.Height-shelf.PreviewOffset)<1,
                "picker is anchored to the fitted Dock height");
            step(cx,30,300);
            Check(IsVisible&&picker!=null,"stationary preview held");
            step(shelf.Center(item+1),30,1);
            Check(picker==null,"release preview on lateral movement without delay");
            // A left-hand icon can open a wide picker clamped to the screen.
            // Travel to its far card slowly enough to outlast a simple timeout.
            step(Width/2,300,45);
            catalog.Items[item].Windows=Enumerable.Range(1,3)
                .Select(number=>new TaskItem{Title="百度网盘",Name="百度网盘",Handle=IntPtr.Zero}).ToList();
            cx=shelf.Center(item);
            step(cx,30,80);
            var group=picker;
            Check(group!=null&&previewIndex==item&&CountCloseButtons(group)==3,
                "multi-window picker opens from the same icon");
            Check(Enumerable.Range(0,3).All(slot=>group.MatchesCaption(slot,"百度网盘")),
                "three same-name previews use Windows labels without prefixes or suffixes");
            desktop=false;
            wheel=0;
            Message(hwnd,0x20A,new IntPtr(65536),IntPtr.Zero,ref handled);
            Check(picker==group,"sub-threshold touchpad motion keeps the picker");
            wheel=0;
            double farX=group.Left+group.Width-36, gapY=baseY-group.Top-group.Height-1;
            for(int frame=1;frame<=60;frame++){
                double t=frame/60.0;
                step(cx+(farX-cx)*t,30+(gapY-30)*t,1);
            }
            Check(IsVisible&&picker==group&&previewIndex==item,"slow diagonal crossing over adjacent icons keeps the original picker");
            step(farX,gapY,60);
            Check(IsVisible&&picker==group,"a pause under the far thumbnail keeps both surfaces visible");
            step(farX,gapY+group.Height/2,90);
            Check(IsVisible&&picker==group,"hovering the far thumbnail keeps the picker and Dock alive");
            step(farX,baseY-group.Top+30,8);
            Check(picker==group,"brief overshoot above the thumbnail row is tolerated");
            step(farX,baseY-group.Top+30,30);
            Check(picker==null,"leaving the preview and Dock dismisses the picker after the grace period");
            desktop=true;
            step(Width/2,300,45);
            cx=shelf.Center(item);
            step(cx,30,80);
            Check(picker!=null&&previewIndex==item,"reopen the group for a lateral sweep");
            step(shelf.Center(item+1),33,1);
            Check(picker==null&&dwellIndex==item+1,"three DIPs of upward drift do not delay a lateral sweep");

            step(Width/2,300,45);
            cx=shelf.Center(item);
            step(cx,Math.Min(70,shelf.HitHeight-3),80);
            group=picker;
            Check(group!=null&&previewIndex==item,"preview opens high on the source icon");
            double downX=cx+5;
            step(downX,20,15);
            Check(picker==group&&previewOrigin.X==cx,"moving down within the source icon keeps magnification anchored");
            farX=group.Left+group.Width-36;
            gapY=baseY-group.Top-group.Height-1;
            for(int frame=1;frame<=60;frame++){
                double t=frame/60.0;
                step(downX+(farX-downX)*t,20+(gapY-20)*t,frame==30?14:1);
            }
            step(farX,gapY+group.Height/2,30);
            Check(picker==group&&previewIndex==item,"a lower starting point and mid-route pause still reach the far thumbnail");
            step(Width/2,300,45);
            p.Previews=false;p.Wheel=false;selected=-1;handled=false;
            Message(hwnd,0x20A,new IntPtr(-120*65536),IntPtr.Zero,ref handled);
            Check(!handled&&selected==-1,"wheel disabled");
            p.ShowStart=false;catalog.Rebuild();shelf.Reset(Width);
            Check(catalog.SameSection(1,0)&&catalog.Items[0].Fixed,"reorder when Start is hidden");
            Check(!LocalPaths.IsLocal(@"\\offline.invalid\a\test")&&!LocalPaths.IsLocal("https://example.org")&&LocalPaths.Available(Environment.SystemDirectory),"offline paths");
            TestWindowPeek();
            TestClose();
            var config=Panel.Create(p,delegate{},delegate{},true);
            config.Measure(new Size(842,672));config.Arrange(new Rect(0,0,842,672));config.UpdateLayout();
            var txt=(TextBlock)config.FindName("Keys");
            Check(txt.Text.Contains("空格")&&txt.ActualWidth<=426,"settings content");
            var xml=new System.Xml.Serialization.XmlSerializer(typeof(Preferences));
            using(var stream=new System.IO.MemoryStream()){
                xml.Serialize(stream,p);stream.Position=0;
                Check(((Preferences)xml.Deserialize(stream)).Pins.Count==p.Pins.Count,"preferences round trip");
            }
        }
    }
}
