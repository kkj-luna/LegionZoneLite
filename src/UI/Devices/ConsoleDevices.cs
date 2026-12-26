using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using static LegionZoneLite.Firmware;

namespace LegionZoneLite;
internal sealed partial class MainWindow
{
    UIElement SwitchCard(string label,Button control,Func<bool?> read,Func<string> description){
        if(!dark)return FluentSwitch(label,control,read,description);
        var silver=new LinearGradientBrush(Color.FromRgb(143,149,155),Color.FromRgb(231,241,247),90);
        var graphite=Hex("212933");var dim=Hex("606A74");
        var thumb=new Border{Width=15,Height=15,CornerRadius=new CornerRadius(4)};
        var rail=new Border{Width=44,Height=24,Padding=new Thickness(4,0,4,0),CornerRadius=new CornerRadius(6),BorderBrush=Hex("454B52"),BorderThickness=new Thickness(1),Child=thumb};
        var help=new Border{Width=16,Height=16,Background=Hex("565D65"),CornerRadius=new CornerRadius(8),Child=new TextBlock{Text="?",Foreground=Hex("0B0E12"),FontWeight=FontWeights.Bold,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center},Margin=new Thickness(7,0,0,0)};
        var heading=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
        heading.Children.Add(T(label,16,ink,true));heading.Children.Add(help);
        var unavailable=T("不可用",13,muted);unavailable.HorizontalAlignment=HorizontalAlignment.Right;
        control.Content=rail;control.Background=Brushes.Transparent;control.Margin=new Thickness(0);control.Height=40;
        AutomationProperties.SetName(control,label);
        var box=new Border{Child=Row((-1,heading),(54,unavailable),(56,control)),Height=76,Margin=new Thickness(5,4,5,4),Padding=new Thickness(19,0,12,0),Background=Hex("0B0D11"),BorderThickness=new Thickness(1.3),BorderBrush=Hex("30353B"),CornerRadius=new CornerRadius(16)};
        updates.Add(()=>{
            bool? state=read();bool on=state==true;
            control.IsEnabled=state.HasValue;unavailable.Visibility=state.HasValue?Visibility.Collapsed:Visibility.Visible;
            thumb.HorizontalAlignment=on?HorizontalAlignment.Right:HorizontalAlignment.Left;
            thumb.Background=on?graphite:dim;rail.Background=on?silver:graphite;rail.Opacity=state.HasValue?1:.38;
            var text=state.HasValue?(on?"已开启":"已关闭"):"不可用";
            AutomationProperties.SetItemStatus(control,text);control.ToolTip=text;help.ToolTip=description();box.ToolTip=help.ToolTip;
        });
        return box;
    }
    Machine.DeviceDetails? previewDetails;
    UIElement ConsoleDevices(){
        var details=previewDetails??machine.Details;
        var screen=new Border{Width=95,Height=61,Background=new LinearGradientBrush(Color.FromRgb(51,56,79),Color.FromRgb(2,4,14),90),BorderThickness=new Thickness(3),BorderBrush=Hex("555B68"),Child=new TextBlock{Text="LEGION",FontSize=12,FontWeight=FontWeights.Bold,Foreground=ink,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};
        var laptop=Stack(screen,new Border{Width=120,Height=5,Background=Hex("484F5B"),CornerRadius=new CornerRadius(2)});
        var serial=T("主机编号："+(details.Serial.Length>0?details.Serial:"—"),15,muted);
        var copy=Btn("⧉",()=>{try{Clipboard.SetText(details.Serial);}catch(System.Runtime.InteropServices.COMException){MessageBox.Show(this,"剪贴板暂不可用。");}});
        copy.Background=Brushes.Transparent;copy.ToolTip="复制主机编号";copy.Width=30;copy.Height=26;copy.IsEnabled=details.Serial.Length>0;
        var number=new StackPanel{Orientation=Orientation.Horizontal};number.Children.Add(serial);number.Children.Add(copy);
        var identity=Stack(T(info.Model,21,ink,true),number);identity.VerticalAlignment=VerticalAlignment.Center;
        var banner=Row((160,laptop),(-1,identity));banner.Margin=new Thickness(0,16,0,28);
        var items=new UniformGrid{Columns=4,Margin=new Thickness(6,20,6,12)};
        void Field(string glyph,string label,string value){
            var icon=T(glyph,21,muted);icon.FontFamily=new FontFamily("Segoe MDL2 Assets");
            var text=T(string.IsNullOrWhiteSpace(value)?"—":value,14,muted);text.TextWrapping=TextWrapping.Wrap;text.LineHeight=22;text.MaxHeight=66;text.ToolTip=text.Text;
            var field=Stack(Row((34,icon),(-1,T(label,16,ink,true))),Gap(text,10));field.Margin=new Thickness(12,10,14,10);field.MinHeight=96;items.Children.Add(field);
        }
        Field("\uE950","处理器",info.Processor);Field("\uE7F4","显卡",details.Graphics);Field("\uE7F8","显示器",details.Screen);Field("\uE964","内存",details.Memory);
        Field("\uEDA2","硬盘",details.Drives);Field("\uE977","主板",details.Board);Field("\uE701","网卡",details.Network);Field("\uE767","声卡",details.Audio);Field("\uE83F","电池",details.Battery);
        var extra=new Expander{Header="更多硬件信息与诊断",Foreground=muted,Margin=new Thickness(12,0,12,20),Content=Stack(Live(()=>live.Hardware,true),Live(()=>live.Disks,true),Live(()=>live.Power+"  ·  "+live.Status,true),Btn("联想接口诊断（只读）",()=>_=ShowDiagnostics()))};
        return Stack(banner,new Border{Height=1,Background=edge},items,extra,
            Row((-1,Setting("触摸板",Pad,(0,"开启"),(1,"关闭"))),(-1,Setting("Windows 键锁定",WinKey,(0,"关闭"),(1,"开启")))),
            Row((-1,Setting("开盖开机",Lid,(0,"关闭"),(1,"开启"))),(-1,Setting("通电自启",Boot,(0,"关闭"),(1,"开启")))),
            Row((-1,Setting("Fn + Q 含自定义",FnQ,(0,"关闭"),(1,"开启"))),(-1,PanelControl())),
            Gap(Row((-1,Btn("显示设置",()=>OpenSettings("display"))),(-1,Btn("存储管理",()=>OpenSettings("storagesense"))),(-1,Btn("电源与电池",()=>OpenSettings("powersleep"))),(-1,Btn("触摸板设置",()=>OpenSettings("devices-touchpad")))),14));
    }
}
