using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace LegionZoneLite;
internal sealed partial class MainWindow : Window
{
    readonly Machine machine=new();
    Snapshot live=new("—","—","—","检测中…","—",[],"正在检测硬件…");
    bool changing;
    bool initialized;
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(500)};
    readonly MonitorData reader=new();
    MonitorData info=new();
    readonly List<Action> updates=[];
    bool dark,busy;
    int page;
    internal MainWindow(){
        Title="Legion Zone Lite · R2";Width=1280;Height=840;MinWidth=920;MinHeight=640;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        FontFamily=new FontFamily("Segoe UI, Microsoft YaHei UI");UseLayoutRounding=true;
        dark=AppSettings.LoadTheme();fluentDark=AppSettings.LoadFluentDark();
        Render();
        Loaded+=async (_,_)=>{InitializePanel();StartSync();timer.Start();await Sample();};
        timer.Tick+=async (_,_)=>{if(WindowState==WindowState.Minimized){CheckSupply();return;}await Sample();};
        StateChanged+=async (_,_)=>{if(initialized && WindowState!=WindowState.Minimized){RequestKeys(allKeys);await Sample();}};
        Closing+=(_,e)=>{if(editing&&!CanLeave())e.Cancel=true;};
        Closed+=(_,_)=>{stopped=true;fallback.Stop();timer.Stop();verifyMode.Stop();_ = Task.Run(machine.Dispose);};
    }
    async Task Sample(){
        if(busy||changing||WindowState==WindowState.Minimized)return;
        busy=true;
        try{
            await Task.Run(()=>{reader.Read();machine.Read(reader);});
            live=machine.View;
            if(!initialized){
                initialized=true;
                foreach(var (id,r) in machine.Bios.Limits){ranges[id]=r;draft[id]=r.Default;}
                if(page is 0 or 1 or 2)Render();
            }
            info=new MonitorData{Memory=reader.Memory,Storage=reader.Storage,Times=[..reader.Times],Disk=reader.Disk,Values=[..reader.Values],History=reader.History.Select(h=>h.ToList()).ToArray()};
            foreach(var update in updates)update();
        }catch(Exception ex){Title="Legion Zone Lite  ·  采样失败："+ex.GetType().Name;}
        finally{busy=false;}
    }
}
