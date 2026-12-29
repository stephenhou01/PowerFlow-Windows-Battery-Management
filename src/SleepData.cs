using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
namespace PowerFlow {
internal sealed class SleepCaller {
    public string Kind,Name,Origin;
    public string Key {get{return Kind+"\t"+Origin+"\t"+Name;}}
    public bool Primary {get{return Kind=="SYSTEM"||Kind=="DISPLAY"||Kind=="AWAYMODE"||Kind=="ACTIVELOCKSCREEN";}}
}
internal sealed class SleepSample {
    // Timestamps in UTC milliseconds. No titles, arguments, device identifiers or raw powercfg text.
    public long Time;
    public string Status="OK",Source="?",Screen="?",Lid="?",Locked="?";
    public int Idle=-1,Flags=-1;
    public double? Watts,Pct;
    public List<SleepCaller> Requests=new List<SleepCaller>();
    public string State {get{return Source+" "+Screen+" "+Locked+" "+Lid;}}
    public bool Away {get{return Locked=="1"||Screen=="0"||Lid=="0"||Idle>=120;}}
    public string Serialize(){
        return string.Join("\t",new[]{Time.ToString(CultureInfo.InvariantCulture),Status,Source,Screen,Locked,Lid,
            Idle.ToString(CultureInfo.InvariantCulture),Flags.ToString(CultureInfo.InvariantCulture),
            F(Watts),F(Pct)}.Concat(Requests.Select(x=>x.Key)).ToArray());
    }
    static string F(double? x){return x.HasValue?x.Value.ToString("0.###",CultureInfo.InvariantCulture):"";}
    static double? N(string x){double d;return double.TryParse(x,NumberStyles.Float,CultureInfo.InvariantCulture,out d)?d:(double?)null;}
    public static SleepSample Parse(string row){
        string[] a=row.Split('\t');long time;int idle,flags;
        if(a.Length<10||(a.Length-10)%3!=0||!long.TryParse(a[0],out time)||time<0||time>253402300799999L||
            !int.TryParse(a[6],out idle)||!int.TryParse(a[7],out flags))return null;
        var item=new SleepSample{Time=time,Status=a[1],Source=a[2],Screen=a[3],Locked=a[4],Lid=a[5],Idle=idle,Flags=flags,Watts=N(a[8]),Pct=N(a[9])};
        for(int i=10;i<a.Length;i+=3)item.Requests.Add(new SleepCaller{Kind=a[i],Origin=a[i+1],Name=a[i+2]});
        return item;
    }
}
internal static class SleepSource {
    [DllImport("kernel32.dll")]static extern uint GetOEMCP();
    static readonly string[] order={"DISPLAY","SYSTEM","AWAYMODE","EXECUTION","PERFBOOST","ACTIVELOCKSCREEN"};
    static readonly Regex Item=new Regex(@"^\s*[\[【]([^\]】]+)[\]】]\s*(.+)$");
    static string Caller(string raw){
        // Remove hardware instance IDs and retain the service tag if supplied.
        string v=Regex.Replace(raw,@"\s+\((?:[^()]*\\|[A-Za-z0-9_]+#).*$","").Trim();
        v=Regex.Replace(v,@"[\x00-\x1f\u202a-\u202e\u2066-\u2069]","").Trim();
        int p=v.LastIndexOfAny(new[]{'/','\\'});
        if(p>=0)v=v.Substring(p+1).Trim();
        if(v.Length==0||Regex.IsMatch(v,@"^(?:[0-9a-f]{2,}&|[0-9a-f]{12,})",RegexOptions.IgnoreCase))return "Device";
        return v.Length>120?v.Substring(0,120):v;
    }
    public static bool Decode(string output,SleepSample target){
        int section=-1;string kind="";bool valid=true;
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(string raw in output.Split('\n')){
            string s=raw.Trim().TrimStart('\uFEFF');
            if(s.Length==0){kind="";continue;}
            Match m=Item.Match(s);
            if(m.Success){
                if(kind==""){valid=false;continue;}
                var call=new SleepCaller{Kind=kind,Origin=m.Groups[1].Value.Trim(),Name=Caller(m.Groups[2].Value)};
                if(seen.Add(call.Key))target.Requests.Add(call);
            }else if((s.EndsWith(":")||s.EndsWith("：")) && s.Length<49){
                string title=s.TrimEnd(':','：').Trim().Replace(" ","").ToUpperInvariant();
                int k=Array.IndexOf(order,title);
                if(k>=0)section=k;
                else if(title=="执行"||title=="執行"||title=="実行"||title=="EXÉCUTION"||title=="EJECUCIÓN")section=3;
                else section++;
                kind=section>=0 && section<order.Length?order[section]:"OTHER";
            }
        }
        if(!valid||section<2){target.Requests.Clear();return false;}
        return true;
    }
    public static void Read(SleepSample sample){
        try{
            string exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                Environment.Is64BitOperatingSystem&&!Environment.Is64BitProcess?"Sysnative":"System32","powercfg.exe");
            var start=new ProcessStartInfo(exe,"/requests"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,
                StandardOutputEncoding=Encoding.GetEncoding((int)GetOEMCP()),StandardErrorEncoding=Encoding.GetEncoding((int)GetOEMCP())};
            using(var p=Process.Start(start)){
                var stdout=p.StandardOutput.ReadToEndAsync();var stderr=p.StandardError.ReadToEndAsync();
                if(!p.WaitForExit(6000)){try{p.Kill();}catch{}sample.Status="TIMEOUT";return;}
                string output=stdout.Result,err=stderr.Result;
                bool denied=!new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent()).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
                if(p.ExitCode!=0||!Decode(output,sample))sample.Status=(denied||Regex.IsMatch(output+err,"denied|permission|权限|administrator|privilege|拒绝",RegexOptions.IgnoreCase))?"ADMIN":"ERROR";
            }
        }catch(UnauthorizedAccessException){sample.Status="ADMIN";}catch{sample.Status="ERROR";}
    }
}
internal sealed class SleepSpan {
    public SleepCaller Request;
    public SleepSample First,Last;
    public int Samples,AwayCount;
    public double Seconds {get{return (Last.Time-First.Time)/1000.0;}}
    public static List<SleepSpan> Group(IEnumerable<SleepSample> samples){
        var all=new List<SleepSpan>();var active=new Dictionary<string,SleepSpan>(StringComparer.OrdinalIgnoreCase);
        foreach(var item in samples){
            var next=new Dictionary<string,SleepSpan>(StringComparer.OrdinalIgnoreCase);
            if(item.Status=="OK"||item.Status=="IMPORT")foreach(var req in item.Requests){
                SleepSpan span;
                if(!active.TryGetValue(req.Key,out span)||item.Time-span.Last.Time>96000||item.Time<span.Last.Time||item.Status!=span.Last.Status||item.Source!=span.Last.Source){
                    span=new SleepSpan{First=item,Request=req};all.Add(span);
                }
                span.Samples++;span.Last=item;if(item.Away)span.AwayCount++;
                next[req.Key]=span;
            }
            active=next;
        }
        return all.OrderByDescending(x=>x.Last.Time).ThenByDescending(x=>x.Request.Primary).ThenByDescending(x=>x.Seconds).ToList();
    }
}
internal sealed class SleepSession {
    public long Start,End,OffUntil;
    public double Total,Delay,Asleep,Drips;
    public double? WaitWh,SleepWh;
    public bool Entered;
    public string Source;
    internal static SleepSession Parse(string xml,DateTime end){
        var doc=new XmlDocument{XmlResolver=null};doc.LoadXml(xml);
        var d=new Dictionary<string,string>();
        foreach(XmlNode node in doc.GetElementsByTagName("Data")){var key=node.Attributes["Name"];if(key!=null)d[key.Value]=node.InnerText;}
        Func<string,double> read=key=>{double x;return d.ContainsKey(key)&&double.TryParse(d[key],NumberStyles.Integer,CultureInfo.InvariantCulture,out x)?x:-1;};
        double duration=read("DurationInUs")/1e6,delay=read("ScreenOffDurationInUs")/1e6,asleep=read("SleepDurationInUs")/1e6;
        if(duration<1||duration>31536000||delay<0||asleep<0||!d.ContainsKey("SleepEntered"))return null;
        long last=new DateTimeOffset(end).ToUnixTimeMilliseconds();
        string ac;d.TryGetValue("PowerStateAc",out ac);
        Func<string,double?> delta=prefix=>{
            double a=read(prefix+"EnergyCapacityAtStart"),b=read(prefix+"EnergyCapacityAtEnd");
            return ac=="false"&&a>0&&b>0&&b<=a&&a<5000000?(double?)((a-b)/1000):null;
        };
        return new SleepSession{End=last,Start=last-(long)Math.Round(1000*duration),OffUntil=last-(long)Math.Round(asleep*1000),
            Total=duration,Delay=delay,Asleep=asleep,Drips=read("DripsResidencyInUs")/1e6,
            Entered=d["SleepEntered"]=="true",Source=ac=="true"?"AC":ac=="false"?"DC":"?",WaitWh=delta("ScreenOff"),SleepWh=delta("Sleep")};
    }
    public static List<SleepSession> Load(){
        var sessions=new List<SleepSession>();
        var q=new EventLogQuery("System",PathType.LogName,"*[System[Provider[@Name='Microsoft-Windows-Kernel-Power'] and (EventID=507) and TimeCreated[timediff(@SystemTime) <= 2592000000]]]"){ReverseDirection=true};
        using(var log=new EventLogReader(q))for(int i=0;i<500;i++){
            using(var row=log.ReadEvent()){
                if(row==null)break;
                try{var parsed=Parse(row.ToXml(),row.TimeCreated.Value);if(parsed!=null)sessions.Add(parsed);}catch(ArgumentException){}catch(XmlException){}
            }
        }
        return sessions;
    }
}
}
