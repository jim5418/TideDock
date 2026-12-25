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
        Action<string> commit;
        Button opener;
        double hue,sat,val;
        bool syncing;
        static readonly string[] palette={"#FFFFFF","#212634","#C4DFFF","#CFC4F8","#A9E4D5","#FFCAB2"};
        static readonly string[] names={"雪白","午夜","晴空","薰衣草","薄荷","蜜桃"};

        internal SurfacePicker(Window window){
            owner=window;
            overlay=(Grid)owner.FindName("ColorOverlay");
            body=(Grid)owner.FindName("SettingsBody");
            field=(Grid)owner.FindName("ColorField");
            hueStrip=(Grid)owner.FindName("ColorHue");
            marker=(Ellipse)owner.FindName("ColorMarker");
            hueMarker=(Ellipse)owner.FindName("HueMarker");
            hex=(TextBox)owner.FindName("ColorHex");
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
            var auto=Add(strip,id+"Auto","跟随 Windows 系统浅色或深色模式");
            auto.Width=86;
            auto.Margin=new Thickness(0,0,5,0);
            auto.FontSize=12.5;
            var label=new StackPanel{Orientation=Orientation.Horizontal};
            var half=new LinearGradientBrush(Colors.White,Color.FromRgb(38,51,74),0);
            half.GradientStops[0].Offset=half.GradientStops[1].Offset=.5;
            label.Children.Add(new Ellipse{Fill=half,Stroke=Brush("#8595AD"),Width=14,Height=14,Margin=new Thickness(0,0,5,0)});
            label.Children.Add(new TextBlock{Text="跟随系统",VerticalAlignment=VerticalAlignment.Center});
            auto.Content=label;
            auto.Click+=delegate{if(choice()!="")write("");};
            var buttons=new Button[palette.Length];
            var marks=new TextBlock[palette.Length];
            for(int i=0;i<palette.Length;i++){
                string value=palette[i];
                Button b=buttons[i]=Add(strip,id+"Swatch"+i,names[i]+"  "+value);
                var color=Brush(value);
                var circle=Circle(b,color);
                marks[i]=new TextBlock{Text="\uE73E",FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=12,
                    HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,
                    Foreground=ShellColors.LightInk(color.Color)?Brushes.White:Brush("#183761")};
                circle.Child=marks[i];
                b.Click+=delegate{if(choice()!=value)write(value);};
            }
            var custom=Add(strip,id+"Custom","自定义颜色");
            var spectrum=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(.9,1)};
            string[] stops={"#0CBBE9","#527EFF","#B653EC","#FF6491","#FFB529"};
            for(int i=0;i<stops.Length;i++)spectrum.GradientStops.Add(new GradientStop(Brush(stops[i]).Color,i*.25));
            var customChip=Circle(custom,spectrum);
            var plus=new Path{Data=Geometry.Parse("M0,5 H10 M5,0 V10"),StrokeThickness=1.6,
                StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
                HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
            customChip.Child=plus;
            custom.Click+=delegate{
                opener=custom;
                commit=write;
                ((TextBlock)owner.FindName("ColorTitle")).Text=id=="Menu"?"菜单栏颜色":"Dock 底板颜色";
                body.IsEnabled=false;
                overlay.Visibility=Visibility.Visible;
                hue=215.0/360;
                SetColor(background(),true);
                hex.Focus();hex.SelectAll();
            };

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
                bool other=!follow&&selected<0;
                custom.BorderBrush=other?blue:Brushes.Transparent;
                customChip.Background=other?(Brush)Brush(value):spectrum;
                plus.Stroke=other&&!ShellColors.LightInk(background())?text:Brushes.White;
                custom.ToolTip="自定义颜色  "+ShellColors.Hex(background());
            });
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
            if(accept)save(ShellColors.Hex(c));
        }
        void Validate(bool valid){
            apply.IsEnabled=valid;
            ((TextBlock)owner.FindName("ColorError")).Text=valid?"":"输入 6 位十六进制色值，如 #20304A";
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
