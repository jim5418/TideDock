using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace TideDock {
    internal static partial class Panel {
        static Action BindMenuTabs(Window w,ScrollViewer scroll){
            var effects=(RadioButton)w.FindName("EffectsTab");
            Action<string,bool> show=(id,value)=>{
                ((FrameworkElement)w.FindName(id)).Visibility=value?Visibility.Visible:Visibility.Collapsed;
            };
            Action update=delegate{
                bool menu=((RadioButton)w.FindName("NavMenu")).IsChecked==true;
                bool motion=effects.IsChecked==true;
                show("MenuTabs",menu);
                show("ResetMenu",menu&&!motion);
                show("ResetMotion",menu&&motion);
                show("MenuLocation",!motion);show("MenuAppearance",!motion);show("MenuLinks",!motion);
                show("EffectRows",motion);show("MotionHelp",motion);
                ((Grid)w.FindName("MenuScene")).Height=motion?103:92;
                scroll.ScrollToTop();
            };
            effects.Checked+=delegate{update();};
            ((RadioButton)w.FindName("AppearanceTab")).Checked+=delegate{update();};
            return update;
        }

        static void BindMotion(Window w,Preferences p,Action save,SurfacePicker picker,MenuStripPreview preview){
            var enable=(CheckBox)w.FindName("MenuEffects");
            var choices=(StackPanel)w.FindName("MotionChoices");
            var colors=(StackPanel)w.FindName("MotionColors");
            var follow=(RadioButton)w.FindName("MatchAccent");
            var play=(Button)w.FindName("TryMotion");
            bool syncing=false;
            Func<string,int,RadioButton> find=(group,i)=>(RadioButton)w.FindName(group+i);
            Action sync=delegate{
                syncing=true;
                try{
                    enable.IsChecked=p.MenuEffects;
                    choices.IsEnabled=play.IsEnabled=p.MenuEffects;
                    choices.Opacity=p.MenuEffects?1:.55;
                    find("MenuHover",p.MenuHover).IsChecked=true;
                    find("MenuClick",p.MenuClick).IsChecked=true;
                    find("MenuOpenEffect",p.MenuOpenEffect).IsChecked=true;
                    follow.IsChecked=p.MenuAccent<0;
                    for(int i=0;i<TidePalette.Count;++i)find("MenuTint",i).IsChecked=i==p.MenuAccent;
                    ((Slider)w.FindName("MenuStrength")).Value=p.MenuStrength;
                }finally{syncing=false;}
            };
            Action commit=delegate{
                if(syncing)return;
                sync();
                save();
                if(p.MenuEffects)preview.Simulate();
            };
            Action<string,int,Action<int>> bind=(group,count,set)=>{
                for(int i=0;i<count;i++){
                    int v=i;
                    var option=find(group,i);
                    option.Checked+=delegate{
                        if(syncing)return;
                        set(v);
                        commit();
                    };
                }
            };
            for(int i=0;i<TidePalette.Count;++i){
                var c=TidePalette.Accent(i);
                var choice=new RadioButton{Style=(Style)w.Resources["Tint"],GroupName="MenuTint",
                    Background=TidePalette.Ink(c),Foreground=ShellColors.LightInk(c)?Brushes.White:Brushes.Black,
                    ToolTip=TidePalette.Name(i)};
                AutomationProperties.SetName(choice,TidePalette.Name(i));
                colors.Children.Add(choice);
                w.RegisterName("MenuTint"+i,choice);
            }
            picker.BindCustom("MenuTint",colors,()=>p.MenuAccent,v=>{p.MenuAccent=v;commit();});
            bind("MenuHover",3,v=>p.MenuHover=v);
            bind("MenuClick",3,v=>p.MenuClick=v);
            bind("MenuOpenEffect",3,v=>p.MenuOpenEffect=v);
            bind("MenuTint",TidePalette.Count,v=>p.MenuAccent=v);
            follow.Checked+=delegate{if(!syncing){p.MenuAccent=-1;commit();}};
            enable.Click+=delegate{p.MenuEffects=enable.IsChecked==true;commit();};
            play.Click+=delegate{preview.Simulate();};
            var defaults=new Preferences();
            SliderFor(w,"MenuStrength",p.MenuStrength,defaults.MenuStrength,"0'%'",v=>{
                if(!syncing){p.MenuStrength=v;save();}
            });
            ((Button)w.FindName("ResetMotion")).Click+=delegate{
                p.CopyMenuEffects(defaults);
                commit();
            };
            sync();
        }
    }
}
