using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using PowerFlow;
// Deterministic fixtures, only linked into the console test binary. Never saved in the user's history.
class Checks {
    static int count;
    static void Check(string name,bool ok){if(!ok)throw new Exception("FAIL "+name);Console.WriteLine("PASS "+name);count++;}
    static long t=Reading.Now-360000;
    static Reading R(double? watts,double wh=25,bool ac=true){
        t+=3000;
        return new Reading{Time=t,AC=ac,Watts=watts,Wh=wh,Full=50,Design=55,Voltage=10,Percent=wh*2,Packs=1};
    }
    static void Main(string[] args){
        L.Use("zh");var e=new Engine();e.Add(R(25),0,true);
        Check("instant",e.Minutes==60 && e.Estimate=="即时功率");
        Check("current",e.Current.Amps==2.5);
        Check("health",Math.Abs(e.Current.Health.Value-90.909)<.001);
        Check("charging",e.Current.State==Mode.Charge);
        var gauge=R(15,52.01);gauge.Full=60.00;gauge.Percent=87;
        Check("capacity-vs-os",gauge.GaugeLabel=="86.6833%" && gauge.DisplayPct==87);
        gauge.Wh=52.02;
        Check("capacity-increment",gauge.GaugeLabel=="86.7000%");
        var held=gauge.GaugeLabel;gauge.Time+=9000;gauge.Watts=30;
        Check("no-synthetic-progress",gauge.GaugeLabel==held);
        gauge.Full=50;gauge.Wh=25;
        Check("four-trailing-zeros",gauge.GaugeLabel=="50.0000%");
        gauge.Wh=50;
        Check("hundred-percent",gauge.GaugeLabel=="100.0000%");
        gauge.Relative=true;
        Check("no-false-precision",gauge.GaugeLabel=="87%");
        gauge.Relative=false;gauge.Full=0;
        Check("zero-full",gauge.GaugeLabel=="87%");
        gauge.Full=60.00;gauge.Wh=null;
        Check("missing-energy",gauge.GaugeLabel=="87%");
        gauge.Percent=null;
        Check("missing-gauge",gauge.GaugeLabel=="—");
        gauge.Percent=80;gauge.Wh=47.92;
        var limitTest=new Engine();limitTest.Add(gauge,80,true);
        Check("no-early-rounded-target",limitTest.Minutes>0 && gauge.GaugePercent<80);
        gauge.Watts=-5;gauge.AC=false;
        Check("discharging-remains-integer",gauge.GaugeLabel=="80%");
        t-=3000;
        var trial=e.Simulate(false,30);
        Check("simulate-30-percent",trial.Seconds==2160 && trial.Gain==30 && !trial.Beyond);
        Check("simulate-30-minutes",Math.Abs(e.Simulate(true,30).Gain.Value-25)<.00001);
        Check("simulate-range",e.Simulate(false,200).Amount==100 && e.Simulate(true,200).Amount==180 && e.Simulate(true,0).Amount==1);
        Check("simulate-cap",e.Simulate(false,60).Beyond && e.Simulate(false,60).Available==50);
        Check("simulate-unchanged",e.Minutes==60 && e.Current.Percent==50 && e.Target==100 && e.Series.Count==1);
        Check("simulate-no-data",new Engine().Simulate(false,30).Seconds==null);
        Check("drag-detents",ChargeScenario.FromFraction(false,.3)==30 && ChargeScenario.FromFraction(true,.5)==90);
        Check("drag-bounds",ChargeScenario.FromFraction(true,-1)==1 && ChargeScenario.FromFraction(false,1.5)==100);
        Check("gain-five",Math.Abs(e.Gain(5).Value-4.1666667)<.00001);
        Check("gain-ten",Math.Abs(e.Gain(10).Value-8.3333333)<.00001);
        Check("one-percent",e.SecondsFor(1)==72);
        Check("five-percent",e.SecondsFor(5)==360);
        Check("split-load-and-loss",Reading.LoadWithLosses(50,20)==30);
        Check("split-battery-supplement",Reading.LoadWithLosses(20,-5)==25);
        Check("split-missing",Reading.LoadWithLosses(null,20)==null && Reading.LoadWithLosses(0,10)==null);
        Check("split-inconsistent",Reading.LoadWithLosses(12,15)==null);
        e.Add(R(25),80,false);Check("manual-target",e.Minutes==36);
        var rr=R(25);rr.Limit=80;e.Add(rr,0,false);Check("hardware-target",e.Target==80 && e.Minutes==36);
        Check("simulate-protection",e.Simulate(false,31).Beyond && e.Simulate(false,31).Available==30);
        e.Add(R(12.5),0,false);Check("smoothed-between-endpoints",e.Average>12.5 && e.Average<25);
        for(int i=0;i<16;i++)e.Add(R(25),0,false);
        Check("weighted",e.Estimate=="加权均值");
        Check("integration",Math.Abs(e.Energy-25*55.5/3600)<.000001);
        int? baseline=e.Minutes;
        for(int i=16;i<20;i++){e.PriorWh[i]=1;e.PriorSec[i]=360;}
        e.Recalculate(0);Check("taper",e.Estimate=="历史曲线" && e.Minutes>baseline);
        e.Add(R(0),0,false);
        Check("simulated-recent-tagged",e.Simulate(true,30).PriorTime.HasValue && e.Simulate(true,30).Gain>0);
        var paused=new Engine();
        paused.Add(new Reading{Time=t-3601000,Watts=25,Full=50,Wh=25,Percent=50},0,true);
        paused.Add(new Reading{Time=t,Watts=0,Full=50,Wh=25,Percent=50,AC=true},0,false);
        Check("no-stale-simulation",!paused.Simulate(false,30).Seconds.HasValue);
        Check("pause-no-speed",!e.Gain(5).HasValue && !e.SecondsFor(1).HasValue);
        Check("pause",e.Current.State==Mode.Paused && e.Minutes==null && e.Seconds==0);
        rr=R(0,40);rr.Limit=80;e.Add(rr,0,false);
        Check("protected",rr.State==Mode.Protected && !e.Minutes.HasValue);
        e.Add(R(0,50),0,false);Check("full",e.Current.State==Mode.Full);
        e.Add(R(-10),0,false);Check("on-ac-discharge",e.Current.State==Mode.OnACDrain && e.Minutes==150);
        e.Add(R(-10,25,false),0,false);Check("drain",e.Current.State==Mode.Drain && e.Minutes==150);
        Check("drain-no-charge-gain",!e.Gain(10).HasValue && !e.SecondsFor(5).HasValue);
        Check("unplug-new-session",e.NewSession && e.Seconds==0);
        e.Add(R(-10,25,false),0,false);
        t+=120000;e.Add(R(-10,25,false),0,false);
        Check("suspend-gap",e.NewSession && e.Energy==0);
        e.Add(new Reading{Time=t+10},0,false);Check("missing",e.Current.State==Mode.Unknown && !e.Minutes.HasValue);
        rr=R(0);rr.Charging=true;e.Add(rr,0,false);Check("zero-power",!e.Minutes.HasValue);
        rr=R(.06);e.Add(rr,0,false);Check("invalid-long-eta",!e.Minutes.HasValue);
        rr=R(10);rr.Full=null;rr.Voltage=null;e.Add(rr,0,false);
        Check("no-full-or-voltage",e.Minutes==null && rr.Amps==null && rr.Health==null);
        Check("sentinels",Reading.Rate(int.MinValue)==null && Reading.Unit(-1,true)==null && Reading.Temperature(0)==null);
        var two=Reading.Total(new List<Reading>{R(10),R(-4)});
        Check("aggregate",two.Packs==2 && two.Wh==50 && two.Full==100 && two.Watts==6 && !two.Voltage.HasValue);
        Check("unknown-pack",Reading.Total(new List<Reading>{R(null),R(20)}).Watts==null);
        e=new Engine();for(int i=0;i<25;i++)e.Add(R(30),0,false);
        for(int i=0;i<4;i++)e.Add(R(1),0,false);
        Check("temporary-slow-suppressed",!e.Slow);
        for(int i=0;i<65;i++)e.Add(R(1),0,false);
        Check("persistent-slow",e.Slow);
        e.Add(R(10,44),0,false);Check("taper-not-anomaly",!e.Slow);
        string dbpath=Path.Combine(args[0],"test-"+Guid.NewGuid()+".db");
        e=new Engine();t=Reading.Now-200000;
        using(var db=new History(dbpath,e)){
            Check("sqlite-open",db.Ready);
            for(int i=0;i<43;i++){e.Add(R(20),0,false);db.Record(e);}
            db.Flush();Check("sqlite-write",!db.WriteFailed && db.Sessions(0,0).Count==1);
        }
        e=new Engine();
        using(var db=new History(dbpath,e)){
            Check("sqlite-reload",e.Series.Count>15 && e.PriorSec[10]>=120);
            Check("sqlite-energy",Math.Abs(db.Sessions(0,0)[0].InWh-.7)<.00001);
            Check("sqlite-paging",db.Sessions(0,1).Count==0);
            e.Add(R(10),0,true);db.Record(e);
            e.Add(R(10),0,false);db.Record(e);
            e.Add(R(-5),0,false);db.Record(e);db.Flush();
            Check("three-second-tail",db.Sessions(0,0)[0].Sec==3);
        }
        File.Delete(dbpath);
        if(File.Exists(dbpath+"-journal"))File.Delete(dbpath+"-journal");
        TrendChecks.Run(args[0],Check);
        LanguageChecks.Run(args[0],Check);
        Console.WriteLine("TOTAL PASS "+count);
    }
}
