using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using PowerFlow;

class LabChecks {
    static int count;
    static void Check(bool ok,string text){
        if(!ok)throw new Exception(text);
        count++;Console.WriteLine("PASS "+text);
    }
    static bool Eq(double? a,double b){return a.HasValue && Math.Abs(a.Value-b)<.00001;}
    static Reading R(int s,double power){return new Reading{AC=false,Time=1000000L+s*1000L,Full=40,Wh=30,Watts=-power,Design=50,Packs=1};}
    static EnergyTrial Pair(bool first,int length,double on,double off){
        var t=new EnergyTrial();
        int s=0;
        t.Start("sample.exe",length,first,R(0,first?on:off));
        while(t.Measuring){s+=3;t.Tick(R(s,first?on:off),first);}
        if(t.Step!=TrialStep.Change)throw new Exception("missing A");
        t.Tick(R(++s,50),first);
        Check(!t.Resume(first,R(s,50)),"wrong second state rejected");
        t.Resume(!first,R(++s,first?off:on));
        while(t.Measuring){s+=3;t.Tick(R(s,first?off:on),!first);}
        Check(t.Step==TrialStep.Complete && Eq(t.Pair.On,on)&&Eq(t.Pair.Off,off),"clipped integration, both orders");
        return t;
    }
    static EnergyTrial Start(){
        var t=new EnergyTrial();t.Start("test.exe",300,true,R(0,10));return t;
    }
    static void Logic(string dir){
        var e=Pair(true,301,12,9).Pair;
        var b=Pair(false,301,12,9).Pair;
        Check(Eq(e.Percent,25)&&Eq(e.Minutes,380.0/6)&&Eq(e.OnWh,12*301/3600.0),"watts, Wh, minutes at 5% reserve, percent");
        var loss=Pair(false,301,9,12).Pair;
        Check(loss.Delta<0&&loss.Minutes<0&&loss.Percent<0,"higher consumption retained");
        Check(new EnergyProfile(new[]{e,b}).Status=="few","limited evidence");
        Check(new EnergyProfile(new[]{e,b,loss}).Status=="variable","mixed signs");
        Check(new EnergyProfile(new[]{e,e,e}).Status=="reverse","same order flagged");
        Check(new EnergyProfile(new[]{e,b,e}).Status=="consistent","repeated, reversed comparisons");
        Check(!EnergyPair.RuntimeChange(null,9,8).HasValue,"missing capacity");
        var t=Start();t.Tick(R(1,10),false);Check(t.Error=="changed","process exits early");
        var r=R(1,10);r.AC=true;
        t=Start();t.Tick(r,true);Check(t.Error=="dc","AC with discharge rejected");
        t=Start();t.Tick(R(16,12),true);Check(t.Error=="gap","sampling gap rejected");
        t=Start();t.Tick(R(-1,12),true);Check(t.Error=="gap","clock reversal");
        t=Start();r=R(2,10);r.Watts=null;t.Tick(r,true);Check(t.Error=="dc","missing reading");
        t=Start();r=R(3,9);r.Packs=2;t.Tick(r,true);Check(t.Error=="gap","battery change");
        t=Start();t.Cancel("gap");t.Tick(R(3,15),true);Check(!t.Active&&t.Step==TrialStep.Interrupted,"freeze on interruption");
        t=Start();for(int i=1;i<=34;i++)t.Tick(R(i*10,8),true);
        for(int i=35;i<=94;i++)t.Tick(R(i*10,8),true);
        Check(t.Error=="timeout","paired rounds must be adjacent");
        t=Start();t.Tick(R(13,5),true);t.Tick(R(23,15),true);
        Check(Eq(t.Elapsed,3)&&Eq(t.Wh,13.5*3/3600),"exclude warm-up with linear interpolation");
        var a=new LabSnapshot{Cpu=new CpuSet{Busy=100,Time=1000},Gpu=new Dictionary<string,long>()};
        var z=new LabSnapshot{Cpu=new CpuSet{Busy=40000100,Time=6000},Gpu=new Dictionary<string,long>()};
        foreach(int id in new[]{1,2,3}){
            a.Cpu.Jobs[id]=new CpuValue{Name="app",Created=100,Ticks=0};
            z.Cpu.Jobs[id]=new CpuValue{Name="app",Created=id==3?200:100,Ticks=10000000};
            a.Gpu[id+"|0|3D"]=0;z.Gpu[id+"|0|3D"]=5000000;
        }
        a.Gpu["1|1|Compute"]=0;z.Gpu["1|1|Compute"]=8000000;
        var l=LabTotals.From(new[]{a,z});
        Check(Eq(l.Busy,4)&&Eq(l.Jobs["app"].Cpu,2)&&Eq(l.Jobs[Activity.SystemRest].Cpu,2),"same-name aggregation, PID reuse, residual");
        Check(Eq(l.Jobs["app"].Gpu,20)&&l.Jobs["app"].Engine=="3D","same GPU engine summed, independent engines not added");
        z.Gpu=null;l=LabTotals.From(new[]{a,z});Check(!l.GpuAvailable&&l.Jobs["app"].Gpu==null,"missing GPU");
        var path=Path.Combine(dir,"test.db");
        using(var db=new History(path,new Engine())){
            e.App="demo'例.exe";
            Check(!db.SavePair(t.Pair),"reject partial pair");
            Check(db.SavePair(e)&&db.SavePair(e)&&db.SavePair(b)&&db.ReadPairs().Count==2,"save and deduplicate retries");
        }
        using(var db=new History(path,new Engine())){
            var set=db.ReadPairs();Check(set.Count==2&&set.Any(x=>x.App==e.App&&Eq(x.On,12)),"local SQLite reload");
            Check(db.RemovePair(e.Id)&&db.ReadPairs().Count==1,"remove one pair only");
        }
    }
    static void Main(string[] args){
        Logic(args[0]);
        using(var s=new LabSampler()){
            var names=s.Sample(Reading.Now,true);
            if(names!=null)Check(names.NamesOnly && names.Cpu.Names.Count>0 && names.Cpu.Jobs.Count==0 && names.Gpu==null,
                "comparison skips CPU time and GPU counters");
            var a=s.Sample(Reading.Now);Thread.Sleep(1100);var b=s.Sample(Reading.Now);
            if(a!=null&&b!=null){
                var u=LabTotals.From(new[]{a,b});
                Console.WriteLine("PDH probe ({0}-bit): {1} jobs, {2} GPU counters, {3} jobs with readings, {4:0.00}s busy",IntPtr.Size*8,b.Cpu.Jobs.Count,b.Gpu==null?0:b.Gpu.Count,u.Jobs.Values.Count(j=>j.Gpu.HasValue),u.Busy);
            }else Console.WriteLine("No interactive session available");
        }
        Console.WriteLine("LAB PASS "+count);
    }
}
