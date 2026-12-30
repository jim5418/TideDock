using System;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TideDock {
    internal sealed partial class MenuBarWindow {
        readonly Catalog iconCatalog;
        readonly Image applicationIcon;
        readonly Border iconInk;
        readonly Viewbox waveMark;
        TaskItem iconRequest;
        int iconEpoch;

        internal void ShowIcon(BitmapSource icon){
            if(!pref.MenuAppIcon)icon=null;
            if(applicationIcon.Source==icon)return;
            applicationIcon.Source=icon;
            waveMark.Visibility=icon==null?Visibility.Visible:Visibility.Collapsed;
            bool stencil=icon!=null&&IsStencil(icon);
            applicationIcon.Visibility=stencil?Visibility.Collapsed:Visibility.Visible;
            iconInk.OpacityMask=stencil?new ImageBrush(icon){Stretch=Stretch.Uniform}:null;
            iconInk.Visibility=stencil?Visibility.Visible:Visibility.Collapsed;
        }

        // A transparent, single-ink mark can disappear against a matching bar.
        // Reuse its exact alpha as a mask for the same dynamic ink as the title.
        // Never flatten multicolor icons or artwork with its own background.
        static bool IsStencil(BitmapSource source){
            if(source.Format!=PixelFormats.Pbgra32)return false;
            double scale=32.0/Math.Max(source.PixelWidth,source.PixelHeight);
            if(scale<1)source=new TransformedBitmap(source,new ScaleTransform(scale,scale));
            var data=new byte[source.PixelWidth*source.PixelHeight*4];
            source.CopyPixels(data,source.PixelWidth*4,0);
            bool black=true,white=true,clear=false,solid=false;
            for(int i=0;i<data.Length;i+=4){
                int a=data[i+3];
                if(a<32){clear=true;continue;}
                if(a>192)solid=true;
                for(int j=i;j<i+3;j++){
                    if(data[j]>a/6)black=false;
                    if(data[j]<a-a/6)white=false;
                }
                if(!black&&!white)return false;
            }
            return clear&&solid;
        }

        void SyncIcon(TaskItem active){
            if(iconCatalog==null)return; // Detached settings previews supply their own sample.
            // The settings panel has its own commands and isn't in Tasks.Scan.
            var settings=iconCatalog.SettingsWindow;
            if(active==null&&settings!=null&&settings.Handle==prior&&settings.ProcessId==priorPid)
                active=settings;
            if(!pref.MenuAppIcon)active=null;
            var cached=active==null?null:iconCatalog.CachedIcon(active.Path);
            if(active==null||cached!=null){
                if(iconRequest!=null){++iconEpoch;iconRequest=null;}
                ShowIcon(cached);
                return;
            }
            // Scans recreate TaskItems even when only a tab caption changed.
            if(iconRequest!=null&&iconRequest.Handle==active.Handle&&iconRequest.ProcessId==active.ProcessId&&
                String.Equals(iconRequest.Path,active.Path,StringComparison.OrdinalIgnoreCase))return;
            iconRequest=active;
            int epoch=++iconEpoch;
            ShowIcon(null);
            // A new window or an app hidden from the Dock may have no cached
            // image. Shell lookups must never delay opening a menu or switching.
            ThreadPool.QueueUserWorkItem(delegate{
                BitmapSource icon;
                try{
                    if(!SameWindow(active))return;
                    icon=AppIcons.Load(active.Path,active.Handle);
                }catch(Exception){return;}
                if(icon==null||Dispatcher.HasShutdownStarted)return;
                Dispatcher.BeginInvoke((Action)delegate{
                    if(disposing||epoch!=iconEpoch||!pref.MenuAppIcon||!SameWindow(active))return;
                    iconCatalog.RememberIcon(active.Path,icon);
                    ShowIcon(icon);
                });
            });
        }
    }
}
