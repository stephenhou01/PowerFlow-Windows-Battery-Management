using System;
using System.IO;
using Microsoft.Win32;
using System.Windows.Forms;
namespace PowerFlow {
internal sealed class Options {
    readonly string file;
    public string Language="auto";
    public int Theme,Target,Alpha=90,X=int.MinValue,Y=int.MinValue;
    public bool Mini,ClickThrough,Top=true,AutoHide,NotifyFull,NotifyAlert;
    public bool Stored=true,TrackApps=true,TrackSleep=true;
    public Options(string root){
        file=Path.Combine(root,"settings.ini");
        try{
            if(!File.Exists(file))return;
            foreach(var line in File.ReadAllLines(file)){
                var p=line.Split('=');int n;
                if(p.Length!=2)continue;
                if(p[0]=="language"){Language=L.Normalize(p[1]);continue;}
                if(!int.TryParse(p[1],out n))continue;
                bool on=n==1;
                switch(p[0]){
                    case "trackSleep":TrackSleep=on;break;
                    case "trackApps":TrackApps=on;break;
                    case "theme":if(n>=0 && n<=2)Theme=n;break;
                    case "target":if(n==0 || n>=40 && n<=100)Target=n;break;
                    case "alpha":if(n>=40 && n<=100)Alpha=n;break;
                    case "x":X=n;break;case "y":Y=n;break;
                    case "mini":Mini=on;break;case "pass":ClickThrough=on;break;case "top":Top=on;break;
                    case "autoHide":AutoHide=on;break;case "notifyFull":NotifyFull=on;break;case "notifyAlert":NotifyAlert=on;break;
                }
            }
        }catch{Stored=false;}
    }
    public void Save(){
        try{
            File.WriteAllLines(file+".new",new[]{"language="+Language,"trackApps="+B(TrackApps),"trackSleep="+B(TrackSleep),"theme="+Theme,"target="+Target,"alpha="+Alpha,"x="+X,"y="+Y,"mini="+B(Mini),"pass="+B(ClickThrough),"top="+B(Top),"autoHide="+B(AutoHide),"notifyFull="+B(NotifyFull),"notifyAlert="+B(NotifyAlert)});
            if(File.Exists(file))File.Replace(file+".new",file,null);else File.Move(file+".new",file);Stored=true;
        }catch{Stored=false;}
    }
    static int B(bool b){return b?1:0;}
    public bool Dark {get{
        if(Theme!=0)return Theme==2;
        try{return Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1))==0;}catch{return false;}
    }}
    const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    static string Command {get{return "\""+Application.ExecutablePath+"\"";}}
    public static bool StartUp {get{
        try{return string.Equals(Registry.GetValue(@"HKEY_CURRENT_USER\"+RunKey,"PowerFlow",null) as string,Command,StringComparison.OrdinalIgnoreCase);}catch{return false;}
    }}
    public static void ToggleRun(){
        try{using(var key=Registry.CurrentUser.CreateSubKey(RunKey)){
            if(StartUp)key.DeleteValue("PowerFlow",false);else key.SetValue("PowerFlow",Command);
        }}catch{MessageBox.Show(L.RunFailed,"PowerFlow");}
    }
}
}
