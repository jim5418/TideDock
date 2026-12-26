using System.Xml.Serialization;

namespace TideDock {
    public partial class Preferences {
        // Only one side of each pair is stored. The live fields hold the other
        // appearance, so edits to either side survive the next switch.
        public ThemeChoice DockThemeBase, PausedDockTheme;
        public ThemeChoice UndoDockThemeBase, UndoPausedDockTheme;

        [XmlIgnore]
        public bool DockThemeEnabled {
            get {
                // An older version stored the applied values and one undo point.
                // Checking the gallery also recognizes a theme left after undo.
                return PausedDockTheme==null && (DockThemeBase!=null ||
                    PreviousTheme!=null || TideThemes.Match(this,false)>=0);
            }
        }
        internal bool CanEnableTheme {
            get { return PausedDockTheme!=null || DockThemeEnabled; }
        }

        ThemeChoice OrdinaryDock(){
            if(DockThemeBase!=null)return DockThemeBase;
            // In older files the previous selection may itself be a theme.
            // Prefer the user's original custom Dock when it is recoverable.
            var plain=new Preferences();
            if(PreviousTheme!=null){
                PreviousTheme.Apply(plain,false);
                if(TideThemes.Match(plain,false)>=0)plain=new Preferences();
            }
            return new ThemeChoice(plain,false);
        }

        internal bool SetDockTheme(bool enabled){
            if(enabled==DockThemeEnabled || (enabled&&PausedDockTheme==null))return false;
            var current=new ThemeChoice(this,false);
            if(enabled){
                PausedDockTheme.Apply(this,false);
                PausedDockTheme=null;
                DockThemeBase=current;
            }else{
                OrdinaryDock().Apply(this,false);
                DockThemeBase=null;
                PausedDockTheme=current;
            }
            return true;
        }

        internal void UseTheme(int index,bool linkMenu){
            if(index<0||index>=TideThemes.All.Length)return;
            var next=TideThemes.All[index];
            bool enabled=DockThemeEnabled;
            if(enabled&&next.Matches(this,linkMenu))return;
            // Capture the pre-application switch state as well as the colors.
            // Toggling the switch does not consume or replace the undo point.
            UndoDockThemeBase=enabled?OrdinaryDock():null;
            UndoPausedDockTheme=PausedDockTheme;
            PreviousTheme=new ThemeChoice(this,linkMenu);
            DockThemeBase=UndoDockThemeBase??new ThemeChoice(this,false);
            PausedDockTheme=null;
            next.Apply(this,linkMenu);
        }

        internal bool UndoTheme(){
            if(PreviousTheme==null)return false;
            PreviousTheme.Apply(this,true);
            PreviousTheme=null;
            DockThemeBase=UndoDockThemeBase;
            PausedDockTheme=UndoPausedDockTheme;
            UndoDockThemeBase=UndoPausedDockTheme=null;
            return true;
        }
    }
}
