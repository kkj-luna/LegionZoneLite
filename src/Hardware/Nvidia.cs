using System.Runtime.InteropServices;
namespace LegionZoneLite;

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
