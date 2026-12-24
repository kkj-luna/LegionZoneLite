using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static LegionZoneLite.Firmware;

namespace LegionZoneLite;
internal sealed partial class MainWindow
{
    static readonly Dictionary<int,SolidColorBrush> ModeColors=new(){
        [1]=new(Color.FromRgb(61,156,255)),[2]=new(Color.FromRgb(246,250,255)),[3]=new(Color.FromRgb(255,60,70)),
        [255]=new(Color.FromRgb(169,138,255)),[0]=new(Color.FromRgb(145,159,177))};
    static SolidColorBrush ModeColor(int? mode)=>ModeColors.GetValueOrDefault(mode==Extreme?255:mode??0,ModeColors[0]);
    static string ModeLabel(int? mode)=>mode switch{1=>"安静模式",2=>"均衡模式",3=>"野兽模式",Extreme=>"自定义 · 超能模式",255=>"自定义模式",_=>"模式未识别"};
    const string Emblem="M 0,0 L 34,17 34,29 10,17 Z M 72,0 L 62,17 38,29 38,17 Z M 26,29 L 36,34 46,29 36,66 Z";
    UIElement Cockpit(){
        var face=new ConsoleFace{Width=1600,Height=750};
        var display=new Viewbox{Child=face,MaxHeight=468,Stretch=System.Windows.Media.Stretch.Uniform};
        var power=Live(()=>live.Power);power.HorizontalAlignment=HorizontalAlignment.Right;
        var header=Row((-1,T(info.Model,21,ink,true)),(-1,power));header.Margin=new Thickness(14,0,14,0);
        void Sync()=>face.SetMode(Displayed(Mode));
        modeUpdates.Add(Sync);updates.Add(Sync);
        updates.Add(()=>{
            face.SetData(info.Values,live.Cpu,live.Gpu,info.Memory);
            face.ToolTip=$"{ModeLabel(Displayed(Mode))} · 五维图仅为模式示意，非实测\nCPU  ·  {info.Processor}\n{live.Cpu}\nGPU  ·  {live.Gpu}\n内存  ·  {info.Memory}";
        });
        var manage=Btn("☰",()=>{extremeDetails=false;page=2;Render();});
        manage.ToolTip="管理方案";manage.Background=Brushes.Transparent;manage.FontSize=20;manage.Foreground=muted;
        System.Windows.Automation.AutomationProperties.SetName(manage,"管理方案");
        var strip=Row((58,T("Fn + Q",13,muted)),(-1,PerformanceModes()),(58,manage));
        strip.MaxWidth=740;
        return Stack(header,display,strip,Gap(new Border{Child=Controls()},10));
    }
    void PreviewModes(string folder){
        System.IO.Directory.CreateDirectory(folder);
        initialized=dark=true;page=0;
        foreach(int id in Parameters.Keys)machine.Bios.ExtremeDefaults[id]=1;
        info.Values=[32,68,54];info.Memory="17.3 / 32.0 GB";info.Storage="582.1 / 953.0 GB";info.Disk=61;
        live=new("58 °C   风扇 2100 RPM   3860 MHz","64 °C   72 W   1875 MHz   显存 4.1/8 GB   风扇 2400 RPM","已接电  ·  100%","","",new(){[Mode]=1,[Display]=0,[Charge]=2,[Pad]=0,[Machine.WindowsPower]=1},"界面预览  ·  使用模拟读数");
        Render();var root=(FrameworkElement)Content;
        foreach(var (id,name) in new[]{(1,"安静"),(2,"均衡"),(3,"野兽"),(Extreme,"自定义")}){
            previewMode=id;RepaintMode();root.Measure(new Size(1280,850));root.Arrange(new Rect(0,0,1280,850));root.UpdateLayout();
            var tiles=Descendants(root).OfType<Button>().Where(b=>b.Tag is int).ToArray();
            if(tiles.Length!=4||tiles.Any(b=>b.ActualWidth<140))throw new InvalidOperationException("模式入口布局异常");
            if(!Descendants(root).OfType<Button>().Any(b=>b.Tag is int key&&key==(id==Extreme?255:id)&&b.Foreground==ModeColor(id)))throw new InvalidOperationException("模式联动异常");
            var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap(1280,850,96,96,PixelFormats.Pbgra32);bitmap.Render(root);
            var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
            using var file=System.IO.File.Create(System.IO.Path.Combine(folder,$"Cockpit-{id}.png"));encoder.Save(file);
        }
    }
    sealed class ConsoleFace:FrameworkElement{
        int? mode;
        double?[] values=new double?[3];
        string cpu="—",gpu="—",memory="—";
        public void SetMode(int? value){if(mode==value)return;mode=value;InvalidateVisual();}
        public void SetData(double?[] data,string c,string g,string m){
            if(cpu==c&&gpu==g&&memory==m&&values.SequenceEqual(data))return;
            values=[..data];cpu=c;gpu=g;memory=m;InvalidateVisual();
        }
        static Point Polar(double x,double y,double radius,double angle){
            double a=angle*Math.PI/180;return new(x+radius*Math.Cos(a),y+radius*Math.Sin(a));
        }
        static StreamGeometry Sweep(double x,double y,double r,double start,double degrees,double inner){
            var path=new StreamGeometry();using(var g=path.Open()){
                Point At(double rad,double offset)=>Polar(x,y,rad,start+offset);
                g.BeginFigure(At(r,0),true,true);
                g.ArcTo(At(r,degrees),new(r,r),0,degrees>180,SweepDirection.Clockwise,true,false);
                g.LineTo(At(inner,degrees),true,false);
                g.ArcTo(At(inner,0),new(inner,inner),0,degrees>180,SweepDirection.Counterclockwise,true,false);
            }return path;
        }
        // Reuse the perforated dial face across both instruments and all samples.
        static readonly DrawingGroup Dots=BuildDots();
        static DrawingGroup BuildDots(){
            var dots=new DrawingGroup();using(var d=dots.Open()){
                for(int j=0;j<8;j++){
                    var brush=new SolidColorBrush(Color.FromArgb((byte)(36+14*j),195,209,222));
                    for(int i=0;i<192;i++)d.DrawEllipse(brush,null,Polar(0,0,141+5*j,i*360d/192),.95,.95);
                }
            }dots.Freeze();return dots;
        }
        protected override void OnRender(DrawingContext dc){
            var tint=ModeColor(mode);var c=tint.Color;var white=Hex("E4F1FA");var grey=Hex("949EA7");
            Color Light(byte a)=>Color.FromArgb(a,c.R,c.G,c.B);
            Brush A(byte a)=>new SolidColorBrush(Light(a));
            var dpi=VisualTreeHelper.GetDpi(this).PixelsPerDip;
            void Text(string value,double x,double y,double size,Brush brush,bool sport=false){
                var type=new Typeface(new FontFamily(sport?"Arial, Microsoft YaHei UI":"Segoe UI, Microsoft YaHei UI"),sport?FontStyles.Italic:FontStyles.Normal,sport?FontWeights.Bold:FontWeights.Normal,FontStretches.Normal);
                var t=new FormattedText(value,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,type,size,brush,dpi);
                dc.DrawText(t,new(x-t.Width/2,y-t.Height/2));
            }
            void Halo(double x,double y,double rx,double ry,byte opacity)=>dc.DrawEllipse(new RadialGradientBrush(Light(opacity),Light(0)),null,new(x,y),rx,ry);
            Halo(800,500,790,220,11);
            void Instrument(int index,double x,string telemetry){
                const double y=320;int side=index==0?-1:1;
                var center=new Point(x,y);var load=values[index];double sweep=Math.Clamp(load??0,0,100)*3.6;
                Halo(x,y,235,235,24);
                dc.DrawEllipse(new RadialGradientBrush(Color.FromRgb(31,32,38),Color.FromRgb(4,5,8)),new Pen(A(36),2),center,187,187);
                if(sweep>0){
                    var fill=new RadialGradientBrush();fill.GradientStops.Add(new(Light(0),0));fill.GradientStops.Add(new(Light(6),.47));fill.GradientStops.Add(new(Light(108),.82));fill.GradientStops.Add(new(Light(52),1));
                    dc.PushClip(Sweep(x,y,190,90,Math.Min(sweep,359.999),96));
                    dc.DrawEllipse(fill,new Pen(A(192),3),center,186,186);dc.Pop();
                    var end=Polar(x,y,145,90+sweep);Halo(end.X,end.Y,68,68,64);
                    dc.DrawLine(new Pen(tint,2.4),Polar(x,y,99,90+sweep),Polar(x,y,187,90+sweep));
                }
                dc.PushTransform(new TranslateTransform(x,y));dc.DrawDrawing(Dots);dc.Pop();
                dc.DrawEllipse(Hex("101015"),new Pen(new LinearGradientBrush(Light(113),Light(9),90),1.6),center,99,99);
                Text(load.HasValue?$"{load:F0}%":"—",x,y-20,55,white,true);Text(index==0?"CPU":"GPU",x,y+32,27,white,true);
                int? Read(string unit){
                    var m=System.Text.RegularExpressions.Regex.Match(telemetry,@"(\d+)\s*"+unit);
                    return int.TryParse(m.Groups[1].Value,out int n)?n:null;
                }
                var temp=Read("°C");var rpm=Read("RPM");var mhz=Read("MHz");
                // The temperature track tapers to zero at its lower end.
                dc.PushTransform(new TranslateTransform(x,y));dc.PushTransform(new ScaleTransform(-side,1));
                var band=Geometry.Parse("M -242,0 L -215,0 Q -207,177 -32,218 Q -225,191 -242,0 Z");
                dc.DrawGeometry(Hex("33373D"),null,band);
                if(temp is >0){double angle=82*Math.Clamp(temp.Value/100d,0,1);dc.PushClip(Sweep(0,0,260,98,angle,10));dc.DrawGeometry(new LinearGradientBrush(Light(90),c,90),null,band);dc.Pop();}
                dc.DrawLine(new Pen(white,2),new(-246,0),new(-214,0));dc.Pop();dc.Pop();
                Text(temp.HasValue?$"{temp}°C":"—",x+side*281,y-31,27,white);Text("0°C",x+side*8,y+219,22,grey);
                double tx=x+side*230;dc.DrawRoundedRectangle(null,new Pen(white,2.5),new(tx-4,y-44,8,20),4,4);dc.DrawEllipse(white,null,new(tx,y-23),6,6);
                void Metric(double xx,string value,string unit){
                    Text(value,xx-29,606,26,white,true);Text(unit,xx+48,606,24,grey,true);
                    dc.DrawLine(new Pen(A(50),2),new(xx-61,635),new(xx+61,635));dc.DrawLine(new Pen(A(190),2),new(xx-61,635),new(xx-7,635));
                }
                Metric(x-108,rpm?.ToString()??"—","RPM");Metric(x+108,mhz.HasValue?(telemetry.Contains('≈')?"≈":"")+$"{mhz.Value/1000d:F1}":"—","GHz");
            }
            Instrument(0,410,cpu);Instrument(1,1190,gpu);
            Halo(800,130,170,155,21);
            string[] labels=["散热","GPU","节能","静音","CPU"];
            Point Axis(int i,double r)=>Polar(800,132,r,-90+72*i);
            void Polygon(double[] radii,Brush? fill,Pen pen){
                var path=new StreamGeometry();using(var g=path.Open()){
                    g.BeginFigure(Axis(0,radii[0]),true,true);for(int i=1;i<5;i++)g.LineTo(Axis(i,radii[i]),true,false);
                }dc.DrawGeometry(fill,pen,path);
            }
            for(int r=60;r<=100;r+=10)Polygon([r,r,r,r,r],null,new Pen(A(33),1));
            for(int i=0;i<5;i++){
                var p=Axis(i,130);Text(labels[i],p.X,p.Y+12,18,grey);dc.DrawLine(new Pen(A(32),1),new(800,132),Axis(i,100));
            }
            // Illustrative mode silhouettes, never firmware limits or sensor readings.
            double[] profile=mode switch{1=>[55,48,93,96,54],2=>[73,73,73,73,73],3=>[94,96,42,38,96],Extreme=>[98,98,35,32,98],255=>[76,88,62,56,82],_=>[]};
            if(profile.Length>0){
                Polygon(profile,new LinearGradientBrush(Light(115),Light(43),90),new Pen(A(210),1.8));
                for(int i=0;i<5;i++)dc.DrawEllipse(tint,new Pen(white,1),Axis(i,profile[i]),3.5,3.5);
            }
            Text(mode==Extreme?"超能":ModeLabel(mode),800,128,19,white);Text("模式示意",800,152,15,grey);
            dc.DrawGeometry(A(38),null,Sweep(800,553,111,166,208,101));
            if(values[2] is double ram && ram>0)dc.DrawGeometry(new LinearGradientBrush(Light(65),c,0),null,Sweep(800,553,111,166,208*Math.Min(1,ram/100),101));
            for(int i=0;i<=40;i++)dc.DrawLine(new Pen(A(63),2),Polar(800,553,85,166+i*5.2),Polar(800,553,i%5==0?74:80,166+i*5.2));
            Text("DRAM",800,521,25,white,true);Text(values[2] is double v?$"{v:F0}%":"—",800,558,34,white,true);Text(memory,800,606,22,grey);
            var rim=new LinearGradientBrush();rim.GradientStops.Add(new(Light(0),0));rim.GradientStops.Add(new(Light(173),.5));rim.GradientStops.Add(new(Light(0),1));
            Halo(800,691,330,37,28);
            dc.DrawGeometry(null,new Pen(rim,3),Geometry.Parse("M 140,624 Q 250,774 460,706 Q 490,696 526,696 H 1074 Q 1110,696 1140,706 Q 1350,774 1460,624"));
            dc.DrawGeometry(null,new Pen(rim,1.6),Geometry.Parse("M 466,696 L 730,640 M 870,640 L 1134,696"));
        }
    }
}
