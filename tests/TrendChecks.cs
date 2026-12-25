using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using PowerFlow;
static class TrendChecks {
    static long Day(int offset){return new DateTimeOffset(DateTime.Today.AddDays(offset).AddHours(12)).ToUnixTimeMilliseconds();}
    static Reading R(long t,double w=-10,double full=50,int cycles=300){
        return new Reading{Time=t,Design=55,Full=full,Cycles=cycles,AC=false,Watts=w,Packs=1,PackKey="A"};
    }
    static Activity A(string name){return new Activity{Foreground=Activity.Name(name)};}
    static bool Near(double value,double expected){return Math.Abs(value-expected)<.000002;}
    static DayHealth D(int index,double percent){
        return new DayHealth{Day=index,Start=Day(index),Last=Day(index),Design=100,Initial=percent,Full=percent};
    }
    public static void Run(string dir,Action<string,bool> check){
        var list=new List<DayHealth>{D(-30,95),D(-29,95),D(-28,80),D(-2,93),D(-1,93),D(0,94)};
        var v=new WearView(list);
        check("median-rejects-outlier",Near(v.Monthly.Value,-60.0/28) && Near(v.DaysPerPoint.Value,14));
        check("actual-vs-smoothed",Near(v.Change,-1) && Near(v.DeltaWh,-1));
        list.RemoveAt(1);
        check("sparse-no-rate",!new WearView(list).Monthly.HasValue);
        var flat=Enumerable.Range(0,15).Select(i=>D(i,95)).ToList();
        check("flat-does-not-predict",new WearView(flat).Monthly==0 && !new WearView(flat).DaysPerPoint.HasValue);
        flat.RemoveAt(14);
        check("less-than-two-weeks",!new WearView(flat).Monthly.HasValue);
        var recovered=Enumerable.Range(0,31).Select(i=>D(i,90+i*.1)).ToList();
        check("calibration-can-recover",new WearView(recovered).Monthly>0 && !new WearView(recovered).DaysPerPoint.HasValue);
        check("app-name-only",Activity.Name(@"C:\Folder\子目录\Demo.EXE")=="demo.exe");
        check("empty-app",Activity.Name("")==Activity.Other);
        var a=new CpuSet{Time=1,Busy=50000000};var b=new CpuSet{Time=60001,Busy=115000000};
        for(int i=0;i<4;i++){
            a.Jobs[i]=new CpuValue{Created=i+1,Name="test.exe",Ticks=20000000};
            b.Jobs[i]=new CpuValue{Created=i+1,Name="TEST.exe",Ticks=40000000};
        }
        b.Jobs[2].Created=99;
        b.Jobs[3].Ticks=20200000;b.Jobs[3].Name="tiny.exe";
        var diff=CpuSet.Compare(a,b);
        check("combine-workers-and-skip-reused-pid",diff.Count==2 && diff["test.exe"]==4 && diff[Activity.SystemRest]==2.5);
        b.Time=87000;check("cpu-no-suspend-bridge",CpuSet.Compare(a,b)==null);
        var path=Path.Combine(dir,Guid.NewGuid()+".db");
        var t=Day(0);
        var fg=A("浏览'器.exe");
        using(var h=new History(path,new Engine())){
            check("stats-created",h.StatsReady);
            var prev=new Reading();
            var old=R(Day(-91),-20,51,289);
            h.Track(prev,old,fg,true);
            h.Track(old,R(old.Time+3000,-20,51,289),fg,false);
            h.Flush();
            var r=R(t,-10,50);h.Track(old,r,fg,false);
            check("inactive-gap-ignored",h.Wear(0).Observed==3 && h.Usage(1,t).Rows.Count==0);
            var r2=R(t+3000,-14,49.8,301);
            var next=A("浏览'器.exe");next.Cpu=new Dictionary<string,double>{{"worker.exe",3.5}};
            h.Track(r,r2,next,false);
            var u=h.Usage(1,t);
            check("trapezoid-foreground",Near(u.Rows[fg.Foreground].Wh,.01) && u.Rows[fg.Foreground].Seconds==3);
            check("cpu-independent",u.Rows["worker.exe"].Cpu==3.5 && u.Rows["worker.exe"].Wh==0);
            var r3=R(t+6000,-10,49.8,301);
            h.Track(r2,r3,A("B.exe"),false);
            check("switched-no-misattribution",Near(h.Usage(1,t).Rows[Activity.Other].Wh,.01));
            var plugged=R(t+9000,-8,49.8,301);plugged.AC=true;
            h.Track(r3,plugged,null,false);
            var unplugged=R(t+12000,-8,49.8,301);
            h.Track(plugged,unplugged,A("b.exe"),false);
            h.Track(unplugged,R(t+15000,-10,49.8,301),A("b.exe"),true);
            var rel=R(t+18000);rel.Relative=true;
            h.Track(r3,rel,fg,false);
            check("ac-and-resume-and-relative-excluded",Near(h.Usage(1,t).Rows.Values.Sum(x=>x.Wh),.02));
            check("daily-first-preserved",h.Wear(7).Days.Count==1 && Near(h.Wear(7).DeltaWh,-.2) && h.Wear(7).CycleDelta==1);
            check("long-retention-separate",h.Wear(0).Days.Count==2 && h.Wear(90).Days.Count==1);
            h.Flush();h.Flush();check("transactions",!h.StatsFailed && !h.WriteFailed);
            check("no-double-billing",Near(h.Usage(1,t).Rows[fg.Foreground].Wh,.01));
        }
        using(var h=new History(path,new Engine())){
            check("unicode-roundtrip",h.Usage(30,t).Rows[fg.Foreground].Seconds==3);
            check("app-prune",h.Usage(120,t).Rows[fg.Foreground].Seconds==3);
            var r=R(t+30000,-10,49.7,301);
            h.Track(new Reading(),r,null,true);
            check("retains-before-90-days",h.Wear(0).Days.Count==2);
            check("reopen-preserves-baseline",h.Wear(1).First.Initial==50 && h.Wear(1).First.Start==t && h.Wear(1).Last.Full==49.7);
            h.Track(r,R(t+33000,-10,49.7,301),null,false);
            check("optout-still-records-capacity",h.Wear(1).Last.OnBattery==9 && h.Usage(1,t).Rows.Values.Sum(x=>x.Seconds)==6);
            var n=R(t+36000,-10,54,10);n.PackKey="NEW";
            h.Track(r,n,null,false);
            check("replacement-separated",h.Wear(0).First.Start==n.Time && h.Wear(0).Change==0);
            check("clear-only-usage",h.ClearUsage() && h.Usage(30,t).Rows.Count==0 && h.Wear(0).Days.Count==1);
        }
        using(var h=new History(path,new Engine())){
            check("clear-persistent",h.Usage(30,t).Rows.Count==0);
        }
        File.Delete(path);if(File.Exists(path+"-journal"))File.Delete(path+"-journal");
    }
}
