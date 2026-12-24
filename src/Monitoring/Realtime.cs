using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using static LegionZoneLite.Firmware;
namespace LegionZoneLite;

internal sealed partial class MainWindow
{
    readonly DispatcherTimer fallback=new(){Interval=TimeSpan.FromMilliseconds(250)};
    volatile bool stopped;
    bool readingKeys;
    readonly HashSet<int> pendingKeys=[];
    readonly System.Collections.Concurrent.ConcurrentDictionary<string,string> subscriptions=new();
    static readonly int[] hotKeys=[Mode,Pad,WinKey];
    static readonly int[] allKeys=[Mode,Pad,WinKey,Charge,Display,FullFan,FnQ,Lid,Boot,Machine.WindowsPower];
    readonly Dictionary<string,int> eventCounts=[];
    readonly Dictionary<string,long> pendingEvents=[];
    readonly Dictionary<string,string> lastEventRead=[];
    // Event values are for presentation only. Writes always use the verified snapshot.
    int? previewMode;
    long newestModeEvent;
    bool modeReading;
    readonly DispatcherTimer verifyMode=new(){Interval=TimeSpan.FromMilliseconds(100)};
    readonly Dictionary<string,(long Start,int? Value,string Feedback)> modeArrivals=[];
    int? Displayed(int key)=>key==Mode && previewMode.HasValue?previewMode:live.Settings.GetValueOrDefault(key);
    static int? EventMode(int? raw)=>raw is 1 or 2 or 3 or Extreme or 255?raw:null;
    void RepaintMode(){foreach(var update in modeUpdates)update();}
    readonly List<Action> modeUpdates=[];
    void ModeSignal(string name,long received,int? raw){
        if(received<newestModeEvent)return;
        newestModeEvent=received;
        previewMode=EventMode(raw)??previewMode;
        RepaintMode();
        string feedback=$"载荷={raw?.ToString()??"缺失"} · "+(previewMode.HasValue&&modeUpdates.Count>0?$"界面赋值 {Stopwatch.GetElapsedTime(received).TotalMilliseconds:F1} ms":"等待回读");
        modeArrivals[name]=(received,previewMode,feedback);
        lastEventRead[name]=feedback;
        // Both events usually describe the same hotkey press. Repaint now,
        // then verify once after the last signal, not once per notification.
        verifyMode.Stop();verifyMode.Start();
    }
    async void ConfirmMode(){
        if(modeReading||changing||stopped||!initialized||WindowState==WindowState.Minimized)return;
        modeReading=true;
        long version=newestModeEvent;
        var batch=modeArrivals.ToArray();modeArrivals.Clear();
        try{
            int? actual=await Task.Run(machine.ReadMode);
            if(stopped||version!=newestModeEvent)return;
            foreach(var (name,entry) in batch){
                lastEventRead[name]=$"{entry.Feedback} · 核对 {Stopwatch.GetElapsedTime(entry.Start).TotalMilliseconds:F1} ms 模式={actual?.ToString()??"未知"}";
            }
            if(previewMode.HasValue&&previewMode!=actual){
                await Task.Delay(100);
                if(stopped||changing||version!=newestModeEvent)return;
                await Task.Run(machine.ReadMode);
            }
            if(stopped||version!=newestModeEvent)return;
            bool hadPreview=previewMode.HasValue;
            previewMode=null;PresentKeys();if(hadPreview)RepaintMode();
        }catch(Exception ex){
            if(version==newestModeEvent){previewMode=null;RepaintMode();}
            Title="Legion Zone Lite · 模式回读失败："+ex.GetType().Name;
        }finally{
            modeReading=false;
            if(!stopped&&modeArrivals.Count>0&&!verifyMode.IsEnabled)verifyMode.Start();
        }
    }
    int tick;
    string SyncReport()=>string.Join("\n",subscriptions.OrderBy(x=>x.Key).Select(x=>
        $"{x.Key}: {x.Value} · {eventCounts.GetValueOrDefault(x.Key)} 次 {lastEventRead.GetValueOrDefault(x.Key)}"));
    void HandleNotification(string name,long received,int[] keys,int? raw){
        if(stopped)return;
        eventCounts[name]=eventCounts.GetValueOrDefault(name)+1;
        if(!initialized||WindowState==WindowState.Minimized)return;
        if(keys.Contains(Mode)){ModeSignal(name,received,raw);return;}
        pendingEvents.TryAdd(name,received);
        RequestKeys(keys);
    }
    void StartSync(){
        verifyMode.Tick+=(_,_)=>{verifyMode.Stop();ConfirmMode();};
        fallback.Tick+=(_,_)=>{
            if(!initialized||changing||WindowState==WindowState.Minimized)return;
            tick++;
            if(tick%4==0)CheckSupply();
            if(!Admin||!Target)return;
            if(tick%8==0)RequestKeys(allKeys);
            else if(tick%4==0)RequestKeys(hotKeys);
            else RequestKeys(Mode);
        };
        fallback.Start();
        if(!Admin||!Target)return;
        Subscribe();
    }
    void Subscribe(){
        Watch("THERMAL_MODE",Mode);
        Watch("SMART_FAN_MODE",Mode);
        Watch("KEYLOCK_STATUS",Pad,WinKey);
        Watch("POWER_CHARGE_MODE",Charge);
    }
    void Watch(string name,params int[] keys){
        subscriptions[name]="正在连接";
        var worker=new Thread(()=>{
            object? source=null;
            try{
                dynamic service=Connect(@"root\wmi");
                const string prefix="LENOVO_GAMEZONE_";
                source=service.ExecNotificationQuery("SELECT * FROM "+prefix+name+"_EVENT");
                subscriptions[name]="已监听";
                while(!stopped){
                    try{
                        object? notification=((dynamic)source).NextEvent(3000);
                        if(notification==null)continue;
                        long received=Stopwatch.GetTimestamp();
                        int? raw=null;
                        try{
                            string? field=name switch{"THERMAL_MODE" or "SMART_FAN_MODE"=>"mode",_=>null};
                            if(field!=null){
                                object? val=((dynamic)notification).Properties_.Item(field).Value;
                                if(val is not null and not DBNull)raw=Convert.ToInt32(val);
                            }
                        }catch(Exception){ /* Fall back to an authoritative read when payload is unavailable. */ }
                        finally{if(Marshal.IsComObject(notification))Marshal.ReleaseComObject(notification);}
                        if(stopped)break;
                        // Notifications are hints, not authority to change settings.

                        Dispatcher.InvokeAsync(()=>HandleNotification(name,received,keys,raw),DispatcherPriority.Normal);
                    }catch(COMException e) when((uint)e.HResult is 0x80043001 or 0x80041069){ }
                }
            }catch(Exception e){subscriptions[name]=$"轮询兜底 (0x{e.HResult:X8})";}
            finally{if(source!=null&&Marshal.IsComObject(source))Marshal.ReleaseComObject(source);}
        }){IsBackground=true,Name="Legion "+name};
        worker.Start();
    }
    // UI-thread queue: collapse duplicate notifications but keep events received during a read.
    async void RequestKeys(params int[] keys){
        if(stopped||!initialized||WindowState==WindowState.Minimized)return;
        if(keys.Contains(Mode)&&!modeReading&&!verifyMode.IsEnabled)ConfirmMode();
        foreach(int key in keys)if(key!=Mode)pendingKeys.Add(key);
        if(readingKeys||changing)return;
        readingKeys=true;
        try{
            while(pendingKeys.Count!=0&&!changing&&!stopped){
                int[] batch=[..pendingKeys];pendingKeys.Clear();
                var arrivals=pendingEvents.ToArray();pendingEvents.Clear();
                await Task.Run(()=>machine.Sync(batch));
                foreach(var (name,start) in arrivals){
                    var elapsed=System.Diagnostics.Stopwatch.GetElapsedTime(start);
                    string result=name is "SMART_FAN_MODE" or "THERMAL_MODE"?$" 模式={machine.View.Settings.GetValueOrDefault(Mode)?.ToString()??"未知"}":"";
                    lastEventRead[name]=$"事件到首次回读 {elapsed.TotalMilliseconds:F1} ms{result}";
                }
                if(!changing&&!stopped)PresentKeys();
            }
        }catch(Exception ex){Title="Legion Zone Lite · 状态读取失败："+ex.GetType().Name;}
        finally{readingKeys=false;}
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
        if(pulses<30||Displayed(Mode)!=2)throw new InvalidOperationException("慢回读阻塞界面");
        Console.WriteLine($"模拟 3.1 秒硬件锁：UI 心跳 {pulses} 次，最新事件已显示");
    }
    void PresentKeys(){
        var next=machine.View;
        if(ReferenceEquals(live,next))return;
        live=next;
        foreach(var update in updates)update();
    }
}
