using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Diagnostics;
using System.Windows.Threading;

namespace LegionZoneLite;
internal sealed partial class MainWindow
{
    internal static void SelfCheck(){
        AppSettings.UseTemporaryDirectory();
        var test=new MainWindow();
        if(Firmware.Target)test.Subscribe();
        test.Select(true);
        if(!new MainWindow().dark)throw new InvalidOperationException("Cockpit restore");
        test.Select(false);
        if(new MainWindow().dark)throw new InvalidOperationException("Fluent restore");
        Task.Run(test.reader.Read).GetAwaiter().GetResult();Thread.Sleep(150);
        Task.Run(test.reader.Read).GetAwaiter().GetResult();Thread.Sleep(150);
        if(test.reader.Values[0]==null || test.reader.Values[2]==null)throw new InvalidOperationException("Metrics");
        Task.Run(()=>test.machine.Read(test.reader)).GetAwaiter().GetResult();
        Console.WriteLine($"CPU {test.reader.Values[0]} GPU {test.reader.Values[1]} RAM {test.reader.Values[2]} {test.machine.View.Gpu} {test.machine.View.Cpu} 电源模式 {Native.PowerMode()} {test.machine.View.Power} {test.machine.View.Status} 参数 {test.machine.Bios.Limits.Count}");
        if(Firmware.Target && test.machine.Bios.Limits.Count!=13)Environment.ExitCode=1;
        test.initialized=true;
        foreach(var (id,r) in test.machine.Bios.Limits){test.ranges[id]=r;test.draft[id]=r.Default;}
        if(test.ranges.Count>0){
            test.SaveProfile("test");test.draft.Clear();test.LoadProfile("test");
            if(test.draft.Count!=test.ranges.Count)throw new InvalidOperationException("配置恢复");
            test.live=test.machine.View;
            foreach(var table in test.machine.FanTables){
                Console.WriteLine($"{table.Name} {table.Min}–{table.Max} RPM / {table.Step}，试调可用 {table.Valid}");
                if(!table.Valid)continue;
                var rpm=table.Points.Select(p=>p.Rpm).ToArray();
                for(int i=0;i<rpm.Length;i++){
                    var (lo,hi)=table.Bounds(i,rpm);
                    if(lo>rpm[i]||hi<rpm[i]||lo<table.Min||hi>table.Max||i+1>=table.UpStart&&i+1<=table.UpEnd&&lo<rpm[i])throw new InvalidOperationException("风扇节点边界");
                }
            }
            if(test.machine.Bios.HasExtreme){
                if(EventMode(Firmware.Extreme)!=224||!Firmware.Valid(Firmware.Mode,224))throw new InvalidOperationException("超能状态识别");
                Console.WriteLine($"超能：{test.machine.Bios.ExtremeDefaults.Count} 项，风扇表 {test.machine.ExtremeFans.Count} 组");
                foreach(bool style in new[]{true,false}){
                    test.dark=style;test.page=2;test.extremeDetails=true;test.Render();
                    var view=(FrameworkElement)test.Content;view.Measure(new Size(920,640));view.Arrange(new Rect(0,0,920,640));view.UpdateLayout();
                    if(Descendants(view).OfType<Slider>().Any())throw new InvalidOperationException("超能预设应只读");
                }
                test.extremeDetails=false;
            }
            test.OpenProfile(null);
            if(!test.editing||test.original!=null||test.dirty)throw new InvalidOperationException("新建方案");
            try{test.SaveProfile("test");throw new InvalidOperationException("重名覆盖");}catch(InvalidDataException){}
            test.Back();test.OpenProfile("test");
            foreach(bool style in new[]{true,false}){
                test.dark=style;test.Render();var editor=(FrameworkElement)test.Content;
                editor.Measure(new Size(920,640));editor.Arrange(new Rect(0,0,920,640));editor.UpdateLayout();
                if(test.fanDraft is {} curve){
                    int handles=Descendants(editor).OfType<Border>().Count(b=>b.Tag as string=="fan-node");
                    if(handles!=curve.Count)throw new InvalidOperationException("拖动节点数");
                    for(int i=0;i<curve.Count;i++){
                        var (lo,hi)=curve.Limits(i);curve.Set(i,100000);
                        if(curve.Offset(i)!=hi)throw new InvalidOperationException("节点上限");
                        curve.Set(i,-100000);if(curve.Offset(i)!=lo)throw new InvalidOperationException("节点下限");
                        curve.Reset();
                    }
                    curve.Set(0,1);
                    Console.WriteLine($"{handles} 个可拖动节点，双风扇上下限通过");
                }
                var sliders=Descendants(editor).OfType<Slider>().Where(s=>s.Tag is int).ToArray();
                if(sliders.Length!=test.ranges.Count)throw new InvalidOperationException("滑块数量");
                foreach(var slider in sliders){
                    int id=(int)slider.Tag;var options=test.ranges[id].Choices;
                    for(int i=0;i<options.Length;i++){
                        slider.Value=i;if(test.draft[id]!=options[i])throw new InvalidOperationException("档位映射");
                    }
                }
            }
            var savedOffset=test.fanDraft?.Offset(0);
            test.SaveProfile("重命名");test.Back();test.Defaults();test.LoadProfile("重命名");
            if(test.fanDraft?.Offset(0)!=savedOffset||test.draft.Keys.Any(k=>k<0))throw new InvalidOperationException("风扇预览存取隔离");
            if(ProfileStore.Load().ContainsKey("test")||test.draft.Any(p=>p.Value!=test.ranges[p.Key].Choices[^1]))throw new InvalidOperationException("重命名回读");
            test.Defaults();Console.WriteLine("新建、重名保护、编辑、双主题滑块全档位和重命名回读通过");
            File.Delete(AppSettings.ProfileFile);
        }
        test.live=test.machine.View;
        foreach(bool style in new[]{true,false})foreach(int n in new[]{0,1,2,3}){test.page=n;test.dark=style;test.Render();var root=(FrameworkElement)test.Content;root.Measure(new Size(1140,760));root.Arrange(new Rect(0,0,1140,760));root.UpdateLayout();}
        if(test.ranges.Count>0){
            if(test.ranges[0x0202FF00].Choices.Contains(61)||!test.ranges[0x0202FF00].Choices.Contains(60))throw new InvalidOperationException("离散值检测");
            test.draft[0x0202FF00]=61;test.SaveProfile("invalid");
            try{test.LoadProfile("invalid");throw new InvalidOperationException("无效配置被接受");}catch(InvalidDataException){}
            File.Delete(AppSettings.ProfileFile);
        }
        Console.WriteLine($"硬件详情 {test.live.Hardware.Length} 字符，风扇表 {test.live.Hardware.Contains("风扇 1")}，双主题布局已检查");
        using(var counter=new CpuFrequency()){
            if(CpuFrequency.Valid(0)||counter.Read(0).StartsWith("0 MHz"))throw new InvalidOperationException("频率回退");
            Thread.Sleep(550);Console.WriteLine(counter.Read(0));
            if(counter.Read(4200)!="4200 MHz")throw new InvalidOperationException("频率优先级");
        }
        Console.WriteLine(Panel.Inspect()?.ToString()??"未识别可切换内屏");
        test.page=0;test.Render();
        if(test.modeUpdates.Count==0)throw new InvalidOperationException("模式刷新绑定");
        test.changing=true;
        long now=System.Diagnostics.Stopwatch.GetTimestamp();
        test.ModeSignal("SMART_FAN_MODE",now,2);
        test.ModeSignal("THERMAL_MODE",now-1,3);
        if(test.Displayed(Firmware.Mode)!=2||EventMode(0)!=null||EventMode(255)!=255)throw new InvalidOperationException("旧模式事件覆盖");
        test.ModeSignal("THERMAL_MODE",now+1,3);
        if(test.Displayed(Firmware.Mode)!=3||test.live.Settings.GetValueOrDefault(Firmware.Mode)!=test.machine.View.Settings.GetValueOrDefault(Firmware.Mode))throw new InvalidOperationException("事件状态隔离");
        Console.WriteLine("模式快速路径、未知值与乱序事件检查通过");
        test.CheckSlowMode();
        test.stopped=true;
        Console.WriteLine(string.Join(", ",test.subscriptions.Select(x=>x.Key+":"+x.Value)));
        var history=new MonitorData();
        history.Times.Add(Environment.TickCount64-61000);
        foreach(var series in history.History)series.Add(100);
        history.Read();
        if(history.Times.Count!=1||history.History.Any(x=>x.Count!=1))throw new InvalidOperationException("历史时间轴");
        test.machine.Dispose();
        File.Delete(AppSettings.ThemeFile);
    }
    // Offline regression: hold the same gate as the firmware for three seconds.
    // The dispatcher must still accept successive signals and remain interactive.
    void CheckSlowMode(){
        changing=false;initialized=true;
        using var acquired=new ManualResetEventSlim();
        var worker=Task.Run(()=>{lock(machine.Gate){acquired.Set();Thread.Sleep(3100);}});
        acquired.Wait();
        var frame=new DispatcherFrame();int pulses=0;
        var pulse=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(50)};
        pulse.Tick+=(_,_)=>{
            pulses++;
            if(pulses==3)ModeSignal("SMART_FAN_MODE",Stopwatch.GetTimestamp(),1);
            if(pulses==8)ModeSignal("THERMAL_MODE",Stopwatch.GetTimestamp(),2);
            if(worker.IsCompleted)frame.Continue=false;
        };
        pulse.Start();ConfirmMode();Dispatcher.PushFrame(frame);pulse.Stop();verifyMode.Stop();
        if(pulses<30||Displayed(Firmware.Mode)!=2)throw new InvalidOperationException("慢回读阻塞界面");
        Console.WriteLine($"模拟 3.1 秒硬件锁：UI 心跳 {pulses} 次，最新事件已显示");
    }
}
