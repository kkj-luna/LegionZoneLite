namespace LegionZoneLite;

internal sealed record Snapshot(string Cpu,string Gpu,string Power,string Hardware,string Disks,Dictionary<int,int?> Settings,string Status){public Dictionary<int,string> Reasons {get;init;}=[];}
