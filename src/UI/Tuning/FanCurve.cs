using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace LegionZoneLite;
internal sealed partial class MainWindow
{
    FanCurve? fanDraft;
    FanCurve? NewCurve(){
        var fans=machine.FanTables;
        if(fans.Count!=2||fans.Any(f=>!f.Valid)||fans[0].Points.Length!=fans[1].Points.Length)return null;
        return new FanCurve(fans.ToArray());
    }
    // Both fans move by the same number of firmware steps. The axis is their mean duty ratio.
    sealed class FanCurve(Machine.FanTable[] fans){
        public readonly int[][] Rpm=fans.Select(f=>f.Points.Select(p=>p.Rpm).ToArray()).ToArray();
        public int Count=>Rpm[0].Length;
        public int Offset(int i)=>(Rpm[0][i]-fans[0].Points[i].Rpm)/fans[0].Step;
        public double Ratio(int i)=>(Rpm[0][i]/(double)fans[0].Max+Rpm[1][i]/(double)fans[1].Max)/2;
        public double Step=>fans.Average(f=>f.Step/(double)f.Max);
        public (int Low,int High) Limits(int i){
            int low=int.MinValue,high=int.MaxValue;
            for(int k=0;k<2;k++){
                var f=fans[k];var (a,b)=f.Bounds(i,Rpm[k]);int start=f.Points[i].Rpm;
                low=Math.Max(low,(a-start)/f.Step);high=Math.Min(high,(b-start)/f.Step);
            }
            return (low,high);
        }
        public void Set(int i,int target){
            var (lo,hi)=Limits(i);Assign(i,Math.Clamp(target,lo,hi));
        }
        void Assign(int i,int offset){
            for(int k=0;k<2;k++)Rpm[k][i]=fans[k].Points[i].Rpm+offset*fans[k].Step;
        }
        public void Reset(){for(int i=0;i<Count;i++)Assign(i,0);}
        public void Restore(Dictionary<int,int> data){
            for(int i=0;i<Count;i++)if(data.Remove(-1000-i,out int offset)){
                if(offset is < -12000 or >12000)throw new InvalidDataException("风扇偏移无效");
                Assign(i,offset);
            }
            for(int i=0;i<Count;i++){
                var (lo,hi)=Limits(i);
                if(Offset(i)<lo||Offset(i)>hi)throw new InvalidDataException("方案曲线不符合本机风扇限制。");
            }
        }
    }
    UIElement InteractiveFans(FanCurve curve){
        const double top=24,height=240,left=54;
        var plot=new Canvas{Height=302,Margin=new Thickness(6,6,12,0),Background=Brushes.Transparent};
        double WidthAvailable()=>Math.Max(1,plot.ActualWidth-left-16);
        double X(int i)=>left+WidthAvailable()*(i+1)/(curve.Count+1);
        double Y(int i)=>top+height*(1-curve.Ratio(i));
        var color=dark?Hex("DFEEFF"):accent;
        var grid=new Canvas{IsHitTestVisible=false};plot.Children.Add(grid);
        var shade=new Polygon{Fill=new LinearGradientBrush(((SolidColorBrush)color).Color,Colors.Transparent,90),Opacity=.24,IsHitTestVisible=false};
        var line=new Polyline{Stroke=color,StrokeThickness=2,Opacity=.76,IsHitTestVisible=false};
        plot.Children.Add(shade);plot.Children.Add(line);
        var dots=new Border[curve.Count];var diamonds=new Border[curve.Count];
        var infoText=T("",14,ink);var bubble=new Border{Background=track,BorderBrush=edge,BorderThickness=new Thickness(1),Padding=new Thickness(12,8,12,8),CornerRadius=new CornerRadius(6),Child=infoText,Visibility=Visibility.Hidden,IsHitTestVisible=false};
        int selected=-1;double anchor=0;int start=0;
        void Position(int i){
            Canvas.SetLeft(dots[i],X(i)-16);Canvas.SetTop(dots[i],Y(i)-16);
            diamonds[i].Background=i==selected?accent:color;
        }
        void RefreshPlot(){
            var points=new PointCollection();
            for(int i=0;i<curve.Count;i++){points.Add(new Point(X(i),Y(i)));Position(i);}
            line.Points=points;var fill=new PointCollection(points){new Point(X(curve.Count-1),top+height),new Point(X(0),top+height)};shade.Points=fill;
            bubble.Visibility=selected<0?Visibility.Hidden:Visibility.Visible;
            if(selected<0)return;
            int n=selected;var fans=machine.FanTables;var (lo,hi)=curve.Limits(n);
            var extra=machine.CpuSensorTemps.Length==curve.Count?$"\nCPU 传感器温度：{machine.CpuSensorTemps[n]} °C":"";
            infoText.Text=$"节点 {n+1}   ·   {curve.Ratio(n):P0}\nCPU 温度：{fans[0].Points[n].Temp} °C\nGPU 温度：{fans[1].Points[n].Temp} °C{extra}\nCPU 风扇：{curve.Rpm[0][n]} RPM\nGPU 风扇：{curve.Rpm[1][n]} RPM"+(lo==hi?"\n已达节点限制":"");
            bubble.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));var size=bubble.DesiredSize;
            Canvas.SetLeft(bubble,X(n)+size.Width+24<plot.ActualWidth?X(n)+20:Math.Max(0,X(n)-size.Width-20));
            Canvas.SetTop(bubble,Math.Clamp(Y(n)-size.Height/2,0,Math.Max(0,plot.Height-size.Height)));
        }
        void Move(int i,int offset){int old=curve.Offset(i);curve.Set(i,offset);if(old!=curve.Offset(i))dirty=true;RefreshPlot();}
        for(int j=0;j<curve.Count;j++){
            int i=j;
            var diamond=diamonds[i]=new Border{Width=12,Height=12,RenderTransform=new RotateTransform(45,6,6),BorderThickness=new Thickness(1),BorderBrush=color};
            var dot=dots[i]=new Border{Width=32,Height=32,Background=Brushes.Transparent,Child=diamond,Focusable=true,Cursor=Cursors.SizeNS,Tag="fan-node"};
            System.Windows.Automation.AutomationProperties.SetName(dot,$"风扇节点 {i+1}，上下箭头调整");
            dot.MouseEnter+=(_,_)=>{if(Mouse.Captured==null){selected=i;RefreshPlot();}};
            dot.MouseLeave+=(_,_)=>{if(!dot.IsMouseCaptured&&selected==i){selected=-1;RefreshPlot();}};
            dot.MouseLeftButtonDown+=(_,e)=>{dot.Focus();selected=i;anchor=e.GetPosition(plot).Y;start=curve.Offset(i);dot.CaptureMouse();RefreshPlot();e.Handled=true;};
            dot.MouseMove+=(_,e)=>{if(dot.IsMouseCaptured)Move(i,start+(int)Math.Round((anchor-e.GetPosition(plot).Y)/(height*curve.Step)));};
            dot.MouseLeftButtonUp+=(_,e)=>{if(dot.IsMouseCaptured)dot.ReleaseMouseCapture();e.Handled=true;};
            dot.LostMouseCapture+=(_,_)=>{selected=dot.IsMouseOver?i:-1;RefreshPlot();};
            dot.GotKeyboardFocus+=(_,_)=>{selected=i;RefreshPlot();};
            dot.LostKeyboardFocus+=(_,_)=>{if(selected==i&&!dot.IsMouseCaptured){selected=-1;RefreshPlot();}};
            dot.KeyDown+=(_,e)=>{if(e.Key is Key.Up or Key.Down){selected=i;Move(i,curve.Offset(i)+(e.Key==Key.Up?1:-1));e.Handled=true;}};
            plot.Children.Add(dot);
        }
        plot.Children.Add(bubble);
        plot.SizeChanged+=(_,_)=>{
            grid.Children.Clear();
            void Label(string text,double x,double y){var label=T(text,12,muted);Canvas.SetLeft(label,x);Canvas.SetTop(label,y);grid.Children.Add(label);}
            for(int i=0;i<=10;i++){
                double y=top+height*i/10;
                grid.Children.Add(new Line{X1=left,X2=left+WidthAvailable(),Y1=y,Y2=y,Stroke=edge,StrokeDashArray=[3,3]});
                if(i%2==0)Label($"{100-i*10}%",6,y-9);
            }
            for(int i=0;i<curve.Count;i++){
                grid.Children.Add(new Line{X1=X(i),X2=X(i),Y1=top,Y2=top+height,Stroke=edge,StrokeDashArray=[3,3]});
                Label((i+1).ToString(),X(i)-5,top+height+9);
            }
            Label("节点",6,top+height+9);RefreshPlot();
        };
        return Stack(Row((-1,T("  自定义风扇曲线  ·  上下拖动菱形，或用 ↑ ↓ 微调",15,ink,true)),(128,Btn("重置曲线",()=>{curve.Reset();dirty=true;RefreshPlot();}))),plot,
            T("  纵轴为两把风扇相对最高转速的平均值。曲线随方案保存在本地，不写入设备。",13,muted));
    }
}
