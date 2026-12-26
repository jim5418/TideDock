using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace TideDock {
    internal static class Recycle {
        const int Abort = unchecked((int)0x80004004);
        const int NotInSyncRoot = unchecked((int)0x80070186);
        const uint TSF_DELETE_RECYCLE_IF_POSSIBLE = 0x80;
        const uint FOFX_RECYCLEONDELETE = 0x80000, FOFX_ADDUNDORECORD = 0x20000000;
        const uint FOF_NO_CONNECTED_ELEMENTS = 0x2000, FOF_SILENT = 4;
        const uint FOF_NOERRORUI = 0x400, FOFX_EARLYFAILURE = 0x100000;
        const uint Flags = FOFX_RECYCLEONDELETE | FOFX_ADDUNDORECORD | FOF_NO_CONNECTED_ELEMENTS |
            FOF_SILENT | FOF_NOERRORUI | FOFX_EARLYFAILURE;

        [StructLayout(LayoutKind.Sequential)]
        struct FileInfo {
            public uint Attributes, CreatedLow, CreatedHigh, AccessLow, AccessHigh, WriteLow, WriteHigh;
            public uint Volume, SizeHigh, SizeLow, Links, IndexHigh, IndexLow;
            public bool Same(FileInfo b) {
                return Volume == b.Volume && IndexHigh == b.IndexHigh && IndexLow == b.IndexLow &&
                    CreatedLow == b.CreatedLow && CreatedHigh == b.CreatedHigh &&
                    WriteLow == b.WriteLow && WriteHigh == b.WriteHigh &&
                    SizeHigh == b.SizeHigh && SizeLow == b.SizeLow;
            }
        }
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern uint GetDriveType(string root);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern SafeFileHandle CreateFile(
            string path,uint access,uint share,IntPtr security,uint disposition,uint flags,IntPtr template);
        [DllImport("kernel32.dll")] static extern bool GetFileInformationByHandle(SafeFileHandle h,out FileInfo info);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern uint GetFinalPathNameByHandle(
            SafeFileHandle file,StringBuilder result,uint size,uint flags);
        [DllImport("cldapi.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern int CfGetSyncRootInfoByPath(string path,int kind,out long id,int size,out int bytes);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int MessageBox(
            IntPtr owner,string text,string caption,uint flags);

        static bool Under(string path,string folder) {
            return !String.IsNullOrEmpty(folder) &&
                path.StartsWith(folder.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);
        }
        static bool Inspect(string path,out FileInfo info) {
            info = new FileInfo();
            // LocalPaths checks DOS device mappings and each directory before descending.
            if (String.IsNullOrEmpty(path) || path.Length <= 3 || path.IndexOf('/') >= 0 ||
                !LocalPaths.Available(path) || GetDriveType(path.Substring(0,3)) != 3 ||
                path.IndexOf(@"\$Recycle.Bin\",StringComparison.OrdinalIgnoreCase) >= 0 ||
                Under(path,Environment.GetFolderPath(Environment.SpecialFolder.Windows)) ||
                Under(path,Environment.GetEnvironmentVariable("OneDrive")) ||
                Under(path,Environment.GetEnvironmentVariable("OneDriveCommercial")) ||
                Under(path,Environment.GetEnvironmentVariable("OneDriveConsumer"))) return false;
            // OPEN_EXISTING, metadata access only, don't resolve reparse points or recall content.
            using (var h = CreateFile(path,0x80,7,IntPtr.Zero,3,0x00200000 | 0x00100000,IntPtr.Zero)) {
                if (h.IsInvalid || !GetFileInformationByHandle(h,out info)) return false;
                const uint reject = 0x4 | 0x10 | 0x400 | 0x1000 | 0x40000 | 0x80000 | 0x100000 | 0x400000;
                if ((info.Attributes & reject) != 0 || info.Links != 1 || (info.IndexLow | info.IndexHigh) == 0)
                    return false;
                var final = new StringBuilder(path.Length + 5);
                uint count = GetFinalPathNameByHandle(h,final,(uint)final.Capacity,0);
                if (count == 0 || count >= final.Capacity ||
                    !String.Equals(final.ToString(),@"\\?\"+path,StringComparison.OrdinalIgnoreCase)) return false;
                long syncRoot;
                int bytes;
                return CfGetSyncRootInfoByPath(path,0,out syncRoot,8,out bytes) == NotInSyncRoot;
            }
        }
        static Dictionary<string,FileInfo> Check(string[] paths) {
            if (paths == null || paths.Length == 0) return null;
            var files = new Dictionary<string,FileInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (string path in paths) {
                FileInfo info;
                if (!Inspect(path,out info) || files.ContainsKey(path)) return null;
                files.Add(path,info);
            }
            return files;
        }
        public static bool CanMove(string[] paths) {
            try { return Check(paths) != null; } catch { return false; }
        }
        public static void Move(IntPtr owner,string[] paths) {
            string caption = Ui.T("TideDock · 移到回收站","TideDock · Move to Recycle Bin");
            try {
                var files = Check(paths);
                if (files == null) {
                    MessageBox(owner,Ui.T("未移动任何文件。请只选择本机固定磁盘上的普通文件，避开同步文件夹、链接和系统文件。",
                        "No files were moved. Select regular files on a local fixed drive. Exclude synced folders, links and system files."),caption,0x30);
                    return;
                }
                var text = new StringBuilder().AppendFormat(Ui.T("将以下 {0} 个文件移到 Windows 回收站？",
                    files.Count==1?"Move this file to the Windows Recycle Bin?":"Move these {0} files to the Windows Recycle Bin?"),files.Count).AppendLine();
                int shown = 0;
                foreach (var path in files.Keys) {
                    if (shown == 6) break;
                    text.AppendLine().Append(path);
                    shown++;
                }
                if (files.Count > shown) text.AppendLine().AppendFormat(Ui.T("另有 {0} 个文件",
                    files.Count-shown==1?"And 1 more file":"And {0} more files"),files.Count-shown);
                text.AppendLine().AppendLine().Append(Ui.T("无法回收时将停止，不会改为永久删除。",
                    "If a file can't be recycled, TideDock will stop. It will never delete files permanently."));
                // OK / Cancel with Cancel as the default. Do not queue any work before OK.
                if (MessageBox(owner,text.ToString(),caption,0x10000 | 0x100 | 0x20 | 1) != 1) return;
                if (ToBin(owner,files)) return;
            } catch (COMException ex) {
                if (Cancelled(ex.ErrorCode)) return;
            } catch { }
            MessageBox(owner,Ui.T("Windows 无法确认所有文件都已移入回收站，操作已停止。请检查原文件夹和回收站。",
                "Windows couldn't confirm that all files reached the Recycle Bin. TideDock stopped. Check the original folder and the Recycle Bin."),caption,0x30);
        }
        static bool Cancelled(int hr) {
            return hr == unchecked((int)0x800704C7) || hr == unchecked((int)0x80270000) || hr == 0x00270005;
        }

        [ComImport,Guid("3AD05575-8857-4850-9277-11B85BDB8E09")] class ShellOperation {}
        [ComImport,Guid("947AAB5F-0A5C-4C13-B4D6-4BF7836FC9F8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IFileOperation {
            void Advise(IFileOperationProgressSink eventsSink,out uint cookie);
            void Unadvise(uint cookie);
            void SetOperationFlags(uint flags);
            void Skip4(); void Skip5(); void Skip6();
            void SetOwnerWindow(IntPtr hwnd);
            void Skip8(); void Skip9(); void Skip10(); void Skip11();
            void Skip12(); void Skip13(); void Skip14(); void Skip15();
            void DeleteItem(IShellItem item,IntPtr itemSink);
            void Skip17(); void Skip18();
            [PreserveSig] int PerformOperations();
            void GetAnyOperationsAborted(out int aborted);
        }
        [ComImport,Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItem {
            void SkipBind(); void SkipParent();
            void GetDisplayName(uint mode,[MarshalAs(UnmanagedType.LPWStr)] out string path);
        }
        [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,PreserveSig=false)]
        static extern void SHCreateItemFromParsingName(string path,IntPtr bind,ref Guid id,out IShellItem item);
        static string FilePath(IShellItem item) {
            string path;
            item.GetDisplayName(0x80058000,out path); // SIGDN_FILESYSPATH
            return path;
        }
        static bool ToBin(IntPtr owner,Dictionary<string,FileInfo> files) {
            var operation = (IFileOperation)new ShellOperation();
            var sink = new Guard(files);
            uint cookie = 0;
            try {
                if (owner != IntPtr.Zero) operation.SetOwnerWindow(owner);
                operation.SetOperationFlags(Flags);
                operation.Advise(sink,out cookie);
                Guid id = typeof(IShellItem).GUID;
                foreach (var f in files) {
                    FileInfo check;
                    if (!Inspect(f.Key,out check) || !f.Value.Same(check)) return false;
                    IShellItem item;
                    SHCreateItemFromParsingName(f.Key,IntPtr.Zero,ref id,out item);
                    try {
                        if (!String.Equals(f.Key,FilePath(item),StringComparison.OrdinalIgnoreCase)) return false;
                        operation.DeleteItem(item,IntPtr.Zero);
                    } finally { Marshal.ReleaseComObject(item); }
                }
                int hr = operation.PerformOperations(), aborted;
                operation.GetAnyOperationsAborted(out aborted);
                if (sink.Blocked) return false;
                if (sink.Cancel || Cancelled(hr)) return true;
                return hr >= 0 && aborted == 0 && sink.Completed == files.Count;
            } finally {
                try { if (cookie != 0) operation.Unadvise(cookie); }
                finally { Marshal.ReleaseComObject(operation); GC.KeepAlive(sink); }
            }
        }

        [ComImport,ComVisible(true),Guid("04B0F1A7-9490-44BC-96E1-4296A31252E2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IFileOperationProgressSink {
            [PreserveSig] int StartOperations();
            [PreserveSig] int FinishOperations(int hr);
            [PreserveSig] int PreRenameItem(uint f,IntPtr item,IntPtr name);
            [PreserveSig] int PostRenameItem(uint f,IntPtr item,IntPtr name,int hr,IntPtr created);
            [PreserveSig] int PreMoveItem(uint f,IntPtr item,IntPtr dest,IntPtr name);
            [PreserveSig] int PostMoveItem(uint f,IntPtr item,IntPtr dest,IntPtr name,int hr,IntPtr created);
            [PreserveSig] int PreCopyItem(uint f,IntPtr item,IntPtr dest,IntPtr name);
            [PreserveSig] int PostCopyItem(uint f,IntPtr item,IntPtr dest,IntPtr name,int hr,IntPtr created);
            [PreserveSig] int PreDeleteItem(uint flags,IShellItem item);
            [PreserveSig] int PostDeleteItem(uint flags,IntPtr item,int hr,IntPtr recycled);
            [PreserveSig] int PreNewItem(uint f,IntPtr dest,IntPtr name);
            [PreserveSig] int PostNewItem(uint f,IntPtr dest,IntPtr name,IntPtr template,uint attributes,int hr,IntPtr created);
            [PreserveSig] int UpdateProgress(uint total,uint done);
            [PreserveSig] int ResetTimer();
            [PreserveSig] int PauseTimer();
            [PreserveSig] int ResumeTimer();
        }
        [ComVisible(true),ClassInterface(ClassInterfaceType.None)]
        sealed class Guard : IFileOperationProgressSink {
            readonly Dictionary<string,FileInfo> expected;
            readonly HashSet<string> approved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            public int Completed;
            public bool Blocked, Cancel;
            public Guard(Dictionary<string,FileInfo> files) { expected = files; }
            int Stop() { Blocked = true; return Abort; }
            public int PreDeleteItem(uint flags,IShellItem item) {
                // Returning a failure here cancels this item and all pending operations.
                if (Blocked || (flags & TSF_DELETE_RECYCLE_IF_POSSIBLE) == 0) return Stop();
                try {
                    string path = FilePath(item);
                    FileInfo prior, actual;
                    if (expected.TryGetValue(path,out prior) && Inspect(path,out actual) &&
                        prior.Same(actual) && approved.Add(path)) return 0;
                } catch { }
                return Stop();
            }
            public int PostDeleteItem(uint flags,IntPtr item,int hr,IntPtr recycled) {
                if (Cancelled(hr)) { Cancel=true; return Abort; }
                if (hr < 0 || recycled == IntPtr.Zero || Completed >= approved.Count) return Stop();
                Completed++;
                return 0;
            }
            public int StartOperations() { return 0; }
            public int FinishOperations(int hr) { if (Cancelled(hr)) Cancel=true; return 0; }
            public int PreRenameItem(uint f,IntPtr a,IntPtr b) { return Stop(); }
            public int PostRenameItem(uint f,IntPtr a,IntPtr b,int hr,IntPtr c) { return Stop(); }
            public int PreMoveItem(uint f,IntPtr a,IntPtr b,IntPtr c) { return Stop(); }
            public int PostMoveItem(uint f,IntPtr a,IntPtr b,IntPtr c,int hr,IntPtr d) { return Stop(); }
            public int PreCopyItem(uint f,IntPtr a,IntPtr b,IntPtr c) { return Stop(); }
            public int PostCopyItem(uint f,IntPtr a,IntPtr b,IntPtr c,int hr,IntPtr d) { return Stop(); }
            public int PreNewItem(uint f,IntPtr a,IntPtr b) { return Stop(); }
            public int PostNewItem(uint f,IntPtr a,IntPtr b,IntPtr c,uint attr,int hr,IntPtr d) { return Stop(); }
            public int UpdateProgress(uint total,uint done) { return 0; }
            public int ResetTimer() { return 0; }
            public int PauseTimer() { return 0; }
            public int ResumeTimer() { return 0; }
        }
    }
}
