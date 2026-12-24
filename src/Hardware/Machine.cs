using System.Runtime.InteropServices;
using System.IO;
using static LegionZoneLite.Firmware;
namespace LegionZoneLite;

internal static class Native
{
    [DllImport("kernel32.dll")] static extern bool GetSystemPowerStatus(out Power status);
    [StructLayout(LayoutKind.Sequential)] struct Power {public byte line,flags,percent,saver;public int left,total;}
    [DllImport("powrprof.dll")] static extern uint CallNtPowerInformation(int level,nint input,uint length,[Out] uint[] output,uint size);
    public static string CpuClock(){
        var values=new uint[Environment.ProcessorCount*6];
        if(CallNtPowerInformation(11,0,0,values,(uint)values.Length*4)!=0)return "—";
        var freq=values.Where((_,i)=>i%6==2).Max();
        return freq>0?$"{freq} MHz (Windows)":"—";
    }
    public static bool? Supply()=>GetSystemPowerStatus(out var p)&&p.line<=1?p.line==1:null;
    public static bool Ac()=>Supply()==true;
    public static string Battery()=>GetSystemPowerStatus(out var p)?(p.line==1?"已接电":p.line==0?"使用电池":"供电未知")+(p.percent<=100?$"  ·  {p.percent}%":"")+(p.saver==1?"  ·  省电":""):"—";
    [DllImport("powrprof.dll")] static extern uint PowerGetEffectiveOverlayScheme(out Guid scheme);
    [DllImport("powrprof.dll")] static extern uint PowerSetActiveOverlayScheme(ref Guid scheme);
    static readonly Guid[] schemes=[new("961cc777-2547-4f9d-8174-7d86181b8a7a"),Guid.Empty,new("ded574b5-45a0-4f42-8737-46345c09c238")];
    public static int? PowerMode(){try{return PowerGetEffectiveOverlayScheme(out var g)==0?Array.IndexOf(schemes,g):null;}catch(EntryPointNotFoundException){return null;}}
    public static void SetPower(int n){if(n<0||n>=schemes.Length||PowerSetActiveOverlayScheme(ref schemes[n])!=0||PowerMode()!=n)throw new InvalidOperationException("Windows 未确认电源模式，当前电源计划可能不支持。");}
}

// Only the system driver DLL is loaded. Do not initialize a sleeping hybrid GPU just to monitor it.
internal sealed class Nvidia : IDisposable
{
    const string Lib="nvml.dll";
    [StructLayout(LayoutKind.Sequential)] struct Memory {public ulong total,free,used;}
    [StructLayout(LayoutKind.Sequential)] struct Usage {public uint gpu,mem;}
    [DllImport(Lib),DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlInit_v2();
    [DllImport(Lib),DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlShutdown();
    [DllImport(Lib),DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlDeviceGetHandleByIndex_v2(uint index,out nint handle);
    [DllImport(Lib),DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlDeviceGetTemperature(nint h,uint type,out uint temp);
    [DllImport(Lib),DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlDeviceGetPowerUsage(nint h,out uint power);
    [DllImport(Lib),DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlDeviceGetClockInfo(nint h,uint type,out uint freq);
    [DllImport(Lib),DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlDeviceGetMemoryInfo(nint h,out Memory memory);
    [DllImport(Lib),DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlDeviceGetUtilizationRates(nint h,out Usage usage);
    bool ready;
    nint handle;
    public string Read(ref double? gpu){
        try{
            if(!ready)ready=nvmlInit_v2()==0;
            if(!ready||handle==0 && nvmlDeviceGetHandleByIndex_v2(0,out handle)!=0)return "";
            var fields=new List<string>();
            if(nvmlDeviceGetUtilizationRates(handle,out var u)==0)gpu=u.gpu;
            if(nvmlDeviceGetTemperature(handle,0,out var t)==0)fields.Add($"{t} °C");
            if(nvmlDeviceGetClockInfo(handle,0,out var f)==0)fields.Add($"{f} MHz");
            if(nvmlDeviceGetPowerUsage(handle,out var p)==0)fields.Add($"{p/1000.0:F1} W");
            if(nvmlDeviceGetMemoryInfo(handle,out var m)==0)fields.Add($"显存 {m.used/1073741824d:F1}/{m.total/1073741824d:F1} GB");
            return string.Join("   ",fields);
        }catch(Exception){return "";}
    }
    public void Dispose(){if(ready)nvmlShutdown();ready=false;handle=0;}
}

internal sealed record Snapshot(string Cpu,string Gpu,string Power,string Hardware,string Disks,Dictionary<int,int?> Settings,string Status){public Dictionary<int,string> Reasons {get;init;}=[];}
internal sealed class Machine : IDisposable
{
    public const int WindowsPower=-7;
    public readonly Firmware Bios=new();
    readonly Nvidia gpu=new();
    readonly CpuFrequency clock=new();
    public readonly object Gate=new();
    readonly object sampling=new();
    volatile string cpuTelemetry="—",fanTelemetry="—",gpuTelemetry="—";
    int sensorBusy;
    string hardware="",disks="",status="";
    int count;
    bool singleNvidia;
    Dictionary<int,int?> settings=[];
    public volatile Snapshot View=new("—","—","—","正在读取…","—",[],"正在检测设备…");
    static string Query(dynamic w,string cls,Func<dynamic,string> read){
        var list=new List<string>();
        try{foreach(dynamic row in w.ExecQuery("SELECT * FROM "+cls))list.Add(read(row));}catch(Exception e){Console.Error.WriteLine(e);}
        return string.Join("、",list.Distinct());
    }
    public sealed record FanTable(string Name,(int Temp,int Rpm)[] Points,int Min,int Max,int Step,int UpStart,int UpEnd){
        public bool Valid=>Min>=0&&Max>Min&&Max<=12000&&Step>0&&Step<=Max-Min&&
            (UpStart==0&&UpEnd==0||UpStart>=1&&UpStart<=UpEnd&&UpEnd<=Points.Length)&&
            Points.All(p=>p.Rpm>=Min&&p.Rpm<=Max&&(p.Rpm-Min)%Step==0)&&
            Points.Zip(Points.Skip(1)).All(p=>p.First.Rpm<=p.Second.Rpm&&p.First.Temp<=p.Second.Temp);
        public (int Low,int High) Bounds(int i,int[] rpm){
            int low=i==0?Min:rpm[i-1];
            if(i+1>=UpStart&&i+1<=UpEnd)low=Math.Max(low,Points[i].Rpm);
            return (low,i+1<rpm.Length?rpm[i+1]:Min+(Max-Min)/Step*Step);
        }
    }
    public readonly List<FanTable> FanTables=[],ExtremeFans=[];
    public int[] CpuSensorTemps=[];
    internal sealed record DeviceDetails(string Serial="",string Graphics="",string Screen="",string Memory="",string Drives="",string Board="",string Network="",string Audio="",string Battery="");
    public DeviceDetails Details {get;private set;}=new();
    void Inventory(){
        try{
            dynamic w=Connect(@"root\cimv2");
            var graphics=new List<string>();var screens=new List<string>();
            string cards=Query((object)w,"Win32_VideoController",v=>{
                string name=v.Properties_.Item("Name").Value;
                int Number(string key){object? raw=v.Properties_.Item(key).Value;return raw is null or DBNull?0:Convert.ToInt32(raw);}
                int width=Number("CurrentHorizontalResolution");
                int height=Number("CurrentVerticalResolution");
                int hz=Number("CurrentRefreshRate");
                graphics.Add(name);
                if(width>0&&height>0)screens.Add($"{width} × {height}"+(hz>1?$" · {hz} Hz":""));
                return width>0&&height>0&&hz>1?$"{name}  {width} × {height}  {hz} Hz":name;
            });
            singleNvidia=cards.Contains("NVIDIA")&&!cards.Contains("Intel")&&!cards.Contains("AMD")&&!cards.Contains("Radeon") && cards.Split("NVIDIA").Length==2;
            string ram=Query((object)w,"Win32_PhysicalMemory",r=>$"{r.Properties_.Item("Manufacturer").Value} {Convert.ToUInt64(r.Properties_.Item("Capacity").Value)/1073741824} GB / 条  ·  {r.Properties_.Item("ConfiguredClockSpeed").Value} MT/s");
            string drives=Query((object)w,"Win32_DiskDrive",r=>$"{r.Properties_.Item("Model").Value} ({Convert.ToDouble(r.Properties_.Item("Size").Value)/1e9:F0} GB)");
            string board=Query((object)w,"Win32_BaseBoard",r=>$"{r.Properties_.Item("Manufacturer").Value} {r.Properties_.Item("Product").Value}");
            string bios=Query((object)w,"Win32_BIOS",r=>$"{r.Properties_.Item("SMBIOSBIOSVersion").Value}");
            string network=Query((object)w,"Win32_NetworkAdapter WHERE PhysicalAdapter=True",r=>$"{r.Properties_.Item("Name").Value}");
            string audio=Query((object)w,"Win32_SoundDevice",r=>$"{r.Properties_.Item("Name").Value}");
            string serial=Query((object)w,"Win32_BIOS",r=>$"{r.Properties_.Item("SerialNumber").Value}").Trim();
            string batteryName=Query((object)w,"Win32_Battery",r=>$"{r.Properties_.Item("Name").Value}");
            Details=new(serial,string.Join("、",graphics),string.Join("、",screens.Distinct()),ram,drives,board,network,audio,batteryName);
            hardware=$"显卡与显示  ·  {cards}\n内存  ·  {ram}\n磁盘  ·  {drives}\n主板  ·  {board}    BIOS  ·  {bios}\n网卡  ·  {network}\n音频  ·  {audio}";
            dynamic root=Connect(@"root\wmi");
            string design=Query((object)root,"BatteryStaticData",r=>$"{r.Properties_.Item("DesignedCapacity").Value/1000d:F1} Wh");
            string full=Query((object)root,"BatteryFullChargedCapacity",r=>$"{r.Properties_.Item("FullChargedCapacity").Value/1000d:F1} Wh");
            if(Target){
                string tables=Query((object)root,"LENOVO_FAN_TABLE_DATA WHERE Mode=255 OR Mode=224",r=>{
                    bool extreme=Convert.ToInt32(r.Properties_.Item("Mode").Value)==Extreme;
                    int sensor=Convert.ToInt32(r.Properties_.Item("Sensor_ID").Value);
                    if(sensor is not (1 or 4 or 5))return "";
                    var temp=((Array)r.Properties_.Item("SensorTable_Data").Value).Cast<object>();
                    var rpm=((Array)r.Properties_.Item("FanTable_Data").Value).Cast<object>();
                    int Field(string key){try{return Convert.ToInt32(r.Properties_.Item(key).Value??-1);}catch{return -1;}}
                    int count=Field("FanTable_Len");
                    var points=temp.Zip(rpm,(a,b)=>(Temp:Convert.ToInt32(a),Rpm:Convert.ToInt32(b))).Take(count).ToArray();
                    if(!extreme&&sensor==1){CpuSensorTemps=points.Select(p=>p.Temp).ToArray();return "";}
                    if(count>=2&&count==Field("SensorTable_Len")&&points.Length==count&&points.All(p=>p.Temp is >=0 and <=125 && p.Rpm is >=0 and <=12000))
                        (extreme?ExtremeFans:FanTables).Add(new($"风扇 {Field("Fan_Id")}  ·  传感器 {sensor}",points,Field("CurrentFanMinSpeed"),Field("CurrentFanMaxSpeed"),Field("FanSpeedStep"),Field("StartOnlyUpwardAdjustNumber"),Field("EndOnlyUpwardAdjustNumber")));
                    if(extreme)return "";
                    return $"风扇 {r.Properties_.Item("Fan_Id").Value}  ·  "+string.Join("   ",temp.Zip(rpm,(a,b)=>$"{a}°/{b}"));
                });
                if(tables!="")hardware+="\n固件自定义风扇表（°C / RPM，非实时转速）\n"+tables.Trim('、').Replace("、","\n");
            }
            FanTables.Sort((a,b)=>string.CompareOrdinal(a.Name,b.Name));
            if(design!=""||full!="")Details=Details with{Battery=string.Join("\n",new[]{batteryName,design!=""?"设计容量 "+design:"",full!=""?"满充容量 "+full:""}.Where(v=>v.Length>0))};
            if(design!=""||full!="")hardware+=$"\n电池  ·  设计容量 {design}    满充容量 {full}";
        }catch(Exception e){hardware="设备详情不可用："+e.Message;Console.Error.WriteLine(e);}
        status=!Target?"当前机型仅开放监控与 Windows 设置。":!Admin?"联想控制和部分传感器需要右键以管理员身份运行。":"未识别的硬件控制已禁用，可在「我的设备」查看接口诊断。";
        try{if(Target)Bios.Discover();}catch(Exception e){status+="  固件检测："+e.Message;Console.Error.WriteLine(e);}
    }
    // Only one sensor job may be in flight. A slow firmware getter must not
    // hold up the Windows/NVIDIA sample or a UI update.
    void ScheduleSensors(){
        if(!Admin||!Target||Interlocked.Exchange(ref sensorBusy,1)!=0)return;
        _=Task.Run(()=>{
            try{
                string Field(int key,int max,string unit){
                    lock(Gate)return Bios.Sensor(key) is int v && v>=0&&v<=max?$"{v} {unit}":"—";
                }
                cpuTelemetry=$"{Field(0,125,"°C")}   风扇 {Field(2,12000,"RPM")}";
                fanTelemetry=Field(3,12000,"RPM");
                if(!singleNvidia)gpuTelemetry=Field(1,125,"°C");
                if(firmwareClock!=0||Environment.TickCount64>=retryClockAfter){
                    lock(Gate)firmwareClock=Bios.Sensor(4)??0;
                    retryClockAfter=Environment.TickCount64+30000;
                }
            }finally{Volatile.Write(ref sensorBusy,0);}
        });
    }
    long retryClockAfter;
    volatile int firmwareClock;
    public void Read(MonitorData data){
        lock(sampling){
            if(count==0){lock(Gate){Inventory();Refresh();}}
            if(!Admin||!Target)Sync(WindowsPower);
            ScheduleSensors();
            if(count%60==0){
                var parts=new List<string>();
                foreach(var disk in DriveInfo.GetDrives())try{if(disk.DriveType==DriveType.Fixed && disk.IsReady)parts.Add($"{disk.Name}  可用 {disk.AvailableFreeSpace/1073741824d:F1} / {disk.TotalSize/1073741824d:F1} GB");}catch(IOException){}catch(UnauthorizedAccessException){}
                disks=string.Join("     ",parts);
            }
            count++;
            string cpu=$"{cpuTelemetry}   {clock.Read(firmwareClock)}";
            string display=singleNvidia && View.Settings.GetValueOrDefault(Display) is null or 3 ? gpu.Read(ref data.Values[1]):"";
            if(display=="")display=gpuTelemetry;
            display+="   风扇 "+fanTelemetry;
            data.Values[1]??=data.Gpu();
            data.History[1][^1]=data.Values[1];
            var battery=Native.Battery();
            lock(publish)View=new(cpu,display,battery,hardware,disks,View.Settings,status){Reasons=View.Reasons};
        }
    }
    readonly object publish=new();
    public int? ReadMode(){
        lock(Gate){Sync(Mode);return settings[Mode];}
    }
    public void Sync(params int[] keys){
        // Release the bus between unrelated reads so a mode notification can preempt the batch.
        if(keys.Length>1){foreach(int key in keys)Sync(key);return;}
        lock(Gate){
            bool dirty=false;
            foreach(int id in keys){
                int? next=id==WindowsPower?Native.PowerMode():Bios.TryRead(id);
                dirty|=!settings.TryGetValue(id,out var old)||old!=next||View.Reasons.GetValueOrDefault(id)!=Bios.Reasons.GetValueOrDefault(id);
                settings[id]=next;
            }
            if(dirty)lock(publish)View=View with{Settings=new(settings),Reasons=new(Bios.Reasons)};
        }
    }
    public void Refresh()=>Sync(Mode,Pad,Charge,Display,WinKey,FnQ,FullFan,Lid,Boot,WindowsPower);
    public void Dispose(){lock(sampling){clock.Dispose();gpu.Dispose();}}
}
