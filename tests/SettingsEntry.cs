using System;
using System.Linq;

namespace TideDock {
    internal sealed partial class DockWindow {
        static void TestSettingsEntry(){
            // Simulate repeated Tasks.Scan results. TideDock's own windows are
            // absent from those lists even while Settings is open or minimized.
            var pref=SamplePreferences();
            var windows=SampleWindows();
            var model=new Catalog(pref);
            var settings=new TaskItem{Key="#settings",Name="Dock Settings",Title="TideDock",
                Path=System.Reflection.Assembly.GetExecutingAssembly().Location,Handle=(IntPtr)72,ProcessId=93};
            Func<string[]> keys=()=>model.Items.Select(e=>e.Key).ToArray();
            foreach(bool showTasks in new[]{true,false}){
                pref.ShowTasks=showTasks;
                model.Rebuild(windows);
                var before=keys();
                string xml=Snapshot(pref);
                Check(!before.Contains("#settings"),"closed settings have no running icon");

                model.SettingsWindow=settings;
                model.Rebuild();
                var entry=model.Items.Single(e=>e.Key=="#settings");
                Check(entry.Section==1&&!entry.Fixed&&entry.Windows.Single()==settings&&
                    model.Items.IndexOf(entry)<model.Items.FindIndex(e=>e.Stack)&&
                    keys().Where(key=>key!="#settings").SequenceEqual(before),
                    "settings are a single running window with existing entries in place, show tasks="+showTasks);
                model.Rebuild(windows);
                model.Rebuild(SampleWindows());
                Check(model.Items.Single(e=>e.Key=="#settings").Windows.Single()==settings&&
                    !windows.Any(w=>w.Key=="#settings")&&Snapshot(pref)==xml,
                    "refreshes retain the settings target without editing the scan or preferences");

                model.SettingsWindow=null;
                model.Rebuild();
                Check(keys().SequenceEqual(before)&&Snapshot(pref)==xml,
                    "closing settings removes its entry without leaving a pin or changing order");
            }

            pref.Pins.Add(Pin.FromPath(settings.Path));
            model.SettingsWindow=settings;
            model.Rebuild();
            Check(model.Items.Single(e=>e.Key=="#settings").Fixed&&
                model.Items.Count(e=>e.Pin.Path==settings.Path)==1,"a pinned copy hosts settings without a duplicate icon");

            // When all icons are hidden, reuse the existing safety shortcut.
            pref.ShowStart=pref.ShowDesktop=pref.ShowDownloads=pref.ShowBin=pref.ShowTasks=false;
            pref.Pins.Clear();
            model.Rebuild();
            model.SettingsWindow=settings;
            model.Rebuild();
            Check(model.Items.Single().Windows.Single()==settings,"open settings replace the empty-dock shortcut");
            model.SettingsWindow=null;
            model.Rebuild();
            var fallback=model.Items.Single();
            Check(fallback.Key=="#settings"&&fallback.Windows.Count==0&&!fallback.Fixed,
                "closing restores only the empty-dock shortcut, with no stale window handle");
        }
    }
}
