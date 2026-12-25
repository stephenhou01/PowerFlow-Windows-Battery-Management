using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
namespace PowerFlow {
// SQLite via Windows' built-in engine. SQL accepts only invariant numbers, encoded identifiers and constants.
internal sealed partial class History : IDisposable {
    const string Lib="winsqlite3.dll";
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int Row(IntPtr arg,int count,IntPtr values,IntPtr names);
    [DllImport(Lib,CallingConvention=CallingConvention.StdCall,CharSet=CharSet.Unicode,ExactSpelling=true)]static extern int sqlite3_open16(string path,out IntPtr db);
    [DllImport(Lib,CallingConvention=CallingConvention.StdCall)]static extern int sqlite3_close(IntPtr db);
    [DllImport(Lib,CallingConvention=CallingConvention.StdCall)]static extern int sqlite3_exec(IntPtr db,string sql,Row cb,IntPtr arg,out IntPtr error);
    [DllImport(Lib,CallingConvention=CallingConvention.StdCall)]static extern void sqlite3_free(IntPtr ptr);
    IntPtr db;
    long lastFlush,lastPoint,lastPrune;
    public bool Ready,WriteFailed;
    readonly List<string> pending=new List<string>();
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    static string Num(double? d){return d.HasValue?d.Value.ToString("0.#########",Inv):"NULL";}
    bool Run(string sql, Action<string[]> read=null){
        if(db==IntPtr.Zero)return false;
        IntPtr err;
        Row callback=null;
        if(read!=null)callback=delegate(IntPtr ptr,int n,IntPtr cells,IntPtr names){
            try{
                var cols=new string[n];
                for(int i=0;i<n;i++)cols[i]=Marshal.PtrToStringAnsi(Marshal.ReadIntPtr(cells,i*IntPtr.Size));
                read(cols); return 0;
            }catch{return 1;}
        };
        int code=sqlite3_exec(db,sql,callback,IntPtr.Zero,out err);
        if(err!=IntPtr.Zero)sqlite3_free(err);
        return code==0;
    }
    public History(string path,Engine e){
        try{
            if(sqlite3_open16(path,out db)!=0)return;
            Ready=Run("PRAGMA busy_timeout=120; PRAGMA journal_mode=TRUNCATE; PRAGMA cache_size=-512; CREATE TABLE IF NOT EXISTS points(t INTEGER PRIMARY KEY,s INTEGER,mode INTEGER,w REAL,p REAL,energy REAL,sec REAL); CREATE INDEX IF NOT EXISTS sessions ON points(s); CREATE INDEX IF NOT EXISTS charge_idx ON points(s,p,energy,sec) WHERE mode=1;");
            if(!Ready)return;
            lastFlush=lastPrune=Reading.Now;
            CreateStats(); Prune(); Learn(e);
            Run("SELECT t,s,mode,w,p FROM points WHERE t>"+(Reading.Now-3600000)+" AND t<"+Reading.Now+" ORDER BY t",r=>{
                e.Series.Add(new Dot{T=long.Parse(r[0]),Session=long.Parse(r[1]),State=(Mode)int.Parse(r[2]),W=Maybe(r[3]),P=Maybe(r[4])});
            });
        }catch{Ready=false;}
    }
    void Prune(){PruneStats();Run("DELETE FROM points WHERE t<"+(Reading.Now-90L*86400000));}
    static double? Maybe(string s){return s==null?(double?)null:double.Parse(s,Inv);}
    public void Learn(Engine e){
        Array.Clear(e.PriorSec,0,20);Array.Clear(e.PriorWh,0,20);
        Run("SELECT min(19,cast(p/5 as int)),sum(energy),sum(sec) FROM points WHERE mode=1 AND p BETWEEN 0 AND 100 AND sec>0 AND s<>"+e.Session+" GROUP BY 1",r=>{
            int b=int.Parse(r[0]); e.PriorWh[b]=double.Parse(r[1],Inv);e.PriorSec[b]=double.Parse(r[2],Inv);
        });
    }
    double prevEnergy,prevSec,tailEnergy,tailSec;
    Reading tail;
    long tailSession;
    void AppendTail(){
        if(tail==null)return;
        var r=tail;
        pending.Add("("+r.Time+","+tailSession+","+(int)r.State+","+Num(r.Watts)+","+Num(r.Percent)+","+Num(tailEnergy-prevEnergy)+","+Num(tailSec-prevSec)+")");
        prevEnergy=tailEnergy;prevSec=tailSec;lastPoint=r.Time;tail=null;
    }
    public void Record(Engine e){
        if(!Ready)return;
        var r=e.Current;
        if(e.NewSession){AppendTail();prevEnergy=prevSec=0;}
        tail=r;tailEnergy=e.Energy;tailSec=e.Seconds;tailSession=e.Session;
        if(e.NewSession || r.Time-lastPoint>=5000)AppendTail();
        if(r.Time-lastFlush>=45000 || r.Time<lastFlush)Flush();
        if(r.Time-lastPrune>86400000){Prune();lastPrune=r.Time;}
    }
    public void Flush(){
        if(!Ready)return;
        AppendTail();
        if(pending.Count==0 && staged.Count==0 && (today==null || today.Last==lastSaved))return;
        lastFlush=Reading.Now;
        var prior=lastSaved;
        if(Run("BEGIN IMMEDIATE") && SaveStats() &&
            (pending.Count==0 || Run("INSERT OR REPLACE INTO points VALUES "+string.Join(",",pending))) && Run("COMMIT")){
            pending.Clear();staged.Clear();WriteFailed=false;StatsFailed=false;
        }else{
            Run("ROLLBACK");lastSaved=prior;StatsFailed=true;
            // Keep the original charging log usable even if the new tables fail.
            if(pending.Count>0 && Run("INSERT OR REPLACE INTO points VALUES "+string.Join(",",pending))){pending.Clear();WriteFailed=false;}
            else{WriteFailed=true;if(pending.Count>240)pending.RemoveRange(0,pending.Count-240);}
        }
    }
    public List<SpanInfo> Sessions(long exclude,int page){
        var list=new List<SpanInfo>();
        Run("SELECT min(t),max(t),min(p),max(p),sum(energy),sum(sec) FROM points WHERE mode=1 AND s<>"+exclude+" GROUP BY s ORDER BY s DESC LIMIT 6 OFFSET "+(page*5),r=>{
            list.Add(new SpanInfo{Start=long.Parse(r[0]), End=long.Parse(r[1]),First=Maybe(r[2]),Last=Maybe(r[3]),InWh=double.Parse(r[4],Inv),Sec=double.Parse(r[5],Inv)});
        });return list;
    }
    public void Dispose(){if(db!=IntPtr.Zero){Flush();sqlite3_close(db);db=IntPtr.Zero;}}
}
}
