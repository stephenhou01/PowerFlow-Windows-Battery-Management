using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
namespace PowerFlow {
internal abstract class Surface:Form {
    [DllImport("user32.dll")]static extern uint GetDpiForWindow(IntPtr hwnd);
    [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int attr,ref int value,int size);
    [DllImport("dwmapi.dll")]static extern int DwmExtendFrameIntoClientArea(IntPtr h,ref Margins m);
    struct Margins {public int Left,Right,Top,Bottom;}
    protected readonly Controller Host;
    protected Engine E {get{return Host.Engine;}}
    protected float ScaleUI=1;
    int logicalW,logicalH;
    protected Surface(Controller host,int width,int height){
        Host=host;logicalW=width;logicalH=height;
        Text="PowerFlow";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;
        StartPosition=FormStartPosition.Manual; AutoScaleMode=AutoScaleMode.None;
        TopMost=true;DoubleBuffered=true;KeyPreview=true;
        SetStyle(ControlStyles.ResizeRedraw|ControlStyles.AllPaintingInWmPaint|ControlStyles.Opaque,true);
    }
    protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ExStyle|=0x80;cp.ClassStyle|=0x20000;return cp;}}
    protected void LayoutAt(Point pos){
        Location=pos;
        float dpi=1;
        try{dpi=(float)GetDpiForWindow(Handle)/96;}catch{using(var g=CreateGraphics())dpi=g.DpiX/96;}
        Fit(dpi,Screen.FromPoint(pos).WorkingArea);
    }
    void Fit(float dpi,Rectangle area){
        ScaleUI=Math.Min(Math.Max(.75f,dpi),Math.Min((area.Height-12f)/logicalH,(area.Width-12f)/logicalW));
        ClientSize=new Size((int)Math.Round(logicalW*ScaleUI),(int)Math.Round(logicalH*ScaleUI));
        int corner=2;
        bool rounded=false;
        try{rounded=DwmSetWindowAttribute(Handle,33,ref corner,4)==0;}catch{}
        if(!rounded)using(var path=Art.Box(0,0,Width,Height,ScaleUI*(logicalH>100?19:14)))Region=new Region(path);
    }
    protected void Material(){
        if(SystemInformation.TerminalServerSession || SystemInformation.HighContrast)return;
        try{
            int dark=Host.Dark?1:0,style=2;
            DwmSetWindowAttribute(Handle,20,ref dark,4);
            if(DwmSetWindowAttribute(Handle,38,ref style,4)==0){
                var margins=new Margins{Left=1,Right=1,Top=1,Bottom=1};
                DwmExtendFrameIntoClientArea(Handle,ref margins);
            }
        }catch{}
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x02E0 && logicalH>0){
            var r=(Rectangle)Marshal.PtrToStructure(m.LParam,typeof(Rectangle));
            Fit(((int)m.WParam&0xffff)/96f,Screen.FromPoint(r.Location).WorkingArea);
            Location=r.Location;return;
        }
        base.WndProc(ref m);
    }
}
internal sealed partial class PanelWindow:Surface {
    internal int Page;
    readonly List<KeyValuePair<RectangleF,Action>> zones=new List<KeyValuePair<RectangleF,Action>>();
    PointF mouse=new PointF(-1,-1);
    readonly Timer animation=new Timer{Interval=20};
    readonly Stopwatch elapsed=new Stopwatch();
    float Reveal=1;
    int focus=-1;
    internal long HiddenAt;
    internal PanelWindow(Controller host):base(host,372,662){
        animation.Tick+=(s,e)=>{Reveal=1-(float)Math.Pow(1-Math.Min(1,elapsed.Elapsed.TotalMilliseconds/340),3);
            Invalidate();if(Reveal>=1)animation.Stop();};
        Deactivate+=(s,e)=>{if(!Host.Applying && !Host.MenuOpen && Visible)Dismiss();};
        FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Dismiss();}};
    }
    protected override void Dispose(bool disposing){if(disposing)animation.Dispose();base.Dispose(disposing);}
    internal void Dismiss(){StopDrag();confirmUntil=0;animation.Stop();Hide();HiddenAt=Reading.Now;Host.Cadence();BufferedGraphicsManager.Current.Invalidate();}
    internal void Open(int page){
        Rectangle area=Screen.FromPoint(Cursor.Position).WorkingArea;
        if(!Visible || !area.Contains(Location))LayoutAt(new Point(area.Left+10,area.Top+10));
        var gap=(int)(12*ScaleUI);
        Location=new Point(area.Right-Width-gap,Math.Max(area.Top,area.Bottom-Height-gap));
        Material();Go(page);Reveal=1;
        Show();Activate();BringToFront();Host.Cadence();
        if(page==0 && SystemInformation.IsMenuAnimationEnabled){Reveal=.2f;elapsed.Restart();animation.Start();}
    }
    internal void Go(int page){
        StopDrag();Page=page;focus=-1;FlowVisibility();
        taskDetail=null;
        ResetView();
        if(page==8){sleepSub=0;sleepOffset=0;spanDetail=null;sessionDetail=null;Host.Sleep.Force();Host.Sleep.Reload();}
        if(page==2){historyPage=0;Reload();}
        Invalidate();
    }
    protected override void OnKeyDown(KeyEventArgs e){
        if(KeyForTrial(e.KeyCode)){e.Handled=true;return;}
        if(e.KeyCode==Keys.Escape || e.KeyCode==Keys.Back){if(Page==0)Dismiss();else if(Page==9&&taskDetail!=null)Go(9);else Go(0);}
        if(e.KeyCode>=Keys.F1 && e.KeyCode<=Keys.F5)Go((int)e.KeyCode-(int)Keys.F1);
        if(e.KeyCode==Keys.F6 || e.KeyCode==Keys.F7)Go(e.KeyCode==Keys.F6?6:7);
        if(e.KeyCode==Keys.F8)Go(8);
        if(e.KeyCode==Keys.F9)Go(9);
        if(e.KeyCode==Keys.F10){Host.ShowLab();e.Handled=true;e.SuppressKeyPress=true;return;}
        if(e.KeyCode==Keys.Enter && focus>=0 && focus<zones.Count)zones[focus].Value();
        if(e.KeyCode==Keys.Tab && zones.Count>0){focus=(focus+(e.Shift?-1:1)+zones.Count)%zones.Count;Invalidate();}
        base.OnKeyDown(e);
    }
    protected override bool IsInputKey(Keys key){var k=key&Keys.KeyCode;return k==Keys.Tab || (Page==0 && (k==Keys.Left || k==Keys.Right || k==Keys.Home || k==Keys.End)) || base.IsInputKey(key);}
    protected override void OnMouseMove(MouseEventArgs e){
        var prior=mouse;
        mouse=new PointF(e.X/ScaleUI,e.Y/ScaleUI);
        if(sliding){DragTo(mouse.X);return;}
        if(focus<0 && !(Page==6 && (mouse.Y>265 && mouse.Y<400 || prior.Y>265 && prior.Y<400)) && !(Page==0 && (mouse.Y>=403 && mouse.Y<=451 || prior.Y>=403 && prior.Y<=451)) && !zones.Exists(z=>z.Key.Contains(prior)!=z.Key.Contains(mouse)))return;
        Cursor=Page==0 && OnRail(mouse)?Cursors.SizeWE:zones.Exists(z=>z.Key.Contains(mouse))?Cursors.Hand:Cursors.Default;
        focus=-1;Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e){mouse=new PointF(-1,-1);Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){
        if(e.Button!=MouseButtons.Left)return;
        var pt=new PointF(e.X/ScaleUI,e.Y/ScaleUI);
        if(sliding){DragTo(pt.X);StopDrag();return;}
        foreach(var z in zones)if(z.Key.Contains(pt)){z.Value();Invalidate();break;}
    }
    bool Zone(float x,float y,float w,float h,Action act){
        var r=new RectangleF(x,y,w,h);
        zones.Add(new KeyValuePair<RectangleF,Action>(r,act));return r.Contains(mouse);
    }
    void Button(Canvas c,string icon,int x,int y,int w,int h,Action act,bool active=false){
        if(Zone(x,y,w,h,act)||active)c.Rect(x,y,w,h,9,active?c.P.Tint:c.P.Chip);
        c.Icon(icon,x+(w-20)/2f,y+(h-20)/2f,20,active?c.P.Green:c.P.Muted);
    }
    void Segments(Canvas c,float x,float y,float w,float h,string[] names,int selected,Action<int> action,float size=12){
        var p=c.P;
        c.Rect(x,y,w,h,8,p.Chip);
        float sw=(w-4)/names.Length;
        for(int i=0;i<names.Length;i++){
            int idx=i;float left=x+2+i*sw;
            bool hot=Zone(left,y,sw,h,()=>action(idx));
            if(i==selected){c.Rect(left,y+2,sw,h-4,6,p.Dark?Palette.Mix(p.Card,p.Green,.17f):p.Card);}
            c.Text(names[i],left,y-.5f,sw,h,size,selected==i?p.Green:hot?p.Ink:p.Muted,i==selected,1);
        }
    }
    protected override void OnPaint(PaintEventArgs e){
        zones.Clear();
        var g=e.Graphics;
        var p=new Palette(Host.Dark,E.Current.State);
        var c=new Canvas(g,p,ScaleUI);
        g.Clear(p.Back);
        using(var grad=new LinearGradientBrush(new PointF(0,0),new PointF(0,221),p.Tint,p.Back)){
            grad.WrapMode=WrapMode.TileFlipXY;
            g.FillRectangle(grad,0,0,372,220);
        }
        if(Page==0)Home(c);
        else{
            Button(c,"back",14,13,34,34,()=>Go(Page==9&&taskDetail!=null?9:0));
            c.Text(new[]{"",L.Details,L.History,L.Settings,L.Flow,"",L.Insights,L.Insights,L.SleepLog,L.TaskTitle}[Page],53,12,215,35,17,p.Ink,true);
            if(Page!=3)Button(c,"gear",316,13,34,34,()=>Go(3));
            if(Page==1)Details(c);else if(Page==2)HistoryPage(c);else if(Page==3)Preferences(c);else if(Page==4)FlowPage(c);else ObservePage(c);
        }
        Footer(c);
        if(focus>=0 && focus<zones.Count){
            var f=zones[focus].Key;
            using(var h=Art.Box(f.X,f.Y,f.Width,f.Height,7))using(var pen=new Pen(p.Green,1.2f))g.DrawPath(pen,h);
        }
        using(var h=Art.Box(.6f,.6f,370.8f,660.8f,18))using(var pen=new Pen(Color.FromArgb(p.Dark?64:32,p.Muted),1))g.DrawPath(pen,h);
    }
}
}
