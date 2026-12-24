using System.Runtime.InteropServices;
namespace LegionZoneLite;

// Windows performance counters: nominal MHz times uncapped processor performance.
internal sealed class CpuFrequency : IDisposable
{
    [DllImport("pdh.dll")] static extern uint PdhOpenQueryW(nint source,nint data,out nint query);
    [DllImport("pdh.dll",CharSet=CharSet.Unicode,ExactSpelling=true)] static extern uint PdhAddEnglishCounterW(nint query,string path,nint data,out nint counter);
    [DllImport("pdh.dll")] static extern uint PdhCollectQueryData(nint query);
    [DllImport("pdh.dll")] static extern uint PdhGetFormattedCounterValue(nint counter,uint format,nint type,out Reading reading);
    [DllImport("pdh.dll")] static extern uint PdhCloseQuery(nint query);
    [StructLayout(LayoutKind.Explicit)] struct Reading{[FieldOffset(0)]public uint Status;[FieldOffset(8)]public double Value;}
    nint query,mhz,performance;
    bool attempted;
    public static bool Valid(double mhz)=>mhz is >=1 and <=9000;
    public string Read(int? firmware){
        if(firmware is int value && Valid(value))return $"{value} MHz";
        if(!attempted){
            attempted=true;
            const string path=@"\Processor Information(_Total)\";
            if(PdhOpenQueryW(0,0,out query)!=0 || PdhAddEnglishCounterW(query,path+"Processor Frequency",0,out mhz)!=0 || PdhAddEnglishCounterW(query,path+"% Processor Performance",0,out performance)!=0)Dispose();
        }
        if(query!=0 && PdhCollectQueryData(query)==0 &&
            PdhGetFormattedCounterValue(mhz,0x8200,0,out var clock)==0 && clock.Status<=1 &&
            PdhGetFormattedCounterValue(performance,0x8200,0,out var ratio)==0 && ratio.Status<=1){
            double estimate=clock.Value*ratio.Value/100;
            if(Valid(estimate))return $"≈ {estimate:F0} MHz (Windows 估算)";
        }
        return Native.CpuClock();
    }
    public void Dispose(){if(query!=0)PdhCloseQuery(query);query=0;}
}
