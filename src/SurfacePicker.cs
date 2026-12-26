using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace TideDock {
    // Both appearance pages share one editor. Only the final Apply commits a color.
    internal sealed class SurfacePicker {
        readonly Window owner;
        readonly Grid overlay,body,field,hueStrip;
        readonly Ellipse marker,hueMarker;
        readonly TextBox hex;
        readonly Button apply;
        readonly List<Action> refreshers=new List<Action>();
        Action<Color> commit;
        Button opener;
        double hue,sat,val;
        bool syncing;
        static readonly string[] palette={"#FFFFFF","#212634","#C4DFFF","#CFC4F8","#A9E4D5","#FFCAB2"};
        static readonly string[] names={"雪白","午夜","晴空","薰衣草","薄荷","蜜桃"};
        static readonly string[] englishNames={"Snow","Midnight","Sky","Lavender","Mint","Peach"};

        internal SurfacePicker(Window window){
            owner=window;
            overlay=(Grid)owner.FindName("ColorOverlay");
            body=(Grid)owner.FindName("SettingsBody");
            field=(Grid)owner.FindName("ColorField");
            hueStrip=(Grid)owner.FindName("ColorHue");
            marker=(Ellipse)owner.FindName("ColorMarker");
            hueMarker=(Ellipse)owner.FindName("HueMarker");
            hex=(TextBox)owner.FindName("ColorHex");
            hex.ToolTip=Ui.T("输入 6 位色值，如 #D5E7FF","Enter six hex digits, such as #D5E7FF");
            AutomationProperties.SetName(hex,Ui.T("十六进制颜色","Hex color"));
            apply=(Button)owner.FindName("ColorApply");
            hex.TextChanged+=delegate{
                if(syncing)return;
                Color c;
                bool valid=ShellColors.Parse(hex.Text,out c);
                Validate(valid);
                if(valid)SetColor(c,false);
            };
            apply.Click+=delegate{Dismiss(true);};
            ((Button)owner.FindName("ColorCancel")).Click+=delegate{Dismiss(false);};
            ((Border)owner.FindName("ColorBackdrop")).MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
                e.Handled=true;Dismiss(false);
            };
            foreach(var area in new[]{field,hueStrip}){
                area.SizeChanged+=delegate{MoveMarkers();};
                area.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
                    area.CaptureMouse();Select(area,e.GetPosition(area));e.Handled=true;
                };
                area.MouseMove+=delegate(object sender,MouseEventArgs e){
                    if(area.IsMouseCaptured&&e.LeftButton==MouseButtonState.Pressed)Select(area,e.GetPosition(area));
                };
                area.MouseLeftButtonUp+=delegate{area.ReleaseMouseCapture();};
            }
        }
        Button Add(StackPanel strip,string id,string label){
            var button=new Button{Width=29,Height=30,Padding=new Thickness(0),BorderBrush=Brushes.Transparent,
                Background=Brushes.Transparent,ToolTip=label};
            owner.RegisterName(id,button);
            AutomationProperties.SetName(button,label);
            strip.Children.Add(button);
            return button;
        }
        static SolidColorBrush Brush(string value){
            Color c;
            ShellColors.Parse(value,out c);
            var b=new SolidColorBrush(c);b.Freeze();return b;
        }
        static Border Circle(Button button,Brush color){
            var disk=new Border{Width=22,Height=22,CornerRadius=new CornerRadius(11),
                BorderThickness=new Thickness(1),BorderBrush=new SolidColorBrush(Color.FromArgb(38,22,40,76)),
                Background=color};
            button.Content=disk;
            return disk;
        }
        internal void Bind(string id,Func<string> choice,Func<Color> background,Action<string> write){
            var strip=(StackPanel)owner.FindName(id+"Colors");
            var auto=Add(strip,id+"Auto",Ui.T("跟随 Windows 系统浅色或深色模式","Follow Windows light or dark mode"));
            auto.Width=86;
            auto.Margin=new Thickness(0,0,5,0);
            auto.FontSize=12.5;
            var label=new StackPanel{Orientation=Orientation.Horizontal};
            var half=new LinearGradientBrush(Colors.White,Color.FromRgb(38,51,74),0);
            half.GradientStops[0].Offset=half.GradientStops[1].Offset=.5;
            label.Children.Add(new Ellipse{Fill=half,Stroke=Brush("#8595AD"),Width=14,Height=14,Margin=new Thickness(0,0,5,0)});
            label.Children.Add(new TextBlock{Text=Ui.T("跟随系统","System"),VerticalAlignment=VerticalAlignment.Center});
            auto.Content=label;
            auto.Click+=delegate{if(choice()!="")write("");};
            var buttons=new Button[palette.Length];
            var marks=new TextBlock[palette.Length];
            for(int i=0;i<palette.Length;i++){
                string value=palette[i];
                Button b=buttons[i]=Add(strip,id+"Swatch"+i,Ui.T(names[i],englishNames[i])+"  "+value);
                var color=Brush(value);
                var circle=Circle(b,color);
                marks[i]=new TextBlock{Text="\uE73E",FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=12,
                    HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,
                    Foreground=ShellColors.LightInk(color.Color)?Brushes.White:Brush("#183761")};
                circle.Child=marks[i];
                b.Click+=delegate{if(choice()!=value)write(value);};
            }
            BindSpectrum(id,strip,()=>id=="Menu"?Ui.T("菜单栏颜色","Menu Bar color"):Ui.T("Dock 底板颜色","Dock background"),
                background,()=>choice()!=""&&Array.IndexOf(palette,choice())<0,c=>{
                    var value=ShellColors.Hex(c);
                    if(choice()!=value)write(value);
                });
            var line=Brush("#D3DDE8");
            var text=Brush("#273C57");
            refreshers.Add(delegate{
                var blue=(Brush)owner.Resources["Blue"];
                var fill=(Brush)owner.Resources["Soft"];
                string value=choice();
                bool follow=value=="";
                auto.Background=follow?fill:Brushes.White;
                auto.Foreground=follow?blue:text;
                auto.BorderBrush=follow?blue:line;
                int selected=Array.IndexOf(palette,value);
                for(int i=0;i<palette.Length;i++){
                    buttons[i].BorderBrush=i==selected?blue:Brushes.Transparent;
                    marks[i].Visibility=i==selected?Visibility.Visible:Visibility.Hidden;
                }
            });
        }
        internal void BindCustom(string id,StackPanel strip,Func<int> read,Action<int> commit){
            Func<Color> current=delegate{
                int i=read();
                if(i==-1&&owner.Resources.Contains("PaletteIndex"))i=(int)owner.Resources["PaletteIndex"];
                return TidePalette.Accent(i);
            };
            BindSpectrum(id,strip,()=>id=="MenuTint"?Ui.T("菜单栏动效颜色","Menu Bar effect color"):
                Ui.T("Dock 点缀色","Dock accent"),current,()=>TidePalette.IsCustom(read()),c=>{
                    int value=TidePalette.Custom(c);
                    if(read()!=value)commit(value);
                });
        }
        void BindSpectrum(string id,StackPanel strip,Func<string> title,Func<Color> current,Func<bool> selected,Action<Color> write){
            var custom=Add(strip,id+"Custom",Ui.T("自定义颜色","Custom color"));
            var spectrum=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(.9,1)};
            string[] stops={"#0CBBE9","#527EFF","#B653EC","#FF6491","#FFB529"};
            for(int i=0;i<stops.Length;i++)spectrum.GradientStops.Add(new GradientStop(Brush(stops[i]).Color,i*.25));
            spectrum.Freeze();
            var chip=Circle(custom,spectrum);
            var plus=new Path{Data=Geometry.Parse("M0,5 H10 M5,0 V10"),StrokeThickness=1.6,
                StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
                HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
            chip.Child=plus;
            Action refresh=delegate{
                Color c=current();
                bool active=selected();
                custom.BorderBrush=active?(Brush)owner.Resources["Blue"]:Brushes.Transparent;
                chip.Background=active?(Brush)TidePalette.Ink(c):spectrum;
                plus.Stroke=active&&!ShellColors.LightInk(c)?Brushes.Black:Brushes.White;
                custom.ToolTip=Ui.T("自定义颜色","Custom color")+"  "+ShellColors.Hex(c);
            };
            refreshers.Add(refresh);
            refresh();
            custom.Click+=delegate{
                opener=custom;
                commit=delegate(Color c){write(c);refresh();};
                ((TextBlock)owner.FindName("ColorTitle")).Text=title();
                body.IsEnabled=false;
                overlay.Visibility=Visibility.Visible;
                hue=215.0/360;
                SetColor(current(),true);
                hex.Focus();hex.SelectAll();
            };
        }
        internal void Refresh(){foreach(var refresh in refreshers)refresh();}
        internal bool HandleKey(Key key){
            if(commit==null)return false;
            if(key!=Key.Escape&&key!=Key.Enter)return false;
            if(key==Key.Escape||!(Keyboard.FocusedElement is Button)){
                Dismiss(key==Key.Enter);
                return true;
            }
            return false;
        }
        void Dismiss(bool accept){
            Color c=default(Color);
            if(commit==null||(accept&&!ShellColors.Parse(hex.Text,out c)))return;
            var save=commit;
            commit=null;
            overlay.Visibility=Visibility.Collapsed;
            body.IsEnabled=true;
            opener.Focus();
            if(accept)save(c);
        }
        void Validate(bool valid){
            apply.IsEnabled=valid;
            ((TextBlock)owner.FindName("ColorError")).Text=valid?"":Ui.T("输入 6 位十六进制色值，如 #20304A","Enter six hex digits, such as #20304A");
            ((Border)owner.FindName("HexOutline")).BorderBrush=Brush(valid?"#D3DDE8":"#E3737B");
        }
        void SetColor(Color c,bool rewrite){
            double r=c.R/255.0,g=c.G/255.0,b=c.B/255.0;
            val=Math.Max(Math.Max(r,g),b);
            double range=val-Math.Min(Math.Min(r,g),b);
            sat=val==0?0:range/val;
            if(range>0){
                double sector=val==r?(g-b)/range:val==g?2+(b-r)/range:4+(r-g)/range;
                hue=(sector+6)%6/6;
            }
            Draw(c,rewrite);
        }
        Color Hsv(double s,double v){
            Func<double,byte> channel=n=>{
                double k=(n+6*hue)%6;
                return (byte)Math.Round(255*v*(1-s*Math.Max(0,Math.Min(1,Math.Min(k,4-k)))));
            };
            return Color.FromRgb(channel(5),channel(3),channel(1));
        }
        void Select(Grid area,Point cursor){
            if(area.ActualWidth<=0||area.ActualHeight<=0)return;
            double x=Math.Max(0,Math.Min(1,cursor.X/area.ActualWidth));
            if(area==hueStrip)hue=x;
            else{sat=x;val=1-Math.Max(0,Math.Min(1,cursor.Y/area.ActualHeight));}
            Draw(Hsv(sat,val),true);
        }
        void MoveMarkers(){
            Canvas.SetLeft(marker,sat*field.ActualWidth-7);
            Canvas.SetTop(marker,(1-val)*field.ActualHeight-7);
            Canvas.SetLeft(hueMarker,hue*hueStrip.ActualWidth-9);
        }
        void Draw(Color color,bool rewrite){
            if(rewrite){
                syncing=true;
                try{hex.Text=ShellColors.Hex(color);}finally{syncing=false;}
                if(!apply.IsEnabled)Validate(true);
            }
            field.Background=hueMarker.Fill=new SolidColorBrush(Hsv(1,1));
            marker.Fill=((Border)owner.FindName("ColorSample")).Background=new SolidColorBrush(color);
            MoveMarkers();
        }
    }
}
