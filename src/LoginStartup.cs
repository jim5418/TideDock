using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using Microsoft.Win32;

namespace TideDock {
    // Registration is per Windows account. Never change Windows' own approval settings.
    internal sealed class LoginStartup {
        const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
        const string Name="TideDock";
        readonly Func<string> read;
        readonly Action<string> write;
        readonly string command;

        internal static readonly LoginStartup Current=new LoginStartup(
            Assembly.GetExecutingAssembly().Location,ReadCommand,WriteCommand);

        internal LoginStartup(string executable,Func<string> read,Action<string> write){
            this.read=read;
            this.write=write;
            command="\""+executable+"\" --quiet";
        }
        static string ReadCommand(){
            using(var key=Registry.CurrentUser.OpenSubKey(RunKey)){
                return key==null?null:key.GetValue(Name,null,RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
            }
        }
        static void WriteCommand(string value){
            using(var key=Registry.CurrentUser.CreateSubKey(RunKey)){
                if(key==null)throw new UnauthorizedAccessException();
                if(value==null)key.DeleteValue(Name,false);
                else key.SetValue(Name,value,RegistryValueKind.String);
            }
        }
        internal bool Registered {
            get {return String.Equals(read(),command,StringComparison.OrdinalIgnoreCase);}
        }
        internal void SetEnabled(bool enable){
            if(Registered==enable)return;
            if(enable&&command.Length>260)
                throw new PathTooLongException("请将 TideDock 移到路径较短的本机文件夹。");
            write(enable?command:null);
            if(Registered!=enable)throw new IOException("Windows 未保存启动项更改。");
        }

        // Only the user's explicit Allow action can add a startup entry.
        // A missing entry after an earlier decision must stay missing.
        internal void Offer(Preferences pref,string[] args,Func<bool> ask,Action save){
            if(args.Length!=0||pref.StartupPromptSeen)return;
            if(Registered){
                pref.StartupPromptSeen=true;
                save();
                return;
            }
            bool granted=ask();
            pref.StartupPromptSeen=true;
            try{if(granted)SetEnabled(true);}
            finally{save();}
        }
        internal static Window CreatePrompt(){
            var assembly=Assembly.GetExecutingAssembly();
            Window dialog;
            using(var stream=assembly.GetManifestResourceStream("StartupPrompt.xaml"))
                dialog=(Window)XamlReader.Load(stream);
            dialog.Icon=AppIcons.Load(assembly.Location,IntPtr.Zero);
            ((Image)dialog.FindName("Logo")).Source=dialog.Icon;
            dialog.MaxWidth=SystemParameters.WorkArea.Width;
            var skip=(Button)dialog.FindName("Skip");
            var allow=(Button)dialog.FindName("Allow");
            dialog.Loaded+=delegate{skip.Focus();};
            allow.Click+=delegate{dialog.DialogResult=true;};
            return dialog;
        }
        internal static void OnLaunch(Preferences pref,string[] args){
            try {
                Current.Offer(pref,args,delegate{return CreatePrompt().ShowDialog()==true;},pref.Save);
            } catch(Exception ex) {
                Program.Error(ex);
                MessageBox.Show("无法确认自启选择已保存。请在「程序坞设置 → 系统」中检查。"+
                    Environment.NewLine+"Check your sign-in preference in TideDock settings under System.",
                    "TideDock",MessageBoxButton.OK,MessageBoxImage.Warning);
            }
        }
    }
}
