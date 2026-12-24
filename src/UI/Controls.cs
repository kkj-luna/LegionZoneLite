using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using static LegionZoneLite.Firmware;

namespace LegionZoneLite;
internal sealed partial class MainWindow
{
    readonly Machine machine=new();
    Snapshot live=new("—","—","—","检测中…","—",[],"正在检测硬件…");
    bool changing;
    bool initialized;
    readonly Dictionary<int,int> draft=[];
    readonly Dictionary<int,Firmware.Range> ranges=[];
    static string ProfileFile=>Path.Combine(Path.GetDirectoryName(FileName)!,"profiles.json");
    TextBlock Live(Func<string> get,bool wrap=false){
        var text=T(get(),15,muted);
        if(wrap)text.TextWrapping=TextWrapping.Wrap;
        updates.Add(()=>text.Text=get());return text;
    }
    async Task Write(string prompt,Action change){
        if(changing||MessageBox.Show(this,prompt+"\n\n确认继续？","确认更改",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        changing=true;IsEnabled=false;
        try{
            await Task.Run(()=>{lock(machine.Gate){try{change();}finally{machine.Refresh();}}});
            Title="Legion Zone Lite  ·  "+prompt.Split('。')[0]+"（已回读）";
        }catch(Exception e){Title="Legion Zone Lite  ·  操作未确认";MessageBox.Show(this,e.Message,"操作未确认",MessageBoxButton.OK,MessageBoxImage.Warning);}
        finally{IsEnabled=true;changing=false;PresentKeys();RequestKeys(allKeys);await Sample();}
    }
    UIElement Setting(string label,int key,params (int Id,string Text)[] options){
        if(dark&&options.Length==2&&options.Any(o=>o.Text=="开启")&&options.Any(o=>o.Text=="关闭")){
            int on=options.Single(o=>o.Text=="开启").Id,off=options.Single(o=>o.Text=="关闭").Id;
            bool? State(){
                var current=Displayed(key);
                if(key==FullFan&&Displayed(Mode)!=255)return null;
                return current==on?true:current==off?false:null;
            }
            var toggle=Btn("",()=>{
                if(State() is not bool enabled)return;
                int old=enabled?on:off,next=enabled?off:on;
                string warning=key==Pad&&enabled?"\n请先连接外接鼠标，避免失去指针控制。":"";
                _=Write($"将{label}切换为「{(enabled?"关闭":"开启")}」。"+warning,()=>machine.Bios.Change(key,old,next));
            });
            return SwitchCard(label,toggle,State,()=>State()==null?(key==FullFan&&Displayed(Mode)!=255?"仅自定义模式可用":live.Reasons.GetValueOrDefault(key,"未读取到有效状态")):key switch{
                Pad=>"控制触摸板。关闭前请连接外接鼠标。",WinKey=>"开启后禁用 Windows 键。",Lid=>"打开笔记本上盖时自动开机。",
                Boot=>"连接电源时自动开机。",FnQ=>"将自定义模式加入 Fn + Q 切换顺序。",_=>"仅在自定义模式下允许切换全速风扇。"});
        }
        int start=updates.Count;
        var line=new UniformGrid{Columns=options.Length};
        var state=Live(()=>key==Mode&&Displayed(key)==Extreme?"自定义 · 超能模式":options.FirstOrDefault(o=>o.Id==Displayed(key)).Text??live.Reasons.GetValueOrDefault(key,"—"));
        foreach(var option in options){
            bool picker=key==Mode&&option.Id==255;
            var activeFill=dark&&key!=Mode?Hex("35455F"):accent;
            Button button=null!;button=Btn(picker?"自定义  ▾":option.Text,()=>{
                if(picker){ShowChoices(button);return;}
                if(Displayed(key) is not int old||old==option.Id)return;
                string warning=key switch{
                    Display=>"\n可能需要重启。切换前保存工作，断开外接显示器并关闭占用独显的程序。",
                    Pad when option.Id==1=>"\n请先连接外接鼠标，避免失去指针控制。",
                    Charge=>"\n将改变电池充电策略，可能同时取消养护模式。",_=>""};
                _=Write($"将{label}切换为「{option.Text}」。"+warning,()=>{
                    if(key==Machine.WindowsPower)Native.SetPower(option.Id);else machine.Bios.Change(key,old,option.Id);
                });
            });
            if(dark&&page==0&&key!=Mode){button.Height=33;button.FontSize=14;button.Margin=new Thickness(3,2,3,2);}
            Action<bool>? paint=dark&&key==Mode?ModeTile(button,option.Id,option.Text):null;
            updates.Add(()=>{
                var current=Displayed(key);
                bool selected=current==option.Id||picker&&current==Extreme;
                button.IsEnabled=current.HasValue && !selected && (options.Any(o=>o.Id==current)||key==Mode&&current==Extreme) && (key!=FullFan ||live.Settings.GetValueOrDefault(Mode)==255);
                if(picker||dark&&selected)button.IsEnabled=true;
                if(paint!=null)paint(selected);else{
                    button.Background=selected?activeFill:track;button.Foreground=selected?System.Windows.Media.Brushes.White:dark?muted:ink;
                }
                if(!button.IsMouseOver)button.Opacity=selected||button.IsEnabled?1:.55;
            });
            line.Children.Add(button);
        }
        state.HorizontalAlignment=HorizontalAlignment.Right;
        updates.Add(()=>state.ToolTip=state.Text);
        if(key==Mode)modeUpdates.AddRange(updates.Skip(start));
        if(dark&&key==Mode&&page==0)return line;
        if(dark&&page==0){
            var icon=T(key switch{Display=>"\uE7F4",Charge=>"\uE83E",Pad=>"\uEFA5",_=>"\uE945"},16,Hex("A4C6FB"));
            icon.FontFamily=new System.Windows.Media.FontFamily("Segoe MDL2 Assets");
            var box=Card(Stack(Row((26,icon),(150,T(label,15,ink,true)),(-1,state)),Gap(line,6)),10);
            box.Margin=new Thickness(5,4,5,4);return box;
        }
        return Card(Stack(Row((-1,T(label,16,ink,true)),(-1,state)),Gap(line,8)),dark?11:14);
    }
    UIElement PowerSetting()=>Setting("Windows 电源模式",Machine.WindowsPower,(0,"最佳能效"),(1,"均衡"),(2,"最佳性能"));
    UIElement PerformanceModes()=>Setting("性能模式",Mode,(1,"安静"),(2,"均衡"),(3,"野兽"),(255,"自定义"));
    UIElement Controls(){
        var modes=dark?null:PerformanceModes();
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
        return Stack(Card(Stack(Live(()=>live.Power+"    ·    "+live.Status,true),Gap(Live(()=>"CPU    "+live.Cpu,true)),Gap(Live(()=>"GPU    "+live.Gpu,true))),14),
            Row((-1,modes!),(154,Btn("管理方案  ›",()=>{extremeDetails=false;page=2;Render();}))),Row((-1,display),(-1,charging)),Row((-1,pad),(-1,PowerSetting())));
    }
    async Task ShowDiagnostics(){
        var report=await Task.Run(()=>{lock(machine.Gate)return machine.Bios.Diagnostics();});
        report+="\n实时同步 · 轻量版 R2\n"+SyncReport();
        var text=new TextBox{Text=report,IsReadOnly=true,FontSize=15,Padding=new Thickness(12),VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        var copy=Btn("复制诊断结果",()=>{try{Clipboard.SetText(report);}catch(Exception){text.SelectAll();text.Focus();}});
        var panel=new DockPanel();DockPanel.SetDock(copy,Dock.Bottom);panel.Children.Add(copy);panel.Children.Add(text);
        if(IsVisible)new Window{Title="联想接口诊断 · 只读",Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=620,Height=560,Content=panel,Background=bg}.ShowDialog();
    }
    static string PanelPreference=>Path.Combine(Path.GetDirectoryName(FileName)!,"auto-panel.txt");
    bool autoPanel;
    bool? lastSupply;
    string panelStatus="";
    void InitializePanel(){
        if(!Target)return;
        try{autoPanel=File.ReadAllText(PanelPreference).Trim()=="on";}catch(IOException){}catch(UnauthorizedAccessException){}
        lastSupply=Native.Supply();
    }
    bool switchingPanel;
    async void CheckSupply(){
        if(!autoPanel||changing||switchingPanel)return;
        if(Native.Supply() is not bool ac)return;
        if(lastSupply.HasValue && lastSupply!=ac){
            switchingPanel=true;
            try{panelStatus=await Task.Run(()=>Panel.Switch(ac));}catch(Exception){panelStatus="内屏状态变化，已跳过";}
            finally{switchingPanel=false;}
        }
        lastSupply=ac;
    }
    UIElement PanelControl(){
        string detail="内屏接电 165 Hz / 电池 60 Hz，外屏不受影响";
        var control=Btn(autoPanel?"关闭":"开启",()=>{
            if(!autoPanel&&MessageBox.Show(this,"仅当软件运行且电源状态变化时切换内屏：接电 165 Hz，电池 60 Hz。不会立即切换，也不修改外屏。开启前请关闭其他软件的同类功能。","内屏自动刷新率",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(PanelPreference)!);
                File.WriteAllText(PanelPreference,autoPanel?"off":"on");autoPanel=!autoPanel;
                lastSupply=Native.Supply();panelStatus="";Render();
            }catch(Exception ex){MessageBox.Show(this,ex.Message);}
        },autoPanel);
        if(dark)return SwitchCard("内屏自动刷新率",control,()=>Target?autoPanel:null,()=>!Target?"机型未验证":panelStatus.Length>0?panelStatus:detail);
        control.IsEnabled=Target;
        return Card(Stack(Row((-1,T("内屏自动刷新率 · "+(autoPanel?"已开启":"已关闭"),16,ink,true)),(90,control)),Live(()=>!Target?"机型未验证":panelStatus.Length>0?panelStatus:detail,true)),14);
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
    Dictionary<string,Dictionary<int,int>> Profiles(){
        if(!File.Exists(ProfileFile))return [];
        return JsonSerializer.Deserialize<Dictionary<string,Dictionary<int,int>>>(File.ReadAllText(ProfileFile))??throw new InvalidDataException("配置文件无效");
    }
}
