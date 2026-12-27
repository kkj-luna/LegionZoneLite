using System.IO;

namespace LegionZoneLite;
internal static class AppSettings
{
    static string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LegionZoneLite");
    internal static string Folder=>folder;
    internal static string ThemeFile=>Path.Combine(folder,"theme.txt");
    internal static string ProfileFile=>Path.Combine(folder,"profiles.json");
    internal static string PanelPreference=>Path.Combine(folder,"auto-panel.txt");

    // Both self-checks run in a dedicated process and must never touch user settings.
    internal static void UseTemporaryDirectory()=>folder=Path.Combine(Path.GetTempPath(),Path.GetRandomFileName());
    internal static string AppearanceFile=>Path.Combine(folder,"fluent-color.txt");
    internal static bool LoadFluentDark()=>Read(AppearanceFile)=="Dark";
    internal static void SaveFluentDark(bool enabled)=>Save(AppearanceFile,enabled?"Dark":"Light");
    internal static bool LoadTheme()=>Read(ThemeFile)=="Cockpit";
    internal static bool LoadAutoPanel()=>Read(PanelPreference)=="on";
    internal static void SaveTheme(bool dark)=>Save(ThemeFile,dark?"Cockpit":"Fluent");
    internal static void SaveAutoPanel(bool enabled)=>Save(PanelPreference,enabled?"on":"off");

    static string? Read(string path){
        try{return File.ReadAllText(path).Trim();}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){return null;}
    }
    static void Save(string path,string value){
        Directory.CreateDirectory(folder);
        File.WriteAllText(path,value);
    }
}
