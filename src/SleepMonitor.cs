using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Text;
namespace PowerFlow {
internal sealed class SleepReport {
    public List<SleepSpan> History=new List<SleepSpan>();
    public List<SleepSession> Sessions=new List<SleepSession>();
    public bool EventsFailed,Incomplete;
    public int Good,Missing;
    public static SleepReport Load(string dir){
        var report=new SleepReport();
        try{report.Sessions=SleepSession.Load();}catch{report.EventsFailed=true;}
        try{
            var list=new List<SleepSample>();
            if(Directory.Exists(dir))foreach(var path in Directory.GetFiles(dir,"requests-????????.tsv").OrderBy(p=>p)){
                DateTime day;if(!SleepMonitor.Day(path,out day)||day<DateTime.UtcNow.Date.AddDays(-29))continue;
                using(var fs=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
                using(var file=new StreamReader(fs)){
                    string line;
                    while((line=file.ReadLine())!=null){
                        var item=SleepSample.Parse(line);
                        if(item==null){report.Incomplete=true;list.Add(new SleepSample{Status="BAD"});continue;}
                        if(item.Status=="OK"||item.Status=="IMPORT")report.Good++;
                        else if(item.Status!="START"&&item.Status!="OFF")report.Missing++;
                        list.Add(item);
                    }
                }
            }
            report.History=SleepSpan.Group(list);
        }catch{report.Incomplete=true;}
        return report;
    }
    public IEnumerable<SleepSpan> DuringWait(SleepSession session){
        return History.Where(x=>x.Last.Time>=session.Start && x.First.Time<session.OffUntil && x.Request.Primary);
    }
}
internal sealed class SleepMonitor:IDisposable {
    [DllImport("user32.dll")]static extern IntPtr RegisterPowerSettingNotification(IntPtr h,ref Guid g,int flags);
    [DllImport("user32.dll")]static extern bool UnregisterPowerSettingNotification(IntPtr h);
    [DllImport("wtsapi32.dll")]static extern bool WTSRegisterSessionNotification(IntPtr h,int flags);
    [DllImport("wtsapi32.dll")]static extern bool WTSUnRegisterSessionNotification(IntPtr h);
    [DllImport("powrprof.dll")]static extern int CallNtPowerInformation(int n,IntPtr p,uint l,out uint flags,uint size);
    [StructLayout(LayoutKind.Sequential)]struct Input{public uint Size,Time;}
    [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref Input data);
    static readonly Guid screenId=new Guid("6fe69556-704a-47a0-8f24-c28d936fda47");
    static readonly Guid lidId=new Guid("ba3e0f4d-b817-4094-a2d1-d56379e6a0f3");
    readonly IntPtr window,screenToken,lidToken;
    readonly object sync=new object();
    readonly Action<Action> post;
    readonly Action changed;
    readonly string folder;
    int revision,priorFlags=-99;
    long next,previous,refreshAfter;
    string screen="?",lid="?",locked="?",ac="?";
    bool pending,busy,enabled,rendering;
    volatile bool disposed;
    DateTime lastPrune;
    internal SleepSample Last;
    internal SleepReport Report;
    internal bool IoError;
    internal bool Busy{get{return busy;}}
    internal bool LabInterrupted{get{return screen=="0"||locked=="1"||lid=="0";}}
    internal string Folder{get{return folder;}}
    internal SleepMonitor(IntPtr handle,string root,bool on,Action<Action> toUI,Action repaint){
        window=handle;post=toUI;changed=repaint;folder=Path.Combine(root,"SleepRequests");
        enabled=on;var s=screenId;var l=lidId;
        try{screenToken=RegisterPowerSettingNotification(handle,ref s,0);lidToken=RegisterPowerSettingNotification(handle,ref l,0);WTSRegisterSessionNotification(handle,0);}catch{}
        pending=true;
    }
    internal void Message(ref Message m){
        if(m.Msg==0x2b1){
            int n=m.WParam.ToInt32();
            if(n==7||n==8){locked=n==7?"1":"0";Force();}
        }else if(m.Msg==0x218&&m.WParam.ToInt32()==0x8013&&m.LParam!=IntPtr.Zero){
            var key=(Guid)Marshal.PtrToStructure(m.LParam,typeof(Guid));
            if((key==screenId||key==lidId)&&Marshal.ReadInt32(m.LParam,16)>=4){
                int v=Marshal.ReadInt32(m.LParam,20);if(key==screenId)screen=v.ToString();else lid=v.ToString();
                Force();
            }
        }
    }
    internal void Force(){next=0;refreshAfter=0;}
    internal void Enable(bool value){
        enabled=value;revision++;priorFlags=-99;Last=null;pending=true;Force();
        // A resume/start boundary prevents stitching together observations around a pause.
    }
    static int Flags(){uint flags;try{return CallNtPowerInformation(16,IntPtr.Zero,0,out flags,4)==0?(int)flags:-1;}catch{return -1;}}
    static int IdleTime(){var input=new Input{Size=8};try{if(GetLastInputInfo(ref input))return (int)(unchecked((uint)Environment.TickCount-input.Time)/1000);}catch{}return -1;}
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    internal static bool Day(string path,out DateTime day){
        return DateTime.TryParseExact(Path.GetFileNameWithoutExtension(path),"'requests-'yyyyMMdd",Inv,DateTimeStyles.None,out day);
    }
    void Save(SleepSample snap,bool boundary){
        lock(sync){
            Directory.CreateDirectory(folder);
            var today=DateTime.UtcNow.Date;
            if(lastPrune!=today){
                foreach(var path in Directory.GetFiles(folder,"requests-????????.tsv")){
                    DateTime day;if(Day(path,out day)&&day<today.AddDays(-29))File.Delete(path);
                }
                lastPrune=today;
            }
            string file=Path.Combine(folder,"requests-"+today.ToString("yyyyMMdd",Inv)+".tsv");
            string prefix=boundary?new SleepSample{Time=snap.Time,Status="START"}.Serialize()+Environment.NewLine:"";
            File.AppendAllText(file,prefix+snap.Serialize()+Environment.NewLine,new UTF8Encoding(false));
        }
    }
    // Called by the existing sensor timer. No wake timer, power request, hook or service.
    public void Check(Reading reading,bool viewing){
        long now=Reading.Now;
        if(viewing && !rendering && (Report==null||now>=refreshAfter))Reload();
        if(disposed||busy||!enabled||reading.Time==0)return;
        string current=reading.AC==true?"AC":reading.AC==false?"DC":"?";
        int flags=Flags(),idle=IdleTime();
        bool away=locked=="1"||screen=="0"||lid=="0"||idle>=120;
        bool crossed=Last!=null&&Last.Away!=away;
        bool gap=now<previous||now-previous>95000;
        if(!gap&&now<next&&flags==priorFlags&&current==ac&&!crossed)return;
        if(!gap&&now-previous<1000)return;
        current=current=="?"?ac:current;
        var point=new SleepSample{Time=now,Source=current,Idle=idle,Screen=screen,Locked=locked,Lid=lid,Flags=flags,Watts=reading.Watts,Pct=reading.GaugePercent};
        int gen=revision;bool split=pending||gap;
        priorFlags=flags;previous=now;ac=current;busy=true;
        next=now+(away||viewing||flags>0?30000:60000);
        bool noPermission=Last!=null && Last.Status=="ADMIN";
        ThreadPool.QueueUserWorkItem(delegate{
            bool error=false;
            if(noPermission)point.Status="ADMIN";else SleepSource.Read(point);
            if(!disposed&&gen==Volatile.Read(ref revision)){
                try{Save(point,split);}catch{error=true;}
            }
            post(()=>{
                busy=false;if(disposed||gen!=revision)return;
                Last=point;IoError=error;pending=error;refreshAfter=0;
                changed();
            });
        });
    }
    public void Refresh(){Force();if(Last!=null && Last.Status!="OK")Last=null;Reload();}
    public void Reload(){
        if(rendering||disposed)return;
        rendering=true;refreshAfter=Reading.Now+60000;
        ThreadPool.QueueUserWorkItem(delegate{
            var report=SleepReport.Load(folder);
            post(()=>{rendering=false;if(disposed)return;Report=report;changed();});
        });
    }
    static string Csv(string s){
        s=(s??"").Replace("\r"," ").Replace("\n"," ");
        if(s.Length>0&&"=+-@".IndexOf(s.TrimStart().FirstOrDefault())>=0)s="'"+s;
        return "\""+s.Replace("\"","\"\"")+"\"";
    }
    internal void Export(string path){
        using(var writer=new StreamWriter(new FileStream(path,FileMode.Create,FileAccess.Write,FileShare.None),new UTF8Encoding(true))){
            writer.WriteLine("LocalTime,ReadStatus,Source,DisplayOn,Locked,LidOpen,IdleSeconds,ExecutionFlags,Watts,BatteryPercent,RequestType,CallerType,Caller");
            if(Directory.Exists(folder))foreach(string f in Directory.GetFiles(folder,"requests-????????.tsv").OrderBy(p=>p)){
                DateTime day;if(!Day(f,out day)||day<DateTime.UtcNow.Date.AddDays(-29))continue;
                using(var fs=new FileStream(f,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
                using(var file=new StreamReader(fs)){
                    string line;
                    while((line=file.ReadLine())!=null){
                        var s=SleepSample.Parse(line);if(s==null||s.Status=="START")continue;
                        string head=Reading.Local(s.Time).ToString("yyyy-MM-dd HH:mm:ss",Inv)+","+string.Join(",",s.Serialize().Split('\t').Skip(1).Take(9).Select(x=>{double d;return double.TryParse(x,NumberStyles.Float,Inv,out d)?x:Csv(x);}));
                        if(s.Requests.Count==0)writer.WriteLine(head+",,,");
                        foreach(var call in s.Requests)writer.WriteLine(head+","+Csv(call.Kind)+","+Csv(call.Origin)+","+Csv(call.Name));
                    }
                }
            }
        }
    }
    public void Dispose(){
        disposed=true;try{WTSUnRegisterSessionNotification(window);
            if(screenToken!=IntPtr.Zero)UnregisterPowerSettingNotification(screenToken);
            if(lidToken!=IntPtr.Zero)UnregisterPowerSettingNotification(lidToken);}catch{}
    }
}
}
