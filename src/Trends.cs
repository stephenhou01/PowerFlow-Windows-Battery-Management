using System;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Globalization;
namespace PowerFlow {
internal sealed class DayHealth {
    public int Day;
    public long Start,Last;
    public double Design,Initial,Full,OnBattery,Wh,Observed;
    public int? FirstCycles,Cycles;
    public double Health {get{return Full*100/Design;}}
    public double Baseline {get{return Initial*100/Design;}}
    public static int DateIndex(long ms){return (Reading.Local(ms).Date-new DateTime(1970,1,1)).Days;}
    public static string Identity(Reading r){
        if(r.Relative || !(r.Design>0 && r.Design<10000 && r.Full>0 && r.Full<r.Design*1.6))return null;
        return (r.PackKey??"unknown")+"-"+r.Packs+"-"+Math.Round(r.Design.Value*1000);
    }
}
internal sealed class WearView {
    public readonly List<DayHealth> Days;
    public readonly DayHealth First,Last;
    public readonly double Change,DeltaWh,SecondsOnBattery,Energy,Observed;
    public readonly double? Monthly,DaysPerPoint;
    public readonly int? CycleDelta;
    // Compare two separated groups of daily readings. The first and last seven
    // calendar days must each have at least three observations on distinct dates.
    static double Median(IEnumerable<double> values){
        var x=values.OrderBy(n=>n).ToArray();
        return (x[(x.Length-1)/2]+x[x.Length/2])/2;
    }
    public WearView(List<DayHealth> days){
        Days=days;
        if(days.Count==0)return;
        First=days[0];Last=days[days.Count-1];
        Change=Last.Health-First.Baseline;DeltaWh=Last.Full-First.Initial;
        CycleDelta=Last.Cycles-First.FirstCycles;
        SecondsOnBattery=days.Sum(x=>x.OnBattery);Energy=days.Sum(x=>x.Wh);Observed=days.Sum(x=>x.Observed);
        if(Last.Day-First.Day<14)return;
        var left=days.Where(x=>x.Day<=First.Day+6).ToList();
        var right=days.Where(x=>x.Day>=Last.Day-6).ToList();
        if(left.Count<3 || right.Count<3)return;
        double span=Median(right.Select(x=>(double)x.Day))-Median(left.Select(x=>(double)x.Day));
        double change=Median(right.Select(x=>x.Health))-Median(left.Select(x=>x.Health));
        Monthly=30*change/span;
        if(change<=-1)DaysPerPoint=span/(-change);
    }
}
internal sealed class UsageRow {
    public string Name;
    public double Wh,Seconds,Cpu;
    public double Average {get{return Seconds>0?Wh*3600/Seconds:0;}}
    public void Add(double wh,double seconds,double cpu){Wh+=wh;Seconds+=seconds;Cpu+=cpu;}
}
internal sealed class UsageDay {
    public int Day;
    public readonly Dictionary<string,UsageRow> Rows=new Dictionary<string,UsageRow>(StringComparer.OrdinalIgnoreCase);
    public void Add(string name,double wh,double seconds,double cpu){
        UsageRow row;
        if(!Rows.TryGetValue(name,out row))Rows[name]=row=new UsageRow{Name=name};
        row.Add(wh,seconds,cpu);
    }
}
internal sealed partial class History {
    // Names are stored as UTF-8 hex, to avoid interpolating any user-supplied
    // characters in SQL or relying on a machine-specific Windows ANSI code page.
    static string Hex(string s){return BitConverter.ToString(Encoding.UTF8.GetBytes(s.ToLowerInvariant())).Replace("-","");}
    static string Decode(string s){
        var b=new byte[s.Length/2];
        for(int i=0;i<b.Length;i++)b[i]=byte.Parse(s.Substring(i*2,2),NumberStyles.HexNumber,Inv);
        return Encoding.UTF8.GetString(b);
    }
    static int? CountOf(string value){return value==null ? (int?)null : int.Parse(value,Inv);}
    const string Fields="day,start,last,design,initial,full,baseCycles,cycles,observed,dc,wh";
    internal bool StatsReady{get;private set;}
    internal bool StatsFailed{get;private set;}
    string pack;
    DayHealth today;
    long lastSaved;
    string foreground;
    public void ResetAppWindow(){foreground=null;}
    readonly Dictionary<int,UsageDay> staged=new Dictionary<int,UsageDay>();
    void CreateStats(){
        StatsReady=Run("CREATE TABLE IF NOT EXISTS capacity(pack TEXT,day INTEGER,start INTEGER,last INTEGER,design REAL,initial REAL,full REAL,baseCycles INTEGER,cycles INTEGER,observed REAL,dc REAL,wh REAL,PRIMARY KEY(pack,day));"+
            "CREATE TABLE IF NOT EXISTS usage_day(day INTEGER,name TEXT,wh REAL,dc REAL,cpu REAL,PRIMARY KEY(day,name));");
    }
    void PruneStats(){if(StatsReady)Run("DELETE FROM usage_day WHERE day<"+(DayHealth.DateIndex(Reading.Now)-29));}
    static DayHealth FromRow(string[] r){
        return new DayHealth{Day=int.Parse(r[0],Inv),Start=long.Parse(r[1],Inv),Last=long.Parse(r[2],Inv),
            Design=double.Parse(r[3],Inv),Initial=double.Parse(r[4],Inv),Full=double.Parse(r[5],Inv),
            FirstCycles=CountOf(r[6]),Cycles=CountOf(r[7]),Observed=double.Parse(r[8],Inv),
            OnBattery=double.Parse(r[9],Inv),Wh=double.Parse(r[10],Inv)};
    }
    bool SaveDay(){
        if(today==null || today.Last==lastSaved)return true;
        var a=today;
        bool ok=Run("INSERT OR REPLACE INTO capacity (pack,"+Fields+") VALUES('"+pack+"',"+a.Day+","+a.Start+","+a.Last+","+Num(a.Design)+","+Num(a.Initial)+","+Num(a.Full)+","+Num(a.FirstCycles)+","+Num(a.Cycles)+","+Num(a.Observed)+","+Num(a.OnBattery)+","+Num(a.Wh)+")");
        if(ok)lastSaved=a.Last;else StatsFailed=true;
        return ok;
    }
    // A single row per pack and local day keeps the very first measurement and
    // latest reading. Write on transitions and reuse the existing batch flush.
    void Capacity(Reading r,int day,double elapsed,double dc,double wh){
        string id=DayHealth.Identity(r);
        if(id==null)return;
        string key=Hex(id);
        if(today==null || pack!=key || today.Day!=day){
            if(!SaveDay())return;
            DayHealth found=null;
            if(!Run("SELECT "+Fields+" FROM capacity WHERE pack='"+key+"' AND day="+day,a=>found=FromRow(a))){StatsFailed=true;return;}
            pack=key;today=found;
            lastSaved=today==null?0:today.Last;
            if(today==null){
                today=new DayHealth{Day=day,Start=r.Time,Last=r.Time,Design=r.Design.Value,Initial=r.Full.Value,Full=r.Full.Value,FirstCycles=r.Cycles,Cycles=r.Cycles};
                SaveDay();
            }
        }
        if(r.Time<today.Last)return;
        today.Last=r.Time;today.Full=r.Full.Value;today.Cycles=r.Cycles??today.Cycles;
        today.FirstCycles=today.FirstCycles??r.Cycles;
        today.Observed+=elapsed;today.OnBattery+=dc;today.Wh+=wh;
    }
    internal void Track(Reading previous,Reading r,Activity app,bool reset){
        if(!StatsReady)return;
        int day=DayHealth.DateIndex(r.Time);
        double elapsed=(r.Time-previous.Time)/1000.0;
        if(reset || previous.Time<=0 || elapsed<=0 || elapsed>15 || DayHealth.DateIndex(previous.Time)!=day ||
           previous.PackKey!=r.PackKey || previous.Packs!=r.Packs || previous.Design!=r.Design)elapsed=0;
        bool discharging=Activity.OnBattery(r);
        double dc=discharging && elapsed>0 && Activity.OnBattery(previous)?elapsed:0;
        double wh=dc>0?-(r.Watts.Value+previous.Watts.Value)*dc/7200:0;
        Capacity(r,day,elapsed,dc,wh);
        if(!discharging || app==null){foreground=null;return;}
        if(dc>0 && foreground!=null){
            UsageDay part;
            if(!staged.TryGetValue(day,out part))staged[day]=part=new UsageDay{Day=day};
            string current=string.Equals(foreground,app.Foreground,StringComparison.OrdinalIgnoreCase)?foreground:Activity.Other;
            part.Add(current,wh,dc,0);
            if(app.Cpu!=null)foreach(var pair in app.Cpu)part.Add(pair.Key,0,0,pair.Value);
        }
        foreground=app.Foreground??Activity.Other;
    }
    internal WearView Wear(int days){
        var result=new List<DayHealth>();
        if(today==null)return new WearView(result);
        int floor=days==0?int.MinValue:today.Day-days+1;
        if(!Run("SELECT "+Fields+" FROM capacity WHERE pack='"+pack+"' AND day>="+floor+" AND day<"+today.Day+" ORDER BY day",r=>result.Add(FromRow(r))))StatsFailed=true;
        result.Add(today);
        // A cycle counter reset can signal a replacement on hardware without an ID.
        int first=0;int? prev=null;
        for(int i=0;i<result.Count;i++){
            if(result[i].FirstCycles<prev)first=i;
            prev=result[i].Cycles??prev;
        }
        if(first>0)result.RemoveRange(0,first);
        return new WearView(result);
    }
    internal UsageDay Usage(int days,long now){
        int end=DayHealth.DateIndex(now),start=end-days+1;
        var view=new UsageDay();
        if(!Run("SELECT name,sum(wh),sum(dc),sum(cpu) FROM usage_day WHERE day BETWEEN "+start+" AND "+end+" GROUP BY name",
            r=>view.Add(Decode(r[0]),double.Parse(r[1],Inv),double.Parse(r[2],Inv),double.Parse(r[3],Inv))))StatsFailed=true;
        foreach(var part in staged.Values)if(part.Day>=start && part.Day<=end)
            foreach(var row in part.Rows.Values)view.Add(row.Name,row.Wh,row.Seconds,row.Cpu);
        return view;
    }
    internal bool ClearUsage(){
        if(!StatsReady || !Run("DELETE FROM usage_day"))return false;
        staged.Clear();ResetAppWindow();return true;
    }
    bool SaveStats(){
        if(!StatsReady)return true;
        if(!SaveDay())return false;
        if(staged.Count==0)return true;
        var sql=new StringBuilder();
        foreach(var group in staged.Values)foreach(var row in group.Rows.Values){
            string id="'"+Hex(row.Name)+"'";
            string prefix=group.Day+","+id;
            sql.Append("INSERT OR IGNORE INTO usage_day VALUES(").Append(prefix).Append(",0,0,0);")
               .Append("UPDATE usage_day SET wh=wh+").Append(Num(row.Wh)).Append(",dc=dc+").Append(Num(row.Seconds))
               .Append(",cpu=cpu+").Append(Num(row.Cpu)).Append(" WHERE day=").Append(group.Day).Append(" AND name=").Append(id).Append(";");
        }
        return Run(sql.ToString());
    }
}
}
