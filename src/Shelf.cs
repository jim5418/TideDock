using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;

namespace TideDock {
    // The icon positions and their hit areas come from the same continuous layout.
    internal sealed partial class Shelf : FrameworkElement {
        readonly Catalog catalog;
        Preferences P {get{return catalog.Pref;}}
        int Count { get {return catalog.Items.Count;} }
        double[] centers={},sizes={},targets={};
        bool[] breaks={};
        double width,unit, gap, inset,group;
        double reveal, bounce, kickAt=-9999;
        int hot=-1, kick=-1;
        public int Drag=-1,DropIndex=-1;
        double[] slide={};
        public void ClearDrag(){
            // A drop may change indices without changing the foreground app.
            if(Drag>=0)markerIndex=-1;
            Drag=DropIndex=-1;
            Array.Clear(slide,0,slide.Length);
        }
        public bool Compact;
        public bool NoLabel;
        public string FileHint;
        double statusWidth,restWidth,left,compactOffset;
        int statusIndex;
        public double LeftEdge {get{return left;}}
        public Rect StatusRect {get; private set;}
        public int StatusAt(Point pt){
            if(Peek>=0||reveal<.65||statusWidth==0||pt.X<StatusRect.Left||pt.X>StatusRect.Right)return -1;
            double py=ActualHeight-pt.Y-(1-reveal)*(unit+(Compact?15:23)+29);
            if(py<StatusRect.Top-5||py>StatusRect.Bottom+5)return -1;
            return StatusArea.Hit(StatusRect,new Point(pt.X,Math.Max(StatusRect.Top,Math.Min(StatusRect.Bottom,py))),P);
        }
        public bool InStatusColumn(double x){
            return statusWidth>0&&x>=StatusRect.Left-6&&x<=StatusRect.Right+6;
        }
        public Func<string,int> Badge;
        public int Peek=-1;
        public double DragX;
        public double Progress {get{return reveal;}}
        public double Total {get{return width;}}
        public double BaseWidth {get{return restWidth;}}
        public double BaseHeight {get{return unit + compactOffset * 2 + 31;}}
        public double HitHeight {get{return Compact?50:MaxSize()+32;}}
        double IconBaseline {get{return Compact?14:22;}}
        double IconHeight(double size){return size+(size-unit)*.135;}
        // Use the fitted row's peak, independent of which icon is still animating.
        // Leave room for the plate at rest and the badge on a magnified icon.
        internal double PreviewOffset {
            get {
                if(Compact)return 54;
                double peak=unit*(P.Magnify?P.Zoom:1);
                double clearance=Math.Max(11,peak*.39*.22+2);
                return Math.Ceiling(Math.Max(BaseHeight+6,IconBaseline+IconHeight(peak)+clearance));
            }
        }
        public int Selected {get{return hot;}}
        public double Center(int index){return centers[index];}
        public Shelf(Catalog c){
            catalog=c;RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.Linear);
            Focusable=true;Cursor=System.Windows.Input.Cursors.Hand;
        }
        public void Reset(double screen){
            int n=Count;centers=new double[n];sizes=new double[n];targets=new double[n];breaks=new bool[n];
            slide=new double[n];
            statusWidth=StatusArea.WidthFor(P);
            if(statusWidth>0)statusWidth+=12;
            statusIndex=n>0&&catalog.Items[n-1].Key=="#desktop"?n-1:n;
            int dividers=0;
            for(int i=1;i<n;i++){
                breaks[i]=(i!=statusIndex||statusWidth==0)&&catalog.Items[i].Section!=catalog.Items[i-1].Section;
                if(breaks[i])dividers++;
            }
            double zoom=P.Magnify?P.Zoom-1:0;
            double normal=Math.Max(4,Math.Min(P.Size,
                (screen-40-statusWidth)/(1.205*n+(statusWidth>0?5.7:2.9)*zoom+.285+.28*dividers)));
            // Compress vertically under shell flyouts. Preserve each button's horizontal
            // position so a second click on the clock still hits the clock.
            unit=Compact?Math.Min(normal,31):normal;
            compactOffset=(normal-unit)*.5;
            gap=normal*.205+2*compactOffset;inset=normal*.245+compactOffset;group=normal*.28;
            restWidth=n*(unit+gap)-gap+2*inset+dividers*group+statusWidth;
            for(int i=0;i<n;i++)sizes[i]=unit;
            PrepareFaces();cachedLabel=null;
            Place(screen); hot=-1; kick=-1; bounce=0; clickPhase=-1; lightLevel=0;
            markerIndex=-1; markerLevel=0;
            InvalidateVisual();
        }
        double MaxSize(){double m=unit;foreach(double s in sizes)m=Math.Max(m,s);return m;}
        double Span(double focus,double scale, bool assign) {
            double w=inset*2-gap+statusWidth;
            for(int i=0;i<Count;i++){
                double dist=i-focus;
                if(statusWidth>0&&(i<statusIndex)!=(focus<statusIndex-.5))dist+=dist>=0?statusWidth/(unit+gap):-statusWidth/(unit+gap);
                double size=unit*(1+scale*Math.Exp(-.402*dist*dist));
                w+=size+gap+(breaks[i]?group:0);
                if(assign)targets[i]=size;
            }
            return w;
        }
        bool locked;
        double shift;
        public void HoldStatus(bool hold){
            hold=hold&&statusWidth>0;
            if(hold&&!locked){
                shift=left-(ActualWidth-restWidth)*.5;
                for(int i=0;i<statusIndex;i++)shift+=sizes[i]-unit;
            }
            locked=hold;
        }
        double LayoutLeft(double screen,double span,double[] values){
            // Expand around the pointer until it actually enters the system area.
            double x=(screen-span)*.5+shift;
            if(locked){
                x=(screen-restWidth)*.5+shift;
                for(int i=0;i<statusIndex;i++)x-=values[i]-unit;
            }
            return Math.Max(7,Math.Min(screen-span-7,x));
        }
        double Probe(double f,double scale){
            // Solve for the logical position underneath the pointer even while widths expand.
            double span=Span(f,scale,true);
            double x=LayoutLeft(ActualWidth,span,targets)+inset,prev=0;
            for(int i=0;i<Count;i++){
                if(i==statusIndex)x+=statusWidth;
                if(breaks[i])x+=group;
                double center=x+targets[i]*.5;
                if(i>=f) return i==0?center:prev+(center-prev)*(f-i+1);
                prev=center;x+=targets[i]+gap;
            }
            return prev;
        }
        void Place(double screen){
            width=2*inset-gap+statusWidth;
            for(int i=0;i<Count;i++)width+=sizes[i]+gap+(breaks[i]?group:0);
            left=LayoutLeft(screen,width,sizes);
            double x=left+inset;
            StatusRect=Rect.Empty;
            activeIndex=-1;
            for(int i=0;i<=Count;i++){
                if(i==statusIndex&&statusWidth>0){
                    double h=Compact?40:Math.Min(50,unit+12);
                    StatusRect=new Rect(x+6-(i==Count?gap/2:compactOffset),ActualHeight-(Compact?4:8)-(unit+(Compact?15:23)+h)/2,statusWidth-12,h);
                    x+=statusWidth;
                }
                if(i==Count)break;
                if(activeKey!=null&&catalog.Items[i].Key==activeKey&&catalog.Items[i].Windows.Count>0)activeIndex=i;
                if(breaks[i])x+=group;centers[i]=x+sizes[i]/2;x+=sizes[i]+gap;
            }
        }
        public int Closest(double x){
            int i=0;
            while(i<Count-1&&x>(centers[i]+centers[i+1])*.5)i++;
            return i;
        }
        public void Bounce(int index,double now){
            kickAt=now;
            kick=SystemParameters.ClientAreaAnimation&&P.ClickEffect!=StyleOptions.Still&&index>=0&&index<Count?index:-1;
        }
        static double Follow(double a,double b,double dt,double tau){
            if(Math.Abs(b-a)<.005)return b;
            return a+(b-a)*(1-Math.Exp(-dt/tau));
        }
        public bool Step(double now,double dt,bool show,double pointer,int selection,bool hover,double? previewX=null){
            if(sizes.Length!=Count)Reset(ActualWidth);
            if(Drag>=0&&Drag<Count){
                // Freeze the hit targets as icons slide aside to show the drop slot.
                for(int i=0;i<Count;i++){
                    int slot=i;
                    if(DropIndex>=0&&DropIndex<Count){
                        if(i>Drag&&i<=DropIndex)slot--;
                        if(i<Drag&&i>=DropIndex)slot++;
                    }
                    slide[i]=Follow(slide[i],centers[slot]-centers[i],dt,45);
                }
                InvalidateVisual();
                return true;
            }
            bool dirty=false;
            if(!locked&&shift!=0){shift=Follow(shift,0,dt,45);dirty=true;}
            double r=Follow(reveal,show?1:0,dt,show?52:48);
            if(r!=reveal){reveal=r;dirty=true;}
            double scale=show&&hover&&P.Magnify?(Compact?Math.Min(.18,P.Zoom-1):P.Zoom-1):0;
            double focus=selection;
            // Keep the same fractional magnification under the original pointer
            // while travelling to a preview. Snapping to an integer shifts icons.
            if((selection<0||previewX.HasValue)&&scale>0) {
                pointer=previewX??pointer;
                double lo=0,hi=Count-1;
                for(int j=0;j<11;j++){
                    double f=(lo+hi)*.5;
                    if(Probe(f,scale)<pointer)lo=f;else hi=f;
                }
                focus=(lo+hi)*.5;
            }
            Span(focus,scale,true);
            for(int i=0;i<Count;i++){
                double s=Follow(sizes[i],targets[i],dt,selection>=0?45:24);
                if(sizes[i]!=s)dirty=true;
                sizes[i]=s;
            }
            Place(ActualWidth);
            int h=show&&hover?(selection<0?Closest(pointer):selection):-1;
            if(hot!=h){dirty=true;hot=h;}
            if(StepEffects(now,dt,h,show&&Peek<0))dirty=true;
            if(dirty||Drag>=0)InvalidateVisual();
            return dirty;
        }

        static readonly Dictionary<string,Brush> palette=new Dictionary<string,Brush>();
        static Brush B(string hex){
            Brush b;if(!palette.TryGetValue(hex,out b)){
                if(hex.Contains("/")){
                    string[] a=hex.Split('/');
                    var g=new LinearGradientBrush(){StartPoint=new Point(.5,0),EndPoint=new Point(.5,1)};
                    for(int i=0;i<a.Length;i++)g.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#"+a[i]),(double)i/(a.Length-1)));
                    b=g;
                }else b=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+hex));
                b.Freeze();palette.Add(hex,b);
            }
            return b;
        }
        static Pen Line(string hex,double size){var p=new Pen(B(hex),size);p.Freeze();return p;}
        static Rect Grow(Rect rect,double px,double y){
            rect.Inflate(px,px);rect.Offset(0,y);return rect;
        }
        static void Round(DrawingContext d,Rect r,double radius,string fill,string edge=null,double weight=1){
            d.DrawRoundedRectangle(fill==null?null:B(fill),edge==null?null:Line(edge,weight),r,radius,radius);
        }
        static void Shade(DrawingContext d,Rect r,double radius,bool small){
            if(small){
                Round(d,Grow(r,2,2),radius+2,"0609112D"); Round(d,Grow(r,1,1.5),radius+1,"0C061434");
                Round(d,Grow(r,.25,1),radius,"10081834");
            }else{
                Round(d,Grow(r,4,1.5),radius+4,"05001129");Round(d,Grow(r,1.5,1),radius+1.5,"08001129");
            }
        }
        FormattedText Text(string text,double size,Brush brush,FontWeight? weight=null){
            return new FormattedText(text,CultureInfo.GetCultureInfo(Ui.T("zh-CN","en-US")),FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI, Microsoft YaHei UI"),FontStyles.Normal,weight??FontWeights.Medium,FontStretches.Normal),size,brush,VisualTreeHelper.GetDpi(this).PixelsPerDip);
        }
        // Cache each static icon face once. Motion draws one textured rectangle;
        // indicators and badges stay live and independent of the base texture.
        sealed class Face { public BitmapSource Source, Image; }
        readonly Dictionary<string,Face> faces=new Dictionary<string,Face>();
        internal void RefreshLabels(){
            cachedLabel=null;
            // Only a missing icon can have a localized initial baked into its face.
            foreach(var item in catalog.Items)
                if(item.Icon==null&&item.Key!="#start"&&item.Key!="#desktop")faces.Remove(item.Key);
            PrepareFaces();
            InvalidateVisual();
        }
        void PrepareFaces(){
            if(faces.Count>90)faces.Clear();
            foreach(var item in catalog.Items){
                Face cached;
                if(faces.TryGetValue(item.Key,out cached)&&cached.Source==item.Icon)continue;
                try{
                    var v=new DrawingVisual();
                    using(var dc=v.RenderOpen())PaintFace(dc,item,new Rect(6,6,80,80));
                    var image=new RenderTargetBitmap(184,184,192,192,PixelFormats.Pbgra32);
                    image.Render(v);image.Freeze();
                    faces[item.Key]=new Face{Source=item.Icon,Image=image};
                }catch { faces.Remove(item.Key); }
            }
        }
        void DrawIcon(DrawingContext d,Entry item,Rect rect) {
            Face cached;
            if(faces.TryGetValue(item.Key,out cached)&&cached.Source==item.Icon){
                rect.Inflate(rect.Width*.075,rect.Height*.075);
                d.DrawImage(cached.Image,rect);
            }else PaintFace(d,item,rect);
        }
        Brush plate,statusTint,peekTint;
        Pen markerEdge;
        string lastDockColor;
        double lastOpacity;
        bool lastDark;
        void UpdateBrushes(){
            bool dark=P.Dark;
            if(plate!=null&&lastOpacity==P.BarOpacity&&lastDark==dark&&lastDockColor==P.DockColor)return;
            lastOpacity=P.BarOpacity;lastDark=dark;lastDockColor=P.DockColor;
            if(String.IsNullOrEmpty(lastDockColor)){
                plate=B(dark?"252936/212634/1C202C":"F8FAFF/F1F6FB/E8EEF6").Clone();
                statusTint=B(dark?"192132":"F4F9FF").Clone();
                peekTint=B(dark?"E0333848":"EAF5F8FF");
                markerEdge=null;
            }else{
                // Only retain the current custom tint. Dragging in the picker
                // must not add a brush for every intermediate RGB to palette.
                Color tint=P.DockBackground;
                plate=new SolidColorBrush(tint);
                statusTint=new SolidColorBrush(tint);
                peekTint=new SolidColorBrush(Color.FromArgb((byte)(dark?224:234),tint.R,tint.G,tint.B));
                peekTint.Freeze();
                // Give accent lines a hairline edge when they match the plate.
                markerEdge=Line(dark?"A8FFFFFF":"98101A31",.75);
            }
            plate.Opacity=lastOpacity/100;plate.Freeze();
            statusTint.Opacity=Math.Max(0,(48-lastOpacity)/100);statusTint.Freeze();
        }
        string previousLabel;
        FormattedText cachedLabel;
        void PaintFace(DrawingContext d,Entry item,Rect rect) {
            double s=rect.Width, radius=s*.231;
            string key=item.Key;
            bool isStart=key=="#start",tile=!item.Stack;
            bool full=key=="weixin"||key=="wechat"||key=="cursor"||key=="youdaodict"||key=="wemeetapp"||key=="asusmyasus";
            if(tile) {
                Shade(d,rect,radius,true);
                if(!full||item.Icon==null)Round(d,rect,radius,isStart?"57CEFD/1789F7/0961E4":"FFFFFF/FAFBFD/EEF1F5","50FFFFFF",.65);
            }
            if(isStart) {
                double side=.254*s,h=.032*s;
                for(int r=0;r<2;r++) for(int c=0;c<2;c++)
                    Round(d,new Rect(rect.X+s*.23+c*(side+h),rect.Y+s*.23+r*(side+h),side,side),s*.014,"FFFFFF");
            } else if(key=="#desktop"){
                d.PushTransform(new TranslateTransform(rect.X,rect.Y));
                d.PushTransform(new ScaleTransform(s/100,s/100));
                Round(d,new Rect(0,0,100,100),23,"56D9E7/1DABC8/18619D");
                Round(d,new Rect(12,19,76,51),6,"FFFFFF");
                Round(d,new Rect(16.5,23.5,67,39.5),2,"273B8F/796FD6/F2B6C0");
                d.DrawEllipse(B("FFEBC3"),null,new Point(64,36),6,6);
                d.DrawGeometry(B("6D72C4"),null,Geometry.Parse("M17 55 L40 36 L61 56 L74 46 L83 56 L83 62 L17 62Z"));
                d.DrawGeometry(B("244591"),null,Geometry.Parse("M17 55 L32 46 L54 58 L66 53 L83 60 L83 63 L17 63Z"));
                Round(d,new Rect(44,69,12,11),1,"FFFFFF");
                Round(d,new Rect(31,78,38,4.5),2,"FFFFFF");
                d.Pop();d.Pop();
            } else if(item.Icon!=null){
                var b=item.Icon;
                double factor=(!tile||full)?1:(key=="chatgpt"?.766:key=="chrome"||key=="msedge"?.826:.79);
                double f=factor*s/Math.Max(b.PixelWidth,b.PixelHeight);
                double w=f*b.PixelWidth,h=f*b.PixelHeight;
                if(full)d.PushClip(new RectangleGeometry(rect,radius,radius));
                d.DrawImage(b,new Rect(rect.X+(s-w)*.5,rect.Y+(s-h)*.5,w,h));
                if(full)d.Pop();
            } else {
                string name=item.DisplayName;
                string initial=String.IsNullOrWhiteSpace(name)?"?":StringInfo.GetNextTextElement(name).ToUpperInvariant();
                var t=Text(initial,s*.52,B("2464CD"));
                d.DrawText(t,new Point(rect.X+(s-t.Width)*.5,rect.Y+(s-t.Height)*.5));
            }
            if(tile)Round(d,Grow(rect,-.4,0),radius-.4,null,"88FFFFFF/11FFFFFF/1A223556",.8);
        }
        void DrawBadge(DrawingContext d,Entry entry,Rect rect){
            if(!P.Badges)return;
            int count=Badge==null?0:Badge(entry.Key);if(count==0)return;
            double height=count<0?Math.Max(10,rect.Width*.27):Math.Max(15,rect.Width*.39);
            var label=count<0?null:Text(count>99?"99+":count.ToString(),height*.68,Brushes.White);
            double w=label==null?height:Math.Max(height,label.Width+7);
            var tag=new Rect(rect.Right-w*.64,rect.Top-height*.22,w,height);
            Round(d,tag,height/2,"FF544A/F02034","FCFFFFFF",1.25);
            if(label!=null)d.DrawText(label,new Point(tag.X+(w-label.Width)/2,tag.Y+(height-label.Height)/2-.25));
        }
        protected override void OnRender(DrawingContext d){
            if(reveal<=0||Count!=sizes.Length)return;
            UpdateBrushes();
            if(Peek>=0&&Peek<Count){
                var tiny=new Rect(ActualWidth/2-19,ActualHeight-55+60*(1-reveal),38,38);
                Shade(d,Grow(tiny,6,0),15,true);
                d.DrawRoundedRectangle(peekTint,Line("BFFFFFFF",.8),Grow(tiny,6,0),15,15);
                DrawIcon(d,catalog.Items[Peek],tiny);DrawBadge(d,catalog.Items[Peek],tiny);
                return;
            }
            double bottom=ActualHeight-(Compact?4:8), h=unit+(Compact?15:23), baseline=ActualHeight-IconBaseline;
            var bar=new Rect(left,bottom-h,width,h);double radius=h*.335;
            double dy=(1-reveal)*(h+29);
            d.PushTransform(new TranslateTransform(0,dy));
            bool fade=reveal<.59;
            if(fade)d.PushOpacity(Math.Min(1,reveal*1.7));
            // A transparent hit strip fills the short trip between the edge and the icons.
            d.DrawRectangle(B("01000000"),null,new Rect(left,bar.Top,width,h+9));
            DrawSurface(d,bar,radius);
            if(statusWidth>0){
                if(statusIndex>0&&P.DockStyle!=StyleOptions.Floating)Round(d,new Rect(StatusRect.X-5,bar.Top+11,1,h-22),.5,lastDark?"43ECF5FF":"32303C53");
                if(P.BarOpacity<48){
                    d.DrawRoundedRectangle(statusTint,null,Grow(StatusRect,2,0),11,11);
                }
                StatusArea.Draw(d,StatusRect,P);
            }
            for(int i=0;i<Count;i++){
                if(breaks[i]&&P.DockStyle!=StyleOptions.Islands&&P.DockStyle!=StyleOptions.Floating){
                    double x=(centers[i]-sizes[i]*.5)-(group+gap)*.5;
                    Round(d,new Rect(x-.6,bar.Top+14,.75,Math.Max(1,h-28)),.6,lastDark?"43ECF5FF":"32303C53");
                    Round(d,new Rect(x+.6,bar.Top+12,.75,Math.Max(1,h-24)),.35,"50FFFFFF");
                }
                if(Drag==i&&DropIndex>=0)continue;
                var item=catalog.Items[i]; double s=Drag>=0?unit:sizes[i],cx=centers[i]+slide[i];
                var rect=new Rect(cx-s*.5,baseline-IconHeight(s)-(kick==i?bounce:0),s,s);
                if(kick==i)DrawClick(d,rect);
                DrawIcon(d,item,rect);
                DrawBadge(d,item,rect);
            }
            if(P.Indicators)DrawIndicators(d,bottom-(Compact?4.5:6.6));
            if(Drag>=0&&Drag<Count){
                if(DropIndex>=0&&DropIndex<Count) {
                    double x=centers[DropIndex];
                    var slot=new Rect(x-unit*.5,baseline-unit,unit,unit);
                    Round(d,slot,unit*.23,"271478FF","911478FF",1.3);
                    Round(d,new Rect(x-unit*.25,baseline+4,unit*.5,3),1.5,"1478FF");
                    var lift=new Rect(DragX-unit*.55,baseline-unit*1.1-14,unit*1.1,unit*1.1);
                    DrawIcon(d,catalog.Items[Drag],lift);DrawBadge(d,catalog.Items[Drag],lift);
                }
            }else if((FileHint!=null||P.Labels)&&hot>=0&&hot<Count&&reveal>.73&&!Compact&&!NoLabel) {
                var item=catalog.Items[hot];
                string label=FileHint??item.DisplayName;
                if(cachedLabel==null||previousLabel!=label){
                    previousLabel=label;cachedLabel=Text(Ui.ShortLabel(label,34),13,B("FFFFFF"),FontWeights.Normal);
                }
                var txt=cachedLabel;
                double w=txt.Width+25,y=baseline-IconHeight(MaxSize())-43-(kick==hot?bounce:0);
                var box=new Rect(Math.Max(4,Math.Min(ActualWidth-w-4,centers[hot]-w*.5)),y,w,29);
                Shade(d,box,9,true);
                Round(d,box,9,"EE323743/EE232630","48FFFFFF",.75);
                d.DrawText(txt,new Point(box.X+(w-txt.Width)*.5,box.Y+(29-txt.Height)*.5-.3));
            }
            if(fade)d.Pop();d.Pop();
        }
    }
}
