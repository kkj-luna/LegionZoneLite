using System.Runtime.InteropServices;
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
