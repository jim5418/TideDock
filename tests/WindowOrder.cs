using System;
using System.Collections.Generic;
using System.Linq;

namespace TideDock
{
    internal sealed partial class DockWindow
    {
        static void TestWindowOrder()
        {
            Func<int, uint, string, string, TaskItem> window = (handle, pid, key, title) =>
                new TaskItem { Handle = (IntPtr)handle, ProcessId = pid, Key = key, Title = title };
            var order = new WindowOrder();
            var a = window(11, 100, "editor", "Draft");
            var b = window(12, 100, "editor", "Draft");
            var c = window(13, 101, "editor", "Third");
            var other = window(21, 200, "browser", "Other app");
            var initial = new List<TaskItem> { c, other, b, a };
            order.Observe(initial);
            var group = initial.Where(w => w.Key == "editor").ToList();
            var preview = order.Ordered(group);
            Check(preview.SequenceEqual(new[] { a, b, c }), "initial preview order across processes and duplicate titles");
            Check(initial.SequenceEqual(new[] { c, other, b, a }) && group.SequenceEqual(new[] { c, b, a }) &&
                !Object.ReferenceEquals(preview, group), "preserve foreground-first lists for activation");

            var updated = window(11, 100, "editor", "Renamed");
            order.Observe(new List<TaskItem> { updated, other, c, b });
            Check(order.Ordered(new List<TaskItem> { updated, c, b }).SequenceEqual(new[] { updated, b, c }),
                "focus and title changes keep slots and return fresh window data");

            var d = window(14, 100, "editor", "Fourth");
            var e = window(15, 100, "editor", "Fifth");
            var otherNew = window(22, 200, "browser", "New browser");
            var batch = new List<TaskItem> { e, c, d, updated };
            Check(order.Ordered(batch).SequenceEqual(new[] { updated, c, d, e }),
                "new windows on a fresh picker list append before the next scan");
            order.Observe(new List<TaskItem> { e, otherNew, c, d, other, updated });
            Check(order.Ordered(batch).SequenceEqual(new[] { updated, c, d, e }),
                "one close and multiple opens in one scan");
            Check(order.Ordered(new List<TaskItem> { otherNew, other }).SequenceEqual(new[] { other, otherNew }),
                "ordering one application preserves other applications");

            // b disappeared for one full scan. An identical identity is now a new window.
            order.Observe(new List<TaskItem> { updated, b, e, d, c });
            Check(order.Ordered(new List<TaskItem> { b, d, c, updated, e }).SequenceEqual(new[] { updated, c, d, e, b }),
                "closed handle reappears on the right");
            var reused = window(11, 102, "editor", "Renamed");
            var changedOwner = new List<TaskItem> { c, reused, d };
            order.Observe(changedOwner);
            Check(order.Ordered(changedOwner).SequenceEqual(new[] { c, d, reused }),
                "same handle under a new process receives a fresh slot");
            var changedApp = window(13, 101, "browser", "Third");
            order.Observe(new List<TaskItem> { changedApp, d, reused });
            Check(order.Ordered(new List<TaskItem> { changedApp, d, reused }).SequenceEqual(new[] { d, reused, changedApp }),
                "a shell frame reassigned to another app gets a fresh slot");

            var empty = new List<TaskItem>();
            order.Observe(empty);
            Check(order.Ordered(empty).Count == 0 && order.Ordered(new List<TaskItem> { d, reused })
                .SequenceEqual(new[] { reused, d }), "empty scan expires all prior window positions");
        }
    }
}
