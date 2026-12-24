using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace TideDock
{
    internal static class LocalPaths
    {
        const uint Invalid = 0xffffffff;
        const uint DirectoryBit = 0x10;
        // Reparse points include junctions, symlinks, and cloud placeholders.
        const uint Indirect = 0x400 | 0x1000 | 0x40000 | 0x400000;
        static readonly Regex Device = new Regex(@"^\\Device\\(?:HarddiskVolume[0-9]+|Harddisk[0-9]+\\Partition[0-9]+|Ramdisk[0-9]*|CdRom[0-9]+)\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        static readonly Regex App = new Regex(@"^[a-zA-Z0-9._-]+_[a-zA-Z0-9]+![a-zA-Z0-9._-]+\z");
        static readonly Regex Reserved = new Regex(@"^(?:CON|PRN|AUX|NUL|CONIN\$|CONOUT\$|(?:COM|LPT)[0-9¹²³])(?:\.|$)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern uint QueryDosDevice(string device, StringBuilder output, int capacity);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern uint GetFileAttributes(string path);

        public static bool IsLocal(string path) { return Check(path, false); }
        public static bool Available(string path) { return Check(path, true); }

        static bool Check(string path, bool requireExisting)
        {
            if (String.IsNullOrEmpty(path) || path.Length < 3 || path.Length > 32766) return false;
            char letter = Char.ToUpperInvariant(path[0]);
            if (letter < 'A' || letter > 'Z' || path[1] != ':' || (path[2] != '\\' && path[2] != '/')) return false;
            path = path.Replace('/', '\\');
            if (path.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || path.IndexOf(':', 2) >= 0 ||
                path.IndexOf('*') >= 0 || path.IndexOf('?') >= 0 || path.Contains(@"\\")) return false;
            // Query the local DOS device table before doing any filesystem I/O.
            // Mapped SMB/WebDAV drives and SUBST aliases are not direct volumes.
            var device = new StringBuilder(512);
            if (QueryDosDevice(letter + ":", device, device.Capacity) == 0 || !Device.IsMatch(device.ToString())) return false;
            string[] parts = path.Substring(3).Split('\\');
            string prefix = path.Substring(0, 3);
            bool missing = false;
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i];
                if (part.Length == 0 && i == parts.Length - 1)
                    return missing || i != 0 || GetFileAttributes(prefix) != Invalid;
                if (part.Length == 0 || part.EndsWith(".", StringComparison.Ordinal) ||
                    part.EndsWith(" ", StringComparison.Ordinal) || Reserved.IsMatch(part)) return false;
                if (missing) continue;
                prefix += (i == 0 ? "" : "\\") + part;
                // Inspect one component at a time. Never step through a reparse point.
                uint attr = GetFileAttributes(prefix);
                if (attr == Invalid)
                {
                    int error = Marshal.GetLastWin32Error();
                    if (requireExisting || (error != 2 && error != 3)) return false;
                    missing = true;
                }
                else if ((attr & Indirect) != 0 || (i < parts.Length - 1 && (attr & DirectoryBit) == 0)) return false;
            }
            return true;
        }

        public static bool IsShellItem(string path)
        {
            const string prefix = @"shell:AppsFolder\";
            return String.Equals(path, "shell:Downloads", StringComparison.OrdinalIgnoreCase) ||
                String.Equals(path, "shell:RecycleBinFolder", StringComparison.OrdinalIgnoreCase) ||
                (path != null && path.Length <= 256 && path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                 App.IsMatch(path.Substring(prefix.Length)));
        }

        // Read only the optional local EXE hint from a local Shell Link. Never call
        // Resolve or follow the PIDL, network target, arguments, or IconLocation.
        // A click still opens the original .lnk with all of its user-defined options.
        internal static string ShortcutExe(string path)
        {
            if (!Available(path) || !path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) return null;
            try
            {
                byte[] data;
                using (var stream = File.OpenRead(path))
                using (var reader = new BinaryReader(stream))
                {
                    if (stream.Length < 80 || stream.Length > 1024 * 1024) return null;
                    data = reader.ReadBytes((int)stream.Length);
                }
                if (BitConverter.ToInt32(data, 0) != 76 || BitConverter.ToInt32(data, 4) != 0x21401) return null;
                int flags = BitConverter.ToInt32(data, 20);
                if ((flags & 2) == 0) return null;
                int info = 76 + ((flags & 1) == 0 ? 0 : 2 + BitConverter.ToUInt16(data, 76));
                if (info > data.Length - 28) return null;
                int size = BitConverter.ToInt32(data, info), head = BitConverter.ToInt32(data, info + 4);
                if (size < 28 || size > data.Length - info || head < 28 || head > size ||
                    (BitConverter.ToInt32(data, info + 8) & 1) == 0) return null;
                int offset = head >= 36 ? BitConverter.ToInt32(data, info + 28) : 0;
                bool wide = offset != 0;
                if (!wide) offset = BitConverter.ToInt32(data, info + 16);
                if (offset < head || offset >= size) return null;
                string field = (wide ? Encoding.Unicode : Encoding.Default).GetString(data, info + offset, size - offset);
                int end = field.IndexOf('\0');
                if (end <= 0) return null;
                string exe = field.Substring(0, end);
                if (exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && Available(exe)) return exe;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (ArgumentException) { }
            return null;
        }
    }
}
