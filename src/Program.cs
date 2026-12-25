using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Runtime.InteropServices;
using System.Reflection;
using Microsoft.Win32;
[assembly:AssemblyTitle("PowerFlow")]
[assembly:AssemblyDescription("Battery power, charging and health monitor")]
[assembly:AssemblyVersion("1.5.0.0")]
[assembly:AssemblyFileVersion("1.5.0.0")]
namespace PowerFlow {
internal sealed class Controller:Form {
    const string WindowTitle="PowerFlow.Controller.8E522CB9";
    const int Command=0x8012;
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string title);
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
    [DllImport("user32.dll")]static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr hwnd,out int pid);
    [DllImport("user32.dll")]static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    static string home;
    internal readonly Options Options;
    internal readonly History History;
    internal readonly Engine Engine=new Engine();
    readonly NotifyIcon tray=new NotifyIcon();
    ContextMenuStrip menu;
    readonly ActivityReader activity=new ActivityReader();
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
    [STAThread]static void Main(string[] args){
        try{SetProcessDpiAwarenessContext(new IntPtr(-4));}catch{}
        int page=args.Length==0?-1:Array.IndexOf(new[]{"--panel","--details","--history","--settings","--flow","--quit","--health","--apps"},args[0]);
        bool first;
        using(var mutex=new Mutex(true,@"Local\PowerFlow.8E522CB9",out first)){
            if(!first){
                IntPtr h=IntPtr.Zero;
                for(int i=0;i<30 && h==IntPtr.Zero;i++){h=FindWindow(null,WindowTitle);if(h==IntPtr.Zero)Thread.Sleep(40);}
                if(h!=IntPtr.Zero){int pid;GetWindowThreadProcessId(h,out pid);AllowSetForegroundWindow(pid);PostMessage(h,Command,new IntPtr(Math.Max(0,page)),IntPtr.Zero);}
                return;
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
        History=new History(Path.Combine(home,"history.db"),Engine);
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
        Post(()=>{if(e.Mode==PowerModes.Suspend){History.Flush();generation++;reset=true;}else{if(e.Mode==PowerModes.Resume){reset=true;generation++;}Poll();}});
    }
    void DisplayChanged(object sender,EventArgs e){Post(()=>{if(panel!=null)panel.Dismiss();if(mini!=null){mini.Hide();mini.Apply();}});}
    void PreferencesChanged(object sender,UserPreferenceChangedEventArgs e){Post(()=>{
            if(Options.Language=="auto" && L.Use("auto"))RefreshLanguage();
            Dark=Options.Dark;RefreshWindows();
        });}
    protected override void WndProc(ref Message m){
        if(m.Msg==Command){int page=m.WParam.ToInt32();if(page==5)Quit();else if(page>=0 && page<=7)Open(page);return;}
        if(m.Msg==0x11 && History!=null)History.Flush();
        base.WndProc(ref m);
    }
    void Poll(){
        if(busy || closing)return;
        busy=true;
        int epoch=generation;bool track=Options.TrackApps && History.StatsReady;
        ThreadPool.QueueUserWorkItem(delegate{
            Reading sample;
            try{sample=provider.Read();}catch(Exception ex){Log(ex);sample=new Reading{Time=Reading.Now};}
            Activity use=null;
            try{use=activity.Read(sample,track,epoch);}catch{}
            Post(()=>{busy=false;if(!closing && epoch==generation)UpdateReading(sample,use);});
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
    public void Open(int page){if(panel==null)panel=new PanelWindow(this);panel.Open(page);Poll();}
    public void ResetActivity(){
        generation++;History.ResetAppWindow();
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
    void Quit(){Application.ExitThread();}
    void Cleanup(){
        closing=true;timer.Stop();timer.Dispose();
        SystemEvents.PowerModeChanged-=PowerChanged;SystemEvents.UserPreferenceChanged-=PreferencesChanged;SystemEvents.DisplaySettingsChanged-=DisplayChanged;
        tray.Visible=false;tray.Dispose();menu.Dispose();icon.Dispose();
        if(panel!=null)panel.Dispose();if(mini!=null)mini.Dispose();
        History.Dispose();if(!busy)provider.Dispose();
    }
}
}
