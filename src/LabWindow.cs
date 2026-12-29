using System;
using System.Drawing;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace PowerFlow {
// Independent from the dismissible tray panel. The controller owns the only
// sampler, and all Form and SQLite operations stay on the UI thread.
internal sealed partial class LabWindow:Form {
    const int W=860,H=624;
    readonly Controller host;
    readonly Palette p;
    readonly List<LabSnapshot> window=new List<LabSnapshot>();
    internal LabTotals Totals=new LabTotals();
    internal readonly EnergyTrial Trial=new EnergyTrial();
    internal LabSnapshot Current;
    internal Reading Last;
    internal bool Blocked,Unsaved;
    int page;
    readonly List<Control>[] views={new List<Control>(),new List<Control>(),new List<Control>()};
    readonly Button[] nav=new Button[3];
    internal readonly ComboBox AppBox=new ComboBox(),LengthBox=new ComboBox();
    internal readonly CheckBox MinimizeTest=new CheckBox();
    internal LiveRanking LiveGrid;
    internal DataGridView ProfileGrid,RoundGrid;
    internal Button StartTest,StopTest,LaunchTest,RepeatTest,RemoveTest;
    internal List<EnergyPair> Saved;
    bool filling;
    internal float ScaleLab;
    readonly Font normal;
    internal bool NeedsCounters{get{return Trial.Active || (WindowState!=FormWindowState.Minimized && page!=2);}}
    internal bool ShowingLive{get{return page==0 && !Trial.Active && WindowState!=FormWindowState.Minimized;}}
    static string T(string key){return LabText.S(key);}
    static string SignedLab(double n){return n.ToString("+0.00;-0.00;0.00");}
    static string MinutesLab(double? n){return n.HasValue?n.Value.ToString("+0;-0;0")+" "+T("mins"):"—";}
    internal string SelectedApp{get{return AppBox.SelectedItem as string;}}
    internal int Duration{get{return new[]{180,300,600,900}[Math.Max(0,LengthBox.SelectedIndex)];}}
    bool Present(string name){return Current!=null && name!=null && Current.Cpu.Names.Contains(name);}
    int Px(int logical){return (int)Math.Round(logical*ScaleLab);}
    internal LabWindow(Controller owner){
        host=owner;p=new Palette(owner.Dark,Mode.Drain);
        SuspendLayout();
        Text="PowerFlow  ·  "+T("title");
        FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.Manual;
        BackColor=p.Back;ForeColor=p.Ink;DoubleBuffered=true;KeyPreview=true;
        var area=Screen.FromPoint(Cursor.Position).WorkingArea;
        Location=area.Location;
        float dpi=1;using(var g=CreateGraphics())dpi=g.DpiX/96;
        int frameW=Width-ClientSize.Width,frameH=Height-ClientSize.Height;
        ScaleLab=Math.Max(.5f,Math.Min(dpi,Math.Min((area.Width-frameW-16f)/W,(area.Height-frameH-16f)/H)));
        ClientSize=new Size(Px(W),Px(H));
        normal=new Font(L.Face,13*ScaleLab,FontStyle.Regular,GraphicsUnit.Pixel);
        Font=normal;
        try{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);}catch{}
        for(int i=0;i<3;i++){
            int j=i;
            nav[i]=ActionButton(-1,T(new[]{"live","compare","library"}[i]),405+145*i,20,137,36,()=>View(j));
        }
        LiveGrid=new LiveRanking(p,ScaleLab);
        Add(0,LiveGrid,294,218,542,319);
        LaunchTest=ActionButton(0,T("test"),645,548,191,35,TestSelected);
        LiveGrid.SelectedIndexChanged+=(s,e)=>{if(!filling)UpdateButtons();};
        LiveGrid.MouseDoubleClick+=(s,e)=>{if(LiveGrid.IndexFromPoint(e.Location)>=0)TestSelected();};
        LiveGrid.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;TestSelected();}};
        Combo(AppBox,26,111,364);
        Combo(LengthBox,410,111,158);
        foreach(int n in new[]{3,5,10,15})LengthBox.Items.Add(n+" "+T("mins"));
        LengthBox.SelectedIndex=1;
        AppBox.SelectedIndexChanged+=(s,e)=>ChoiceChanged();
        LengthBox.SelectedIndexChanged+=(s,e)=>ChoiceChanged();
        MinimizeTest.Checked=true;MinimizeTest.Text=T("minimize");MinimizeTest.ForeColor=p.Muted;
        Add(1,MinimizeTest,584,75,250,26);
        StartTest=ActionButton(1,T("start"),584,102,250,42,Advance);
        StopTest=ActionButton(1,T("end"),658,185,159,34,()=>{Trial.Cancel("cancelled");RefreshLab();});
        ProfileGrid=Grid(2,24,83,812,190,new[]{"app","time","rounds","median","range","quality"},new[]{173,94,65,118,159,171});
        RoundGrid=Grid(2,24,323,812,163,new[]{"date","order","on","off","impact","%","runtime"},new[]{159,85,92,92,102,87,145});
        ProfileGrid.SelectionChanged+=(s,e)=>{if(!filling)LoadRounds();};
        RoundGrid.SelectionChanged+=(s,e)=>{if(!filling){UpdateButtons();Invalidate();}};
        RepeatTest=ActionButton(2,T("again"),475,537,177,34,Repeat);
        RemoveTest=ActionButton(2,T("delete"),666,537,169,34,Remove);
        View(0);
        ResumeLayout(false);
        Location=new Point(area.Left+Math.Max(0,(area.Width-Width)/2),area.Top+Math.Max(0,(area.Height-Height)/2));
    }
    protected override void Dispose(bool disposing){
        base.Dispose(disposing);
        if(disposing&&normal!=null)normal.Dispose();
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
        if(e.CloseReason==CloseReason.UserClosing && (Trial.Active||Unsaved) &&
            MessageBox.Show(this,T("leave"),"PowerFlow",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)e.Cancel=true;
        base.OnFormClosing(e);
    }
    protected override void OnKeyDown(KeyEventArgs e){
        if(e.KeyCode==Keys.Escape&&!AppBox.DroppedDown&&!LengthBox.DroppedDown){e.Handled=true;Close();return;}
        base.OnKeyDown(e);
    }
    void Add(int tab,Control control,int x,int y,int w,int h){
        control.SetBounds(Px(x),Px(y),Px(w),Px(h));
        if(tab>=0)views[tab].Add(control);
        Controls.Add(control);
    }
    void Combo(ComboBox box,int x,int y,int w){
        box.DropDownStyle=ComboBoxStyle.DropDownList;box.FlatStyle=FlatStyle.Flat;
        box.BackColor=p.Card;box.ForeColor=p.Ink;box.IntegralHeight=false;
        box.DropDownHeight=Px(265);box.AccessibleName=box==AppBox?T("app"):T("time");
        Add(1,box,x,y,w,32);
    }
    Button ActionButton(int tab,string label,int x,int y,int w,int h,Action action){
        var b=new Button{Text=label,FlatStyle=FlatStyle.Flat,UseVisualStyleBackColor=false,BackColor=p.Chip,ForeColor=p.Ink,Cursor=Cursors.Hand};
        b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=Palette.Mix(p.Green,p.Card,.18f);
        b.Click+=(s,e)=>action();Add(tab,b,x,y,w,h);return b;
    }
    void Accent(Button b,bool active){
        if(b.Tag is bool && (bool)b.Tag==active)return;
        b.Tag=active;
        b.BackColor=active?p.Green:p.Chip;b.ForeColor=active?(p.Dark?p.Back:Color.White):p.Ink;
        b.FlatAppearance.MouseOverBackColor=active?Palette.Mix(p.Green,p.Ink,.10f):p.Tint;
    }
    sealed class BufferedGrid:DataGridView {
        internal BufferedGrid(){DoubleBuffered=true;}
    }
    DataGridView Grid(int tab,int x,int y,int w,int h,string[] keys,int[] weights){
        var grid=new BufferedGrid{ReadOnly=true,MultiSelect=false,AllowUserToAddRows=false,
            AllowUserToDeleteRows=false,AllowUserToResizeRows=false,AllowUserToResizeColumns=false,
            AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,RowHeadersVisible=false,
            ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight=Px(36),SelectionMode=DataGridViewSelectionMode.FullRowSelect,
            BackgroundColor=p.Card,BorderStyle=BorderStyle.None,GridColor=p.Line,CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal,
            ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None,EnableHeadersVisualStyles=false,ScrollBars=ScrollBars.Vertical,
            AccessibleName=T(tab==0?"live":keys[0]=="app"?"library":"detail")};
        grid.RowTemplate.Height=Px(tab==0?35:31);
        grid.ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle{Font=normal,ForeColor=p.Muted,BackColor=p.Chip,
            SelectionForeColor=p.Muted,SelectionBackColor=p.Chip,Alignment=DataGridViewContentAlignment.MiddleCenter,WrapMode=DataGridViewTriState.False};
        grid.DefaultCellStyle=new DataGridViewCellStyle{Font=normal,ForeColor=p.Ink,BackColor=p.Card,SelectionBackColor=p.Tint,
            SelectionForeColor=p.Ink,Alignment=DataGridViewContentAlignment.MiddleCenter,Padding=new Padding(Px(4),0,Px(4),0)};
        for(int i=0;i<keys.Length;i++){
            var name=keys[i];
            var col=new DataGridViewTextBoxColumn{HeaderText=name=="%"||name=="GPU"?name:T(name),FillWeight=weights[i],SortMode=DataGridViewColumnSortMode.NotSortable};
            if(i==0){col.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleLeft;col.HeaderCell.Style.Alignment=DataGridViewContentAlignment.MiddleLeft;}
            grid.Columns.Add(col);
        }
        Add(tab,grid,x,y,w,h);return grid;
    }
    internal void View(int index){
        if(page==0 && index!=0){window.Clear();Totals=new LabTotals();}
        page=index;
        for(int i=0;i<3;i++){
            foreach(var control in views[i])control.Visible=i==page;
            Accent(nav[i],i==page);
        }
        if(page==2)LoadProfiles(null,0);
        if(page==0)FillLive();
        if(page==1)FillNames(SelectedApp);
        RefreshLab();
    }
    internal void Interrupt(){
        if(Trial.Active)host.LabNotice(this,T("discard"));
        Trial.Cancel("gap");window.Clear();Totals=new LabTotals();Current=null;Blocked=true;
        if(page==0)FillLive();
        RefreshLab();
    }
    internal void ResetTracking(){
        Interrupt();AppBox.Items.Clear();RefreshLab();
    }
    internal void Receive(Reading reading,LabSnapshot snapshot,bool gap){
        Last=reading;
        if(gap||!host.Options.TrackApps||snapshot==null){
            if(Trial.Active||Current!=null||!Blocked)Interrupt();
            return;
        }
        Blocked=false;Current=snapshot;
        if(ShowingLive && !snapshot.NamesOnly){
            if(window.Count>0 && (snapshot.Time<=window.Last().Time || snapshot.Time-window.Last().Time>15000))window.Clear();
            window.Add(snapshot);
            while(window.Count>1 && snapshot.Time-window[0].Time>60000)window.RemoveAt(0);
            Totals=LabTotals.From(window);
        }else if(window.Count!=0){
            window.Clear();Totals=new LabTotals();
        }
        if(Trial.Active){
            var before=Trial.Step;
            Trial.Tick(Last,Present(Trial.Pair.App));
            if(Trial.Step==TrialStep.Complete)SaveResult();
            if(Trial.Step!=before){
                if(Trial.Step==TrialStep.Change)host.LabNotice(this,T("switch"));
                if(Trial.Step==TrialStep.Complete)host.LabNotice(this,Unsaved?L.NotSaved:T("finished"));
                if(Trial.Step==TrialStep.Interrupted)host.LabNotice(this,T("discard"));
            }
        }
        if(page==0 && (ShowingLive || LiveGrid.Items.Count>0))FillLive();
        if(page==1&&!Trial.Active&&!AppBox.DroppedDown)FillNames(SelectedApp);
        RefreshLab();
    }
    internal void RefreshLab(){
        var title="PowerFlow  ·  "+T("title")+(Trial.Active?"  ·  "+(Trial.Step==TrialStep.Change?T("next"):Clock(Trial.Left)):"");
        if(Text!=title)Text=title;
        UpdateButtons();Invalidate();
    }
    void FillNames(string preferred){
        if(Trial.Active||Unsaved)return;
        var candidates=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if(Current!=null)foreach(string n in Current.Cpu.Names)if(CanTest(n))candidates.Add(n);
        if(CanTest(preferred)&&host.Options.TrackApps)candidates.Add(preferred);
        var names=candidates.OrderBy(n=>n,StringComparer.CurrentCultureIgnoreCase).ToArray();
        filling=true;
        if(!names.SequenceEqual(AppBox.Items.Cast<string>())){
            AppBox.BeginUpdate();
            AppBox.Items.Clear();AppBox.Items.AddRange(names);
            AppBox.EndUpdate();
        }
        if(preferred!=null && SelectedApp!=preferred)AppBox.SelectedItem=preferred;
        if(AppBox.SelectedIndex<0&&names.Length>0){
            var first=Totals.Ranked.FirstOrDefault(j=>candidates.Contains(j.Name));
            if(first!=null)AppBox.SelectedItem=first.Name;
        }
        filling=false;
    }
    static bool CanTest(string n){
        if(string.IsNullOrEmpty(n)||!n.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))return false;
        return !new[]{"powerflow.exe","dwm.exe","csrss.exe","winlogon.exe","explorer.exe","sihost.exe","fontdrvhost.exe","svchost.exe","ctfmon.exe","taskhostw.exe","lsass.exe","services.exe","smss.exe"}.Contains(n,StringComparer.OrdinalIgnoreCase);
    }
    static object Row(DataGridView grid){return grid.CurrentRow==null?null:grid.CurrentRow.Tag;}
    void UpdateButtons(){
        if(StartTest==null || RepeatTest==null)return;
        AppBox.Enabled=LengthBox.Enabled=!Trial.Active&&!Unsaved&&host.Options.TrackApps;
        MinimizeTest.Enabled=!Trial.Measuring;
        StopTest.Visible=page==1&&Trial.Active;
        StartTest.Text=T(Unsaved?"retry":Trial.Second&&Trial.Active?"next":"start");
        StartTest.Enabled=Unsaved || (host.Options.TrackApps && !Blocked && Current!=null && EnergyTrial.Valid(Last)
            && Reading.Now-Last.Time<10000 && !Trial.Measuring && SelectedApp!=null
            && (Trial.Step!=TrialStep.Change||Present(Trial.Pair.App)==Trial.RequireOn));
        LaunchTest.Enabled=CanTest(LiveGrid.SelectedName)&&!Trial.Active&&!Unsaved;
        RepeatTest.Enabled=Row(ProfileGrid)!=null&&!Trial.Active&&!Unsaved&&host.Options.TrackApps;
        RemoveTest.Enabled=Row(RoundGrid)!=null;
        foreach(var b in new[]{StartTest,LaunchTest,RepeatTest})Accent(b,b.Enabled);
    }
    void ChoiceChanged(){
        if(filling)return;
        if(!Trial.Active&&!Unsaved)Trial.Reset();
        UpdateButtons();Invalidate();
    }
    void TestSelected(){
        string name=LiveGrid.SelectedName;
        if(!CanTest(name)||Trial.Active||Unsaved)return;
        Trial.Reset();View(1);FillNames(name);RefreshLab();
    }
    void Advance(){
        bool began=false;
        if(Unsaved)SaveResult();
        else if(!StartTest.Enabled||Last==null||Reading.Now-Last.Time>=10000)return;
        else if(Trial.Step==TrialStep.Change)began=Trial.Resume(Present(Trial.Pair.App),Last);
        else if(!Trial.Active && CanTest(SelectedApp))began=Trial.Start(SelectedApp,Duration,Present(SelectedApp),Last);
        RefreshLab();
        if(began&&MinimizeTest.Checked)WindowState=FormWindowState.Minimized;
    }
    void SaveResult(){
        Unsaved=!host.History.SavePair(Trial.Pair);
        if(page==2&&!Unsaved)LoadProfiles(Trial.Pair.App,Trial.Pair.Seconds);
    }
    void FillLive(){
        filling=true;
        try{LiveGrid.SetRows(Totals);}finally{filling=false;}
    }
    void LoadProfiles(string app,int seconds){
        Saved=host.History.ReadPairs();
        filling=true;ProfileGrid.Rows.Clear();
        if(Saved!=null)foreach(var g in Saved.GroupBy(x=>new{x.App,x.Seconds})){
            var v=new EnergyProfile(g);
            int i=ProfileGrid.Rows.Add(g.Key.App,g.Key.Seconds/60+" "+T("mins"),v.Rows.Count,SignedLab(v.Delta)+" W",
                v.Low.ToString("0.00")+" … "+v.High.ToString("0.00")+" W",T(v.Status));
            ProfileGrid.Rows[i].Tag=v;
            if(g.Key.App==app&&g.Key.Seconds==seconds)ProfileGrid.CurrentCell=ProfileGrid.Rows[i].Cells[0];
        }
        filling=false;LoadRounds();
    }
    void LoadRounds(){
        var v=Row(ProfileGrid) as EnergyProfile;
        filling=true;RoundGrid.Rows.Clear();
        if(v!=null)foreach(var r in v.Rows){
            int i=RoundGrid.Rows.Add(Reading.Local(r.Time).ToString("yyyy-MM-dd HH:mm"),T(r.OnFirst?"on":"off"),
                r.On.ToString("0.00")+" W",r.Off.ToString("0.00")+" W",SignedLab(r.Delta)+" W",
                SignedLab(r.Percent)+"%",MinutesLab(r.Minutes));
            RoundGrid.Rows[i].Tag=r;
        }
        filling=false;UpdateButtons();Invalidate();
    }
    void Repeat(){
        var v=Row(ProfileGrid) as EnergyProfile;
        if(v==null||Trial.Active||Unsaved)return;
        var r=v.Rows[0];Trial.Reset();View(1);FillNames(r.App);
        LengthBox.SelectedIndex=Math.Max(0,Array.IndexOf(new[]{180,300,600,900},r.Seconds));RefreshLab();
    }
    void Remove(){
        var r=Row(RoundGrid) as EnergyPair;
        if(r==null||MessageBox.Show(this,T("confirm"),"PowerFlow",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        if(!host.History.RemovePair(r.Id))MessageBox.Show(this,L.NotSaved);
        LoadProfiles(r.App,r.Seconds);
    }
}
}
