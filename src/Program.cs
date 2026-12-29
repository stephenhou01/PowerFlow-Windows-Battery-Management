using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Runtime.InteropServices;
using System.Reflection;
using Microsoft.Win32;
[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
[assembly:AssemblyTitle("PowerFlow")]
[assembly:AssemblyDescription("Battery power, charging and health monitor")]
[assembly:AssemblyVersion("1.8.0.0")]
[assembly:AssemblyFileVersion("1.8.0.0")]
namespace PowerFlow {
internal sealed class Controller:Form {
    const string WindowTitle="PowerFlow.Controller.8E522CB9";
    const int Command=0x8012;
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string title);
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr SendMessageTimeout(IntPtr h,int msg,IntPtr w,IntPtr l,uint flags,uint timeout,out IntPtr value);
    [DllImport("user32.dll")]static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr hwnd,out int pid);
    [DllImport("user32.dll")]static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    static string home;
    internal readonly Options Options;
    internal readonly PowerTasks Tasks;
    internal readonly SleepMonitor Sleep;
    internal readonly History History;
    internal readonly Engine Engine=new Engine();
    readonly NotifyIcon tray=new NotifyIcon();
    ContextMenuStrip menu;
    readonly ActivityReader activity=new ActivityReader();
    readonly LabSampler labReader=new LabSampler();
    LabWindow lab;
    int labRevision;
    long lastLive;
    int generation;
    readonly WindowsProvider provider=new WindowsProvider();
    readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
    PanelWindow panel;
    MiniWindow mini;
    internal bool Dark,Applying;
    bool busy,closing,reset=true;
    Icon icon;
    string lastIcon;
    long lastAlert;
    int pendingPage=-1;
    public bool MenuOpen {get{return menu!=null && menu.Visible;}}
    // A per-user in-place update can leave an older tray instance running.
    // Only hand off from an older build in the same install directory.
    // Page 99 returns the controller protocol revision (zero before 1.8).
    const int Revision=1805;
    static bool HandOff(IntPtr hwnd,int pid){
        try{
            string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","PowerFlow");
            if(!String.Equals(Path.GetDirectoryName(Application.ExecutablePath),dir,StringComparison.OrdinalIgnoreCase))return false;
            using(var old=System.Diagnostics.Process.GetProcessById(pid)){
                string path=old.MainModule.FileName;
                string name=Path.GetFileName(path);
                if(!String.Equals(Path.GetDirectoryName(path),dir,StringComparison.OrdinalIgnoreCase)||
                   !(name=="PowerFlow.exe"||name=="PowerFlow.previous.exe"||name.StartsWith("PowerFlow.previous-",StringComparison.OrdinalIgnoreCase))||
                   old.StartTime.ToUniversalTime()>=File.GetLastWriteTimeUtc(Application.ExecutablePath))return false;
                IntPtr reply;
                if(SendMessageTimeout(hwnd,Command,new IntPtr(99),IntPtr.Zero,2,1200,out reply)==IntPtr.Zero||
                   reply.ToInt64()<0||reply.ToInt64()>=Revision)return false;
                int current;
                if(GetWindowThreadProcessId(hwnd,out current)==0||current!=pid)return false;
                return PostMessage(hwnd,Command,new IntPtr(5),IntPtr.Zero)&&old.WaitForExit(6500);
            }
        }catch{return false;}
    }
    [STAThread]static void Main(string[] args){
        try{SetProcessDpiAwarenessContext(new IntPtr(-4));}catch{}
        int page=args.Length==0?-1:Array.IndexOf(new[]{"--panel","--details","--history","--settings","--flow","--quit","--health","--apps","--sleep","--tasks","--lab"},args[0]);
        bool first;
        using(var mutex=new Mutex(true,@"Local\PowerFlow.8E522CB9",out first)){
            if(!first){
                IntPtr h=IntPtr.Zero;
                for(int i=0;i<30 && h==IntPtr.Zero;i++){h=FindWindow(null,WindowTitle);if(h==IntPtr.Zero)Thread.Sleep(40);}
                if(h==IntPtr.Zero)return;
                int pid;GetWindowThreadProcessId(h,out pid);AllowSetForegroundWindow(pid);
                if(page==5||!HandOff(h,pid)){
                    PostMessage(h,Command,new IntPtr(Math.Max(0,page)),IntPtr.Zero);return;
                }
                try{if(!mutex.WaitOne(1200))return;}catch(AbandonedMutexException){}
                if(page==0)page=10;
            }
            if(page==5)return;
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            home=File.Exists(Path.Combine(Application.StartupPath,"portable.txt"))?Path.Combine(Application.StartupPath,"Data"):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PowerFlow");
            try{Directory.CreateDirectory(home);}catch{}
            Application.ThreadException+=(s,e)=>Log(e.Exception);
            try{
                using(var app=new Controller(page)){Application.Run();app.Cleanup();}
            }catch(Exception ex){Log(ex);MessageBox.Show(L.StartFail+ex.Message,"PowerFlow");}
        }
    }
    static void Log(Exception ex){
        try{string file=Path.Combine(home,"error.log");if(!File.Exists(file)||new FileInfo(file).Length<131072)File.AppendAllText(file,DateTime.Now+"  "+ex+Environment.NewLine);}catch{}
    }
    Controller(int page){
        Text=WindowTitle;ShowInTaskbar=false;var _=Handle;
        Options=new Options(home);L.Use(Options.Language);Dark=Options.Dark;
        Tasks=new PowerTasks(home);
        History=new History(Path.Combine(home,"history.db"),Engine);
        Sleep=new SleepMonitor(Handle,home,Options.TrackSleep,Post,RefreshWindows);
        icon=Art.Glyph(null,Color.Transparent);
        tray.Text="PowerFlow · "+L.Reading;tray.Icon=icon;
        tray.MouseClick+=(s,e)=>{
            if(e.Button!=MouseButtons.Left)return;
            if(panel!=null && panel.Visible)panel.Dismiss();
            else if(panel==null || Reading.Now-panel.HiddenAt>260)Open(0);
        };
        BuildMenu();tray.Visible=true;
        pendingPage=page;
        timer.Tick+=(s,e)=>Poll();Cadence();timer.Start();
        SystemEvents.PowerModeChanged+=PowerChanged;
        SystemEvents.UserPreferenceChanged+=PreferencesChanged;
        SystemEvents.DisplaySettingsChanged+=DisplayChanged;
        Poll();
    }
    void Post(Action action){try{if(!closing && IsHandleCreated)BeginInvoke(action);}catch(InvalidOperationException){}}
    void PowerChanged(object sender,PowerModeChangedEventArgs e){
        Post(()=>{if(e.Mode==PowerModes.Suspend){if(lab!=null)lab.Interrupt();History.Flush();generation++;reset=true;}else{if(e.Mode==PowerModes.Resume){Sleep.Force();reset=true;generation++;}Poll();}});
    }
    void DisplayChanged(object sender,EventArgs e){Post(()=>{if(panel!=null)panel.Dismiss();if(mini!=null){mini.Hide();mini.Apply();}});}
    void PreferencesChanged(object sender,UserPreferenceChangedEventArgs e){Post(()=>{
            if(Options.Language=="auto" && L.Use("auto"))RefreshLanguage();
            Dark=Options.Dark;RefreshWindows();
        });}
    protected override void WndProc(ref Message m){
        if(Sleep!=null)Sleep.Message(ref m);
        if(lab!=null && Sleep!=null && (m.Msg==0x218 || m.Msg==0x2b1) && Sleep.LabInterrupted)lab.Interrupt();
        if(m.Msg==Command){int page=m.WParam.ToInt32();if(page==99)m.Result=new IntPtr(Revision);else if(page==5)Quit();else if(page>=0 && page<=10)Open(page);return;}
        if(m.Msg==0x11 && History!=null)History.Flush();
        base.WndProc(ref m);
    }
    void Poll(){
        if(busy || closing)return;
        busy=true;
        int epoch=generation;bool track=Options.TrackApps && History.StatsReady;
        int revision=labRevision;
        bool monitor=lab!=null && Options.TrackApps && !Sleep.LabInterrupted && lab.NeedsCounters;
        bool live=monitor && lab.ShowingLive;
        long now=Reading.Now;
        // Windows can send bursts of status notifications. Keep reading the
        // battery but don't run a second GPU query or repaint for each event.
        bool skip=live && now>=lastLive && now-lastLive<2400;
        bool full=live && !skip;
        if(!skip)lastLive=full?now:0;
        ThreadPool.QueueUserWorkItem(delegate{
            Reading sample;
            try{sample=provider.Read();}catch(Exception ex){Log(ex);sample=new Reading{Time=Reading.Now};}
            Activity use=null;
            try{use=activity.Read(sample,track,epoch);}catch{}
            if(!live)labReader.Reset();
            LabSnapshot counters=monitor&&!skip?labReader.Sample(sample.Time,!full):null;
            Post(()=>{
                busy=false;
                if(closing || epoch!=generation)return;
                bool gap=reset;
                UpdateReading(sample,use);
                if(lab!=null && revision==labRevision && (!skip&&monitor || !Options.TrackApps || gap || Sleep.LabInterrupted))
                    lab.Receive(sample,counters,gap||Sleep.LabInterrupted);
            });
        });
    }
    void UpdateReading(Reading r,Activity use){
        var previous=Engine.Current;bool slow=Engine.Slow;
        bool gap=reset;
        Engine.Add(r,Options.Target,reset);reset=false;
        if(Engine.NewSession && previous.Time>0){
            History.Flush();
            if(r.State==Mode.Charge){History.Learn(Engine);Engine.Recalculate(Options.Target);}
            if(panel!=null && panel.Visible && panel.Page==2)panel.Go(2);
        }
        History.Track(previous,r,use,gap);
        History.Record(Engine);
        Sleep.Check(r,panel!=null && panel.Visible && panel.Page==8);
        if(Options.NotifyFull && previous.Time>0 && (r.State==Mode.Full && previous.State!=Mode.Full || previous.GaugePercent<Engine.Target && r.GaugePercent>=Engine.Target))
            Notify(r.State==Mode.Full?L.Charged:L.Format(L.ReachedPct,Engine.Target));
        if(Options.NotifyAlert && (r.State==Mode.OnACDrain && previous.State!=Mode.OnACDrain || Engine.Slow && !slow))
            Notify(Engine.Slow?L.SlowNotice:L.PlugNotice);
        UpdateTray();RefreshWindows();
        if(Options.Mini && mini==null)ShowMini();
        if(pendingPage>=0){int p=pendingPage;pendingPage=-1;Open(p);}
    }
    void Notify(string text){
        if(Reading.Now-lastAlert<60000)return;
        lastAlert=Reading.Now;tray.ShowBalloonTip(4000,"PowerFlow",text,ToolTipIcon.Info);
    }
    internal void LabNotice(LabWindow source,string text){
        if(closing||lab!=source||source.WindowState!=FormWindowState.Minimized)return;
        // Do not expose application names or readings in system notifications.
        try{tray.ShowBalloonTip(5000,"PowerFlow · "+LabText.S("title"),text,ToolTipIcon.Info);}catch{}
    }
    void UpdateTray(){
        var a=Engine.Current; string s;
        bool flow=Engine.InFlow;
        if(flow && a.Watts.HasValue)s=Math.Round(Math.Abs(a.Watts.Value),MidpointRounding.AwayFromZero).ToString("0");
        else s=flow||a.DisplayPct<0?"–":a.DisplayPct.ToString();
        string key=s+a.State.ToString()+Engine.Slow;
        if(lastIcon!=key){
            var p=new Palette(false,a.State);
            var next=Art.Glyph(s,Engine.Slow?p.Orange:p.Accent);
            tray.Icon=next;icon.Dispose();icon=next;lastIcon=key;
        }
        string status=Engine.Slow?L.Slow:Reading.Label(a.State);
        string power=a.Watts.HasValue?Math.Abs(a.Watts.Value).ToString("0.0")+" W":"—";
        string health=PanelWindow.Fmt(a.Health,"0.0","%","—");
        string first=status+"  "+a.GaugeLabel;
        string tip=first+"\n"+L.Power+"  "+power+"\n"+Engine.Forecast+"\n"+L.Health+"  "+health;
        if(tip.Length>63)tip=first+"\n"+power+" · "+L.Health+" "+health+(Engine.Minutes.HasValue?"\n"+Engine.Duration+" · "+Engine.When:"");
        if(tip.Length>63)tip=first+"\n"+power+(Engine.Minutes.HasValue?" · "+Engine.When:"");
        if(tip.Length>63)tip=first+"\n"+power;
        if(tip.Length>63)tip=a.GaugeLabel+" · "+power;
        if(tray.Text!=tip)tray.Text=tip;
    }
    void RefreshWindows(){
        if(panel!=null && panel.Visible)panel.Invalidate();
        if(mini!=null && mini.Visible)mini.Invalidate();
    }
    void BuildMenu(){
        var previous=menu;
        menu=new ContextMenuStrip();
        menu.Font=new Font(L.Face,10);menu.ShowImageMargin=false;menu.ShowCheckMargin=true;
        Func<string,Action,ToolStripMenuItem> item=(name,act)=>{
            var i=new ToolStripMenuItem(name);i.Click+=(s,e)=>Post(act);menu.Items.Add(i);return i;
        };
        item(L.ShowDetails,()=>Open(1));
        item(L.Flow,()=>Open(4));
        var floating=item(L.Floating,ToggleMini);
        item(L.ShowHistory,()=>Open(2));
        item(L.ShowWear,()=>Open(6));
        item(L.Usage,()=>Open(7));
        item(L.SleepLog+"   F8",()=>Open(8));
        item(L.TaskTitle+"   F9",()=>Open(9));
        item(LabText.S("title")+"   F10",ShowLab);
        menu.Items.Add(new ToolStripSeparator());
        var auto=item(L.StartAuto,Options.ToggleRun);
        item(L.NotifySettings,()=>Open(3));
        var language=item(L.Language+(L.Code=="en"?"":"   /   Language"),()=>{});
        for(int n=0;n<6;n++){
            int k=n;
            var entry=new ToolStripMenuItem(L.Name(k));
            entry.Click+=(s,e)=>Post(()=>SelectLanguage(k));
            language.DropDownItems.Add(entry);
        }
        var theme=item(L.Themes,()=>{});
        string[] themes={L.System,L.Light,L.Dark};
        for(int i=0;i<3;i++){int n=i;theme.DropDownItems.Add(themes[i],null,(s,e)=>{Options.Theme=n;Apply();});}
        menu.Items.Add(new ToolStripSeparator());
        item(L.Exit,Quit);
        menu.Opening+=(s,e)=>{
            for(int n=0;n<6;n++)((ToolStripMenuItem)language.DropDownItems[n]).Checked=Options.Language==L.Choice(n);
            floating.Checked=Options.Mini;auto.Checked=Options.StartUp;
            for(int i=0;i<3;i++)((ToolStripMenuItem)theme.DropDownItems[i]).Checked=Options.Theme==i;
        };
        tray.ContextMenuStrip=menu;
        if(previous!=null)previous.Dispose();
    }
    internal void SelectLanguage(int selection){
        Options.Language=L.Choice(selection);
        L.Use(Options.Language);Options.Save();
        RefreshLanguage();
    }
    void RefreshLanguage(){
        BuildMenu();
        Engine.Recalculate(Options.Target);
        UpdateTray();
        if(panel!=null)panel.LanguageChanged();
        RefreshWindows();
    }
    public void Cadence(){timer.Interval=panel!=null && panel.Visible?1500:3000;}
    public void Open(int page){if(page==10){ShowLab();return;}if(panel==null)panel=new PanelWindow(this);panel.Open(page);Poll();}
    internal void ShowLab(){
        if(panel!=null && panel.Visible)panel.Dismiss();
        if(lab==null){
            lab=new LabWindow(this);
            labRevision++;
            lab.FormClosed+=(s,e)=>{lab=null;labRevision++;lastLive=0;labReader.Reset();};
        }
        if(lab.WindowState==FormWindowState.Minimized)lab.WindowState=FormWindowState.Normal;
        lab.Show();lab.Activate();lab.BringToFront();Poll();
    }
    public void ResetActivity(){
        generation++;History.ResetAppWindow();
        if(lab!=null)lab.ResetTracking();
    }
    public void ToggleMini(){Options.Mini=!Options.Mini;Apply();}
    void ShowMini(){if(mini==null)mini=new MiniWindow(this);mini.Apply();}
    public void Apply(){
        Options.Save();Dark=Options.Dark;
        Engine.Recalculate(Options.Target);UpdateTray();
        bool retain=panel!=null && panel.Visible;
        Applying=true;
        try{if(Options.Mini||mini!=null)ShowMini();if(retain){panel.Activate();panel.BringToFront();}}
        finally{Applying=false;}
        RefreshWindows();
    }
    void Quit(){
        if(lab!=null){lab.Close();if(lab!=null)return;}
        Application.ExitThread();
    }
    void Cleanup(){
        closing=true;Sleep.Dispose();timer.Stop();timer.Dispose();
        if(lab!=null)lab.Dispose();labReader.Dispose();
        SystemEvents.PowerModeChanged-=PowerChanged;SystemEvents.UserPreferenceChanged-=PreferencesChanged;SystemEvents.DisplaySettingsChanged-=DisplayChanged;
        tray.Visible=false;tray.Dispose();menu.Dispose();icon.Dispose();
        if(panel!=null)panel.Dispose();if(mini!=null)mini.Dispose();
        History.Dispose();if(!busy)provider.Dispose();
    }
}
}
