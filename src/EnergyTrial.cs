using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;

namespace PowerFlow {
// One deliberate, equal-duration, two-state test. No process control or
// synthetic load. CPU / GPU time never enters the battery integration.
internal sealed class EnergyPair {
    public long Id,Time;
    public string App;
    public int Seconds;
    public bool OnFirst;
    public double OnWh,OffWh;
    public double? Full;
    public double On {get{return OnWh*3600/Seconds;}}
    public double Off {get{return OffWh*3600/Seconds;}}
    public double Delta {get{return On-Off;}}
    public double Percent {get{return Delta/On*100;}}
    public double? Minutes {get{return RuntimeChange(Full,On,Off);}}
    public static double? RuntimeChange(double? full,double on,double off){
        if(!(full>0&&full<10000&&on>0&&off>0))return null;
        return full*.95*60*(1/off-1/on);
    }
}
internal sealed class EnergyProfile {
    internal readonly List<EnergyPair> Rows;
    internal readonly double Delta,Low,High;
    internal readonly double? Minutes;
    internal string Status;
    public static double Median(IEnumerable<double> values){
        var x=values.OrderBy(v=>v).ToList();
        if(x.Count==0)throw new ArgumentException("No pairs");
        return (x[(x.Count-1)/2]+x[x.Count/2])/2;
    }
    internal EnergyProfile(IEnumerable<EnergyPair> records){
        Rows=records.OrderByDescending(x=>x.Time).ToList();
        Delta=Median(Rows.Select(x=>x.Delta));
        Low=Rows.Min(x=>x.Delta);High=Rows.Max(x=>x.Delta);
        if(Rows.All(x=>x.Minutes.HasValue))Minutes=Median(Rows.Select(x=>x.Minutes.Value));
        // A descriptive repeatability check, not an error bound or probability.
        if(Rows.Count<3)Status="few";
        else if(Low<=0&&High>=0 || Math.Abs(Delta)<.2 || High-Low>Math.Abs(Delta))Status="variable";
        else if(Rows.All(x=>x.OnFirst==Rows[0].OnFirst))Status="reverse";
        else Status="consistent";
    }
}
internal enum TrialStep { Idle, Settle, Measure, Change, Complete, Interrupted }
internal sealed class EnergyTrial {
    internal const int SettleSeconds=20;
    internal TrialStep Step;
    internal EnergyPair Pair;
    internal string Error;
    internal double Elapsed,Wh;
    internal bool Second;
    internal bool RequireOn{get{return Pair.OnFirst!=Second;}}
    internal bool Active{get{return Step==TrialStep.Change||Measuring;}}
    internal bool Measuring{get{return Step==TrialStep.Measure||Step==TrialStep.Settle;}}
    internal double Left {get{return Step==TrialStep.Settle?SettleSeconds-Elapsed:Step==TrialStep.Measure?Pair.Seconds-Elapsed:0;}}
    long last,waitStart;
    double rate;
    string pack;
    int packs;
    double? design;
    internal void Reset(){
        if(Active)return;
        Pair=null;Error=null;Second=false;Wh=Elapsed=0;Step=TrialStep.Idle;
    }
    internal static bool Valid(Reading r){
        return r!=null && r.Time>0 && Activity.OnBattery(r) && !r.Charging;
    }
    internal bool Start(string name,int seconds,bool present,Reading r){
        if(Active || !Valid(r)||string.IsNullOrWhiteSpace(name)||seconds<=0||seconds>3600)return false;
        Pair=new EnergyPair{App=Activity.Name(name),OnFirst=present,Seconds=seconds,Full=r.Full};
        Second=false;Error=null;pack=r.PackKey;packs=r.Packs;design=r.Design;
        Begin(r);return true;
    }
    void Begin(Reading r){
        Step=TrialStep.Settle;Elapsed=Wh=0;last=r.Time;rate=-r.Watts.Value;
    }
    internal bool Resume(bool present,Reading r){
        if(Step!=TrialStep.Change||present!=RequireOn||!Valid(r))return false;
        if(!Check(r))return false;
        Begin(r);return true;
    }
    internal void Cancel(string why){
        if(!Active)return;
        Step=TrialStep.Interrupted;Error=why;
    }
    bool Check(Reading r){
        if(!Valid(r))Cancel("dc");
        else if(r.Packs!=packs||r.PackKey!=pack||r.Design!=design||r.Time<last||r.Time-last>15000)Cancel("gap");
        else if(Step==TrialStep.Change && r.Time-waitStart>600000)Cancel("timeout");
        return Active;
    }
    internal void Tick(Reading r,bool present){
        if(!Active||!Check(r))return;
        if(Step==TrialStep.Change){last=r.Time;return;}
        if(present!=RequireOn){Cancel("changed");return;}
        double dt=(r.Time-last)/1000.0;
        if(dt<=0)return;
        double end=-r.Watts.Value;
        // Linear interpolation clips both boundaries. Never include the time
        // spent switching applications, warming the machine or waiting for input.
        double skip=0;
        if(Step==TrialStep.Settle){
            skip=Math.Min(dt,Left);Elapsed+=skip;
            if(Elapsed>=SettleSeconds-1e-8){Elapsed=0;Step=TrialStep.Measure;}
        }
        if(Step==TrialStep.Measure && dt>skip){
            double length=Math.Min(dt-skip,Pair.Seconds-Elapsed);
            Wh+=(rate+(end-rate)*(skip+length*.5)/dt)*length/3600;
            Elapsed+=length;
            if(Elapsed>=Pair.Seconds-1e-8){
                Elapsed=Pair.Seconds;
                if(RequireOn)Pair.OnWh=Wh;else Pair.OffWh=Wh;
                if(!Second){Second=true;Step=TrialStep.Change;waitStart=r.Time;}
                else{Step=TrialStep.Complete;Pair.Time=r.Time;}
            }
        }
        last=r.Time;rate=end;
    }
}
internal sealed partial class History {
    bool labReady;
    bool PrepareLab(){
        if(!labReady && Ready)labReady=Run("CREATE TABLE IF NOT EXISTS energy_pairs (id INTEGER PRIMARY KEY, t INTEGER NOT NULL, app TEXT NOT NULL, seconds INTEGER NOT NULL, first_on INTEGER NOT NULL, on_wh REAL NOT NULL, off_wh REAL NOT NULL, full REAL)");
        return labReady;
    }
    internal bool SavePair(EnergyPair p){
        if(p==null||string.IsNullOrEmpty(p.App)||p.Time<=0||p.Seconds<=0||!(p.OnWh>0&&p.OffWh>0)||!PrepareLab())return false;
        if(p.Id!=0)return true;
        if(!Run("INSERT INTO energy_pairs(t,app,seconds,first_on,on_wh,off_wh,full) VALUES("+
                p.Time+",'"+Hex(p.App)+"',"+p.Seconds+","+(p.OnFirst?1:0)+","+Num(p.OnWh)+","+Num(p.OffWh)+","+Num(p.Full)+")"))return false;
        Run("SELECT last_insert_rowid()",a=>p.Id=long.Parse(a[0],Inv));
        return true;
    }
    internal List<EnergyPair> ReadPairs(){
        var pairs=new List<EnergyPair>();
        if(!PrepareLab()||!Run("SELECT id,t,app,seconds,first_on,on_wh,off_wh,full FROM energy_pairs ORDER BY t DESC,id DESC",a=>{
            var p=new EnergyPair{Id=long.Parse(a[0],Inv),Time=long.Parse(a[1],Inv),App=Decode(a[2]),
                Seconds=int.Parse(a[3],Inv),OnFirst=a[4]=="1",OnWh=double.Parse(a[5],Inv),OffWh=double.Parse(a[6],Inv),Full=Maybe(a[7])};
            if(p.Seconds>0&&p.OnWh>0&&p.OffWh>0&&p.Time>0&&p.Time<253402300799000L)pairs.Add(p);
        }))return null;
        return pairs;
    }
    internal bool RemovePair(long id){
        return id>0&&PrepareLab()&&Run("DELETE FROM energy_pairs WHERE id="+id.ToString(Inv));
    }
}
}
