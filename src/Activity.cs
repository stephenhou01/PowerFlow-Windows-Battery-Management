using System;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
namespace PowerFlow {
// Per-user session only. No titles, command lines, persistent PIDs or raw paths.
internal sealed class Activity {
    // Database identifiers from 1.4. Translate at display time only.
    public const string Idle="空闲或锁屏",Other="切换或未识别",SystemRest="系统及其余活动";
    public string Foreground;
    public Dictionary<string,double> Cpu;
    public static bool OnBattery(Reading a){return a.AC==false && !a.Relative && a.Watts<0 && a.Watts>-1000;}
    public static string Name(string name){
        if(string.IsNullOrWhiteSpace(name))return Other;
        int slash=Math.Max(name.LastIndexOf('\\'),name.LastIndexOf('/'));
        name=name.Substring(slash+1).Trim();
        if(name.Length>0 && name.Length<=260 && !name.Any(ch=>char.IsControl(ch)))return name.ToLowerInvariant();
        return Other;
    }
}
internal sealed class CpuValue {
    public string Name;
    public long Created,Ticks;
}
internal sealed class CpuSet {
    public long Time,Busy;
    public readonly HashSet<string> Names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public readonly Dictionary<int,CpuValue> Jobs=new Dictionary<int,CpuValue>();
    public static Dictionary<string,double> Compare(CpuSet a,CpuSet b){
        if(a==null || b==null || b.Time-a.Time<50000 || b.Time-a.Time>80000 || b.Busy<=a.Busy)return null;
        var totals=new Dictionary<string,double>(StringComparer.OrdinalIgnoreCase);
        foreach(var pair in b.Jobs){
            CpuValue before,now=pair.Value;
            if(!a.Jobs.TryGetValue(pair.Key,out before) || before.Created!=now.Created || now.Ticks<=before.Ticks)continue;
            double sec=(now.Ticks-before.Ticks)/1e7;
            double prior;totals.TryGetValue(now.Name,out prior);totals[now.Name]=prior+sec;
        }
        // Combine tiny entries and the residual (services, exited processes, kernel activity).
        var result=new Dictionary<string,double>(StringComparer.OrdinalIgnoreCase);
        foreach(var pair in totals)if(pair.Value>=.10)result[pair.Key]=pair.Value;
        double rest=(b.Busy-a.Busy)/1e7-result.Values.Sum();
        if(rest>0)result[Activity.SystemRest]=rest;
        return result;
    }
}
internal sealed class ActivityReader {
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Entry {
        public uint Size,Usage;public int Pid;public IntPtr Heap;
        public uint Module,Threads,Parent;public int Priority;public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string Image;
    }
    [StructLayout(LayoutKind.Sequential)]struct Input {public uint Size,Tick;}
    const string K="kernel32.dll";
    [DllImport(K)]static extern IntPtr CreateToolhelp32Snapshot(int flags,int pid);
    [DllImport(K,CharSet=CharSet.Unicode)]static extern bool Process32First(IntPtr h,ref Entry e);
    [DllImport(K,CharSet=CharSet.Unicode)]static extern bool Process32Next(IntPtr h,ref Entry e);
    [DllImport(K)]static extern bool GetProcessTimes(IntPtr h,out long start,out long end,out long kernel,out long user);
    [DllImport(K)]static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
    [DllImport(K)]static extern int GetCurrentProcessId();
    [DllImport(K)]static extern bool ProcessIdToSessionId(int pid,out int id);
    [DllImport(K)]static extern IntPtr OpenProcess(int access,bool inherit,int pid);
    [DllImport(K)]static extern bool CloseHandle(IntPtr h);
    [DllImport(K,CharSet=CharSet.Unicode)]static extern bool QueryFullProcessImageName(IntPtr h,int flags,StringBuilder path,ref int len);
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr window,out int pid);
    [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref Input info);
    static string Foreground(){
        var i=new Input{Size=8};
        if(GetLastInputInfo(ref i) && unchecked((uint)Environment.TickCount-i.Tick)>=120000)return Activity.Idle;
        int pid;
        if(GetWindowThreadProcessId(GetForegroundWindow(),out pid)==0 || pid<=0)return Activity.Other;
        IntPtr h=OpenProcess(0x1000,false,pid);
        if(h==IntPtr.Zero)return Activity.Other;
        try{
            int n=1024;var path=new StringBuilder(n);
            if(!QueryFullProcessImageName(h,0,path,ref n))return Activity.Other;
            string name=Activity.Name(path.ToString());
            return string.Equals(name,"LockApp.exe",StringComparison.OrdinalIgnoreCase) || string.Equals(name,"LogonUI.exe",StringComparison.OrdinalIgnoreCase)?Activity.Idle:name;
        }finally{CloseHandle(h);}
    }
    internal static CpuSet Capture(long time,bool namesOnly=false){
        int session;
        if(!ProcessIdToSessionId(GetCurrentProcessId(),out session))return null;
        var set=new CpuSet{Time=time};
        IntPtr snapshot=CreateToolhelp32Snapshot(2,0);
        if(snapshot==new IntPtr(-1))return null;
        try{
            Entry row=new Entry{Size=(uint)Marshal.SizeOf(typeof(Entry))};
            if(!Process32First(snapshot,ref row))return null;
            do{
                int other;
                if(row.Pid<=0 || !ProcessIdToSessionId(row.Pid,out other) || session!=other)continue;
                set.Names.Add(Activity.Name(row.Image));
                if(namesOnly)continue;
                IntPtr h=OpenProcess(0x1000,false,row.Pid);
                if(h==IntPtr.Zero)continue;
                try{
                    long created,exit,k,u;
                    if(GetProcessTimes(h,out created,out exit,out k,out u))
                        set.Jobs[row.Pid]=new CpuValue{Name=Activity.Name(row.Image),Created=created,Ticks=k+u};
                }finally{CloseHandle(h);}
            }while(Process32Next(snapshot,ref row));
        }finally{CloseHandle(snapshot);}
        if(namesOnly)return set;
        long idle,kernel,user;
        if(!GetSystemTimes(out idle,out kernel,out user))return null;
        set.Busy=kernel+user-idle;
        return set;
    }
    CpuSet last;
    long prev,next;
    int epoch;
    public Activity Read(Reading a,bool enabled,int generation){
        // Invoked by the existing battery worker. Never schedule a wakeup for app usage.
        if(!enabled || !Activity.OnBattery(a)){last=null;prev=next=0;return null;}
        if(epoch!=generation || prev>=a.Time || a.Time-prev>15000 ||
           (prev>0 && Reading.Local(prev).Date!=Reading.Local(a.Time).Date)){last=null;next=0;}
        epoch=generation;prev=a.Time;
        Activity result=new Activity{Foreground=Activity.Other};
        try{result.Foreground=Foreground();}catch{}
        if(a.Time>=next){
            next=a.Time+60000;
            try{
                var current=Capture(a.Time);
                result.Cpu=CpuSet.Compare(last,current);last=current;
            }catch{last=null;}
        }
        return result;
    }
}
}
