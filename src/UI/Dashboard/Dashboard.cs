using System.Windows;
using System.Windows.Controls;
using static System.Windows.HorizontalAlignment;
using static LegionZoneLite.Firmware;

namespace LegionZoneLite;
internal sealed partial class MainWindow
{
    static readonly string[] Names=["CPU","GPU","内存"];
    string Percent(int n)=>info.Values[n] is double v?$"{v:F0}%":"—";
    string Detail(int n)=>n switch{0=>info.Processor,1=>live.Gpu.Contains("显存")?"NVIDIA 独立显卡":"最忙的 GPU 引擎",_=>info.Memory};
    UIElement Graph(int n){
        var color=n switch{0=>accent,1=>Hex(fluentDark?"59D6BC":"008675"),_=>Hex(fluentDark?"C9A5FF":"7953BB")};
        var plot=new Plot(color,track){Height=58};var detail=T("",13,muted);var value=T("",26,ink,true);value.HorizontalAlignment=Right;
        updates.Add(()=>{
            plot.Times=[..info.Times];plot.Points=[..info.History[n]];plot.InvalidateVisual();
            detail.Text=Detail(n);detail.ToolTip=detail.Text;value.Text=Percent(n);
        });
        var header=Row((24,Symbol(n switch{0=>"",1=>"",_=>""},16,color)),(-1,T(Names[n],15,ink,true)),(84,value));
        return Card(Stack(header,Gap(detail,4),Gap(plot,16),Gap(T("最近 60 秒",12,muted),6)),16);
    }
    UIElement StorageMeter(){
        var number=Live(()=>info.Storage=="—"?"—":$"{info.Disk:F0}%");number.HorizontalAlignment=Right;
        var fill=new Border{Background=accent,CornerRadius=new CornerRadius(3),HorizontalAlignment=HorizontalAlignment.Left};
        var rail=new Border{Height=6,Background=track,CornerRadius=new CornerRadius(3),Child=fill,Margin=new Thickness(10,0,18,0)};
        void Update()=>fill.Width=rail.ActualWidth*Math.Clamp(info.Disk,0,100)/100;
        rail.SizeChanged+=(_,_)=>Update();updates.Add(Update);
        return Card(Row((28,Symbol("")),(76,T("存储空间",14,ink,true)),(-1,rail),(175,Live(()=>info.Storage)),(54,number)),14);
    }
    UIElement Dashboard(){
        if(dark)return Cockpit();
        var status=Live(()=>live.Power+"    ·    "+live.Status,true);status.Margin=new Thickness(6,0,6,6);status.FontSize=13;
        var readings=Card(Stack(Live(()=>"CPU    "+live.Cpu,true),Gap(Live(()=>"GPU    "+live.Gpu,true),6)),14);
        return Stack(status,PerformanceModes(),Row((-1,Graph(0)),(-1,Graph(1)),(-1,Graph(2))),StorageMeter(),Controls(),readings);
    }
    UIElement Controls(){
        var display=Setting("显卡模式",Display,(3,"独显"),(0,"混合"),(1,"集显"),(2,"智能"));
        var charging=Setting("充电模式",Charge,(0,"常规"),(1,"快充"),(2,"养护"));
        var pad=Setting("触摸板",Pad,(0,"开启"),(1,"关闭"));
        if(dark){
            var footer=Live(()=>live.Status,true);footer.Margin=new Thickness(12,6,12,0);
            var capacity=Live(()=>info.Storage);
            var rail=new ProgressBar{Height=4,Background=track,BorderThickness=new Thickness(0),Foreground=accent,Margin=new Thickness(14,0,16,0)};
            updates.Add(()=>rail.Value=Math.Clamp(info.Disk,0,100));
            var storage=Row((72,T("本机存储",14,muted)),(-1,rail),(194,capacity),(55,Live(()=>info.Storage=="—"?"—":$"{info.Disk:F0}%")));
            storage.Margin=new Thickness(12,11,12,0);
            return Stack(Row((-1,display),(-1,charging)),Row((-1,pad),(-1,PowerSetting())),storage,footer);
        }
        return Stack(Row((-1,display),(-1,charging)),Row((-1,pad),(-1,PowerSetting())));
    }
}
