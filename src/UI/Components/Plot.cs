using System.Windows;
using System.Windows.Media;


namespace LegionZoneLite;
internal sealed class Plot(Brush color, Brush track) : FrameworkElement
{
    public long[] Times=[];
    public double?[] Points=[];
    protected override void OnRender(DrawingContext dc)
    {
        double w=ActualWidth,h=ActualHeight;
        if(w<1 || h<1)return;
        for(int i=0;i<3;i++)dc.DrawLine(new Pen(track,1),new(0,h*i/2),new(w,h*i/2));
        Point? last=null;var pen=new Pen(color,2);
        for(int i=0;i<Points.Length;i++){
            if(Points[i] is not double v){last=null;continue;}
            if(i>0&&Times[i]-Times[i-1]>2500)last=null;
            Point p=new(w*(1-(Times[^1]-Times[i])/60000d),h*(1-v/100));
            if(last.HasValue)dc.DrawLine(pen,last.Value,p); last=p;
        }
        if(last.HasValue)dc.DrawEllipse(color,null,last.Value,3,3);
    }
}
