using System;
using System.Collections.Generic;
using System.Linq;

namespace TideDock
{
    // Preview positions belong to live windows, not to their titles or focus.
    internal sealed class WindowOrder
    {
        struct Identity : IEquatable<Identity>
        {
            readonly IntPtr handle;
            readonly uint process;
            readonly string app;

            public Identity(TaskItem window)
            {
                handle = window.Handle;
                process = window.ProcessId;
                app = window.Key ?? String.Empty;
            }

            public bool Equals(Identity other)
            {
                return handle == other.handle && process == other.process &&
                    String.Equals(app, other.app, StringComparison.OrdinalIgnoreCase);
            }

            public override bool Equals(object other) { return other is Identity && Equals((Identity)other); }
            public override int GetHashCode()
            {
                return handle.GetHashCode() ^ process.GetHashCode() ^ StringComparer.OrdinalIgnoreCase.GetHashCode(app);
            }
        }

        Dictionary<Identity, long> positions = new Dictionary<Identity, long>();
        long next;

        // Only a complete scan can tell us which identities disappeared. Windows
        // first seen together have no known creation times, so use back to front.
        public void Observe(List<TaskItem> windows)
        {
            var live = new Dictionary<Identity, long>(windows.Count);
            for (int i = windows.Count - 1; i >= 0; --i)
            {
                var id = new Identity(windows[i]);
                if (live.ContainsKey(id)) continue;
                long position;
                if (!positions.TryGetValue(id, out position)) position = next++;
                live.Add(id, position);
            }
            positions = live;
        }

        // The caller may have a fresher, single-app list. Stable OrderBy places
        // unseen windows last in reverse Z order without changing the scan.
        public List<TaskItem> Ordered(List<TaskItem> windows)
        {
            return windows.AsEnumerable().Reverse().OrderBy(window => {
                long position;
                return positions.TryGetValue(new Identity(window), out position) ? position : long.MaxValue;
            }).ToList();
        }
    }
}
