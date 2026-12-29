using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace PowerFlow {
// PDH exposes cumulative engine execution in 100 ns units. Keep every process
// instance, including multiple contexts sharing a PID and physical engine.
internal sealed class LabSampler:IDisposable {
    [DllImport("pdh.dll",CharSet=CharSet.Unicode)]static extern uint PdhOpenQueryW(string source,IntPtr user,out IntPtr query);
    [DllImport("pdh.dll",CharSet=CharSet.Unicode)]static extern uint PdhAddEnglishCounterW(IntPtr query,string path,IntPtr user,out IntPtr counter);
    [DllImport("pdh.dll")]static extern uint PdhCollectQueryData(IntPtr query);
    [DllImport("pdh.dll")]static extern uint PdhCloseQuery(IntPtr query);
    [DllImport("pdh.dll")]static extern uint PdhGetRawCounterArrayW(IntPtr counter,ref uint size,ref uint count,IntPtr buffer);
    [StructLayout(LayoutKind.Sequential,Pack=8)]
    struct Raw { public uint Status,Low,High; public long First,Second; public uint Count; }
    [StructLayout(LayoutKind.Sequential,Pack=8)]
    struct Item { public IntPtr Name; public Raw Value; }
    static readonly Regex Engine=new Regex(@"^pid_(\d+)_(.+?_phys_\d+_eng_\d+)_engtype_(.+)$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    readonly object sync=new object();
    IntPtr query,counter;
    long retry;
    bool closed;
    void Release(){
        if(query!=IntPtr.Zero){PdhCloseQuery(query);query=counter=IntPtr.Zero;}
    }
    public void Reset(){lock(sync){Release();retry=0;}}
    public void Dispose(){lock(sync){closed=true;Release();}}
    internal LabSnapshot Sample(long time,bool namesOnly=false){
        try{
            var cpu=ActivityReader.Capture(time,namesOnly);
            if(cpu==null||cpu.Names.Count==0)return null;
            var snap=new LabSnapshot{Cpu=cpu,NamesOnly=namesOnly};
            if(namesOnly)return snap;
            lock(sync){
                if(closed || time<retry)return snap;
                try{snap.Gpu=ReadEngines();}catch{snap.Gpu=null;}
                if(snap.Gpu==null){Release();retry=time+60000;}
            }
            return snap;
        }catch{return null;}
    }
    Dictionary<string,long> ReadEngines(){
        if(query==IntPtr.Zero && (PdhOpenQueryW(null,IntPtr.Zero,out query)!=0 ||
            PdhAddEnglishCounterW(query,@"\GPU Engine(*)\Running Time",IntPtr.Zero,out counter)!=0))return null;
        if(PdhCollectQueryData(query)!=0)return null;
        uint size=0,count=0;
        PdhGetRawCounterArrayW(counter,ref size,ref count,IntPtr.Zero);
        if(size==0 || size>16777216)return null;
        size+=4096;
        int stride=Marshal.SizeOf(typeof(Item));
        IntPtr buffer=Marshal.AllocHGlobal((int)size);
        try{
            if(PdhGetRawCounterArrayW(counter,ref size,ref count,buffer)!=0 || count==0 || count>size/stride)return null;
            var data=new Dictionary<string,long>();
            for(int i=0;i<count;i++){
                var entry=(Item)Marshal.PtrToStructure(IntPtr.Add(buffer,i*stride),typeof(Item));
                if(entry.Name==IntPtr.Zero||entry.Value.Status>1||entry.Value.First<0)continue;
                var m=Engine.Match(Marshal.PtrToStringUni(entry.Name));
                if(!m.Success)continue;
                string key=m.Groups[1].Value+"|"+m.Groups[2].Value+"|"+m.Groups[3].Value;
                long v;data.TryGetValue(key,out v);data[key]=v+entry.Value.First;
            }
            return data.Count==0?null:data;
        }finally{Marshal.FreeHGlobal(buffer);}
    }
}
internal sealed class LabSnapshot {
    public CpuSet Cpu;
    public bool NamesOnly;
    public Dictionary<string,long> Gpu;
    internal long Time {get{return Cpu.Time;}}
}
internal sealed class LabJob {
    public string Name,Engine;
    public double Cpu;
    public double? Gpu;
    internal readonly Dictionary<string,double> Engines=new Dictionary<string,double>();
    internal string Display {get{return Name==Activity.SystemRest?L.Rest:Name.EndsWith(".exe")?Name.Substring(0,Name.Length-4):Name;}}
}
internal sealed class LabTotals {
    public readonly Dictionary<string,LabJob> Jobs=new Dictionary<string,LabJob>(StringComparer.OrdinalIgnoreCase);
    public double Busy,Seconds;
    public bool GpuAvailable=true;
    public double Utilization{get{return Seconds<=0?0:Math.Min(100,100*Busy/Seconds/Environment.ProcessorCount);}}
    public IEnumerable<LabJob> Ranked{get{return Jobs.Values.Where(x=>x.Cpu>0 || x.Gpu>0).OrderByDescending(x=>x.Cpu).ThenByDescending(x=>x.Gpu).ThenBy(x=>x.Name);}}
    LabJob Get(string name){
        LabJob value;
        if(!Jobs.TryGetValue(name,out value))Jobs[name]=value=new LabJob{Name=name};
        return value;
    }
    internal static LabTotals From(IList<LabSnapshot> samples){
        var total=new LabTotals{GpuAvailable=samples.Count>1};
        for(int i=1;i<samples.Count;i++){
            LabSnapshot a=samples[i-1],b=samples[i];
            double seconds=(b.Time-a.Time)/1000.0;
            if(seconds<=0||seconds>15||b.Cpu.Busy<a.Cpu.Busy)continue;
            total.Seconds+=seconds;
            total.Busy+=(b.Cpu.Busy-a.Cpu.Busy)/1e7;
            var live=new Dictionary<int,string>();
            foreach(var p in b.Cpu.Jobs){
                CpuValue old;
                if(!a.Cpu.Jobs.TryGetValue(p.Key,out old) || p.Value.Created!=old.Created || old.Ticks>p.Value.Ticks)continue;
                live[p.Key]=p.Value.Name;
                if(old.Ticks<p.Value.Ticks)total.Get(p.Value.Name).Cpu+=(p.Value.Ticks-old.Ticks)/1e7;
            }
            if(a.Gpu==null||b.Gpu==null){total.GpuAvailable=false;continue;}
            foreach(var pair in b.Gpu){
                long old;int pid;string name;
                if(!a.Gpu.TryGetValue(pair.Key,out old)||pair.Value<old)continue;
                int k=pair.Key.IndexOf('|');
                if(k<1||!int.TryParse(pair.Key.Substring(0,k),out pid)||!live.TryGetValue(pid,out name))continue;
                string engine=pair.Key.Substring(k+1);
                var job=total.Get(name);
                double value;job.Engines.TryGetValue(engine,out value);
                job.Engines[engine]=value+(pair.Value-old)/1e7;
            }
        }
        double identified=total.Jobs.Values.Sum(x=>x.Cpu);
        if(total.Busy>identified)total.Get(Activity.SystemRest).Cpu+=total.Busy-identified;
        else total.Busy=identified; // CPU and process counters are sampled a few ms apart.
        if(total.GpuAvailable && total.Seconds>0)foreach(var job in total.Jobs.Values){
            if(job.Engines.Count==0)continue;
            var max=job.Engines.OrderByDescending(n=>n.Value).First();
            job.Gpu=Math.Min(100,max.Value*100/total.Seconds);
            job.Engine=max.Key.Substring(max.Key.LastIndexOf('|')+1);
        }
        return total;
    }
}
}
