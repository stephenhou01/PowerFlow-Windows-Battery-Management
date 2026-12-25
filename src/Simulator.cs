using System;
using System.Drawing;
using System.Windows.Forms;
namespace PowerFlow {
internal sealed partial class PanelWindow {
    const float RailLeft=63,RailRight=309,RailY=305;
    int trialMinutes=30,trialPoints=30;
    bool byTime,sliding;
    int sliderZone=-1;
    int Amount {get{return byTime?trialMinutes:trialPoints;}}
    void Choose(bool time,int n){
        byTime=time;
        int value=Math.Max(1,Math.Min(ChargeScenario.Maximum(time),n));
        if(time)trialMinutes=value;else trialPoints=value;
        Invalidate();
    }
    void DragTo(float x){
        int value=ChargeScenario.FromFraction(byTime,(x-RailLeft)/(RailRight-RailLeft));
        if(value!=Amount)Choose(byTime,value);
    }
    static bool OnRail(PointF pt){return pt.X>=54 && pt.X<=318 && Math.Abs(pt.Y-RailY)<=14;}
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);
        if(Page!=0 || e.Button!=MouseButtons.Left)return;
        var at=new PointF(e.X/ScaleUI,e.Y/ScaleUI);
        if(!OnRail(at))return;
        focus=-1;sliding=true;Capture=true;mouse=at;
        Cursor=Cursors.SizeWE;DragTo(at.X);Invalidate();
    }
    protected override void OnMouseCaptureChanged(EventArgs e){
        if(!Capture && sliding){sliding=false;Invalidate();}
        base.OnMouseCaptureChanged(e);
    }
    void StopDrag(){if(sliding){sliding=false;Capture=false;Cursor=Cursors.Default;Invalidate();}}
    bool KeyForTrial(Keys key){
        if(Page!=0 || sliding)return false;
        switch(key){
            case Keys.Left:Choose(byTime,Amount-1);break;
            case Keys.Right:Choose(byTime,Amount+1);break;
            case Keys.Home:Choose(byTime,1);break;
            case Keys.End:Choose(byTime,ChargeScenario.Maximum(byTime));break;
            default:return false;
        }
        focus=sliderZone;return true;
    }
    static string TrialTime(int seconds){
        if(seconds<3600)return ShortTime(seconds);
        int minutes=(int)Math.Round(seconds/60.0,MidpointRounding.AwayFromZero);
        return minutes/60+L.HourTiny+(minutes%60==0?"":L.TimeSpace+minutes%60+L.MinTiny);
    }
    void Stepper(Canvas c,int x,bool add){
        bool hot=Zone(x-14,RailY-14,28,28,()=>Choose(byTime,Amount+(add?1:-1)));
        bool enabled=add?Amount<ChargeScenario.Maximum(byTime):Amount>1;
        Color ink=enabled?(hot?c.P.Green:c.P.Ink):c.P.Faint;
        c.Circle(x,RailY,11,hot?c.P.Tint:c.P.Chip);
        c.Line(x-4.5f,RailY,x+4.5f,RailY,ink,1.55f);
        if(add)c.Line(x,RailY-4.5f,x,RailY+4.5f,ink,1.55f);
    }
    void Simulator(Canvas c){
        var p=c.P;var scenario=E.Simulate(byTime,Amount);
        c.Line(31,255,341,255,p.Line);
        Segments(c,29,263,121,26,new[]{L.ByCharge,L.ByTime},byTime?1:0,i=>Choose(i==1,i==1?trialMinutes:trialPoints),11.7f);
        string input=byTime?Amount+L.MinUnit:L.Format(L.ToGain,Amount);
        string output=byTime?Fmt(scenario.Gain,"+0.00","%"):scenario.Seconds.HasValue?TrialTime(scenario.Seconds.Value):"—";
        c.Text(input,152,261,68,29,13,p.Ink,true,2);
        c.Text("≈",221,260,23,29,16,p.Faint,false,1,true);
        c.Text(output,244,261,99,29,output.Length>=8?12.6f:14.5f,p.Green,true,2);
        Stepper(c,40,false);Stepper(c,332,true);
        sliderZone=zones.Count;
        bool hover=Zone(54,RailY-14,264,28,()=>{});
        float knob=RailLeft+(RailRight-RailLeft)*Amount/ChargeScenario.Maximum(byTime);
        c.Rect(RailLeft,RailY-2.5f,RailRight-RailLeft,5,2.5f,Palette.Mix(p.Card,p.Muted,.18f));
        c.Rect(RailLeft,RailY-2.5f,Math.Max(5,knob-RailLeft),5,2.5f,p.Green);
        if(hover||sliding)c.Circle(knob,RailY,12,Color.FromArgb(44,p.Green));
        c.Circle(knob,RailY,8.5f,p.Green);c.Circle(knob,RailY,5.8f,p.Card);
        string basis=scenario.PriorTime.HasValue?L.Format(L.Prior,Reading.Local(scenario.PriorTime.Value).ToString("HH:mm")):L.Steady;
        string note;
        if(!scenario.Gain.HasValue)note=L.NeedRate;
        else if(!scenario.Seconds.HasValue)note=L.TooLong;
        else if(scenario.Beyond)note=L.Format(L.MaxGain,basis,scenario.Limit,Fmt(scenario.Available,"0.00","%"));
        else if(scenario.Available.HasValue)note=L.Format(L.Predicted,basis,Fmt(E.Current.GaugePercent,"0.00","%"),Fmt(E.Current.GaugePercent+scenario.Gain,"0.00","%"));
        else note=L.Format(L.Drag,basis);
        c.Text(note,24,319,324,24,11.4f,p.Muted,false,1);
    }
}
}
