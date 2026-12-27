using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TideDock {
    internal sealed partial class DockWindow {
        static void TestActiveMarker(){
            const int width=560,height=150;
            bool motion=SystemParameters.ClientAreaAnimation;
            foreach(bool compact in new[]{false,true}){
                string mode=compact?"compact floating":"regular aurora";
                var pref=SamplePreferences();
                pref.Pins=pref.Pins.Take(2).ToList();
                pref.MenuBar=true;
                pref.ShowDownloads=pref.ShowDesktop=pref.ShowBin=pref.Labels=pref.Magnify=false;
                pref.DockStyle=compact?StyleOptions.Floating:StyleOptions.Aurora;
                pref.Accent=9;
                pref.ActiveMarker=true;
                pref.Indicators=false;
                pref.LineIndicators=compact;
                pref.ClickEffect=StyleOptions.Sparkle;
                var scene=new Catalog(pref);
                scene.Rebuild(SampleWindows());
                int first=scene.Items.FindIndex(i=>i.Key=="sample-0");
                int hover=scene.Items.FindIndex(i=>i.Key=="sample-1");
                int a=scene.Items.FindIndex(i=>i.Key=="running-a");
                int b=scene.Items.FindIndex(i=>i.Key=="running-b");
                var shelf=new Shelf(scene){Compact=compact};
                shelf.Measure(new Size(width,height));
                shelf.Arrange(new Rect(0,0,width,height));
                shelf.Reset(width);
                double now=0;
                Func<int,bool> step=dt=>shelf.Step(now+=dt,dt,true,0,hover,true);
                Func<bool> idle=()=>{
                    for(int i=0;i<48;i++)step(16);
                    return !step(16);
                };
                Func<int,int,byte[]> rows=(y,count)=>{
                    shelf.UpdateLayout();
                    var image=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
                    image.Render(shelf);
                    var pixels=new byte[width*4*count];
                    image.CopyPixels(new Int32Rect(0,y,width,count),pixels,width*4,0);
                    return pixels;
                };
                step(2000);
                // Compare the same row with no indicators, with ordinary running
                // indicators, and with a foreground application.
                int band=height-(compact?9:15);
                int upper=height-(compact?12:19);
                int unit=compact?31:(int)pref.Size;
                var bare=rows(band,1);
                pref.Indicators=true;
                shelf.InvalidateVisual();
                var indicators=rows(band,1);
                var above=rows(upper,1);
                Func<byte[],int,bool> ink=(pixels,x)=>{
                    for(int k=x*4;k<x*4+4;k++)if(Math.Abs(pixels[k]-bare[k])>16)return true;
                    return false;
                };
                Func<byte[],int,int> length=(pixels,index)=>{
                    int x=(int)shelf.Center(index),r=(int)(unit*.42);
                    return Enumerable.Range(x-r,2*r+1).Count(col=>ink(pixels,col));
                };
                Func<int,bool> wide=index=>length(rows(band,1),index)>unit*.49;
                Check(length(indicators,first)>0&&length(indicators,first)<unit*.4&&
                    length(indicators,b)>0&&length(indicators,b)<unit*.4,mode+" keeps ordinary indicators short");
                shelf.SetActive("sample-0");
                Check(idle()&&wide(first)&&!ink(rows(band,1),(int)shelf.Center(first))&&
                    shelf.Selected==hover&&rows(upper,1).SequenceEqual(above),
                    mode+" replaces the running dots with one split foreground pill on the same row");
                shelf.SetActive("running-b");
                step(22);
                var moving=rows(band,1);
                int left=(int)shelf.Center(first)+unit/2, right=(int)shelf.Center(b)-unit/2;
                bool between=Enumerable.Range(left,right-left).Any(x=>ink(moving,x)&&!ink(indicators,x));
                Check(between==motion&&idle()&&wide(b)&&!wide(first)&&ink(rows(band,1),(int)shelf.Center(b))&&
                    rows(upper,1).SequenceEqual(above),mode+" moves to one solid pill and respects system motion settings");

                pref.ActiveMarker=false;
                Check(idle()&&rows(band,1).SequenceEqual(indicators),
                    mode+" disabling the marker preserves ordinary indicators");
                pref.ActiveMarker=true;
                pref.Indicators=false;
                shelf.InvalidateVisual();
                Check(idle()&&rows(band,1).SequenceEqual(bare),mode+" disabling all indicators also hides the marker");
                pref.Indicators=true;
                Check(idle()&&wide(b),mode+" remembers focus when indicators return");

                shelf.Drag=a;
                shelf.DropIndex=b;
                shelf.DragX=shelf.Center(b);
                for(int i=0;i<36;i++)step(16);
                Check(wide(a),mode+" keeps the marker attached when another icon pushes it aside");
                shelf.ClearDrag();
                Check(scene.MoveWithinSection(a,b)&&idle()&&wide(a)&&!wide(b),mode+" follows the key after a completed drop");
                scene.Items[a].Windows.Clear();
                Check(idle()&&length(rows(band,1),a)==0,mode+" clears stale focus after the last window closes and goes idle");

                shelf.SetActive(null);
                step(16);
                int top=height-(compact?14+31:22+(int)pref.Size);
                var sky=rows(top-16,16);
                var interior=rows(top+5,6);
                shelf.Bounce(first,now);
                bool changed=step(170);
                bool stars=!sky.SequenceEqual(rows(top-16,16));
                Check(changed==motion&&stars==motion&&interior.SequenceEqual(rows(top+5,6)),
                    mode+" sparkle draws above the icon only when animations are enabled");
                Check(idle()&&sky.SequenceEqual(rows(top-16,16)),mode+" sparkle leaves no pixels or scheduled frames");
                pref.ClickEffect=StyleOptions.Comet;
                shelf.Bounce(first,now);
                step(120);
                var arc=rows(top-16,16);
                step(80);
                Check((!sky.SequenceEqual(arc))==motion&&(!arc.SequenceEqual(rows(top-16,16)))==motion,
                    mode+" comet travels above the icon with system animations enabled");
                Check(idle()&&sky.SequenceEqual(rows(top-16,16)),mode+" comet ends cleanly without a background loop");
            }
        }
    }
}
