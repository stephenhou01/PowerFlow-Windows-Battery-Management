using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
namespace PowerFlow {
internal sealed partial class PanelWindow {
    readonly string model=WindowsProvider.Model;
    int historyPage;
    List<SpanInfo> recent=new List<SpanInfo>();
    void Reload(){recent=Host.History.Sessions(E.Session,historyPage);}
    void Row(Canvas c,int y,string name,string value,bool unavailable=false){
        c.Text(name,32,y,129,27,12.5f,c.P.Muted);
        c.Text(value,159,y,181,27,12.5f,unavailable?c.P.Faint:c.P.Ink,!unavailable,2);
    }
    void Details(Canvas c){
        var a=E.Current; var p=c.P;
        c.Card(16,62,340,154);
        c.Text(model.Trim().Length==0?L.Device:model,32,69,310,31,13.5f,p.Ink,true,0,true);
        Row(c,100,L.Data,a.Source);
        Row(c,127,L.Packs,a.Packs>0?L.Format(L.PackCount,a.Packs):L.Aggregate);
        Row(c,154,L.Supply,a.AC.HasValue?(a.AC==true?L.Connected:L.Disconnected):L.Unavailable);
        Row(c,181,L.Basis,E.Estimate);
        c.Card(16,226,340,152);
        Row(c,234,L.DesignCapacity,Fmt(a.Design,"0.00"," Wh"));
        Row(c,261,L.Capacity,Fmt(a.Full,"0.00"," Wh"));
        Row(c,288,L.Remaining,Fmt(a.Wh,"0.00"," Wh"));
        Row(c,315,L.Limit,a.Limit.HasValue?a.Limit+"%":L.Unavailable,!a.Limit.HasValue);
        Row(c,342,L.Target,E.Target+"%"+(Host.Options.Target>0?"  ·  "+L.Manual:"  ·  "+L.Automatic));
        c.Card(16,388,340,100);
        Row(c,397,L.Rated,L.Unavailable,true);
        Row(c,424,L.Measured,Fmt(a.Input,"0.0"," W",L.Unavailable),!a.Input.HasValue);
        Row(c,451,L.Load,Fmt(Reading.LoadWithLosses(a.Input,a.Watts),"0.0"," W",L.Unavailable),!a.Input.HasValue);
        c.Text(L.AmpsCalc,23,497,328,23,11.5f,p.Muted,false,1);
        c.Text(a.Relative?L.Relative:L.HealthFormula,23,520,328,23,11.5f,p.Muted,false,1);
    }
    void HistoryPage(Canvas c){
        var p=c.P;var a=E.Current;
        bool active=a.State==Mode.Charge;
        c.Card(16,62,340,117);
        c.Text(active?L.Added:L.Status,32,72,135,22,12,p.Muted);
        c.Text(active && E.Seconds>0?E.Energy.ToString("0.00")+" Wh":Reading.Label(a.State),32,93,308,43,active?26:19,p.Green,true);
        string time=active?L.Format(L.SessionTime,Reading.Local(E.Session).ToString("HH:mm:ss"),(E.Seconds<60?(int)E.Seconds+L.SecUnit:(int)(E.Seconds/60)+L.MinUnit)):L.OnCharge;
        c.Text(time,32,137,308,28,12,p.Muted);
        c.Text(L.Last90,23,187,158,33,13,p.Ink,true);
        c.Text(L.Range,163,187,185,33,11.5f,p.Faint,false,2);
        if(recent.Count==0){
            c.Card(16,223,340,147);c.Icon("history",169,246,34,p.Faint);
            c.Text(Host.History.Ready?L.NoHistory:L.NoDatabase,22,292,328,24,14,p.Muted,true,1);
            c.Text(Host.History.Ready?L.AfterCharge:L.CanMonitor,22,318,328,24,12,p.Faint,false,1);
        }else{
            c.Card(16,223,340,Math.Min(5,recent.Count)*51+10);
            for(int i=0;i<Math.Min(5,recent.Count);i++){
                var row=recent[i];int y=228+i*51;
                if(i>0)c.Line(30,y,342,y,p.Line);
                string timeText=Reading.Local(row.Start).ToString(L.ShortDate+"  HH:mm")+" – "+Reading.Local(row.End).ToString("HH:mm");
                c.Text(timeText,31,y+3,170,23,12.5f,p.Ink,true,0,true);
                c.Text(Fmt(row.First,"0","%")+" → "+Fmt(row.Last,"0","%"),202,y+3,138,23,12,p.Muted,false,2);
                c.Text(row.Sec>0?L.MeanPower+row.Mean.ToString("0.0")+" W  ·  "+(int)row.Sec/60+L.MinShort+" "+(int)row.Sec%60+L.SecUnit:L.TooBrief,31,y+25,200,21,11.5f,p.Faint);
                c.Text(row.Sec>0?row.InWh.ToString("0.00")+" Wh":"—",233,y+23,107,23,13,p.Green,true,2,true);
            }
        }
        if(historyPage>0)Button(c,"back",21,504,36,33,()=>{historyPage--;Reload();});
        if(recent.Count>5)Button(c,"next",315,504,36,33,()=>{historyPage++;Reload();});
        c.Text(!Host.History.Ready||Host.History.WriteFailed?L.WriteFailed:L.Format(L.SaveEvery,historyPage+1),57,504,258,34,11.5f,p.Faint,false,1);
    }
    void Switch(Canvas c,int y,string label,bool on,Action change){
        var p=c.P;
        if(Zone(27,y,318,34,()=>{change();Host.Apply();}))c.Rect(25,y,322,34,8,p.Chip);
        c.Text(label,33,y,254,34,12.5f,p.Ink);
        c.Rect(301,y+7,38,20,10,on?p.Green:Palette.Mix(p.Muted,p.Card,.52f));
        c.Circle(on?329:311,y+17,7,Color.White);
    }
    void LanguageCard(Canvas c){
        var p=c.P;var o=Host.Options;
        c.Card(16,478,340,85);
        c.Text(L.Language+(L.Code=="en"?"":"  /  Language"),30,481,170,23,12,p.Ink,true);
        c.Text(L.CurrentName,201,481,137,23,11.4f,p.Muted,false,2);
        for(int i=0;i<6;i++){
            int k=i;float x=27+(i%3)*107,y=505+(i/3)*27;
            bool chosen=o.Language==L.Choice(i);
            bool hot=Zone(x,y,104,25,()=>Host.SelectLanguage(k));
            c.Rect(x,y,104,25,7,chosen?Palette.Mix(p.Card,p.Green,.15f):hot?p.Tint:p.Chip);
            c.Text(L.Name(i),x+2,y,100,25,11.6f,chosen?p.Green:p.Ink,chosen,1);
        }
    }
    void Preferences(Canvas c){
        var o=Host.Options;var p=c.P;
        c.Card(16,62,340,121);
        c.Text(L.Theme,33,70,83,33,12.5f,p.Ink);
        Segments(c,123,73,216,28,new[]{L.System,L.Light,L.Dark},o.Theme,i=>{o.Theme=i;Host.Apply();});
        Switch(c,108,L.Startup,Options.StartUp,Options.ToggleRun);
        Switch(c,142,L.Floating,o.Mini,()=>o.Mini=!o.Mini);
        c.Card(16,193,340,151);
        Switch(c,200,L.OnTop,o.Top,()=>o.Top=!o.Top);
        Switch(c,234,L.PassThrough,o.ClickThrough,()=>o.ClickThrough=!o.ClickThrough);
        Switch(c,268,L.Hide,o.AutoHide,()=>o.AutoHide=!o.AutoHide);
        c.Text(L.Opacity,33,302,88,34,12.5f,p.Ink);
        int[] alpha={50,70,90,100};
        Segments(c,122,306,217,26,new[]{"50%","70%","90%","100%"},Array.IndexOf(alpha,o.Alpha),i=>{o.Alpha=alpha[i];Host.Apply();});
        c.Card(16,354,340,115);
        Switch(c,360,L.FullAlert,o.NotifyFull,()=>o.NotifyFull=!o.NotifyFull);
        Switch(c,394,L.SlowAlert,o.NotifyAlert,()=>o.NotifyAlert=!o.NotifyAlert);
        c.Text(L.Target,33,428,95,34,12.5f,p.Ink);
        int[] targets={0,60,80,90,100};
        Segments(c,109,432,230,26,new[]{L.Automatic,"60%","80%","90%","100%"},Array.IndexOf(targets,o.Target),i=>{o.Target=targets[i];Host.Apply();},11.2f);
        LanguageCard(c);
        c.Text(L.TargetNote,19,565,334,22,11.5f,p.Muted,false,1);
        c.Text(o.Stored?"PowerFlow  1.5   ·   "+L.LocalOnly:L.SettingsFailed,21,587,330,22,11.5f,o.Stored?p.Faint:p.Red,false,1);
    }
}
}
