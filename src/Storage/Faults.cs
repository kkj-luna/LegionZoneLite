namespace LegionZoneLite;

// A WinExe has no console, so stderr alone would hide these. Keep the latest ones for the diagnostics window.
internal static class Faults{
    const int Capacity=32;
    static readonly List<string> lines=[];
    public static void Add(string source,Exception e){
        lock(lines){
            // A query that fails on every sample would otherwise flood the list.
            string text=$"{source}: {e.GetType().Name} {e.Message}";
            if(lines.Count>0&&lines[^1].EndsWith(text,StringComparison.Ordinal))return;
            if(lines.Count==Capacity)lines.RemoveAt(0);lines.Add($"{DateTime.Now:HH:mm:ss} {text}");
        }
        Console.Error.WriteLine(e);
    }
    public static string Report(){lock(lines)return lines.Count==0?"无后台读取错误。":string.Join("\n",lines);}
}
