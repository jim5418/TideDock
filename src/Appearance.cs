using System;
using System.Globalization;
using System.Windows.Media;
using System.Xml.Serialization;
using Microsoft.Win32;

namespace TideDock {
    // Cache the shell theme. The window message hook refreshes this on theme
    // changes, so neither the drawing loop nor the status timer touches registry.
    internal static class ShellColors {
        static bool dark=ReadDark();
        public static bool Dark {get{return dark;}}
        static bool ReadDark(){
            try{
                using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")){
                    if(key!=null)return Convert.ToInt32(key.GetValue("SystemUsesLightTheme")??
                        key.GetValue("AppsUseLightTheme")??1,CultureInfo.InvariantCulture)==0;
                }
            }catch(Exception){ }
            return false;
        }
        public static bool Refresh(){
            bool next=ReadDark();
            if(next==dark)return false;
            dark=next;return true;
        }
        public static Color Default(bool menu,bool night){
            if(menu)return night?Color.FromRgb(32,35,41):Color.FromRgb(249,250,252);
            return night?Color.FromRgb(33,38,52):Color.FromRgb(241,246,251);
        }
        public static bool Parse(string input,out Color result){
            result=default(Color);
            string s=(input??"").Trim();
            if(s.StartsWith("#",StringComparison.Ordinal))s=s.Substring(1);
            uint v;
            if(s.Length!=6||!UInt32.TryParse(s,NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out v))return false;
            result=Color.FromRgb((byte)(v>>16),(byte)(v>>8),(byte)v);
            return true;
        }
        public static string Hex(Color c){return String.Format(CultureInfo.InvariantCulture,"#{0:X2}{1:X2}{2:X2}",c.R,c.G,c.B);}
        static double Linear(byte v){
            double x=v/255.0;
            return x<=.04045?x/12.92:Math.Pow((x+.055)/1.055,2.4);
        }
        public static bool LightInk(Color c){
            double l=.2126*Linear(c.R)+.7152*Linear(c.G)+.0722*Linear(c.B);
            return l<.20;
        }
    }

    // A blank value follows Windows. Serialize the choice, never the current
    // system color. Compute foreground contrast only when a custom color changes.
    public partial class Preferences {
        sealed class Surface {
            public string Hex="";
            Color rgb;
            bool lightInk;
            public bool Dark {get{return Hex.Length==0?ShellColors.Dark:lightInk;}}
            public Color ColorFor(bool menu){return Hex.Length==0?ShellColors.Default(menu,ShellColors.Dark):rgb;}
            public void Set(string hex){
                if(hex==Hex)return;
                if(!ShellColors.Parse(hex,out rgb)){Hex="";return;}
                Hex=ShellColors.Hex(rgb);lightInk=ShellColors.LightInk(rgb);
            }
        }
        readonly Surface dockSurface=new Surface(), menuSurface=new Surface();
        public string DockColor {get{return dockSurface.Hex;}set{dockSurface.Set(value);}}
        public string MenuColor {get{return menuSurface.Hex;}set{menuSurface.Set(value);}}
        public bool MenuFollowApp;
        public bool MenuAppIcon=true;
        public bool MenuDivider;
        [XmlIgnore] public Color DockBackground {get{return dockSurface.ColorFor(false);}}
        [XmlIgnore] public Color MenuBackground {get{return menuSurface.ColorFor(true);}}
        [XmlIgnore] public bool MenuDark {get{return menuSurface.Dark;}}
        [XmlIgnore] public bool Dark {get{return dockSurface.Dark;}}
        // In v1.6 the optional dark plate was a Dock setting. Migrate it once.
        [XmlElement("Dark")] public bool LegacyDark {
            get{return false;}
            set{if(value&&DockColor=="")DockColor=ShellColors.Hex(ShellColors.Default(false,true));}
        }
        public bool ShouldSerializeLegacyDark(){return false;}

        public const int DefaultMenuHeight=20, DefaultMenuOpacity=100, DefaultMenuDesktopOpacity=0;
        double height=DefaultMenuHeight,opacity=DefaultMenuOpacity,desktopOpacity=DefaultMenuDesktopOpacity;
        public double MenuHeight {
            get{return height;}
            set{height=value>=18&&value<=34?Math.Round(value):DefaultMenuHeight;}
        }
        public double MenuOpacity {
            get{return opacity;}
            set{opacity=value>=0&&value<=100?Math.Round(value):DefaultMenuOpacity;}
        }
        public double MenuDesktopOpacity {
            get{return desktopOpacity;}
            set{desktopOpacity=value>=0&&value<=100?Math.Round(value):DefaultMenuDesktopOpacity;}
        }
    }
}
