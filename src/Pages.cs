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
        c.Text(model.Trim().Length==0?"本机电池":model,32,69,310,31,13.5f,p.Ink,true,0,true);
        Row(c,100,"数据来源",a.Source);
        Row(c,127,"电池组",a.Packs>0?a.Packs+" 组":"系统汇总");
        Row(c,154,"外部供电",a.AC.HasValue?(a.AC==true?"已连接":"未连接"):"暂不可用");
        Row(c,181,"预测依据",E.Estimate);
        c.Card(16,226,340,152);
        Row(c,234,"设计容量",Fmt(a.Design,"0.00"," Wh"));
        Row(c,261,"当前最大容量",Fmt(a.Full,"0.00"," Wh"));
        Row(c,288,"剩余容量",Fmt(a.Wh,"0.00"," Wh"));
        Row(c,315,"充电保护上限",a.Limit.HasValue?a.Limit+"%":"暂不可用",!a.Limit.HasValue);
        Row(c,342,"预测目标",E.Target+"%"+(Host.Options.Target>0?"  ·  手动":"  ·  自动"));
        c.Card(16,388,340,100);
        Row(c,397,"充电器额定功率","暂不可用",true);
        Row(c,424,"实际输入功率",Fmt(a.Input,"0.0"," W","暂不可用"),!a.Input.HasValue);
        Row(c,451,"使用及转换损耗",Fmt(Reading.LoadWithLosses(a.Input,a.Watts),"0.0"," W","暂不可用"),!a.Input.HasValue);
        c.Text("功率为电池端净值，电流由功率和电压换算。",23,497,328,23,11.5f,p.Muted,false,1);
        c.Text(a.Relative?"设备只报告相对单位，无法换算为瓦。":"健康度为满充容量与设计容量之比。",23,520,328,23,11.5f,p.Muted,false,1);
    }
    void HistoryPage(Canvas c){
        var p=c.P;var a=E.Current;
        bool active=a.State==Mode.Charge;
        c.Card(16,62,340,117);
        c.Text(active?"本次充入":"当前状态",32,72,135,22,12,p.Muted);
        c.Text(active && E.Seconds>0?E.Energy.ToString("0.00")+" Wh":Reading.Label(a.State),32,93,308,43,active?26:19,p.Green,true);
        string time=active?"从 "+Reading.Local(E.Session).ToString("HH:mm:ss")+" 开始记录   ·   "+(E.Seconds<60?(int)E.Seconds+" 秒":(int)(E.Seconds/60)+" 分钟")+"有效数据":"下次开始充电时将自动记录";
        c.Text(time,32,137,308,28,12,p.Muted);
        c.Text("过去 90 天",23,187,158,33,13,p.Ink,true);
        c.Text("电量区间  /  充入量",163,187,185,33,11.5f,p.Faint,false,2);
        if(recent.Count==0){
            c.Card(16,223,340,147);c.Icon("history",169,246,34,p.Faint);
            c.Text(Host.History.Ready?"暂无已结束的充电记录":"本地历史库暂不可用",22,292,328,24,14,p.Muted,true,1);
            c.Text(Host.History.Ready?"正在充电的记录会在结束后出现":"实时监控仍可使用",22,318,328,24,12,p.Faint,false,1);
        }else{
            c.Card(16,223,340,Math.Min(5,recent.Count)*51+10);
            for(int i=0;i<Math.Min(5,recent.Count);i++){
                var row=recent[i];int y=228+i*51;
                if(i>0)c.Line(30,y,342,y,p.Line);
                string timeText=Reading.Local(row.Start).ToString("MM/dd  HH:mm")+" – "+Reading.Local(row.End).ToString("HH:mm");
                c.Text(timeText,31,y+3,170,23,12.5f,p.Ink,true,0,true);
                c.Text(Fmt(row.First,"0","%")+" → "+Fmt(row.Last,"0","%"),202,y+3,138,23,12,p.Muted,false,2);
                c.Text(row.Sec>0?"均值 "+row.Mean.ToString("0.0")+" W  ·  "+(int)row.Sec/60+" 分 "+(int)row.Sec%60+" 秒":"观测时间较短",31,y+25,200,21,11.5f,p.Faint);
                c.Text(row.Sec>0?row.InWh.ToString("0.00")+" Wh":"—",233,y+23,107,23,13,p.Green,true,2,true);
            }
        }
        if(historyPage>0)Button(c,"back",21,504,36,33,()=>{historyPage--;Reload();});
        if(recent.Count>5)Button(c,"next",315,504,36,33,()=>{historyPage++;Reload();});
        c.Text(!Host.History.Ready||Host.History.WriteFailed?"历史写入暂不可用":"第 "+(historyPage+1)+" 页   ·   每 45 秒保存至本机",57,504,258,34,11.5f,p.Faint,false,1);
    }
    void Switch(Canvas c,int y,string label,bool on,Action change){
        var p=c.P;
        if(Zone(27,y,318,34,()=>{change();Host.Apply();}))c.Rect(25,y,322,34,8,p.Chip);
        c.Text(label,33,y,254,34,12.5f,p.Ink);
        c.Rect(301,y+7,38,20,10,on?p.Green:Palette.Mix(p.Muted,p.Card,.52f));
        c.Circle(on?329:311,y+17,7,Color.White);
    }
    void Preferences(Canvas c){
        var o=Host.Options;var p=c.P;
        c.Card(16,62,340,121);
        c.Text("外观",33,70,83,33,12.5f,p.Ink);
        Segments(c,123,73,216,28,new[]{"跟随系统","浅色","深色"},o.Theme,i=>{o.Theme=i;Host.Apply();});
        Switch(c,108,"登录 Windows 时启动",Options.StartUp,Options.ToggleRun);
        Switch(c,142,"显示迷你悬浮窗",o.Mini,()=>o.Mini=!o.Mini);
        c.Card(16,193,340,151);
        Switch(c,200,"始终置顶",o.Top,()=>o.Top=!o.Top);
        Switch(c,234,"鼠标穿透",o.ClickThrough,()=>o.ClickThrough=!o.ClickThrough);
        Switch(c,268,"鼠标移开后自动隐藏",o.AutoHide,()=>o.AutoHide=!o.AutoHide);
        c.Text("不透明度",33,302,88,34,12.5f,p.Ink);
        int[] alpha={50,70,90,100};
        Segments(c,122,306,217,26,new[]{"50%","70%","90%","100%"},Array.IndexOf(alpha,o.Alpha),i=>{o.Alpha=alpha[i];Host.Apply();});
        c.Card(16,354,340,115);
        Switch(c,360,"充满或达到目标时通知",o.NotifyFull,()=>o.NotifyFull=!o.NotifyFull);
        Switch(c,394,"插电仍放电或充电变慢时通知",o.NotifyAlert,()=>o.NotifyAlert=!o.NotifyAlert);
        c.Text("预测目标",33,428,95,34,12.5f,p.Ink);
        int[] targets={0,60,80,90,100};
        Segments(c,109,432,230,26,new[]{"自动","60%","80%","90%","100%"},Array.IndexOf(targets,o.Target),i=>{o.Target=targets[i];Host.Apply();},11.2f);
        c.Text("预测目标只用于估算时间，不改变硬件充电设置。",19,481,334,25,11.5f,p.Muted,false,1);
        c.Text(o.Stored?"PowerFlow  1.3   ·   所有数据仅保存在本机":"设置未能保存，请检查目录权限",21,512,330,25,11.5f,o.Stored?p.Faint:p.Red,false,1);
    }
}
}
