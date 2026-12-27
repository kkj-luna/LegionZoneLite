using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.IO;

namespace LegionZoneLite;

internal sealed class MonitorData
{
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out ulong idle,out ulong kernel,out ulong user);
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In,Out] ulong[] status);
    ulong previousIdle, previousTotal;
    static string SystemInfo(string key,string name) => Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\"+key,name,null)?.ToString()?.Trim() ?? "—";
    public string Model = SystemInfo("BIOS","SystemFamily");
    public string Processor = SystemInfo(@"CentralProcessor\0","ProcessorNameString").Replace("(R)","").Replace("(TM)","");
    public string Graphics = "GPU 引擎";
    public string Memory = "物理内存";
    public string Storage = "—";
    public double Disk;
    public double?[] Values = new double?[3];
    public List<double?>[] History = [new(),new(),new()];
    public List<long> Times=[];
    int sample;
    dynamic? wmi;

    double? gpu;long gpuRead;
    // GPUEngine is a heavyweight perf query. Reuse the last value instead of running it on every sample.
    public double? Gpu(){
        if(Environment.TickCount64-gpuRead<1000)return gpu;
        gpuRead=Environment.TickCount64;return gpu=ReadGpu();
    }
    double? ReadGpu()
    {

        try {
            if(wmi == null){
                dynamic locator = Activator.CreateInstance(Type.GetTypeFromProgID("WbemScripting.SWbemLocator")!)!;
                wmi = locator.ConnectServer(".",@"root\cimv2");
            }
            var engines = new Dictionary<string,double>();
            foreach(dynamic row in wmi.ExecQuery("SELECT Name, UtilizationPercentage FROM Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine")){
                string id = row.Properties_.Item("Name").Value;
                int start = id.IndexOf("luid_",StringComparison.Ordinal);
                if(start<0) continue;
                string key = id[start..];
                engines[key] = engines.GetValueOrDefault(key)+Convert.ToDouble(row.Properties_.Item("UtilizationPercentage").Value);
            }
            return engines.Count==0 ? null : Math.Min(100,engines.Values.Max());
        } catch(Exception e){Console.Error.WriteLine(e);wmi=null;return null;}
    }
    public void Read()
    {
        if(GetSystemTimes(out var idle,out var kernel,out var user)){
            ulong total=kernel+user;
            Values[0]=previousTotal!=0 && total>previousTotal ? Math.Clamp(100-100.0*(idle-previousIdle)/(total-previousTotal),0,100) : null;
            previousTotal=total; previousIdle=idle;
        }
        ulong[] mem = new ulong[8]; mem[0]=64;
        if(GlobalMemoryStatusEx(mem)){
            Values[2]=mem[0]>>32;
            Memory=$"{(mem[1]-mem[2])/1073741824.0:F1} / {mem[1]/1073741824.0:F1} GB";
        }
        if(sample++%60==0){
            long total=0,free=0;
            foreach(var disk in DriveInfo.GetDrives()){
                try { if(disk.DriveType==DriveType.Fixed && disk.IsReady){total+=disk.TotalSize;free+=disk.TotalFreeSpace;} }
                catch(IOException){} catch(UnauthorizedAccessException){}
            }
            if(total>0){Disk=100.0*(total-free)/total;Storage=$"{(total-free)/1073741824.0:N1} / {total/1073741824.0:N1} GB";}
        }
        Values[1]=null;
        long now=Environment.TickCount64;Times.Add(now);
        int expired=Times.FindIndex(t=>now-t<=60000);
        if(expired>0)Times.RemoveRange(0,expired);
        for(int i=0;i<3;i++){
            History[i].Add(Values[i]);if(expired>0)History[i].RemoveRange(0,expired);
        }
    }
}
