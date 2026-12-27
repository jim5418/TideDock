using System;
using System.IO;
using System.Xml.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;

namespace TideDock {
    internal sealed partial class DockWindow {
        static void TestPersonalization(){
            var p=SamplePreferences();
            p.MenuBar=true;p.MenuHeight=22;p.MenuOpacity=70;p.MenuColor="#203A52";
            p.MenuClick=99;p.MenuHover=-1;p.MenuAccent=12;p.MenuStrength=Double.NaN;
            Check(p.MenuAccent==-1&&p.MenuClick==0&&p.MenuHover==0&&p.MenuStrength==75,
                "invalid menu properties fall back to defaults");
            var a=new Rect(60,0,40,20);var b=new Rect(110,0,72,20);
            var layer=new MenuMotion(p);
            for(int i=0;i<=MenuMotion.Comet;i++){
                p.MenuClick=i;p.MenuHover=i%3;
                layer.Configure();
                layer.Target(a,false,false,0);
                Check(!layer.Advance(190)&&layer.Current==a,"menu hover settles for style "+i);
                layer.Target(b,true,true,200);layer.Advance(250);
                if(p.AnimateMenu)Check(layer.Current.Left>a.Left&&layer.Current.Left<b.Left,"menu moves between adjacent headings "+i);
                Check(!layer.Advance(800)&&layer.Current==b,"menu click stops drawing at rest "+i);
                layer.Target(Rect.Empty,false,false,850);
                Check(!layer.Advance(1000)&&layer.Current.IsEmpty,"menu pointer exit clears highlight "+i);
            }
            p.MenuEffects=false;
            Check(!layer.Target(a,true,false,0)&&!layer.Running&&layer.Current==a,"disabled motion keeps instant hover feedback");
            p.CopyMenuEffects(new Preferences());
            int saves=0,menus=0,languages=0;
            p.Language="zh";Ui.Initialize(p);
            var w=Panel.CreateWithMenu(p,delegate{saves++;},delegate{},true,delegate{menus++;},delegate{languages++;});
            Func<string,RadioButton> option=id=>(RadioButton)w.FindName(id);
            Action<string> press=id=>((Button)w.FindName(id)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Action<string> select=id=>option(id).IsChecked=true;
            try{
                select("NavStyles");
                select("Hue10");
                Check(TidePalette.Accent(p.Accent)==Colors.Black&&option("Hue10").Foreground==Brushes.White,"black swatch uses a white checkmark");
                select("Hue11");
                Check(TidePalette.Accent(p.Accent)==Colors.White&&option("Hue11").Foreground==Brushes.Black,"white swatch uses a black checkmark");
                var hex=(TextBox)w.FindName("ColorHex");
                press("HueCustom");hex.Text="#298752";press("ColorCancel");
                Check(p.Accent==11&&saves==2,"cancel color picker leaves Dock alone");
                press("HueCustom");hex.Text="#238752";press("ColorApply");
                Check(TidePalette.IsCustom(p.Accent)&&p.MenuTint==p.Accent&&
                    TidePalette.Accent(p.Accent)==Color.FromRgb(35,135,82)&&option("Hue11").IsChecked==false,
                    "custom Dock color clears preset selection and follows through to menu");
                press("SaveStyle");select("Hue6");press("LoadStyle");
                Check(TidePalette.IsCustom(p.Accent),"custom color survives a favorite round trip");
                int prior=saves;
                select("NavMenu");select("EffectsTab");
                Check(((Button)w.FindName("ResetMotion")).Visibility==Visibility.Visible&&
                    ((Border)w.FindName("MenuAppearance")).Visibility==Visibility.Collapsed&&menus==0,
                    "switching menu tabs never changes the layout preference");
                select("MenuHover2");select("MenuClick1");select("MenuOpenEffect2");
                ((Slider)w.FindName("MenuStrength")).Value=45;
                select("MenuTint11");press("MenuTintCustom");hex.Text="#3388bb";press("ColorApply");
                Check(p.MenuHover==2&&p.MenuClick==1&&p.MenuOpenEffect==2&&p.MenuStrength==45&&
                    p.MenuTint==TidePalette.Custom(Color.FromRgb(51,136,187))&&p.MenuTint!=p.Accent&&saves==prior&&menus==6,
                    "menu appearance and custom color are independent of Dock effects");
                press("ResetMenuStrength");
                Check(p.MenuStrength==75&&p.MenuHover==2,"intensity resets independently");
                select("MenuClick3");
                Check(p.MenuClick==MenuMotion.Comet&&p.ClickEffect==StyleOptions.Spring,
                    "menu comet can be selected independently of dock clicks");
                select("NavStyles");select("ClickFx4");press("SaveStyle");select("ClickFx1");press("LoadStyle");
                Check(p.ClickEffect==StyleOptions.Comet&&p.MenuClick==MenuMotion.Comet,"comet survives favorite restore");
                select("NavSystem");select("English");
                Check(languages==1&&p.Language=="en"&&Ui.English,"language selection notifies the shell once");
                var xml=new XmlSerializer(typeof(Preferences));
                using(var input=new StringReader(Snapshot(p))){
                    var copy=(Preferences)xml.Deserialize(input);
                    Check(copy.Language=="en"&&copy.MenuTint==p.MenuTint&&copy.Accent==p.Accent&&
                        copy.MenuClick==MenuMotion.Comet&&copy.ClickEffect==StyleOptions.Comet,
                        "language, both RGB accents and independent comet effects survive XML round trip");
                }
            }finally{w.Close();}
            w=Panel.CreateWithMenu(p,delegate{saves++;},delegate{},true,delegate{menus++;},delegate{languages++;});
            try{
                Check(option("NavSystem").Content.ToString()=="System"&&option("English").IsChecked==true&&
                    w.FindName("TryHint")==null&&w.FindName("ThemeHint")==null&&w.FindName("MotionNote")==null,
                    "English settings omit redundant hints");
                Check((string)option("MenuClick3").Content=="Comet"&&(string)option("ClickFx4").Content=="Comet",
                    "both comet options use the active language");
                var prompt=LoginStartup.CreatePrompt();
                Check((string)((Button)prompt.FindName("Skip")).Content=="Not Now","startup uses just the chosen language");
                prompt.Close();
                select("NavMenu");select("EffectsTab");
                select("MatchAccent");
                Check(p.MenuTint==p.Accent&&p.MenuAccent==-1,"menu color can follow Dock again");
                press("ResetMotion");
                Check(p.MenuClick==0&&p.MenuHover==0&&p.MenuOpenEffect==0&&p.MenuAccent==-1&&p.MenuBar&&
                    p.MenuColor=="#203A52"&&p.MenuHeight==22&&p.MenuOpacity==70&&TidePalette.IsCustom(p.Accent),
                    "reset effects preserves menu placement, dimensions, opacity and Dock accent");
                var m=new MenuBarWindow(p);
                try{
                    var heading=(MenuItem)m.bar.FindName("WindowsMenu");
                    Check((string)heading.Header=="Window","English menu headings");
                    select("NavSystem");select("Chinese");
                    m.ReloadLanguage();
                    Check(languages==2&&p.Language=="zh"&&(string)heading.Header=="窗口","switch Chinese back without replacing menu bar");
                }finally{m.Detach();}
                Check(WindowChrome.GetWindowChrome(w).CaptionHeight>0&&w.ResizeMode==ResizeMode.CanResize,
                    "resizable settings use a real Windows caption");
                w.ShowActivated=false;w.ShowInTaskbar=false;w.Opacity=0;
                w.Show();w.UpdateLayout();
                var h=new WindowInteropHelper(w).Handle;
                press("Maximize");
                Check(w.WindowState==WindowState.Maximized&&Native.IsZoomed(h),"square maximizes the native window");
                press("Maximize");
                Check(w.WindowState==WindowState.Normal,"restore returns to windowed size");
                press("Minimize");
                Check(w.WindowState==WindowState.Minimized&&Native.IsWindow(h),"minimizing preserves the settings handle");
                w.WindowState=WindowState.Normal;
                Check(option("NavSystem").IsChecked==true,"restoring preserves the current page");
                press("Dismiss");
                Check(!Native.IsWindow(h),"dismiss closes only the settings window");
            }finally{
                if(w.IsVisible)w.Close();
                Ui.Initialize(new Preferences{Language="zh"});
            }
        }
    }
}
