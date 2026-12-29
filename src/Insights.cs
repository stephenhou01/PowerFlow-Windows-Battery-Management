using System;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
namespace PowerFlow {
internal sealed partial class PanelWindow {
    int wearRange=3,appRange,modeIndex,rankPage;
    long confirmUntil,nextView;
    bool clearError;
    WearView wear;
    UsageDay use;
    static string Hours(double sec){
        if(sec<60)return Math.Floor(sec)+L.SecUnit;
        if(sec<3600)return (int)(sec/60)+L.MinShort+" "+(int)sec%60+L.SecUnit;
        return (int)(sec/3600)+L.HourUnit+" "+((int)sec/60)%60+L.MinShort;
    }
    static string CompactTime(double seconds){
        if(seconds<60)return ((int)seconds)+L.SecUnit;
        if(seconds<3600)return ((int)seconds/60)+L.MinShort;
        return (seconds/3600).ToString("0.0")+L.HourUnit;
    }
    static string Energy(double wh){return wh<.01 && wh>0?(wh*1000).ToString("0.0")+" mWh":wh.ToString("0.00")+" Wh";}
    void ResetView(){
        confirmUntil=nextView=0;rankPage=0;clearError=false;
        wear=null;use=null;
    }
    void ObservePage(Canvas c){
        Segments(c,16,58,340,34,new[]{L.Wear,L.Usage,L.SleepTab,L.Tasks},Page-6,i=>Go(6+i),12);
        if(Page==9){TaskPage(c);return;}
        if(Page==8){SleepPage(c);return;}
        var db=Host.History;
        if(!db.StatsReady){
            c.Card(16,106,340,135);
            c.Text(L.NoDatabase,30,133,312,33,15,c.P.Ink,true,1);
            c.Text(L.CheckDisk,24,170,324,27,12,c.P.Muted,false,1);
            return;
        }
        if(Reading.Now>=nextView || Reading.Now+16000<nextView || Page==6 && wear==null || Page==7 && use==null){
            if(Page==6)wear=db.Wear(new[]{7,30,90,0}[wearRange]);
            else use=db.Usage(new[]{1,7,30}[appRange],Reading.Now);
            nextView=Reading.Now+(Page==6 || appRange==0?3000:15000);
        }
        if(Page==6)WearPage(c);else UsagePage(c);
        if(db.StatsFailed || db.WriteFailed){
            c.Rect(22,582,328,25,7,c.P.Card);
            c.Text(L.NotSaved,24,582,324,25,12,c.P.Red,true,1);
        }
    }
    static string Signed(double value){return value.ToString("+0.00;-0.00;0.00");}
    void WearPage(Canvas c){
        var p=c.P;var v=wear;
        if(v==null || v.Days.Count==0){
            c.Card(16,105,340,172);
            c.Icon("heart",170,132,32,p.Green);
            c.Text(L.WaitCap,24,177,324,30,16,p.Ink,true,1);
            c.Text(L.DriverCap,24,210,324,25,12,p.Muted,false,1);
            return;
        }
        var a=v.Last;var b=v.First;
        c.Card(16,103,340,110);
        c.Text(L.BatteryHealth,31,114,134,23,12,p.Muted);
        c.Text(a.Health.ToString("0.00")+"%",29,134,165,44,30,p.Green,true,0,true);
        c.Text(L.Format(L.FullWh,a.Full.ToString("0.00")),31,177,154,23,12,p.Ink);
        c.Line(188,120,188,196,p.Line);
        c.Text(L.Cycles,205,114,135,23,12,p.Muted);
        c.Text(a.Cycles.HasValue?a.Cycles+L.CycleUnit:L.Unavailable,204,136,140,39,22,p.Ink,true);
        c.Text(L.Format(L.DesignWh,a.Design.ToString("0.00")),205,177,139,23,12,p.Muted);
        c.Card(16,224,340,192);
        c.Text(L.HealthTrend,31,236,106,27,13,p.Ink,true);
        Segments(c,141,235,200,28,new[]{L.Seven,L.Month,L.Quarter,L.All},wearRange,i=>{wearRange=i;ResetView();},11.5f);
        WearPlot(c,v);
        c.Line(31,379,341,379,p.Line);
        string diff=L.Format(L.Delta,Signed(v.Change));
        c.Text(diff,31,383,195,27,12,p.Ink,true);
        c.Text(Signed(v.DeltaWh)+" Wh",219,383,121,27,13,v.Change<-.01?p.Orange:p.Muted,true,2,true);
        c.Card(16,427,340,152);
        string date=Reading.Local(b.Start).ToString(L.LongDate);
        c.Text(L.Format(L.FromDate,date,v.Days.Count),31,434,222,28,12.5f,p.Ink,true);
        c.Text(v.CycleDelta.HasValue?L.Format(L.DeltaCycles,v.CycleDelta.Value.ToString("+0;-0;0")):L.NoCycles,229,434,111,28,11.5f,p.Muted,false,2);
        c.Text(L.Observed,31,462,98,24,12,p.Muted);
        c.Text(Hours(v.Observed),132,462,208,24,12,p.Ink,true,2);
        c.Text(L.OnBattery,31,486,98,24,12,p.Muted);
        c.Text(Hours(v.SecondsOnBattery)+"  ·  "+Energy(v.Energy),113,486,227,24,12,p.Ink,true,2);
        c.Line(31,514,341,514,p.Line);
        string trend=wearRange==0?L.Longer:v.Monthly.HasValue?L.Format(L.Monthly,Signed(v.Monthly.Value)):L.Learning;
        string hint=v.DaysPerPoint.HasValue?L.Format(L.PointRate,v.DaysPerPoint.Value.ToString("0.0")):
            v.Monthly.HasValue?L.MedianNote:L.WaitDays;
        c.Text(trend,31,519,310,26,12.5f,p.Ink,true);
        c.Text(hint,31,544,309,25,11.4f,p.Muted);
        c.Text(DayHealth.Identity(E.Current)==null?L.RecentValue:L.Daily,18,582,336,26,11.4f,p.Faint,false,1);
    }
    void WearPlot(Canvas c,WearView v){
        var p=c.P;var days=v.Days;
        var b=v.First;var a=v.Last;
        const float l=41,r=330,top=280,bottom=345;
        c.Line(l,top,r,top,p.Line);c.Line(l,(top+bottom)/2,r,(top+bottom)/2,p.Line);c.Line(l,bottom,r,bottom,p.Line);
        double lo=Math.Min(b.Baseline,days.Min(d=>d.Health)),hi=Math.Max(b.Baseline,days.Max(d=>d.Health));
        double half=Math.Max(.5,(hi-lo)*.68);
        double mid=(hi+lo)/2;
        Func<double,float> y=n=>(float)((top+bottom)/2-(bottom-top)*(n-mid)/(2*half));
        if(days.Count==1){
            c.Circle(l+3,y(a.Health),7,Color.FromArgb(40,p.Green));c.Circle(l+3,y(a.Health),3.5f,p.Green);
            c.Rect(64,292,259,40,7,p.Card);
            c.Text(L.Baseline+"   "+b.Baseline.ToString("0.00")+"%   ·   "+b.Initial.ToString("0.00")+" Wh",65,294,258,36,12,p.Muted,true,1);
            c.Text(Reading.Local(b.Start).ToString(L.ShortDate+" HH:mm"),31,350,152,23,11.5f,p.Faint);
            c.Text(L.Tomorrow,161,350,179,23,11.5f,p.Faint,false,2);
            return;
        }
        Func<DayHealth,float> x=d=>l+(r-l)*(d.Day-b.Day)/(a.Day-b.Day);
        DayHealth prev=null;
        foreach(var d in days){
            float xx=x(d),yy=y(d.Health);
            if(prev!=null && d.Day-prev.Day==1)c.Line(x(prev),y(prev.Health),xx,yy,p.Green,1.8f);
            if(days.Count<70 || prev==null || d==a || d.Day-prev.Day>1)c.Circle(xx,yy,d==a?3.6f:2,p.Green);
            prev=d;
        }
        c.Text(Reading.Local(b.Start).ToString(L.CompactDate)+"   "+b.Baseline.ToString("0.00")+"%",31,350,154,23,11.5f,p.Muted);
        c.Text(Reading.Local(a.Last).ToString(L.CompactDate)+"   "+a.Health.ToString("0.00")+"%",184,350,157,23,11.5f,p.Muted,false,2);
        if(mouse.X>=l-6 && mouse.X<=r+6 && mouse.Y>=top-6 && mouse.Y<=bottom+6){
            var picked=days.OrderBy(d=>Math.Abs(x(d)-mouse.X)).First();
            float xx=x(picked),tx=Math.Min(151,Math.Max(30,xx-95));
            c.Line(xx,top,xx,bottom,p.Muted);
            c.Circle(xx,y(picked.Health),4,p.Green);
            float ty=y(picked.Health)<310?318:272;
            c.Rect(tx,ty,190,25,6,p.Ink);
            c.Text(Reading.Local(picked.Last).ToString(L.ShortDate)+"    "+picked.Health.ToString("0.00")+"%    "+picked.Full.ToString("0.00")+" Wh",tx,ty,190,25,11.5f,p.Card,true,1,true);
        }
    }
    void UsagePage(Canvas c){
        var p=c.P;
        Segments(c,16,104,217,30,new[]{L.Today,L.LastWeek,L.LastMonth},appRange,i=>{appRange=i;ResetView();},11.8f);
        SleepButton(c,239,104,117,LabText.S("short")+"  F10",Host.ShowLab);
        var rows=use.Rows.Values;
        double total=rows.Sum(t=>t.Wh),sec=rows.Sum(t=>t.Seconds),cpu=rows.Sum(t=>t.Cpu);
        bool on=Host.Options.TrackApps,processors=modeIndex==1;
        string state=!on?L.Stopped:Activity.OnBattery(E.Current)?L.Recording:E.Current.AC==true?L.OnAC:L.Waiting;
        c.Card(16,145,340,90);
        c.Text(L.Format(L.UseStatus,state),31,154,162,25,12,p.Muted);
        c.Text(sec>0?Energy(total):"—",30,177,163,42,24,p.Blue,true,0,true);
        c.Line(191,161,191,218,p.Line);
        c.Text(L.Logged,207,154,133,25,12,p.Muted);
        c.Text(sec>0?Hours(sec):"—",207,180,132,35,15,p.Ink,true);
        Segments(c,16,246,218,31,new[]{L.Foreground,L.Cpu},modeIndex,i=>{modeIndex=i;rankPage=0;confirmUntil=0;});
        var ranked=rows.Where(t=>processors?t.Cpu>0:t.Wh>0).OrderByDescending(t=>processors?t.Cpu:t.Wh).ToList();
        int pages=Math.Max(1,(ranked.Count+3)/4);rankPage=Math.Min(rankPage,pages-1);
        if(rankPage>0)Button(c,"back",240,246,30,30,()=>rankPage--);
        c.Text((rankPage+1)+" / "+pages,266,246,63,31,11.5f,p.Muted,false,1);
        if(rankPage<pages-1)Button(c,"next",326,246,30,30,()=>rankPage++);
        c.Card(16,287,340,203);
        if(ranked.Count==0){
            c.Icon(processors?"detail":"battery",168,319,35,p.Blue);
            string status=!on?L.AppPaused:processors && Activity.OnBattery(E.Current)?L.FirstSample:L.NoUsage;
            c.Text(status,23,366,326,29,14,p.Ink,true,1);
            c.Text(!on?L.ResumeHint:processors?L.OneMinute:L.UnplugHint,24,399,324,26,12,p.Muted,false,1);
        }else for(int i=0;i<4 && rankPage*4+i<ranked.Count;i++){
            var row=ranked[rankPage*4+i];
            int y=293+i*48;
            double share=processors?row.Cpu/cpu:row.Wh/total;
            bool other=row.Name==Activity.Idle || row.Name==Activity.Other || row.Name==Activity.SystemRest;
            Color color=other?p.Muted:processors?p.Green:p.Blue;
            string detail=processors?Hours(row.Cpu)+" CPU":Energy(row.Wh)+"  ·  "+row.Average.ToString("0.0")+" W";
            string name=row.Name.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)?row.Name.Substring(0,row.Name.Length-4):row.Name;
            if(other)name=row.Name==Activity.Idle?L.Idle:row.Name==Activity.Other?L.UnknownApp:L.Rest;
            c.Text(name,31,y,145,24,12.5f,p.Ink,true);
            c.Text(detail,175,y,165,24,11.5f,p.Muted,false,2);
            float width=processors?248:175;
            if(!processors)c.Text(CompactTime(row.Seconds),208,y+20,74,25,11.5f,p.Muted,false,2);
            c.Rect(31,y+31,width,5,2.5f,p.Chip);
            c.Rect(31,y+31,Math.Max(5,width*(float)share),5,2.5f,color);
            c.Text((share<.001?"<0.1":(share*100).ToString("0.0"))+"%",276,y+20,64,25,12,color,true,2,true);
        }
        c.Text(processors?L.CpuExplain:L.FrontExplain,19,495,334,22,11.5f,p.Muted,false,1);
        c.Text(processors?L.CpuCaveat:L.FrontCaveat,19,517,334,22,11.5f,p.Muted,false,1);
        c.Card(16,546,340,63);
        Switch(c,548,L.TrackApps,on,()=>{Host.ResetActivity();Host.Options.TrackApps=!on;ResetView();});
        c.Text(!Host.Options.Stored?L.SaveError:clearError?L.ClearError:L.Retention,32,579,179,24,11,p.Faint);
        bool asking=confirmUntil>Reading.Now;
        if(Zone(209,578,132,27,()=>{
            if(confirmUntil>Reading.Now){
                Host.ResetActivity();ResetView();clearError=!Host.History.ClearUsage();
            }else confirmUntil=Reading.Now+6000;
        }))c.Rect(209,578,132,25,7,p.Chip);
        c.Text(asking?L.ConfirmClear:L.ClearApps,203,579,136,24,11.5f,asking?p.Red:p.Muted,false,2);
    }
}
}
