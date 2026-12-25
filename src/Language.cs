using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;
namespace PowerFlow {
// Only the UI thread changes culture. Sensor values, SQL and file formats stay invariant.
internal static partial class L {
    [DllImport("kernel32.dll")]static extern ushort GetUserDefaultUILanguage();
    static readonly string[] Codes={"zh","en","fr","es","ja"};
    static readonly string[] Defaults={"zh-CN","en-US","fr-FR","es-ES","ja-JP"};
    static readonly string[] Endonyms={"简体中文","English","Français","Español","日本語"};
    static int index;
    internal static string CurrentName {get{return Endonyms[index];}}
    internal static string TimeSpace {get{return index==0||index==4?"":" ";}}
    internal static string Code {get{return Codes[index];}}
    internal static string Face {get{return Code=="zh"?"Microsoft YaHei UI":Code=="ja"?"Yu Gothic UI":"Segoe UI";}}
    internal static string Choice(int i){return i==0?"auto":Codes[i-1];}
    internal static string Name(int i){return i==0?AutoLanguage:Endonyms[i-1];}
    internal static string Normalize(string code){
        string lang=(code??"").Trim().Split('-','_')[0].ToLowerInvariant();
        return Array.IndexOf(Codes,lang)>=0?lang:"auto";
    }
    internal static string Resolve(string choice,string windows){
        string value=Normalize(choice);
        if(value=="auto")value=Normalize(windows);
        return value=="auto"?"en":value;
    }
    static string WindowsLanguage(){
        try{return CultureInfo.GetCultureInfo((int)GetUserDefaultUILanguage()).Name;}
        catch{return CultureInfo.InstalledUICulture.Name;}
    }
    internal static bool Use(string choice){
        var selected=Resolve(choice,WindowsLanguage());
        int before=index;index=Array.IndexOf(Codes,selected);
        CultureInfo culture=CultureInfo.GetCultureInfo(Defaults[index]);
        Thread.CurrentThread.CurrentUICulture=culture;
        Thread.CurrentThread.CurrentCulture=culture;
        return before!=index;
    }
    internal static string ShortDate {get{return index==2||index==3?"dd/MM":"MM/dd";}}
    internal static string LongDate {get{return index==1?"MM/dd/yyyy":index==2||index==3?"dd/MM/yyyy":"yyyy/MM/dd";}}
    internal static string CompactDate {get{return index==1?"MM/dd/yy":index==2||index==3?"dd/MM/yy":"yy/MM/dd";}}
    internal static string Format(string format,params object[] args){return string.Format(CultureInfo.CurrentCulture,format,args);}
    static string Pick(string zh,string en,string fr,string es,string ja){
        switch(index){case 0:return zh;case 2:return fr;case 3:return es;case 4:return ja;default:return en;}
    }
}
}
