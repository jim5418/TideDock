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
                throw new PathTooLongException(Ui.T("请将 TideDock 移到路径较短的本机文件夹。",
                    "Move TideDock to a local folder with a shorter path."));
            write(enable?command:null);
            if(Registered!=enable)throw new IOException(Ui.T("Windows 未保存启动项更改。","Windows couldn't save the startup setting."));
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
            ((TextBlock)dialog.FindName("Heading")).Text=Ui.T("登录时自动启动 TideDock？","Start TideDock when you sign in?");
            ((TextBlock)dialog.FindName("Details")).Text=Ui.T(
                "允许后，你登录此 Windows 账户时，程序坞会自动运行。随时可以在「程序坞设置 → 系统」中关闭。",
                "TideDock will start automatically when you sign in to this Windows account. You can turn this off anytime in Dock Settings → System.");
            skip.Content=Ui.T("暂不开启","Not Now");
            allow.Content=Ui.T("允许自启","Allow");
            dialog.Loaded+=delegate{skip.Focus();};
            allow.Click+=delegate{dialog.DialogResult=true;};
            return dialog;
        }
        internal static void OnLaunch(Preferences pref,string[] args){
            try {
                Current.Offer(pref,args,delegate{return CreatePrompt().ShowDialog()==true;},pref.Save);
            } catch(Exception ex) {
                Program.Error(ex);
                MessageBox.Show(Ui.T("无法确认自启选择已保存。请在「程序坞设置 → 系统」中检查。",
                    "TideDock couldn't confirm your startup choice. Check Dock Settings → System."),
                    "TideDock",MessageBoxButton.OK,MessageBoxImage.Warning);
            }
        }
    }
}
