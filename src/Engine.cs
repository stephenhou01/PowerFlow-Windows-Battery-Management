using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
namespace PowerFlow {
internal sealed class Dot {
    public long T, Session;
    public double? W,P;
    public Mode State;
}
internal sealed class SpanInfo {
    public long Start,End;
    public double? First,Last;
    public double InWh,Sec;
    public double Mean {get{return Sec>0?InWh*3600/Sec:0;}}
}
// A what-if calculation has no effect on measured samples, predictions, or settings.
internal sealed class ChargeScenario {
    public readonly bool ByTime;
    public readonly int Amount;
    public readonly double? Gain,Available;
    public readonly int? Seconds;
    public readonly long? PriorTime;
    public readonly int Limit;
    public bool Beyond {get{return Available.HasValue && Gain>Available.Value+.000001;}}
    public static int Maximum(bool byTime){return byTime?180:100;}
    public static int FromFraction(bool byTime,double fraction){
        return Math.Max(1,Math.Min(Maximum(byTime),(int)Math.Round(Math.Max(0,Math.Min(1,fraction))*Maximum(byTime),MidpointRounding.AwayFromZero)));
    }
    public ChargeScenario(bool byTime,int amount,double? speed,double? percent,int limit,long? priorTime){
        ByTime=byTime;Amount=Math.Min(Maximum(byTime),Math.Max(1,amount));Limit=limit;PriorTime=priorTime;
        if(percent.HasValue)Available=Math.Max(0,limit-percent.Value);
        if(!(speed>0) || double.IsInfinity(speed.Value))return;
        Gain=byTime?Amount*speed.Value:Amount;
        double sec=byTime?60.0*Amount:60.0*Amount/speed.Value;
        if(sec<=604800)Seconds=Math.Max(1,(int)Math.Round(sec,MidpointRounding.AwayFromZero));
    }
}
internal sealed class Engine {
    public Reading Current=new Reading();
    public readonly List<Dot> Series=new List<Dot>();
    public readonly double[] PriorWh=new double[20], PriorSec=new double[20];
    public double? Average,Speed;
    public double Energy,Seconds;
    public int? Minutes;
    public int WindowSeconds;
    // Symmetric conversions share the same recent rate. They are rate equivalents,
    // independent of the separate taper-aware time to a charge target.
    public double? Gain(int minutes){return Speed>0 && Current.State==Mode.Charge && minutes>0 ? Speed*minutes:null;}
    public int? SecondsFor(int percent){
        if(Current.State!=Mode.Charge || !(Speed>0) || percent<=0)return null;
        double seconds=percent*60/Speed.Value;
        if(seconds>604800 || double.IsNaN(seconds))return null;
        return Math.Max(1,(int)Math.Round(seconds,MidpointRounding.AwayFromZero));
    }
    public ChargeScenario Simulate(bool byTime,int amount){
        double? rate=Current.State==Mode.Charge?Speed:null;
        long? prior=null;
        // Reuse only recent readings from the last valid charging session if collection has paused.
        if(!(rate>0) && Current.Full>0 && !Current.Relative){
            int i=Series.FindLastIndex(d=>d.State==Mode.Charge && d.W>=.05 && d.T<=Current.Time && Current.Time-d.T<=3600000);
            if(i>=0){
                double observed;int span;
                double? w=Weighted(i,out observed,out span);
                if(w>0){rate=100*w/(60*Current.Full);prior=Series[i].T;}
            }
        }
        int ceiling=Math.Min(100,Current.Limit??100);
        return new ChargeScenario(byTime,amount,rate,Current.GaugePercent,ceiling,prior);
    }
    public int Target=100;
    enum Basis {None,Windows,Weighted,Instant,Goal,Curve}
    Basis basis;
    public string Estimate {get{
        switch(basis){
            case Basis.Windows:return L.SystemEstimate;
            case Basis.Weighted:return L.Weighted;
            case Basis.Instant:return L.Instant;
            case Basis.Goal:return L.Reached;
            case Basis.Curve:return L.Curve;
            default:return L.Unavailable;
        }
    }}
    public bool Slow;
    public long Session;
    double peak;
    long slowSince;
    public bool NewSession;
    public static int Bin(double p){return Math.Min(19,Math.Max(0,(int)(p/5)));}
    public bool InFlow { get {return Current.State==Mode.Charge || Current.State==Mode.Drain || Current.State==Mode.OnACDrain;} }
    public void Add(Reading r,int target,bool reset){
        var prev=Series.LastOrDefault();
        double dt=prev==null?0:(r.Time-prev.T)/1000.0;
        NewSession=reset || prev==null || dt<=0 || dt>15 || prev.State!=r.State ||
                   (Current.Packs>0 && Current.Packs!=r.Packs) || (Current.AC!=null && Current.AC!=r.AC);
        if(NewSession){
            Seconds=Energy=peak=0; Session=r.Time; Slow=false;slowSince=0;
        }else if(InFlow && prev.W.HasValue && r.Watts.HasValue && prev.W*r.Watts>0){
            Seconds+=dt;
            Energy+=dt*(Math.Abs(prev.W.Value)+Math.Abs(r.Watts.Value))/7200.0;
        }
        Current=r;
        Series.Add(new Dot{T=r.Time,W=r.Watts,P=r.Percent,Session=Session,State=r.State});
        if(Series.Count>4800)Series.RemoveAll(d=>d.T<r.Time-3600000 && d.Session!=Session);
        if(Series.Count>7200)Series.RemoveRange(0,600);
        Recalculate(target);
        if(r.State==Mode.Charge && r.Percent<80 && Average>0){
            if(Seconds>=30)peak=Math.Max(peak,Average.Value);
            bool low=peak>=5 && Average<peak*.4;
            if(!low)slowSince=0;else if(slowSince==0)slowSince=r.Time;
            Slow=low && r.Time-slowSince>=60000;
        }else {slowSince=0;Slow=false;}
    }
    public void Recalculate(int target){
        Reading r=Current;
        Target=target>0?target:(r.Limit??100);
        var charging=r.State==Mode.Charge;
        Minutes=null;Speed=null;Average=null;WindowSeconds=0;basis=Basis.None;
        if(!InFlow)return;
        if(!r.Watts.HasValue || Math.Abs(r.Watts.Value)<0.05){
            if(!charging && r.Life.HasValue){Minutes=r.Life; basis=Basis.Windows;}
            return;
        }
        double observed;int span;
        double? weighted=Weighted(Series.Count-1,out observed,out span);
        WindowSeconds=span;
        if(!weighted.HasValue)return;
        double avg=weighted.Value;
        Average=avg;
        if(r.Full>0)Speed=100*avg/(60*r.Full);
        basis=observed>=12?Basis.Weighted:Basis.Instant;
        if(!charging){
            if(r.Wh.HasValue)SetMinutes(r.Wh.Value/avg*60);
            if(!Minutes.HasValue && r.Life.HasValue){Minutes=r.Life;basis=Basis.Windows;}
            return;
        }
        if(!(r.Full>0) || !r.Wh.HasValue)return;
        double pos=r.Wh.Value/r.Full.Value*100;
        if(pos>=Target){basis=Basis.Goal;return;}
        double total=0;
        for(int i=Bin(pos);i<20 && i*5<Target;i++){
            double amount=Math.Min(Target,(i+1)*5)-Math.Max(pos,i*5);
            if(amount<=0)continue;
            double watts=avg;
            // Respect this machine's own taper only when the band has enough observations.
            if(PriorSec[i]>=90 && PriorWh[i]>0){
                double weight=(i==Bin(pos)?.25:.8)*Math.Min(1,PriorSec[i]/300);
                watts=avg*(1-weight)+(PriorWh[i]*3600/PriorSec[i])*weight;
                basis=Basis.Curve;
            }
            total+=amount*.01*r.Full.Value/watts*60;
        }
        SetMinutes(total);
    }
    double? Weighted(int end,out double observed,out int span){
        observed=0;span=0;
        if(end<0)return null;
        var anchor=Series[end];
        double sum=0,weights=0;
        for(int i=end;i>=0;i--){
            var d=Series[i];
            double age=(anchor.T-d.T)/1000.0;
            if(age>150 || d.Session!=anchor.Session)break;
            if(!d.W.HasValue || d.W*anchor.W<=0)continue;
            double sec=i==0 || Series[i-1].Session!=anchor.Session?1:Math.Min(6,(d.T-Series[i-1].T)/1000.0);
            double weight=sec*Math.Exp(-age/70);
            sum+=Math.Abs(d.W.Value)*weight;weights+=weight;observed+=sec;
            span=Math.Max(span,(int)Math.Round(age));
        }
        return weights>0?(double?)(sum/weights):null;
    }
    void SetMinutes(double minutes){
        if(minutes>0 && minutes<10080 && !double.IsNaN(minutes))Minutes=(int)Math.Ceiling(minutes);
    }
    public string When { get {return Minutes.HasValue?Reading.Local(Current.Time).AddMinutes(Minutes.Value).ToString("HH:mm"):"—";} }
    public string Duration {get {return Minutes.HasValue?Minutes.Value+L.MinUnit:L.Unavailable;}}
    public string Forecast {
        get {
            if(Current.State==Mode.Full)return L.Charged;
            if(Current.State==Mode.Protected)return L.Protection;
            if(basis==Basis.Goal)return L.AtGoal;
            if(!Minutes.HasValue)return L.NoEta;
            if(Current.State!=Mode.Charge)return L.Format(L.TimeLeft,Duration,When);
            return Target==100?L.Format(L.TimeFull,Duration,When):L.Format(L.TimeTarget,Duration,Target,When);
        }
    }
}
}
