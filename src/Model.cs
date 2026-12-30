using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;
using System.Xml.Serialization;


namespace TideDock {
    public class Pin {
        public string Name, Path, Key;
        public Pin() {}
        public Pin(string name,string file,string key){Name=name;Path=file;Key=key;}
        public static Pin FromPath(string path) {
            string target=path.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)?LocalPaths.ShortcutExe(path):path;
            string key=(target??"").EndsWith(".exe",StringComparison.OrdinalIgnoreCase)
                       ?System.IO.Path.GetFileNameWithoutExtension(target).ToLowerInvariant() : "link:"+path.ToLowerInvariant();
            return new Pin(LocalPaths.Available(path)&&Directory.Exists(path)?new DirectoryInfo(path).Name:System.IO.Path.GetFileNameWithoutExtension(path),path,key);
        }
    }
    // Only visual choices on the Styles page belong to a saved combination.
    public class StyleOptions {
        public const int Classic=0, Islands=1, Aurora=2, Floating=3;
        public const int Spring=0, Ripple=1, Still=2, Sparkle=3, Comet=4;
        public int DockStyle=Classic, Accent=0, ClickEffect=Spring;
        public bool HoverGlow=false, LineIndicators=false, TitlesBelow=false, ActiveMarker=true;
        public void CopyStyle(StyleOptions source){
            DockStyle=source.DockStyle>=0&&source.DockStyle<=Floating?source.DockStyle:Classic;
            Accent=TidePalette.IsValid(source.Accent)?source.Accent:0;
            ClickEffect=source.ClickEffect>=0&&source.ClickEffect<=Comet?source.ClickEffect:Spring;
            HoverGlow=source.HoverGlow;
            LineIndicators=source.LineIndicators;
            TitlesBelow=source.TitlesBelow;
            ActiveMarker=source.ActiveMarker;
        }
        public bool SameStyle(StyleOptions other){
            return other!=null&&DockStyle==other.DockStyle&&Accent==other.Accent&&
                ClickEffect==other.ClickEffect&&HoverGlow==other.HoverGlow&&
                LineIndicators==other.LineIndicators&&TitlesBelow==other.TitlesBelow&&ActiveMarker==other.ActiveMarker;
        }
    }
    public partial class Preferences : StyleOptions {
        public StyleOptions FavoriteStyle;
        public ThemeChoice PreviousTheme;
        static readonly string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TideDock");
        static string file { get {return Path.Combine(folder,"preferences.xml");} }
        public double Size=40,Zoom=1.85,Delay=150;
        public double BarOpacity=42,PreviewDelay=325;
        public bool Wheel=true, ReverseWheel=false, Magnify=true, Previews=true, Labels=true;
        public bool WindowPeek=true;
        public bool Indicators=true, Badges=true, PeekAlerts=true;
        public bool ShowStart=true, ShowDesktop=true, ShowDownloads=true, ShowBin=true;
        public bool ShowTray=true, ShowNetwork=true, ShowVolume=true, ShowBattery=true, ShowTime=true, ShowDate=true;
        public bool StartupPromptSeen=false, MenuBar=false;
        public bool Manage=true, ShowTasks=true, Hide=true, Quiet=false, DesktopRow=true, FreeSpace=true;
        public List<Pin> Pins=new List<Pin>();
        // Only a manual reorder records app keys. No window titles, paths or history.
        public List<string> RunningOrder=new List<string>();
        public bool BinFirst=false;
        static void AddIfFound(List<Pin> list,string name,params string[] paths) {
            foreach(var p in paths) {
                string path=Environment.ExpandEnvironmentVariables(p);
                if(LocalPaths.Available(path)&&File.Exists(path)) {
                    list.Add(new Pin(name,path,Path.GetFileNameWithoutExtension(path).ToLowerInvariant()));return;
                }
            }
        }
        public static Preferences Defaults(){
            var p=new Preferences();
            var l=p.Pins;
            AddIfFound(l,"文件资源管理器",@"%SystemRoot%\explorer.exe");
            AddIfFound(l,"Google Chrome",@"%ProgramFiles%\Google\Chrome\Application\chrome.exe",@"%LocalAppData%\Google\Chrome\Application\chrome.exe");
            AddIfFound(l,"Microsoft Edge",@"%ProgramFiles(x86)%\Microsoft\Edge\Application\msedge.exe",@"%ProgramFiles%\Microsoft\Edge\Application\msedge.exe");
            AddIfFound(l,"微信",@"%ProgramFiles%\Tencent\Weixin\Weixin.exe",@"%ProgramFiles(x86)%\Tencent\WeChat\WeChat.exe");
            AddIfFound(l,"QQ",@"%ProgramFiles%\Tencent\QQNT\QQ.exe",@"%ProgramFiles(x86)%\Tencent\QQNT\QQ.exe",@"%ProgramFiles(x86)%\Tencent\QQ\Bin\QQ.exe");
            if(LocalPaths.Available(Environment.ExpandEnvironmentVariables(@"%LocalAppData%\Packages\OpenAI.Codex_2p2nqsd0c76g0")))
                l.Add(new Pin("ChatGPT",@"shell:AppsFolder\OpenAI.Codex_2p2nqsd0c76g0!App","chatgpt"));
            AddIfFound(l,"Word",@"%ProgramFiles%\Microsoft Office\root\Office16\WINWORD.EXE");
            AddIfFound(l,"Excel",@"%ProgramFiles%\Microsoft Office\root\Office16\EXCEL.EXE");
            AddIfFound(l,"Cursor",@"%LocalAppData%\Programs\cursor\Cursor.exe",@"%ProgramFiles%\cursor\Cursor.exe");
            return p;
        }
        public static Preferences Read(){
            try{
                if(LocalPaths.Available(file))using(var f=File.OpenRead(file)){
                    var p=(Preferences)new XmlSerializer(typeof(Preferences)).Deserialize(f);
                    p.CopyStyle(p);
                    if(p.FavoriteStyle!=null)p.FavoriteStyle.CopyStyle(p.FavoriteStyle);
                    p.Pins.RemoveAll(x=>x==null||string.IsNullOrEmpty(x.Key)||string.IsNullOrEmpty(x.Path)||string.IsNullOrEmpty(x.Name));
                    if(!(p.Size>=32&&p.Size<=64))p.Size=40;
                    if(!(p.Zoom>=1&&p.Zoom<=2.3))p.Zoom=1.85;
                    if(!(p.Delay>=80&&p.Delay<=900))p.Delay=150;
                    if(!(p.BarOpacity>=10&&p.BarOpacity<=95))p.BarOpacity=42;
                    if(!(p.PreviewDelay>=150&&p.PreviewDelay<=1000))p.PreviewDelay=325;
                    return p;
                }
            }catch{}
            return Defaults();
        }
        public void Save(){
            if(!LocalPaths.IsLocal(file)||!LocalPaths.IsLocal(file+".new"))
                throw new IOException(Ui.T("无法在本机安全保存程序坞偏好。","TideDock couldn't save settings safely on this PC."));
            Directory.CreateDirectory(folder);
            using(var f=File.Create(file+".new"))new XmlSerializer(typeof(Preferences)).Serialize(f,this);
            if(File.Exists(file)) File.Replace(file+".new",file,null); else File.Move(file+".new",file);
        }

    }
    internal class Entry {
        public Pin Pin;
        internal bool SettingsPin;
        public string Key { get {return SettingsPin?"#settings":Pin.Key;} }
        public string DisplayName { get {
            if(Fixed||Section!=1||Windows.Count==0)return Pin.Name;
            return RunningName(Windows[0],Windows);
        } }
        // If the executable only supplies a process name, use a shared window
        // caption for display, never for the pin saved to the user's profile.
        internal static string RunningName(TaskItem app,List<TaskItem> windows){
            // Windows may publish a package label that differs from its
            // process key only by case. Do not replace it with a chat title.
            if(!String.IsNullOrWhiteSpace(app.Name)&&LocalPaths.IsShellItem(app.Path))return app.Name;
            if(!String.Equals(app.Name,app.Key,StringComparison.OrdinalIgnoreCase)||
                String.IsNullOrWhiteSpace(app.Title))return app.Name;
            foreach(var w in windows)if(w.Key==app.Key&&w.Title!=app.Title)return app.Name;
            return app.Title;
        }
        public bool Fixed;
        public int Section;
        public BitmapSource Icon;
        public List<TaskItem> Windows=new List<TaskItem>();
        public bool Stack {get {return Key=="#bin"||Key=="#down";}}
        public Entry(Pin pin, int section,bool pinned){Pin=pin;Section=section;Fixed=pinned;}
    }
    internal class Catalog {
        public List<Entry> Items=new List<Entry>();
        public Preferences Pref;
        // Tasks.Scan excludes this process. Include only our settings window,
        // never the Dock, menu bar, popups or other TideDock windows.
        internal TaskItem SettingsWindow;
        readonly Dictionary<string,BitmapSource> images=new Dictionary<string,BitmapSource>(StringComparer.OrdinalIgnoreCase);
        // The menu and Dock share frozen images on the dispatcher. Use the
        // precise executable or package path, not a potentially shared basename.
        internal BitmapSource CachedIcon(string path){
            BitmapSource icon;
            return !String.IsNullOrEmpty(path)&&images.TryGetValue(path,out icon)?icon:null;
        }
        internal void RememberIcon(string path,BitmapSource icon){
            if(icon==null||String.IsNullOrEmpty(path))return;
            if(images.Count>180)images.Clear();
            images[path]=icon;
        }
        List<TaskItem> current=new List<TaskItem>();
        Pin lastShortcut;
        string shortcutTarget;
        bool IsSettingsPin(Pin pin){
            if(SettingsWindow==null||String.IsNullOrEmpty(pin.Path))return false;
            string path=pin.Path;
            if(path.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)){
                if(!String.Equals(pin.Key,Path.GetFileNameWithoutExtension(SettingsWindow.Path),StringComparison.OrdinalIgnoreCase))
                    return false;
                if(lastShortcut!=pin){
                    lastShortcut=pin;
                    shortcutTarget=LocalPaths.ShortcutExe(path);
                }
                path=shortcutTarget;
            }
            return String.Equals(path,SettingsWindow.Path,StringComparison.OrdinalIgnoreCase);
        }
        public Catalog(Preferences pref){Pref=pref;}
        public void Rebuild(List<TaskItem> list=null,int previewIndex=-1) {
            if(list!=null)current=list;
            var live=SettingsWindow==null?current:new List<TaskItem>(current){SettingsWindow};
            // Keep the pointer over the same icon while crossing into a preview.
            // Window lists stay live. The next ordinary scan can move the slots.
            if(previewIndex>=0&&previewIndex<Items.Count&&live.Any(w=>w.Key==Items[previewIndex].Key)){
                var byApp=live.ToLookup(w=>w.Key);
                foreach(var entry in Items)entry.Windows=byApp[entry.Key].ToList();
                return;
            }
            var next=new List<Entry>();
            if(Pref.ShowStart)next.Add(new Entry(new Pin(Ui.T("开始菜单","Start Menu"),"","#start"),0,false));
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(var pin in Pref.Pins) {
                var entry=new Entry(pin,0,true){SettingsPin=IsSettingsPin(pin)};
                if(seen.Add(entry.Key))next.Add(entry);
            }
            if(Pref.ShowTasks||SettingsWindow!=null) {
                var order=Pref.RunningOrder.Concat(Items.Where(x=>x.Section==1).Select(x=>x.Key));
                foreach(var key in order.Concat(live.Select(x=>x.Key))){
                    if(!Pref.ShowTasks&&key!="#settings")continue;
                    if(string.IsNullOrEmpty(key)||!seen.Add(key))continue;
                    var w=live.FirstOrDefault(x=>x.Key==key); if(w==null)continue;
                    next.Add(new Entry(new Pin(string.IsNullOrEmpty(w.Name)?key:w.Name,w.Path??"",key),1,false));
                }
            }
            if(Pref.ShowDownloads)next.Add(new Entry(new Pin(Ui.T("下载","Downloads"),"shell:Downloads","#down"),2,false));
            if(Pref.ShowBin){
                int place=next.Count-(Pref.BinFirst&&Pref.ShowDownloads?1:0);
                next.Insert(place,new Entry(new Pin(Ui.T("回收站","Recycle Bin"),"shell:RecycleBinFolder","#bin"),2,false));
            }
            if(Pref.ShowDesktop)next.Add(new Entry(new Pin(Ui.T("显示桌面","Show Desktop"),"","#desktop"),2,false));
            // Always keep a way back to settings if everything was removed.
            if(next.Count==0)next.Add(new Entry(new Pin(Ui.T("程序坞设置","Dock Settings"),System.Reflection.Assembly.GetExecutingAssembly().Location,"#settings"),0,false));
            foreach(var e in next) {
                e.Windows=live.Where(x=>x.Key==e.Key).ToList();
                if(e.Key=="#start"||e.Key=="#desktop")continue;
                string src=e.Pin.Path;
                string id=string.IsNullOrEmpty(src)?e.Key:src;
                BitmapSource bmp=CachedIcon(id);
                if(bmp==null) {
                    try{
                        bmp=AppIcons.Load(src,e.Windows.Count>0?e.Windows[0].Handle:IntPtr.Zero);
                        RememberIcon(id,bmp);
                    }catch{}
                }
                e.Icon=bmp;
            }
            Items=next;
        }
        public bool SameSection(int from,int to){
            if(from<0||from>=Items.Count||to<0||to>=Items.Count)return false;
            var a=Items[from];var b=Items[to];
            return (a.Fixed&&b.Fixed)||(a.Section==1&&b.Section==1)||(a.Stack&&b.Stack);
        }
        // Both indices denote final visible positions, not gaps. Hidden or closed
        // apps keep their relative place and are never turned into fixed entries.
        public bool MoveWithinSection(int from,int to){
            if(from==to||!SameSection(from,to))return false;
            var source=Items[from];var target=Items[to];
            if(source.Fixed){
                int pos=Pref.Pins.IndexOf(target.Pin);
                if(pos<0||!Pref.Pins.Remove(source.Pin))return false;
                Pref.Pins.Insert(pos,source.Pin);
            }else if(source.Section==1){
                var order=Pref.RunningOrder.Concat(Items.Where(e=>e.Section==1).Select(e=>e.Key))
                    .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                int origin=order.FindIndex(k=>String.Equals(k,source.Key,StringComparison.OrdinalIgnoreCase));
                int pos=order.FindIndex(k=>String.Equals(k,target.Key,StringComparison.OrdinalIgnoreCase));
                if(origin<0||pos<0)return false;
                order.RemoveAt(origin);
                order.Insert(pos,source.Key);
                Pref.RunningOrder=order;
            }else{
                Pref.BinFirst=(from<to?target:source).Key=="#bin";
            }
            Items.RemoveAt(from);
            Items.Insert(to,source);
            return true;
        }
        public void SetPin(Pin pin,int place){
            Pref.Pins.RemoveAll(x=>x.Key==pin.Key);
            if(place>=0)Pref.Pins.Insert(Math.Min(Pref.Pins.Count,place),pin);
            Pref.Save(); Rebuild();
        }
    }
}
