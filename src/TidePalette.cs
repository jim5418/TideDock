using System;
using System.Windows;
using System.Windows.Media;

namespace TideDock {
    internal static class TidePalette {
        // Retain preset indices in saved styles. A separate range represents
        // custom RGB values, including black and colors identical to presets.
        const int CustomBase=0x1000000;
        static readonly int[] Primary={0x1976FF,0x9256ED,0x00A698,0xF05276,0xE98A18,0xDF65A5,0x6659EC,0x168EC1,0xF36840,0x15B7AB,0x000000,0xFFFFFF};
        static readonly int[] Secondary={0x00D6E7,0xFF88B0,0x71E48B,0xFFBD64,0xFE7476,0xAB89FF,0x9AB5FF,0x94DCF8,0xFFC35A,0x4283EB,0x666666,0xAAAAAA};
        static readonly string[] Names={"海蓝","紫罗兰","青绿","珊瑚","琥珀","樱粉","鸢尾","湖蓝","橘红","碧波","纯黑","纯白"};
        static readonly string[] EnglishNames={"Ocean blue","Violet","Teal","Coral","Amber","Blossom pink","Iris","Lake blue","Red-orange","Turquoise","Pure black","Pure white"};
        public static int Count {get{return Primary.Length;}}
        internal static bool IsCustom(int i){return i>=CustomBase&&i<2*CustomBase;}
        public static bool IsValid(int i){return (i>=0&&i<Count)||IsCustom(i);}
        internal static int Custom(Color c){return CustomBase+(c.R<<16)+(c.G<<8)+c.B;}
        static Color Rgb(int v){
            return Color.FromRgb((byte)(v>>16),(byte)((v>>8)&255),(byte)(v&255));
        }
        public static Color Accent(int i){
            return Rgb(IsCustom(i)?i-CustomBase:Primary[i>=0&&i<Count?i:0]);
        }
        public static Color Pair(int i){
            if(!IsCustom(i))return Rgb(Secondary[i>=0&&i<Count?i:0]);
            // Tint dark colors toward white and shade light colors toward black.
            // A neutral input always produces a neutral companion.
            var c=Accent(i);
            return ShellColors.LightInk(c)
                ?Color.FromRgb((byte)(102+c.R*3/5),(byte)(102+c.G*3/5),(byte)(102+c.B*3/5))
                :Color.FromRgb((byte)(c.R*2/3),(byte)(c.G*2/3),(byte)(c.B*2/3));
        }
        public static string Name(int i){
            if(IsCustom(i))return Ui.T("自定义","Custom")+" "+ShellColors.Hex(Accent(i));
            return (Ui.English?EnglishNames:Names)[i>=0&&i<Count?i:0];
        }
        public static SolidColorBrush Ink(Color c){
            var b=new SolidColorBrush(c);b.Freeze();return b;
        }
        public static void Apply(Window w,int i){
            if(w.Resources.Contains("PaletteIndex")&&(int)w.Resources["PaletteIndex"]==i)return;
            w.Resources["PaletteIndex"]=i;
            Color color=Accent(i);
            // Controls with white lettering use a deeper tone of the chosen accent.
            Color text=color;
            while(!ShellColors.LightInk(text))
                text=Color.FromRgb((byte)(text.R*.92),(byte)(text.G*.92),(byte)(text.B*.92));
            text=Color.FromRgb((byte)(text.R*.92),(byte)(text.G*.92),(byte)(text.B*.92));
            var accent=Ink(text);
            w.Resources["Blue"]=accent;
            // Keep selected controls and the sidebar distinct on white panels.
            if(Math.Min(color.R,Math.Min(color.G,color.B))>210)color=text;
            w.Resources["Soft"]=Ink(Color.FromRgb((byte)(229+color.R/10),(byte)(229+color.G/10),(byte)(229+color.B/10)));
            var side=new LinearGradientBrush{EndPoint=new Point(.65,1)};
            side.GradientStops.Add(new GradientStop(Color.FromArgb(37,color.R,color.G,color.B),0));
            side.GradientStops.Add(new GradientStop(Color.FromArgb(10,color.R,color.G,color.B),.64));
            side.GradientStops.Add(new GradientStop(Color.FromArgb(24,color.R,color.G,color.B),1));
            side.Freeze();
            w.Resources["SideTint"]=side;
        }
    }

    // Only the fields changed by a theme are backed up. A null menu color means
    // the user opted out of recoloring the bar, including when undoing.
    public sealed class ThemeChoice {
        public string DockColor, MenuColor;
        public int DockStyle, Accent, ClickEffect;
        public bool HoverGlow, LineIndicators;
        public ThemeChoice(){}
        internal ThemeChoice(Preferences pref,bool includeMenu){
            DockColor=pref.DockColor;
            MenuColor=includeMenu?pref.MenuColor:null;
            DockStyle=pref.DockStyle;Accent=pref.Accent;ClickEffect=pref.ClickEffect;
            HoverGlow=pref.HoverGlow;LineIndicators=pref.LineIndicators;
        }
        internal ThemeChoice(string dock,string menu,int style,int accent,int click,bool glow,bool lines){
            DockColor=dock;MenuColor=menu;DockStyle=style;Accent=accent;
            ClickEffect=click;HoverGlow=glow;LineIndicators=lines;
        }
        internal void Apply(Preferences pref,bool includeMenu){
            pref.DockColor=DockColor;
            if(includeMenu&&MenuColor!=null)pref.MenuColor=MenuColor;
            pref.DockStyle=DockStyle;pref.Accent=Accent;pref.ClickEffect=ClickEffect;
            pref.HoverGlow=HoverGlow;pref.LineIndicators=LineIndicators;
            pref.CopyStyle(pref);
        }
        internal bool Matches(Preferences pref,bool includeMenu){
            return pref.DockColor==DockColor&&(!includeMenu||pref.MenuColor==MenuColor)&&
                DockStyle==pref.DockStyle&&Accent==pref.Accent&&ClickEffect==pref.ClickEffect&&
                HoverGlow==pref.HoverGlow&&LineIndicators==pref.LineIndicators;
        }
    }

    internal static class TideThemes {
        static readonly string[] ZhNames={"晴海","暮樱","薄荷湾","流萤","橘子洲","极夜"};
        static readonly string[] EnNames={"Sunny sea","Cherry dusk","Mint bay","Fireflies","Orange isle","Polar night"};
        static readonly string[] ZhStyles={"经典玻璃","分段胶囊","极光渐变","悬浮图标"};
        static readonly string[] EnStyles={"Classic glass","Segmented capsules","Aurora gradient","Floating icons"};
        static readonly string[] ZhClicks={"轻弹","涟漪","无动效","星芒","流星"};
        static readonly string[] EnClicks={"Bounce","Ripple","None","Sparkle","Comet"};
        internal static string[] Names {get{return Ui.English?EnNames:ZhNames;}}
        internal static string[] Styles {get{return Ui.English?EnStyles:ZhStyles;}}
        internal static string[] Clicks {get{return Ui.English?EnClicks:ZhClicks;}}
        internal static readonly ThemeChoice[] All={
            new ThemeChoice("#C4E7FF","#E9F5FF",StyleOptions.Classic,0,StyleOptions.Ripple,false,true),
            new ThemeChoice("#FFCDE3","#FFF0F5",StyleOptions.Aurora,5,StyleOptions.Sparkle,true,false),
            new ThemeChoice("#A7E6DC","#E3F8F1",StyleOptions.Islands,2,StyleOptions.Spring,true,true),
            new ThemeChoice("#352958","#252241",StyleOptions.Aurora,6,StyleOptions.Sparkle,true,true),
            new ThemeChoice("#FFD1A0","#FFF0DF",StyleOptions.Islands,8,StyleOptions.Ripple,true,false),
            new ThemeChoice("#102C3E","#10232F",StyleOptions.Classic,9,StyleOptions.Still,false,true)
        };
        internal static int Match(Preferences p,bool menu){
            return Array.FindIndex(All,t=>t.Matches(p,menu));
        }
    }
}
