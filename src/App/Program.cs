using System.Windows;

namespace LegionZoneLite;
internal static class Program
{
    [STAThread] static void Main(string[] args){
        var app=new Application();
        if(args is ["--check-gallery"]){MainWindow.CheckGallery();return;}
        if(args is ["--check"]){MainWindow.SelfCheck();return;}
        var win=new MainWindow();
        if(args is ["--preview",var folder]){win.Preview(folder);return;}
        if(args is ["--preview-modes",var target]){win.PreviewModes(target);return;}
        // A WinExe has no console: an unhandled exception would otherwise end the process without a trace.
        AppDomain.CurrentDomain.UnhandledException+=(_,e)=>ErrorLog.Write(e.ExceptionObject as Exception,false);
        TaskScheduler.UnobservedTaskException+=(_,e)=>{ErrorLog.Write(e.Exception,true);e.SetObserved();};
        app.DispatcherUnhandledException+=(_,e)=>{
            ErrorLog.Write(e.Exception,true);
            // Tell the user once; a fault repeating on every tick must not become a dialog storm.
            if(!warned){warned=true;MessageBox.Show("发生未处理的错误，已继续运行并记录到 "+ErrorLog.Path+"。如界面或状态异常，请重启程序。","Legion Zone Lite",MessageBoxButton.OK,MessageBoxImage.Warning);}
            e.Handled=true;
        };
        app.Run(win);
    }
    static bool warned;
}
