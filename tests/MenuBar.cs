using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TideDock {
    internal sealed partial class DockWindow {
        static void TestMenuBar(){
            var pref=SamplePreferences();
            pref.MenuBar=true;
            var order=new WindowOrder();
            var icons=new Catalog(pref);
            var m=new MenuBarWindow(pref,order,icons);
            try{
                var grid=m.bar;
                Func<string,MenuItem> heading=id=>(MenuItem)grid.FindName(id+"Menu");
                var packaged=new TaskItem{Key="chatgpt",Name="ChatGPT",Title="A conversation title",
                    Path=@"shell:AppsFolder\OpenAI.Codex_2p2nqsd0c76g0!App",Handle=(IntPtr)8,ProcessId=80};
                var glyph=(Image)grid.FindName("ApplicationIcon");
                var ink=(Border)grid.FindName("IconInk");
                var wave=(Viewbox)grid.FindName("WaveMark");
                var systemMenu=heading("System");
                var settingsCommand=systemMenu.Items[0];
                var packageImage=BitmapSource.Create(2,1,96,96,PixelFormats.Pbgra32,null,new byte[]{0,0,0,0,0,0,0,255},8);
                var browserImage=BitmapSource.Create(2,1,96,96,PixelFormats.Pbgra32,null,new byte[]{0,0,0,0,255,56,44,255},8);
                icons.RememberIcon(packaged.Path,packageImage);
                Check(glyph.Source==null&&wave.Visibility==Visibility.Visible,"desktop starts with TideDock wave");
                m.SetContext(packaged,packaged.Name,new List<TaskItem>{packaged});
                Check(glyph.Source==packageImage&&wave.Visibility==Visibility.Collapsed&&!pref.MenuFollowApp,
                    "the packaged app icon replaces the wave even with color matching off");
                m.PaintMenu(Colors.Black);
                Check(ink.Visibility==Visibility.Visible&&((ImageBrush)ink.OpacityMask).ImageSource==packageImage&&
                    ink.Background==grid.Resources["Ink"]&&((SolidColorBrush)ink.Background).Color==Colors.White,
                    "a black mark with transparency keeps its shape and uses light ink on a dark bar");
                m.PaintMenu(Colors.White);
                Check(((SolidColorBrush)ink.Background).Color.R<40,"a color change re-inks the same mark without switching apps");
                pref.MenuAppIcon=false;m.ApplyPreferences();
                Check(glyph.Source==null&&wave.Visibility==Visibility.Visible,"disabling app icons immediately restores the wave");
                pref.MenuAppIcon=true;m.ApplyPreferences();
                Check(glyph.Source==packageImage,"reenabling app icons does not need a focus switch");
                var appName=(TextBlock)grid.FindName("ApplicationName");
                Func<string> onlyWindow=()=>((TextBlock)((MenuItem)heading("Windows").Items[5]).Header).Text;
                Check(appName.Text=="ChatGPT"&&heading("Active").FontWeight==FontWeights.Normal&&
                    appName.FontWeight==FontWeights.Normal&&onlyWindow()==packaged.Name,
                    "a packaged app uses its regular-weight label without exposing a chat title");
                packaged.Title="ChatGPT";
                m.SetContext(packaged,packaged.Name,new List<TaskItem>{packaged});
                Check(heading("Active").Items.Count==4&&heading("Active").Items.Cast<MenuItem>()
                    .All(item=>!(item.Header is TextBlock)||((TextBlock)item.Header).Text!="ChatGPT"),
                    "single-window app menu has actions instead of a redundant checked app name");
                var classic=new TaskItem{Key="sample editor",Name="Sample Editor",Title="First conversation",
                    Path=@"C:\Apps\Sample Editor.exe",Handle=(IntPtr)9,ProcessId=81};
                var running=new Entry(new Pin(classic.Name,classic.Path,classic.Key),1,false);
                running.Windows.Add(classic);
                Check(WindowMenuLabel(running,classic)==classic.Name,
                    "Dock context menu does not expose a lone chat or document title");
                Check(Ui.ShortLabel("应用\U0001F30A名称",4)=="应用\U0001F30A…"&&Ui.ShortLabel("e\u0301dit",3)=="e\u0301d…"&&
                    Ui.ShortLabel("A\U0001F30AB",3)=="A\U0001F30AB",
                    "native popup and hover labels keep surrogate pairs and combining accents intact");
                m.SetContext(classic,classic.Name,new List<TaskItem>{classic});
                Check(appName.Text=="Sample Editor"&&onlyWindow()==classic.Name&&running.DisplayName==classic.Name,
                    "matching executable and product names never promote a caption to a menu or Dock label");
                var singleCommand=heading("Active").Items[0];
                var singleEntry=heading("Windows").Items[5];
                var updated=new TaskItem{Key=classic.Key,Name=classic.Name,Title="Second conversation",
                    Path=classic.Path,Handle=classic.Handle,ProcessId=classic.ProcessId};
                m.SetContext(updated,updated.Name,new List<TaskItem>{updated});
                Check(appName.Text==classic.Name&&onlyWindow()==classic.Name,
                    "switching conversations in one classic window leaves the app name alone");
                Check(singleCommand==heading("Active").Items[0]&&singleEntry==heading("Windows").Items[5],
                    "caption-only changes in a single-window app do not rebuild the WPF menus");
                running.Windows.Add(updated);
                Check(WindowMenuLabel(running,updated)==updated.Title&&WindowMenuLabel(running,classic)==classic.Title,
                    "Dock context menu retains titles for switching between multiple windows");
                updated.Title=classic.Title;
                Check(running.DisplayName==classic.Name,"two identical captions cannot override the executable name");
                var anonymous=new TaskItem{Key="editor",Name=" ",Title="Private draft",Handle=(IntPtr)10,ProcessId=82};
                m.SetContext(anonymous,anonymous.Name,new List<TaskItem>{anonymous});
                Check(appName.Text=="editor"&&onlyWindow()=="editor","missing metadata falls back to the process name");
                updated.Name=new string('a',120);
                m.SetContext(updated,updated.Name,new List<TaskItem>{updated});
                Check(appName.Text==updated.Name&&appName.TextTrimming==TextTrimming.CharacterEllipsis&&
                    appName.TextWrapping==TextWrapping.NoWrap&&appName.MaxWidth<=178,
                    "long app names stay in one bounded line without switching to a shorter caption");
                var fake=new TaskItem{Name="Google Chrome",Title="TideDock",Key="chrome",Handle=(IntPtr)11,ProcessId=152};
                var second=new TaskItem{Name="Google Chrome",Key="chrome",Title="Second",Handle=(IntPtr)12,ProcessId=152};
                fake.Path=second.Path=@"C:\Apps\Chrome.exe";
                var list=new List<TaskItem>{second,fake};
                order.Observe(list);
                m.SetContext(fake,fake.Name,list);
                Check(glyph.Source==null&&wave.Visibility==Visibility.Visible,"a missing icon never leaves the previous app visible");
                icons.RememberIcon(fake.Path.ToLowerInvariant(),browserImage);
                m.SetContext(fake,fake.Name,list);
                Check(glyph.Source==browserImage&&systemMenu.Items[0]==settingsCommand,
                    "a late Dock icon updates an unchanged menu without replacing its settings command");
                Check(glyph.Visibility==Visibility.Visible&&ink.Visibility==Visibility.Collapsed&&ink.OpacityMask==null,
                    "a color icon retains its original pixels after a single-color mark");
                Check(heading("Active").Items.Count==4&&heading("File").Items.Count>=3&&
                      heading("Edit").Items.Count>=5,"browser menu has both windows and supported commands");
                Func<int,string> label=i=>((TextBlock)((MenuItem)heading("Active").Items[i]).Header).Text;
                Check(label(0)=="TideDock"&&label(1)=="Second","application menu lists newer window last");
                Check(new[]{heading("Active"),heading("Windows")}.All(h=>h.Items.Cast<MenuItem>()
                    .All(item=>!(item.Header is TextBlock)||((TextBlock)item.Header).FontWeight==FontWeights.Normal)),
                    "active and inactive window rows use the same regular text weight");
                Check(new[]{heading("Active"),heading("Windows")}.All(h=>h.Items.Cast<MenuItem>()
                    .All(item=>(string)item.Tag!="\uE73E")),"window titles have no checkmark in either menu");
                list=new List<TaskItem>{fake,second};
                order.Observe(list);m.SetContext(second,second.Name,list);
                Check(glyph.Source==browserImage&&wave.Visibility==Visibility.Collapsed,
                    "different windows of the same browser share the app icon");
                var other=new TaskItem{Name="Other",Title="Other",Key=fake.Key,Path=@"C:\Other\chrome.exe",Handle=(IntPtr)15,ProcessId=153};
                m.SetContext(other,other.Name,new List<TaskItem>{other});
                Check(glyph.Source==null,"matching executable basenames alone cannot supply an icon");
                other.Title="Unrelated chat";
                m.SetContext(fake,fake.Name,new List<TaskItem>{fake,other});
                Check(heading("Active").Items.Count==4&&heading("Windows").Items.Cast<MenuItem>()
                    .Where(i=>i.Header is TextBlock).Select(i=>((TextBlock)i.Header).Text)
                    .Skip(3).OrderBy(s=>s).SequenceEqual(new[]{fake.Name,other.Name}.OrderBy(s=>s)),
                    "two programs named chrome.exe in separate directories each show their app name");
                other=new TaskItem{Name=fake.Name,Key=fake.Key,Title="One more tab",Path=fake.Path.ToUpperInvariant(),
                    Handle=other.Handle,ProcessId=other.ProcessId};
                m.SetContext(fake,fake.Name,new List<TaskItem>{fake,other});
                Check(new[]{label(0),label(1)}.Contains(other.Title),"one installation across processes lists both native titles");
                var renamed=new TaskItem{Name=other.Name,Key=other.Key,Title="Updated tab",Path=other.Path,
                    ProcessId=other.ProcessId,Handle=other.Handle};
                m.SetContext(fake,fake.Name,new List<TaskItem>{fake,renamed});
                Check(new[]{label(0),label(1)}.Contains(renamed.Title),"a new caption in a multiple-window app still updates");
                var dialog=(IntPtr)70;
                var intermediate=(IntPtr)69;
                Func<IntPtr,uint,IntPtr> chain=(window,pid)=>window==dialog?intermediate:window==intermediate?fake.Handle:IntPtr.Zero;
                var found=MenuBarWindow.FindDialogOwner(dialog,fake.ProcessId,list,chain);
                Check(found==fake&&MenuBarWindow.FindDialogOwner(dialog,999,list,chain)==null&&
                    MenuBarWindow.FindDialogOwner(dialog,fake.ProcessId,list,(window,pid)=>IntPtr.Zero)==null&&
                    MenuBarWindow.FindDialogOwner(dialog,fake.ProcessId,list,(window,pid)=>intermediate)==null,
                    "nested dialog ownership must reach a listed same-process window without loops or breaks");
                m.SetContext(null,"Windows",list,found);
                Check(appName.Text==fake.Name&&glyph.Source==browserImage&&heading("File").Items.Count==0&&
                    heading("Edit").Items.Count==0&&heading("Active").Items.Count==1&&
                    label(0)==Ui.T("返回对话框","Return to Dialog"),
                    "an owned dialog borrows the app name and icon but no close, save or edit commands");
                m.ApplyPreferences();
                Check(glyph.Source==browserImage&&heading("File").Visibility==Visibility.Collapsed,
                    "changing menu preferences in a dialog preserves its owner icon");
                m.SetContext(second,second.Name,list);
                Check(heading("File").Items.Count>0&&heading("Edit").Items.Count>0,
                    "returning to the main window restores regular commands");
                Check(label(0)=="TideDock"&&label(1)=="Second","application menu order survives focus switches");
                foreach(double width in new[]{1440,960,768,640,540,440,360}){
                    m.Width=width;m.ApplyPreferences();
                    grid.Measure(new Size(width,pref.MenuHeight));grid.Arrange(new Rect(0,0,width,pref.MenuHeight));grid.UpdateLayout();
                    var heads=(Menu)grid.FindName("Headings");
                    double end=heads.TranslatePoint(new Point(heads.ActualWidth,0),grid).X;
                    double right=m.signals.TranslatePoint(new Point(),grid).X;
                    Check(end<=right&&heading("System").ActualWidth>20&&m.signals.ActualWidth>0,
                        "menu groups fit without overlapping at "+width);
                    var bmp=new RenderTargetBitmap((int)width,(int)pref.MenuHeight,96,96,PixelFormats.Pbgra32);
                    bmp.Render(grid);
                }
                m.Width=1440;m.ApplyPreferences();
                m.SetContext(null,"桌面",list);
                Check(glyph.Source==null&&wave.Visibility==Visibility.Visible&&systemMenu.Items[0]==settingsCommand,
                    "returning to the desktop keeps the original icon menu and clears the app icon");
                Check(heading("File").Visibility==Visibility.Collapsed&&heading("Edit").Visibility==Visibility.Collapsed&&
                    heading("Windows").Items.Count==4,"desktop menu hides inapp shortcuts, retains window list");
                Check(m.signals.Hit(new Point(15,pref.MenuHeight/2))==MenuSignals.Search,"search has its own hit area");
                var scene=new Catalog(pref);
                scene.Rebuild(SampleWindows());
                var view=new Shelf(scene);
                view.Reset(1440);
                double noStatus=view.BaseWidth;
                pref.MenuBar=false;
                view.Reset(1440);
                Check(view.BaseWidth>noStatus&&view.StatusRect.Width>0,"restoring the status area expands dock");
                pref.MenuBar=true;
                view.Reset(1440);
                Check(view.BaseWidth==noStatus&&view.StatusRect.IsEmpty&&!view.InStatusColumn(700),
                    "menu position frees all status space and hit targets in the dock");
                pref.MenuFollowApp=true;pref.MenuColor="#212634";pref.DockColor="#352958";
                pref.MenuHeight=18;pref.MenuOpacity=63;m.ApplyPreferences();
                string initial=Snapshot(pref);
                Func<string,Color> read=id=>((SolidColorBrush)grid.Resources[id]).Color;
                var dark=Color.FromRgb(24,51,96);
                m.PaintMenu(dark);
                var shadow=(System.Windows.Media.Effects.DropShadowEffect)grid.Resources["MenuShadow"];
                Check(m.signals.Dark&&read("Ink")==Colors.White&&read("Surface")==Color.FromArgb(161,24,51,96)&&
                    shadow.Color.B>shadow.Color.R&&grid.Resources["MenuEdge"]==Brushes.Transparent,
                    "a dark application matches the bar, icons and tinted popup shadow with custom opacity");
                m.PaintMenu(Colors.Ivory);
                var lighter=grid.Resources["Surface"];
                Check(!m.signals.Dark&&read("Ink").R<40&&read("Surface").B==Colors.Ivory.B&&
                    ((System.Windows.Media.Effects.DropShadowEffect)grid.Resources["MenuShadow"]).Color!=shadow.Color,
                    "switching to a bright app updates the clock, glyphs and shadow");
                m.PaintMenu(Colors.Ivory);
                Check(grid.Resources["Surface"]==lighter&&m.Height==18&&initial==Snapshot(pref),
                    "matching a stable color does not allocate a new surface, resize or overwrite preferences");
                m.PaintMenu(null);
                Check(m.signals.Dark&&read("Surface").R==33&&grid.Resources["MenuEdge"]==Brushes.Transparent,
                    "an unavailable title color restores the base color and shadow");
                m.PaintMenu(null,false,true,Colors.White);
                Check(read("Surface").A==0&&!m.signals.Dark&&read("Ink").R<40&&
                    ((SolidColorBrush)m.signals.HitFill).Color.A!=0,
                    "white wallpaper gives the desktop a transparent plate, dark labels and clickable controls");
                m.PaintMenu(null,false,true,dark);
                Check(read("Surface").A==0&&m.signals.Dark&&read("Ink")==Colors.White,
                    "dark wallpaper keeps labels visible at zero opacity");
                var area=new Size(1440,pref.MenuHeight);
                grid.Measure(area);grid.Arrange(new Rect(area));grid.UpdateLayout();
                var scale=VisualTreeHelper.GetDpi(grid).DpiScaleX;
                int w=(int)Math.Round(area.Width*scale);
                var clear=new RenderTargetBitmap(w,(int)Math.Round(area.Height*scale),96*scale,96*scale,PixelFormats.Pbgra32);
                clear.Render(grid);
                var row=new byte[w*4];
                clear.CopyPixels(new Int32Rect(0,(int)(2*scale),w,1),row,w*4,0);
                Check(row[(w/2)*4+3]==0&&row[(int)(10*scale)*4+3]>0&&row[(w-(int)(15*scale))*4+3]>0,
                    "desktop center renders fully clear while heading and status padding remain hit targets");
                pref.MenuDesktopOpacity=40;m.ApplyPreferences();
                Check(read("Surface").A==102&&pref.MenuOpacity==63,
                    "desktop opacity refreshes without changing window opacity");
                m.PaintMenu(Colors.Ivory);
                Check(read("Surface").A==161&&read("Surface").R==255,
                    "switching back to a window restores regular opacity and color");
                m.PaintMenu(Colors.White);pref.MenuFollowApp=false;m.ApplyPreferences();
                Check(read("Surface").B==52&&m.signals.Dark,"turning off app matching restores the original bar immediately");
                pref.MenuDivider=true;m.ApplyPreferences();
                Check(read("MenuEdge").A>0&&read("MenuEdge").A<40&&read("Surface").B==52,
                    "bottom divider can be enabled on the base color independently of matching");
                pref.MenuFollowApp=true;m.ApplyPreferences();m.PaintMenu(Colors.White);
                var line=(Border)grid.FindName("BottomDivider");
                Check(read("MenuEdge").A>0&&read("MenuEdge").R<128&&
                    !line.IsHitTestVisible&&Math.Abs(line.Height*VisualTreeHelper.GetDpi(grid).DpiScaleY-1)<.01,
                    "light application divider is one physical pixel and passes through input");
                pref.MenuDivider=false;m.ApplyPreferences();
                Check(grid.Resources["MenuEdge"]==Brushes.Transparent&&read("Surface").R==255&&m.Height==18&&
                    ((System.Windows.Media.Effects.DropShadowEffect)grid.Resources["MenuShadow"]).Opacity>0,
                    "removing the divider preserves the matched color, bar dimensions and popup shadow");
                pref.MenuOpacity=100;
                foreach(var background in new[]{Colors.White,dark})
                foreach(bool showLine in new[]{false,true}){
                    pref.MenuDivider=showLine;
                    m.ApplyPreferences();m.PaintMenu(background);
                    var size=new Size(1440,pref.MenuHeight);
                    grid.Measure(size);grid.Arrange(new Rect(size));grid.UpdateLayout();
                    var dpi=VisualTreeHelper.GetDpi(grid);
                    int wide=(int)Math.Round(size.Width*dpi.DpiScaleX);
                    int high=(int)Math.Round(size.Height*dpi.DpiScaleY);
                    var pixels=new RenderTargetBitmap(wide,high,dpi.PixelsPerInchX,dpi.PixelsPerInchY,PixelFormats.Pbgra32);
                    pixels.Render(grid);
                    var column=new int[high];
                    pixels.CopyPixels(new Int32Rect(wide/2,0,1,high),column,4,0);
                    Check(column.Take(high-1).All(pixel=>pixel==column[0])&&
                        (column[high-1]!=column[0])==showLine,
                        "rendered bar has "+(showLine?"one physical edge pixel":"no edge residue")+" on "+background);
                }
            }finally{m.Detach();}
        }
    }
}
