using System;
using System.IO;
using System.Xml.Serialization;

namespace TideDock {
    internal sealed partial class DockWindow {
        static void TestThemeSwitch(){
            var xml=new XmlSerializer(typeof(Preferences));
            Func<Preferences,Preferences> reopen=source=>{
                using(var input=new StringReader(Snapshot(source)))return (Preferences)xml.Deserialize(input);
            };
            var p=SamplePreferences();
            p.DockColor="#214363";p.DockStyle=StyleOptions.Floating;p.Accent=7;
            p.MenuBar=true;p.MenuColor="#CAEBCD";p.MenuOpacity=67;p.MenuHeight=24;
            p.MenuAccent=5;p.MenuEffects=false;p.MenuStrength=49;
            p.BarOpacity=37;p.TitlesBelow=true;p.ActiveMarker=false;
            p.FavoriteStyle=new StyleOptions{Accent=8};
            var custom=new ThemeChoice(p,true);
            var initial=Snapshot(p);
            Check(!p.DockThemeEnabled&&!p.CanEnableTheme&&!p.SetDockTheme(false)&&
                !p.SetDockTheme(true)&&!p.UndoTheme()&&initial==Snapshot(p),
                "a new Dock has no implicit theme or history");
            p.UseTheme(0,true);
            var applied=Snapshot(p);
            p.UseTheme(0,true);
            Check(p.DockThemeEnabled&&p.CanEnableTheme&&TideThemes.All[0].Matches(p,true)&&
                !p.SetDockTheme(true)&&applied==Snapshot(p)&&!applied.Contains("DockThemeEnabled"),
                "reapplying a theme preserves the original undo point");
            p=reopen(p);
            Check(p.UndoTheme()&&!p.UndoTheme()&&Snapshot(p)==initial,
                "one undo after restart restores the original XML including the switch state");

            p.UseTheme(3,false);
            p.UseTheme(5,false);
            p=reopen(p);
            Check(p.SetDockTheme(false)&&!p.DockThemeEnabled&&p.CanEnableTheme&&
                !p.SetDockTheme(false)&&custom.Matches(p,true)&&p.PausedDockTheme.MenuColor==null,
                "switching off after two themes restores the original custom Dock");
            p=reopen(p);
            Check(!p.DockThemeEnabled&&p.SetDockTheme(true)&&TideThemes.All[5].Matches(p,false)&&
                p.MenuColor==custom.MenuColor&&p.DockThemeBase.MenuColor==null,
                "the last theme resumes independently of menu color after restart");
            p=reopen(p);
            Check(p.UndoTheme()&&p.PreviousTheme==null&&p.DockThemeEnabled&&
                TideThemes.All[3].Matches(p,false)&&p.SetDockTheme(false)&&custom.Matches(p,true),
                "undo restores the first theme and its non-theme fallback across toggles");

            p.DockColor="#C3DDEF";p.ClickEffect=StyleOptions.Ripple;p.Accent=8;
            p.MenuColor="#081A25";
            var revised=new ThemeChoice(p,true);
            Check(p.SetDockTheme(true)&&TideThemes.All[3].Matches(p,false)&&p.MenuColor==revised.MenuColor,
                "edits made while off do not overwrite the paused theme");
            p.HoverGlow=!p.HoverGlow;
            var editedTheme=new ThemeChoice(p,true);
            p=reopen(p);
            Check(p.DockThemeEnabled&&p.SetDockTheme(false)&&revised.Matches(p,true)&&
                p.MenuBar&&p.MenuOpacity==67&&p.MenuHeight==24&&p.MenuAccent==5&&!p.MenuEffects&&
                p.MenuStrength==49&&p.BarOpacity==37&&p.TitlesBelow&&!p.ActiveMarker&&p.FavoriteStyle.Accent==8,
                "the edited ordinary Dock and independent menu, layout and favorite survive");
            p.UseTheme(2,true);
            Check(TideThemes.All[2].Matches(p,true)&&p.SetDockTheme(false)&&
                p.MenuColor==TideThemes.All[2].MenuColor&&revised.Matches(p,false),
                "only explicit linked application recolors the menu");
            p=reopen(p);
            Check(p.UndoTheme()&&!p.DockThemeEnabled&&revised.Matches(p,true)&&
                p.SetDockTheme(true)&&editedTheme.Matches(p,true),
                "undo from a paused theme restores the prior paused appearance and edits");

            // v1.8 stored a single PreviousTheme and no explicit switch fields.
            var legacy=new Preferences();
            legacy.PreviousTheme=custom;
            TideThemes.All[3].Apply(legacy,true);
            legacy.ClickEffect=StyleOptions.Still;
            legacy=reopen(legacy);
            Check(TideThemes.Match(legacy,false)<0&&legacy.DockThemeEnabled&&
                legacy.SetDockTheme(false)&&custom.Matches(legacy,false)&&
                legacy.MenuColor==TideThemes.All[3].MenuColor&&legacy.MenuAccent==-1,
                "an older edited theme retains its custom Dock fallback and independent menu");
            legacy=new Preferences();
            TideThemes.All[5].Apply(legacy,true);
            legacy.PreviousTheme=new ThemeChoice(legacy,true);
            TideThemes.All[3].Apply(legacy,true);
            legacy=reopen(legacy);
            var classic=new ThemeChoice(new Preferences(),false);
            Check(legacy.DockThemeEnabled&&legacy.SetDockTheme(false)&&classic.Matches(legacy,false)&&
                legacy.SetDockTheme(true)&&TideThemes.All[3].Matches(legacy,true),
                "an older Firefly over Midnight switches to system classic");
            legacy.PreviousTheme=null;
            legacy.DockThemeBase=null;
            legacy.MenuColor="#021122";
            Check(legacy.DockThemeEnabled&&legacy.SetDockTheme(false)&&classic.Matches(legacy,false)&&
                legacy.MenuColor=="#021122","a matching legacy Dock without undo ignores the independent menu");
        }
    }
}
