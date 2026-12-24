using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace TideDock
{
    internal sealed partial class DockWindow
    {
        static void TestSectionOrder()
        {
            var pref = SamplePreferences();
            var windows = SampleWindows();
            var model = new Catalog(pref);
            model.Rebuild(windows);
            Func<string, int> at = key => model.Items.FindIndex(e => e.Key == key);
            Func<string[]> visible = () => model.Items.Select(e => e.Key).ToArray();
            Func<string[]> running = () => model.Items.Where(e => e.Section == 1).Select(e => e.Key).ToArray();
            Func<string[]> shortcuts = () => model.Items.Where(e => e.Stack).Select(e => e.Key).ToArray();
            var pins = pref.Pins.Select(pin => pin.Key).ToList();
            Func<bool> pinsMatch = () => pref.Pins.Select(pin => pin.Key).SequenceEqual(pins) &&
                model.Items.Where(e => e.Fixed).Select(e => e.Key).SequenceEqual(pins);
            var xml = new XmlSerializer(typeof(Preferences));
            Func<byte[]> snapshot = () => {
                using (var stream = new MemoryStream())
                {
                    xml.Serialize(stream, pref);
                    return stream.ToArray();
                }
            };

            var original = visible();
            var saved = snapshot();
            int first = at(pins[0]), app = at("running-a"), down = at("#down"), bin = at("#bin");
            int start = at("#start"), desktopButton = at("#desktop"), count = original.Length;
            Check(start == 0 && first == 1 && app > first && down > app && bin > down && desktopButton == count - 1,
                "section fixture contains all boundaries");
            var rejected = new[] {
                new[] { -1, first }, new[] { first, -1 }, new[] { count, first }, new[] { first, count },
                new[] { first, first }, new[] { app, app }, new[] { bin, bin },
                new[] { start, first }, new[] { first, start },
                new[] { first, app }, new[] { app, first }, new[] { first, bin }, new[] { bin, first },
                new[] { app, down }, new[] { down, app },
                new[] { desktopButton, bin }, new[] { bin, desktopButton }
            };
            Check(rejected.All(pair => !model.MoveWithinSection(pair[0], pair[1]) &&
                visible().SequenceEqual(original) && snapshot().SequenceEqual(saved)),
                "reject invalid, unchanged, anchored and cross-section moves without modifying preferences");

            // The destination is the final absolute index, including the Start button.
            string activePin = pins[0];
            pins.RemoveAt(0);
            pins.Insert(3, activePin);
            Check(model.MoveWithinSection(first, first + 3) && pinsMatch() &&
                model.Items[first + 3].Key == activePin && model.Items[first + 3].Windows.Count == 2,
                "move a pin right without losing either running window");
            pref.ShowStart = false;
            model.Rebuild();
            string last = pins[pins.Count - 1];
            pins.RemoveAt(pins.Count - 1);
            pins.Insert(0, last);
            Check(model.MoveWithinSection(at(last), 0) && pinsMatch() && model.Items[0].Key == last,
                "move a pin left to absolute index zero with Start hidden");
            pref.ShowStart = true;
            model.Rebuild();

            var before = running();
            Check(before.Length == 2, "two unpinned applications");
            var manual = before.Reverse().ToArray();
            Check(model.MoveWithinSection(at(before[0]), at(before[1])) && running().SequenceEqual(manual) &&
                pinsMatch() && model.Items.Where(e => e.Section == 1).All(e => !e.Fixed && e.Windows.Count == 1),
                "reorder running apps without pinning them");
            var focused = windows.OrderByDescending(w => w.Key == before[0]).ToList();
            model.Rebuild(focused);
            Check(running().SequenceEqual(manual), "focus changes preserve manual running order");
            model.Rebuild(focused.Where(w => w.Key != manual[0]).ToList());
            Check(at(manual[0]) == -1 && running().SequenceEqual(new[] { manual[1] }) && pinsMatch(),
                "a closed unpinned app disappears");
            model.Rebuild(focused);
            Check(running().SequenceEqual(manual), "reopening restores the manually chosen position");

            var fresh = new TaskItem { Key = "running-c", Name = "Running C", Title = "C", Path = FixtureIcon };
            focused.Insert(0, fresh);
            model.Rebuild(focused);
            var expected = manual.Concat(new[] { fresh.Key }).ToArray();
            Check(running().SequenceEqual(expected) && pinsMatch(), "a new foreground app appends on the right");
            Check(model.MoveWithinSection(at("#down"), at("#bin")) &&
                shortcuts().SequenceEqual(new[] { "#bin", "#down" }) && model.Items.Last().Key == "#desktop",
                "swap Downloads and Recycle Bin without moving Show Desktop");
            pref.ShowBin = false;
            model.Rebuild();
            Check(shortcuts().SequenceEqual(new[] { "#down" }), "hide only Recycle Bin");
            pref.ShowBin = true;
            model.Rebuild();
            Check(shortcuts().SequenceEqual(new[] { "#bin", "#down" }), "restore the hidden first shortcut in place");

            // Serialize while sections are hidden. A fresh catalog has no previous
            // Entries to mask any missing order information in the preferences.
            pref.ShowDownloads = false;
            pref.ShowTasks = false;
            model.Rebuild();
            Check(shortcuts().SequenceEqual(new[] { "#bin" }) && running().Length == 0 && pinsMatch(),
                "hide Downloads and the running section independently of pins");
            using (var stream = new MemoryStream(snapshot()))
                pref = (Preferences)xml.Deserialize(stream);
            model = new Catalog(pref);
            model.Rebuild(focused);
            Check(shortcuts().SequenceEqual(new[] { "#bin" }) && running().Length == 0 && pinsMatch(),
                "restart retains visibility and fixed order");
            pref.ShowTasks = pref.ShowDownloads = true;
            model.Rebuild();
            Check(running().SequenceEqual(expected) && shortcuts().SequenceEqual(new[] { "#bin", "#down" }) &&
                pinsMatch() && model.Items.First().Key == "#start" && model.Items.Last().Key == "#desktop",
                "restore all manual section orders after a preferences round trip");

            var fallback = new Catalog(new Preferences {
                Manage = false, ShowStart = false, ShowTasks = false, ShowDesktop = false,
                ShowDownloads = false, ShowBin = false
            });
            fallback.Rebuild(new List<TaskItem>());
            Check(fallback.Items.Count == 1 && fallback.Items[0].Key == "#settings" && !fallback.Items[0].Fixed &&
                !fallback.MoveWithinSection(0, 0) && !fallback.MoveWithinSection(0, 1) &&
                fallback.Pref.Pins.Count == 0, "the settings fallback is not a movable pin");
        }
    }
}
