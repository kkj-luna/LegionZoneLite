using System.IO;

namespace LegionZoneLite;

// Unhandled exceptions are appended here so that a silent exit can be traced after the fact.
internal static class ErrorLog{
    const long Limit=64*1024;
    internal static string Path=>System.IO.Path.Combine(AppSettings.Folder,"error.log");
    // ExceptionObject is typed as object, so accept anything and never leave an empty entry.
    internal static void Write(object? error,bool continued){
        try{
            Directory.CreateDirectory(AppSettings.Folder);
            var file=new FileInfo(Path);if(file.Exists&&file.Length>Limit)file.Delete();
            File.AppendAllText(Path,$"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {(continued?"已继续运行":"进程终止")}\r\n{(error?.ToString()??"未知异常")}\r\n\r\n");
        }catch{ /* Logging must never be what stops the app. */ }
    }
}
