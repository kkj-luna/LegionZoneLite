using System.Windows;

namespace LegionZoneLite;
internal sealed partial class MainWindow
{
    async Task Write(string prompt,Action change){
        if(changing||MessageBox.Show(this,prompt+"\n\n确认继续？","确认更改",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        changing=true;IsEnabled=false;
        try{
            await Task.Run(()=>{lock(machine.Gate){try{change();}finally{machine.Refresh();}}});
            fault=null;Title=BaseTitle+"  ·  "+prompt.Split('。')[0]+"（已回读）";
        }catch(Exception e){Title="Legion Zone Lite  ·  操作未确认";MessageBox.Show(this,e.Message,"操作未确认",MessageBoxButton.OK,MessageBoxImage.Warning);}
        finally{IsEnabled=true;changing=false;PresentKeys();RequestKeys(allKeys);await Sample();}
    }
}
