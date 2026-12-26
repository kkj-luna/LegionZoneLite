using Microsoft.Win32.SafeHandles;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace LegionZoneLite;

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
