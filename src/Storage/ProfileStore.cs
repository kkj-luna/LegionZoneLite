using System.IO;
using System.Text.Json;

namespace LegionZoneLite;
internal static class ProfileStore
{
    internal static Dictionary<string,Dictionary<int,int>> Load(){
        var path=AppSettings.ProfileFile;
        if(!File.Exists(path))return [];
        return JsonSerializer.Deserialize<Dictionary<string,Dictionary<int,int>>>(File.ReadAllText(path))??throw new InvalidDataException("配置文件无效");
    }
    internal static void Save(Dictionary<string,Dictionary<int,int>> profiles){
        var path=AppSettings.ProfileFile;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path+".tmp",JsonSerializer.Serialize(profiles));
        File.Move(path+".tmp",path,true);
    }
}
