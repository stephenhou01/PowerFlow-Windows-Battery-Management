using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
namespace PowerFlow {
internal sealed partial class LabWindow {
    static string Clock(double seconds){int s=(int)Math.Ceiling(Math.Max(0,seconds));return (s/60).ToString("00")+":"+(s%60).ToString("00");}
    static string Power(double? w){return w.HasValue?w.Value.ToString("0.00")+" W":"—";}
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);
        if(ScaleLab<=0||LiveGrid==null)return;
        var g=e.Graphics;var saved=g.Save();
        try{
            var c=new Canvas(g,p,ScaleLab);
            Art.Logo(g,24,22,30);
            c.Text("PowerFlow",65,12,122,29,19,p.Ink,true,0,true);
            c.Text(T("title"),65,39,310,23,12,p.Muted);
            if(Trial.Active && page!=1)c.Text(Trial.Step==TrialStep.Change?T("next"):T("measure")+"  "+Clock(Trial.Left),201,15,188,26,12,p.Green,true,2);
            c.Line(24,71,836,71,p.Line);
            if(page==0)DrawActivity(c);else if(page==1)DrawTrial(c);else DrawLibrary(c);
        }finally{g.Restore(saved);}
        if(page==0)LiveGrid.DrawHeader(g,new Rectangle(LiveGrid.Left,Px(182),LiveGrid.Width,LiveGrid.Top-Px(182)));
    }
    void MeasureBox(Canvas c,int x,int y,int w,string label,string value,Color accent){
        c.Card(x,y,w,83);c.Text(label,x+16,y+7,w-30,25,12,p.Muted);
        c.Text(value,x+16,y+30,w-30,44,24,accent,true);
    }
    void DrawActivity(Canvas c){
        var r=host.Engine.Current;
        bool dc=EnergyTrial.Valid(r);
        MeasureBox(c,24,84,261,T("watts"),dc?Power(-r.Watts):"—",p.Blue);
        MeasureBox(c,299,84,262,T("energy"),dc&&host.Engine.Seconds>0?host.Engine.Energy.ToString("0.000")+" Wh":"—",p.Ink);
        MeasureBox(c,575,84,261,T("load"),Totals.Seconds>0?Totals.Utilization.ToString("0.0")+"%":"—",p.Green);
        c.Card(24,182,255,401);
        c.Text(T("share"),38,191,227,28,14,p.Ink,true,1);
        if(Totals.Busy>0){
            var items=Totals.Ranked.Where(j=>j.Cpu>0 && j.Name!=Activity.SystemRest).Take(5).ToList();
            double spare=Totals.Busy-items.Sum(j=>j.Cpu);
            if(spare>.000001)items.Add(new LabJob{Name=T("other"),Cpu=spare});
            var colors=new[]{p.Blue,p.Green,p.Orange,p.Dark?Color.FromArgb(199,159,244):Color.FromArgb(126,89,186),p.Red,p.Faint};
            float angle=-90;
            for(int i=0;i<items.Count;i++){
                var j=items[i];float part=(float)(j.Cpu/Totals.Busy);
                float sweep=i==items.Count-1?270-angle:360*part;
                if(sweep>0)using(var brush=new SolidBrush(colors[i]))c.G.FillPie(brush,68,225,166,166,angle,sweep);
                angle+=sweep;
                int y=403+i*24;
                c.Circle(46,y+12,5,colors[i]);
                c.Text(j.Display,60,y,135,24,12,p.Ink);
                c.Text((part*100).ToString("0.0")+"%",195,y,64,24,12,p.Ink,true,2,true);
            }
            c.Text(Totals.Busy.ToString("0.00")+" "+T("sec"),37,550,228,24,12,p.Muted,false,1);
        }else c.Text(Trial.Active?T("testPause"):host.Options.TrackApps?T("warming"):T("pause"),32,335,240,35,13,p.Muted,false,1);
        c.Text(Trial.Active?T("testPause"):!host.Options.TrackApps?T("pause"):Totals.Seconds<=0?T("warming"):
            Clock(Math.Round(Totals.Seconds))+"   ·   "+(Totals.GpuAvailable?"CPU  /  GPU":T("gpuNA")),297,549,341,34,12,p.Muted);
        c.Text(T("scope"),24,589,812,26,12,p.Muted,false,1);
    }
    string StateLine(){
        if(Unsaved)return L.NotSaved;
        if(!host.Options.TrackApps)return T("pause");
        if(Trial.Step==TrialStep.Interrupted)return T("discard")+"  ·  "+T(Trial.Error);
        if(Trial.Step==TrialStep.Complete)return T("saved")+"  ·  "+Trial.Pair.App;
        if(Trial.Step==TrialStep.Change)return Present(Trial.Pair.App)==Trial.RequireOn?T("second"):T(Trial.RequireOn?"open":"close");
        if(Trial.Measuring)return (Trial.Second?"2 / 2":"1 / 2")+"    "+T(Trial.RequireOn?"on":"off")+"   ·   "+
            T(Trial.Step==TrialStep.Settle?"settle":"measure")+"    "+Clock(Trial.Left);
        if(!EnergyTrial.Valid(Last))return T("dc");
        if(Blocked||Current==null)return T("warming");
        if(SelectedApp==null)return T("pick");
        return T("ready")+"   ·   "+T("order")+"  "+T(Present(SelectedApp)?"on":"off");
    }
    void DrawTrial(Canvas c){
        c.Text(T("app"),27,77,362,28,12,p.Muted);c.Text(T("time"),410,77,160,28,12,p.Muted);
        c.Card(24,165,812,114);
        bool alert=Trial.Step==TrialStep.Interrupted||Unsaved;
        c.Circle(47,201,5,alert?p.Orange:p.Green);
        c.Text(StateLine(),62,181,Trial.Active?585:747,40,17,alert?p.Orange:p.Ink,true);
        c.Rect(45,241,770,8,4,p.Chip);
        double fraction=Trial.Step==TrialStep.Complete?1:Trial.Active?
            ((Trial.Second?1:0)+(Trial.Step==TrialStep.Measure?Trial.Elapsed/Trial.Pair.Seconds:0))*.5:0;
        if(fraction>0)c.Rect(45,241,(float)Math.Max(4,770*fraction),8,4,p.Green);
        c.Line(430,236,430,254,p.Line,2);
        var pair=Trial.Pair;
        bool complete=Trial.Step==TrialStep.Complete;
        for(int i=0;i<2;i++){
            bool on=i==0;
            int x=24+411*i;
            c.Card(x,295,401,137);
            bool current=Trial.Measuring && Trial.RequireOn==on;
            bool measuring=current&&Trial.Step==TrialStep.Measure;
            double raw=pair==null||!complete&&!Trial.Active?0:on?pair.OnWh:pair.OffWh;
            double? wh=measuring&&Trial.Elapsed>0?(double?)Trial.Wh:raw>0?(double?)raw:null;
            double? avg=wh.HasValue?wh*3600/(measuring?Trial.Elapsed:pair.Seconds):null;
            c.Circle(x+23,320,5,on?p.Blue:p.Green);
            c.Text(T(on?"on":"off"),x+36,304,190,32,15,p.Ink,true);
            c.Text(current?Clock(Trial.Left):raw>0?Clock(pair.Seconds):"—",x+232,304,148,32,13,p.Muted,false,2,true);
            c.Line(x+19,343,x+382,343,p.Line);
            c.Text(T("avg"),x+19,349,172,24,12,p.Muted);
            c.Text(T("used"),x+207,349,174,24,12,p.Muted);
            c.Text(Power(avg),x+18,373,178,44,23,on?p.Blue:p.Green,true,0,true);
            c.Text(wh.HasValue?wh.Value.ToString("0.000")+" Wh":"—",x+207,373,173,44,21,p.Ink,true,0,true);
        }
        Color tone=complete&&pair.Delta<0?p.Orange:p.Green;
        MeasureBox(c,24,447,261,T("impact"),complete?SignedLab(pair.Delta)+" W":"—",tone);
        MeasureBox(c,299,447,262,T("impact")+"  %",complete?SignedLab(pair.Percent)+"%":"—",tone);
        MeasureBox(c,575,447,261,T("runtime"),complete?MinutesLab(pair.Minutes):"—",tone);
        c.Text(T("caution"),26,545,808,32,12.2f,p.Muted);
        c.Text(T("note"),26,578,808,32,12.2f,p.Muted);
    }
    void DrawLibrary(Canvas c){
        var v=Row(ProfileGrid) as EnergyProfile;
        c.Text(T("detail")+(v==null?"":"    "+v.Rows[0].App),25,281,458,34,14,p.Ink,true);
        if(v!=null)c.Text(T("runtime")+"   "+MinutesLab(v.Minutes),487,281,347,34,14,p.Green,true,2);
        var r=Row(RoundGrid) as EnergyPair;
        if(r!=null){
            string line=T("on")+"   "+r.OnWh.ToString("0.000")+" Wh     /     "+T("off")+"   "+r.OffWh.ToString("0.000")+" Wh";
            if(r.Full>0)line+="     ·     "+r.Full.Value.ToString("0.00")+" Wh × 95%";
            c.Text(line,26,493,803,32,13,p.Ink);
            c.Text(T("quality")+"   "+T(v.Status),26,534,446,38,13,p.Muted);
        }else c.Text(Saved==null?L.NoDatabase:T("empty"),26,492,808,34,13,p.Muted);
        c.Text(T("note"),26,581,808,31,12,p.Muted);
    }
}
}
