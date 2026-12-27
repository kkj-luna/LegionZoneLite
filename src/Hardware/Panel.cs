using System.Runtime.InteropServices;
namespace LegionZoneLite;

// Only the active eDP source on 83VK. Never change cloned paths or use a default display.
internal static class Panel
{
    [StructLayout(LayoutKind.Explicit,Size=72)] struct DisplayPath{
        [FieldOffset(0)]public long Adapter;
        [FieldOffset(8)]public uint Id;
        [FieldOffset(36)]public uint Technology;
    }
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode,Pack=4)] struct SourceName{
        public uint Type,Size;public long Adapter;public uint Id;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string Name;
    }
    [StructLayout(LayoutKind.Explicit,Size=220)] struct Mode{
        [FieldOffset(68)]public ushort Size;
        [FieldOffset(72)]public uint Fields;
        [FieldOffset(84)]public int Rotation;
        [FieldOffset(168)]public int Bits;
        [FieldOffset(172)]public int Width;
        [FieldOffset(176)]public int Height;
        [FieldOffset(180)]public int Flags;
        [FieldOffset(184)]public int Hz;
    }
    [DllImport("user32.dll")] static extern int GetDisplayConfigBufferSizes(uint flags,out uint paths,out uint modes);
    [DllImport("user32.dll")] static extern int QueryDisplayConfig(uint flags,ref uint count,[Out] DisplayPath[] paths,ref uint modes,[Out] byte[] modeData,nint topology);
    [DllImport("user32.dll")] static extern int DisplayConfigGetDeviceInfo(ref SourceName source);
    [DllImport("user32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)] static extern bool EnumDisplaySettingsW(string name,int index,ref Mode mode);
    [DllImport("user32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)] static extern int ChangeDisplaySettingsExW(string name,ref Mode mode,nint hwnd,uint flags,nint data);
    static string? Find(){
        if(!Firmware.Target||GetDisplayConfigBufferSizes(2,out var n,out var m)!=0||n==0)return null;
        var paths=new DisplayPath[n];
        if(QueryDisplayConfig(2,ref n,paths,ref m,new byte[64*m],0)!=0)return null;
        var active=paths.Take((int)n).ToArray();var panels=active.Where(x=>x.Technology==11).ToArray();
        if(panels.Length!=1)return null;
        var p=panels[0];
        if(active.Count(x=>x.Adapter==p.Adapter&&x.Id==p.Id)!=1)return null;
        var source=new SourceName{Type=1,Size=(uint)Marshal.SizeOf<SourceName>(),Adapter=p.Adapter,Id=p.Id};
        return DisplayConfigGetDeviceInfo(ref source)==0&&!string.IsNullOrWhiteSpace(source.Name)?source.Name:null;
    }
    internal sealed record State(string Device,int Width,int Height,int Current,int Low,int High){
        public override string ToString()=>$"内屏 {Width} × {Height} · {Current} Hz · 电池 {Low} / 接电 {High} Hz";
    }
    public static State? Inspect(){
        var device=Find();var cur=new Mode{Size=220};
        if(device==null||!EnumDisplaySettingsW(device,-1,ref cur))return null;
        var rates=new HashSet<int>();
        for(int i=0;i<4096;i++){
            var mode=new Mode{Size=220};if(!EnumDisplaySettingsW(device,i,ref mode))break;
            if(mode.Width==cur.Width&&mode.Height==cur.Height&&mode.Bits==cur.Bits&&mode.Rotation==cur.Rotation&&mode.Flags==cur.Flags)rates.Add(mode.Hz);
        }
        return Pick(rates) is {} pair?new(device,cur.Width,cur.Height,cur.Hz,pair.Low,pair.High):null;
    }
    // Low is the 60 Hz class; high is the fastest mode the panel lists, whatever its exact rate.
    internal static (int Low,int High)? Pick(IEnumerable<int> rates){
        int low=rates.Where(v=>v is 59 or 60).DefaultIfEmpty().Max(),high=rates.Where(v=>v>=100).DefaultIfEmpty().Max();
        return low>0&&high>0?(low,high):null;
    }
    public static string Switch(bool ac){
        var current=Inspect();if(current==null)return "内屏未就绪或处于复制模式，已跳过";
        int target=ac?current.High:current.Low;
        if(current.Current==target)return current.ToString();
        var mode=new Mode{Size=220,Fields=0x400000,Hz=target}; // DM_DISPLAYFREQUENCY only
        if(ChangeDisplaySettingsExW(current.Device,ref mode,0,2,0)!=0||Inspect()!=current||Native.Supply()!=ac)return "刷新率预检未通过，已跳过";
        if(ChangeDisplaySettingsExW(current.Device,ref mode,0,0,0)!=0)return "Windows 拒绝切换刷新率";
        var after=Inspect();return after?.Current==target?after.ToString():"内屏刷新率尚未确认";
    }
}
