using System.Windows;
using System.Windows.Controls;
using static LegionZoneLite.Firmware;

namespace LegionZoneLite;
internal sealed partial class MainWindow
{
    async Task ShowDiagnostics(){
        var report=await Task.Run(()=>{lock(machine.Gate)return machine.Bios.Diagnostics();});
        report+="\n实时同步 · 轻量版 R2\n"+SyncReport()+"\n\n后台读取错误\n"+Faults.Report();
        var text=new TextBox{Text=report,Background=this.panel,Foreground=ink,BorderBrush=edge,IsReadOnly=true,FontSize=15,Padding=new Thickness(12),VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        var copy=Btn("复制诊断结果",()=>{try{Clipboard.SetText(report);}catch(Exception){text.SelectAll();text.Focus();}});
        var panel=new DockPanel();DockPanel.SetDock(copy,Dock.Bottom);panel.Children.Add(copy);panel.Children.Add(text);
        if(IsVisible)new Window{Title="联想接口诊断 · 只读",Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=620,Height=560,Content=panel,Background=bg}.ShowDialog();
    }
    UIElement Devices(){
        if(dark)return ConsoleDevices();
        return Stack(Card(Stack(T(info.Model,19,ink,true),Gap(T(info.Processor)),Gap(Live(()=>live.Hardware,true)),Gap(Live(()=>live.Disks,true)),Gap(Live(()=>live.Power+"  ·  "+live.Status,true)),Btn("联想接口诊断（只读）",()=>_=ShowDiagnostics()))),
            Setting("Windows 键锁定",WinKey,(0,"关闭"),(1,"开启")),
            Row((-1,Setting("开盖开机",Lid,(0,"关闭"),(1,"开启"))),(-1,Setting("通电自启",Boot,(0,"关闭"),(1,"开启")))),
            Row((-1,Setting("Fn + Q 含自定义",FnQ,(0,"关闭"),(1,"开启"))),(-1,PanelControl())),
            Row((-1,Btn("显示设置",()=>OpenSettings("display"))),(-1,Btn("存储管理",()=>OpenSettings("storagesense"))),(-1,Btn("电源与电池",()=>OpenSettings("powersleep"))),(-1,Btn("触摸板设置",()=>OpenSettings("devices-touchpad")))));
    }
    void OpenSettings(string name){try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:"+name){UseShellExecute=true});}catch(Exception e){MessageBox.Show(e.Message);}}
}
