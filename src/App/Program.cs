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
        app.Run(win);
    }
}
