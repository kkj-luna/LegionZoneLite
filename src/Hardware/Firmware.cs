using Microsoft.Win32.SafeHandles;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace LegionZoneLite;

internal sealed class Firmware
{
    public static readonly bool Admin = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
    public static readonly bool Target = (string?)Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\BIOS","SystemProductName",null)=="83VK";
    public const int Igpu=0x10000, Lid=0x30000, Refresh=0xA0000, FnQ=0x100000, Boot=0x03010001, FullFan=0x04020000;
    public const int Mode=-1, Pad=-2, Charge=-3, Display=-4, WinKey=-6;
    public static readonly Dictionary<int,string> Parameters=new(){
        [0x0102FF00]="CPU 长期功耗 (W)",[0x0106FF00]="CPU 混合负载长期功耗 (W)",
        [0x0107FF00]="CPU Tau (s)",[0x0101FF00]="CPU 短期功耗 (W)",
        [0x0103FF00]="CPU 快速封装功耗 (W)",[0x0103FF01]="CPU 混合负载峰值 (W)",
        [0x0101FF01]="CPU 混合负载短期功耗 (W)",[0x0104FF00]="CPU 温度上限 (°C)",
        [0x0201FF00]="GPU Dynamic Boost (W)",[0x020BFF00]="GPU → CPU 动态分配 (W)",
        [0x0202FF00]="GPU TGP (W)",[0x0203FF00]="GPU 目标温度 (°C)",[0x0204FF00]="接电处理器功耗目标 (W)"};
    public sealed record Range(int Default,int[] Choices);
    public const int Extreme=224;
    public readonly Dictionary<int,int> ExtremeDefaults=[];
    public bool HasExtreme=>ExtremeDefaults.Count==Parameters.Count;
    public readonly Dictionary<int,Range> Limits=[];
    readonly Dictionary<int,int> flags=[];
    readonly Dictionary<string,object> instances=[];
    dynamic? service;
    readonly HashSet<string> supported=[];
    public readonly Dictionary<int,string> Reasons=[];
    public static dynamic Connect(string ns){ dynamic locator=Activator.CreateInstance(Type.GetTypeFromProgID("WbemScripting.SWbemLocator")!)!; return locator.ConnectServer(".",ns); }
    public void Discover(){
        service=Connect(@"root\wmi");
        var discrete=new Dictionary<int,List<int>>();
        foreach(dynamic row in service.ExecQuery("SELECT * FROM LENOVO_DISCRETE_DATA")){
            int id=(int)row.Properties_.Item("IDs").Value;
            if(!discrete.ContainsKey(id))discrete[id]=[];
            discrete[id].Add((int)row.Properties_.Item("Value").Value);
        }
        foreach(dynamic row in service.ExecQuery("SELECT * FROM LENOVO_CAPABILITY_DATA_01")){
            int id=(int)row.Properties_.Item("IDs").Value;
            // The third byte identifies the thermal mode. Match known controls only.
            bool extreme=((id>>8)&255)==Extreme;
            int key=extreme?id|0xFF00:id;
            if(!Parameters.ContainsKey(key) || (int)row.Properties_.Item("Capability").Value==0)continue;
            int min=(int)row.Properties_.Item("MinValue").Value,max=(int)row.Properties_.Item("MaxValue").Value,step=(int)row.Properties_.Item("Step").Value,def=(int)row.Properties_.Item("DefaultValue").Value;
            if(min<0||max<min||max>1000)continue;
            if(extreme){
                if(def>=min&&def<=max)ExtremeDefaults[key]=def;
                continue;
            }
            int[] choices=discrete.TryGetValue(id,out var values)?values.Where(x=>x>=min&&x<=max).Distinct().Order().ToArray():step>0?Enumerable.Range(min,max-min+1).Where(x=>(x-min)%step==0).ToArray():[];
            if(choices.Contains(def))Limits[id]=new(def,choices);
        }
        foreach(dynamic row in service.ExecQuery("SELECT * FROM LENOVO_CAPABILITY_DATA_00"))flags[(int)row.Properties_.Item("IDs").Value]=(int)row.Properties_.Item("Capability").Value;
    }
    object? Call(string type,string method,string? result,params (string Name,int Value)[] args){
        if(service==null)throw new InvalidOperationException("未连接联想 WMI");
        if(!instances.TryGetValue(type,out var obj)){
            foreach(dynamic item in service.ExecQuery("SELECT * FROM LENOVO_"+type)){instances[type]=obj=item;break;}
        }
        if(obj==null)throw new InvalidOperationException("缺少 "+type);
        dynamic target=obj;
        dynamic? input=null;
        if(args.Length>0){
            input=service.Get("LENOVO_"+type).Methods_.Item(method).InParameters.SpawnInstance_();
            foreach(var arg in args)input.Properties_.Item(arg.Name).Value=arg.Value;
        }
        // SWbemObject treats an omitted argument differently from an explicit null.
        // Only retry reads. A failed write may already have reached the controller.
        dynamic? output;
        if(args.Length==0 && result!=null){
            try{output=target.ExecMethod_(method);}
            catch(Exception first){
                try{output=service.ExecMethod(target.Path_.RelPath,method);}
                catch(Exception second){
                    instances.Remove(type);
                    throw new InvalidOperationException($"{method}: 0x{first.HResult:X8} / 0x{second.HResult:X8}",second);
                }
            }
        }else output=target.ExecMethod_(method,input);
        if(result==null)return null;
        return output!.Properties_.Item(result).Value ?? throw new InvalidOperationException("无返回值");
    }
    int Game(string method)=>Convert.ToInt32(Call("GAMEZONE_DATA",method,"Data"));
    void SetGame(string method,int value)=>Call("GAMEZONE_DATA",method,null,("Data",value));
    int Feature(int id)=>Convert.ToInt32(Call("OTHER_METHOD","GetFeatureValue","value",("IDs",id)));
    void SetFeature(int id,int value)=>Call("OTHER_METHOD","SetFeatureValue",null,("IDs",id),("value",value));
    public int? TryRead(int key){
        Reasons.Remove(key);
        int? Fail(string reason){Reasons[key]=reason;return null;}
        if(!Target)return Fail("机型未验证");
        if(!Admin)return Fail("需管理员权限");
        try{
            string? support=key switch{Mode=>"IsSupportSmartFan",Pad=>"IsSupportDisableTP",WinKey=>"IsSupportDisableWinKey",Display=>"IsSupportGSync",_=>null};
            if(support!=null&&!supported.Contains(support)){if(Game(support)<=0)return Fail("固件未报告支持");supported.Add(support);}
            int value;
            switch(key){
                case Mode:value=Game("GetSmartFanMode");break;
                case Pad:value=Game("GetTPStatus");break;
                case WinKey:value=Game("GetWinKeyStatus");break;
                case Charge:value=Energy.Current();break;
                case Display:
                    if(flags.GetValueOrDefault(Igpu)!=7)return Fail("显卡接口未确认");
                    int mux=Game("GetGSyncStatus");
                    if(mux is not (0 or 1))return Fail($"未知 MUX 值 {mux}");
                    value=mux==1?3:Feature(Igpu);
                    if(mux==0 && value is not (0 or 1 or 2))return Fail($"未知集显值 {value}");
                    break;
                default:
                    if(Limits.ContainsKey(key))return Feature(key);
                    if(!flags.TryGetValue(key,out var mask))return Fail("未发现接口");
                    if(mask!=7)return Fail($"能力值 {mask}，写入未验证");
                    value=Feature(key);break;
            }
            return Valid(key,value)?value:Fail($"未识别状态 {value}");
        }catch(Exception ex){return Fail($"读取失败 0x{(ex.InnerException??ex).HResult:X8}");}
    }
    public string Diagnostics(){
        var lines=new List<string>{$"83VK 匹配: {Target}    管理员: {Admin}"};
        if(!Admin||!Target)return lines[0]+"\n未执行联想专用查询。";
        void Probe(string name,Func<int> read){
            try{lines.Add($"{name} = {read()}");}
            catch(Exception ex){lines.Add($"{name}: {ex.GetType().Name} 0x{(ex.InnerException??ex).HResult:X8}");}
        }
        foreach(string name in new[]{"IsSupportSmartFan","GetSmartFanMode","GetThermalMode","IsSupportDisableTP","GetTPStatus","IsSupportDisableWinKey","GetWinKeyStatus","IsSupportGSync","GetGSyncStatus","GetIGPUModeStatus","GetCpuFrequency"})Probe(name,()=>Game(name));
        lines.Add($"IGPU 能力 = {flags.GetValueOrDefault(Igpu)}    自动刷新率能力 = {flags.GetValueOrDefault(Refresh)}");
        if(flags.ContainsKey(Igpu))Probe("IGPU 状态",()=>Feature(Igpu));
        lines.Add(Panel.Inspect()?.ToString()??"未检测到独立启用且支持双档的内屏");
        return string.Join(Environment.NewLine,lines);
    }
    public int? Sensor(int key){
        if(!Admin || !Target)return null;
        try{return key switch{
            0=>Feature(0x05040000),1=>Feature(0x05050000),2=>Feature(0x04030001),3=>Feature(0x04030002),
            _=>DecodeFrequency(Game("GetCpuFrequency"))};}
        catch(Exception){try{return key switch{0=>Game("GetCPUTemp"),1=>Game("GetGPUTemp"),_=>null};}catch(Exception){return null;}}
    }
    static int DecodeFrequency(int v)=>Math.Max(v&65535,(v>>16)&65535);
    public static bool Valid(int key,int value)=>key switch{
        Mode=>value is 1 or 2 or 3 or Extreme or 255, Display=>value is >=0 and <=3,
        Charge=>value is 0 or 1 or 2, Pad or WinKey or Lid or Boot or FnQ or FullFan=>value is 0 or 1,_=>false};
    public void Change(int key,int old,int value){
        if(!Valid(key,old)||!Valid(key,value)||TryRead(key)!=old)throw new InvalidOperationException("状态已变化或接口不可用，请刷新后重试。");
        if(key==Mode && value==Extreme && (!Target||!Admin||!HasExtreme))throw new InvalidOperationException("未确认本机支持超能模式。");
        if(key==Mode && value is 3 or Extreme or 255 && !Native.Ac())throw new InvalidOperationException("请先连接电源。");
        if(key==FullFan && TryRead(Mode)!=255)throw new InvalidOperationException("请先进入自定义模式。");
        switch(key){
            case Mode:SetGame("SetSmartFanMode",value);break;
            case Pad:SetGame("SetTPStatus",value);break;
            case WinKey:SetGame("SetWinKeyStatus",value);break;
            case Charge:Energy.Set(value);break;
            case Display:
                if(old==3 && value!=0 || value==3 && old!=0)throw new InvalidOperationException("请先切换到混合模式并重启，再选择目标模式。");
                if(old==3||value==3)SetGame("SetGSyncStatus",value==3?1:0);
                else SetFeature(Igpu,value);
                break;
            default:SetFeature(key,value);break;
        }
        for(int attempt=0;attempt<8;attempt++){if(TryRead(key)==value)return;Thread.Sleep(50);}
        if(TryRead(key)!=value)throw new InvalidOperationException(key==Display?"未确认显卡已切换，可能需要重启。请保存工作后手动重启核对。":"回读未确认变更，可能受固件或其他软件限制。请核对当前状态。");
    }
    public Dictionary<int,int> ReadProfile(){
        if(TryRead(Mode)!=255)throw new InvalidOperationException("请先进入自定义模式，确认已使用管理员权限。");
        var result=new Dictionary<int,int>();
        foreach(var (id,range) in Limits){
            if(TryRead(id) is not int current||!range.Choices.Contains(current))
                throw new InvalidOperationException(Parameters[id]+" 当前值无法验证，未更改草稿。");
            result[id]=current;
        }
        if(TryRead(Mode)!=255)throw new InvalidOperationException("性能模式已变化，请重试。");
        return result;
    }
    public void Apply(Dictionary<int,int> edits,Dictionary<int,int> expected){
        if(edits.Count==0||!Native.Ac()||TryRead(Mode)!=255)throw new InvalidOperationException("仅可在接电且处于自定义模式时应用。");
        if(edits.TryGetValue(0x0102FF00,out var sustained)&&edits.TryGetValue(0x0101FF00,out var boost)&&sustained>boost ||
           edits.TryGetValue(0x0106FF00,out sustained)&&edits.TryGetValue(0x0101FF01,out boost)&&sustained>boost)
            throw new InvalidOperationException("长期功耗不能超过对应短期限制。");
        var before=ReadProfile();
        if(before.Count!=expected.Count||before.Any(p=>!expected.TryGetValue(p.Key,out int v)||v!=p.Value))throw new InvalidOperationException("参数已变化，请重新读取当前值。");
        foreach(var (id,v) in edits){
            if(!Limits.TryGetValue(id,out var range)||!range.Choices.Contains(v)||!before.ContainsKey(id))throw new InvalidOperationException("参数范围或当前值无法确认，已取消。");

        }
        var changed=new Stack<int>();
        try{
            foreach(var (id,v) in edits){
                if(before[id]==v)continue;
                if(!Native.Ac()||TryRead(Mode)!=255||TryRead(id)!=before[id])throw new InvalidOperationException("硬件状态发生变化");
                changed.Push(id);SetFeature(id,v);
                if(TryRead(id)!=v)throw new InvalidOperationException(Parameters[id]+" 回读不一致");
            }
            if(edits.Any(x=>TryRead(x.Key)!=x.Value))throw new InvalidOperationException("最终参数不一致");
        }catch(Exception e){
            bool restored=true;
            foreach(int id in changed)try{if(TryRead(Mode)!=255||!Native.Ac()){restored=false;break;}SetFeature(id,before[id]);restored&=TryRead(id)==before[id];}catch{restored=false;}
            throw new InvalidOperationException(e.Message+(restored?"；已取消或恢复本次变更。":"；未能确认恢复，请立即核对设置。"));
        }
    }
}

internal static class Energy
{
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern SafeFileHandle CreateFile(string file,uint access,uint share,nint security,uint creation,uint attributes,nint template);
    [DllImport("kernel32.dll",SetLastError=true)] static extern bool DeviceIoControl(SafeFileHandle handle,uint code,ref uint input,uint size,out uint output,uint length,out uint bytes,nint overlap);
    static uint Command(uint command){
        using var handle=CreateFile(@"\\.\EnergyDrv",3,3,0,3,128,0);
        if(handle.IsInvalid||!DeviceIoControl(handle,0x831020F8,ref command,4,out uint result,4,out uint bytes,0))throw new Win32Exception();
        if(command==255 && (bytes!=4||result==uint.MaxValue))throw new InvalidOperationException("无法读取充电模式");
        return result;
    }
    public static int Current(){uint state=Command(255);return (state&32)!=0?2:(state&4)!=0?1:0;}
    public static void Set(int mode){Command(mode==2?8u:5u);Thread.Sleep(100);Command(mode==2?3u:mode==1?7u:8u);}
}
