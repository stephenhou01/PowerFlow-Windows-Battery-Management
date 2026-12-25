using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
namespace PowerFlow {
internal sealed class MiniWindow:Surface {
    [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr hwnd,int index);
    [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr hwnd,int index,int value);
    readonly Timer hide=new Timer{Interval=500};
    Point drag;
    bool dragging,ghost;
    long away;
    protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ExStyle|=0x08000000;return cp;}}
    protected override bool ShowWithoutActivation {get{return true;}}
    public MiniWindow(Controller host):base(host,259,40){
        Text="PowerFlow Mini";
        hide.Tick+=(s,e)=>{
            if(Bounds.Contains(Cursor.Position) || dragging){
                away=Reading.Now;
                if(ghost){Opacity=Host.Options.Alpha/100.0;ghost=false;}
            }else if(!ghost && Reading.Now-away>=4000){Opacity=.01;ghost=true;}
        };
    }
    protected override void Dispose(bool disposing){if(disposing)hide.Dispose();base.Dispose(disposing);}
    public void Apply(){
        var o=Host.Options;
        if(!o.Mini){hide.Stop();Hide();return;}
        if(!Visible){
            var screen=Screen.PrimaryScreen.WorkingArea;
            bool valid=o.X!=int.MinValue && o.Y!=int.MinValue && Screen.FromPoint(new Point(o.X,o.Y)).WorkingArea.Contains(o.X,o.Y);
            LayoutAt(valid?new Point(o.X,o.Y):new Point(screen.Left+10,screen.Top+10));
            if(!valid)Location=new Point(screen.Right-Width-16,screen.Bottom-Height-16);
            Snap(false);Show();
        }
        away=Reading.Now;ghost=false;hide.Enabled=o.AutoHide;
        TopMost=o.Top;Opacity=o.Alpha/100.0;
        int style=GetWindowLong(Handle,-20);
        SetWindowLong(Handle,-20,o.ClickThrough?style|0x80020:style&~0x20);
        Invalidate();
    }
    void Snap(bool save){
        var area=Screen.FromRectangle(Bounds).WorkingArea;
        int x=Left,y=Top,pad=(int)(ScaleUI*14);
        if(x<area.Left+pad)x=area.Left;if(x+Width>area.Right-pad)x=area.Right-Width;
        if(y<area.Top+pad)y=area.Top;if(y+Height>area.Bottom-pad)y=area.Bottom-Height;
        Location=new Point(x,y);
        if(save){Host.Options.X=x;Host.Options.Y=y;Host.Options.Save();}
    }
    protected override void OnMouseDown(MouseEventArgs e){
        if(e.Button==MouseButtons.Right){Host.Open(3);return;}
        if(e.Clicks==2){Host.Open(0);return;}
        dragging=true;drag=e.Location;Capture=true;
    }
    protected override void OnMouseMove(MouseEventArgs e){if(dragging)Location=new Point(Left+e.X-drag.X,Top+e.Y-drag.Y);}
    protected override void OnMouseUp(MouseEventArgs e){if(dragging){dragging=false;Capture=false;Snap(true);}}
    protected override void OnPaint(PaintEventArgs e){
        var a=E.Current;var p=new Palette(Host.Dark,a.State);var c=new Canvas(e.Graphics,p,ScaleUI);
        e.Graphics.Clear(p.Card);
        c.Icon(a.State==Mode.Charge?"bolt":a.Watts<0?"down":a.State==Mode.Full?"battery":"pause",12,10,20,p.Accent);
        c.Text(a.Watts.HasValue?Math.Abs(a.Watts.Value).ToString("0.0")+" W":"—",36,0,71,39,15,p.Accent,true,0,true);
        c.Line(106,12,106,28,p.Line);
        c.Text(a.GaugeLabel,109,0,80,39,14,p.Ink,true,1,true);
        c.Line(191,12,191,28,p.Line);
        c.Text(E.Minutes.HasValue?E.Minutes+L.MinTiny:a.State==Mode.Full?L.MiniFull:"—",193,0,59,39,13,p.Muted,true,1);
    }
}
}
