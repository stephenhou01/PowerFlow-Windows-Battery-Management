using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Runtime.InteropServices;
using System.Reflection;
using Microsoft.Win32;
[assembly:AssemblyTitle("PowerFlow")]
[assembly:AssemblyDescription("电池端功率与充电时间监控")]
[assembly:AssemblyVersion("1.3.0.0")]
[assembly:AssemblyFileVersion("1.3.0.0")]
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
    readonly ContextMenuStrip menu=new ContextMenuStrip();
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
    public bool MenuOpen {get{return menu.Visible;}}
    [STAThread]static void Main(string[] args){
        try{SetProcessDpiAwarenessContext(new IntPtr(-4));}catch{}
        int page=args.Length==0?-1:Array.IndexOf(new[]{"--panel","--details","--history","--settings","--flow","--quit"},args[0]);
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
            }catch(Exception ex){Log(ex);MessageBox.Show("启动失败："+ex.Message,"PowerFlow");}
        }
    }
    static void Log(Exception ex){
        try{string file=Path.Combine(home,"error.log");if(!File.Exists(file)||new FileInfo(file).Length<131072)File.AppendAllText(file,DateTime.Now+"  "+ex+Environment.NewLine);}catch{}
    }
    Controller(int page){
        Text=WindowTitle;ShowInTaskbar=false;var _=Handle;
        Options=new Options(home);Dark=Options.Dark;
        History=new History(Path.Combine(home,"history.db"),Engine);
        icon=Art.Glyph(null,Color.Transparent);
        tray.Text="PowerFlow · 正在读取电池";tray.Icon=icon;
        tray.MouseClick+=(s,e)=>{
            if(e.Button!=MouseButtons.Left)return;
            if(panel!=null && panel.Visible)panel.Dismiss();
            else if(panel==null || Reading.Now-panel.HiddenAt>260)Open(0);
        };
        BuildMenu();tray.ContextMenuStrip=menu;tray.Visible=true;
        pendingPage=page;
        timer.Tick+=(s,e)=>Poll();Cadence();timer.Start();
        SystemEvents.PowerModeChanged+=PowerChanged;
        SystemEvents.UserPreferenceChanged+=PreferencesChanged;
        SystemEvents.DisplaySettingsChanged+=DisplayChanged;
        Poll();
    }
    void Post(Action action){try{if(!closing && IsHandleCreated)BeginInvoke(action);}catch(InvalidOperationException){}}
    void PowerChanged(object sender,PowerModeChangedEventArgs e){
        Post(()=>{if(e.Mode==PowerModes.Suspend){History.Flush();reset=true;}else{if(e.Mode==PowerModes.Resume)reset=true;Poll();}});
    }
    void DisplayChanged(object sender,EventArgs e){Post(()=>{if(panel!=null)panel.Dismiss();if(mini!=null){mini.Hide();mini.Apply();}});}
    void PreferencesChanged(object sender,UserPreferenceChangedEventArgs e){Post(()=>{Dark=Options.Dark;RefreshWindows();});}
    protected override void WndProc(ref Message m){
        if(m.Msg==Command){int page=m.WParam.ToInt32();if(page==5)Quit();else if(page>=0 && page<=4)Open(page);return;}
        if(m.Msg==0x11 && History!=null)History.Flush();
        base.WndProc(ref m);
    }
    void Poll(){
        if(busy || closing)return;
        busy=true;
        ThreadPool.QueueUserWorkItem(delegate{
            Reading sample;
            try{sample=provider.Read();}catch(Exception ex){Log(ex);sample=new Reading{Time=Reading.Now};}
            Post(()=>{busy=false;if(!closing)UpdateReading(sample);});
        });
    }
    void UpdateReading(Reading r){
        var previous=Engine.Current;bool slow=Engine.Slow;
        Engine.Add(r,Options.Target,reset);reset=false;
        if(Engine.NewSession && previous.Time>0){
            History.Flush();
            if(r.State==Mode.Charge){History.Learn(Engine);Engine.Recalculate(Options.Target);}
            if(panel!=null && panel.Visible && panel.Page==2)panel.Go(2);
        }
        History.Record(Engine);
        if(Options.NotifyFull && previous.Time>0 && (r.State==Mode.Full && previous.State!=Mode.Full || previous.GaugePercent<Engine.Target && r.GaugePercent>=Engine.Target))
            Notify(r.State==Mode.Full?"电池已充满":"电量已达到 "+Engine.Target+"%");
        if(Options.NotifyAlert && (r.State==Mode.OnACDrain && previous.State!=Mode.OnACDrain || Engine.Slow && !slow))
            Notify(Engine.Slow?"充电速度持续下降，请检查供电和负载。":"已插电，电池仍在放电。");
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
        string tip=(Engine.Slow?"充电变慢":Reading.Label(a.State))+"  "+a.GaugeLabel
            + "\n电池功率  "+(a.Watts.HasValue?Math.Abs(a.Watts.Value).ToString("0.0")+" W":"暂不可用")
            +"\n"+Engine.Forecast+"\n健康度  "+PanelWindow.Fmt(a.Health,"0.0","%","暂不可用");
        if(tip.Length>63)tip=tip.Replace("   ·   "," · ").Replace("  "," ");
        if(tip.Length>63)tip=tip.Split('\n')[0]+"\n"+tip.Split('\n')[1]+"\n"+Engine.Forecast;
        if(tray.Text!=tip)tray.Text=tip;
    }
    void RefreshWindows(){
        if(panel!=null && panel.Visible)panel.Invalidate();
        if(mini!=null && mini.Visible)mini.Invalidate();
    }
    void BuildMenu(){
        menu.Font=new Font("Microsoft YaHei UI",10);menu.ShowImageMargin=false;menu.ShowCheckMargin=true;
        Func<string,Action,ToolStripMenuItem> item=(name,act)=>{
            var i=new ToolStripMenuItem(name);i.Click+=(s,e)=>Post(act);menu.Items.Add(i);return i;
        };
        item("查看详细信息",()=>Open(1));
        item("功率流向",()=>Open(4));
        var floating=item("显示迷你悬浮窗",ToggleMini);
        item("打开充电历史",()=>Open(2));
        menu.Items.Add(new ToolStripSeparator());
        var auto=item("开机自动启动",Options.ToggleRun);
        item("通知设置",()=>Open(3));
        var theme=item("主题设置",()=>{});
        string[] themes={"跟随系统","浅色","深色"};
        for(int i=0;i<3;i++){int n=i;theme.DropDownItems.Add(themes[i],null,(s,e)=>{Options.Theme=n;Apply();});}
        menu.Items.Add(new ToolStripSeparator());
        item("退出 PowerFlow",Quit);
        menu.Opening+=(s,e)=>{
            floating.Checked=Options.Mini;auto.Checked=Options.StartUp;
            for(int i=0;i<3;i++)((ToolStripMenuItem)theme.DropDownItems[i]).Checked=Options.Theme==i;
        };
    }
    public void Cadence(){timer.Interval=panel!=null && panel.Visible?1500:3000;}
    public void Open(int page){if(panel==null)panel=new PanelWindow(this);panel.Open(page);Poll();}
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
