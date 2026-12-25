using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
namespace PowerFlow {
internal sealed partial class PanelWindow {
    TextBox external;
    string result="";
    internal void LanguageChanged(){
        result="";
        if(external!=null)external.AccessibleName=L.MeterAccess;
        ResetView();Invalidate();
    }
    void FlowVisibility(){
        result="";
        if(Page==4 && external==null){
            external=new TextBox{Multiline=false,MaxLength=7,BorderStyle=BorderStyle.None,TextAlign=HorizontalAlignment.Center,AccessibleName=L.MeterAccess};
            external.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){CalculateOnce();e.SuppressKeyPress=true;}};
            external.TextChanged+=(s,e)=>{result="";Invalidate();};
            Controls.Add(external);
        }
        if(external!=null){external.Clear();external.Visible=Page==4;}
    }
    void CalculateOnce(){
        var a=E.Current;
        double input;
        if(!double.TryParse(external.Text.Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out input) || input<=0 || input>=2000){
            result=L.EnterPower;
        }else if(a.AC!=true || !a.Watts.HasValue || Reading.Now-a.Time>10000){
            result=L.PlugIn;
        }else{
            var rem=Reading.LoadWithLosses(input,a.Watts);
            result=rem.HasValue?L.Format(L.PowerResult,Reading.Local(a.Time).ToString("HH:mm:ss"),rem.Value.ToString("0.0"),a.Watts.Value.ToString("+0.0;-0.0;0")):L.TooLow;
        }
        Invalidate();
    }
    void FlowPage(Canvas c){
        var p=c.P; var a=E.Current;
        var use=Reading.LoadWithLosses(a.Input,a.Watts);
        c.Card(16,63,340,81);
        c.Icon("bolt",33,79,21,p.Green);
        c.Text(L.PowerIn,61,76,120,26,14,p.Ink,true);
        c.Text(a.AC==true?L.ConnectedAC:a.AC==false?L.DisconnectedAC:L.UnknownAC,34,105,183,23,12,p.Muted);
        c.Text(a.AC==false?L.Unplugged:Fmt(a.Input,"0.0"," W",L.Unavailable),180,76,156,50,a.Input.HasValue?24:17,a.Input.HasValue?p.Ink:p.Faint,true,2);
        Color branch=Palette.Mix(p.Muted,p.Card,.45f);
        c.Line(186,144,186,158,branch,1.5f);c.Line(98,158,274,158,branch,1.5f);
        c.Line(98,158,98,174,branch,1.5f);c.Line(274,158,274,174,branch,1.5f);
        c.Card(16,174,164,116);c.Card(192,174,164,116);
        c.Circle(98,174,3,branch);c.Circle(274,174,3,p.Accent);
        c.Text(L.Computer,25,186,146,24,13,p.Muted,true,1);
        c.Text(Fmt(use,"0.0"," W",L.Unavailable),20,211,156,42,use.HasValue?23:17,use.HasValue?p.Ink:p.Faint,true,1);
        c.Text(use.HasValue?L.EstLoss:L.NoMeter,20,253,156,24,11,p.Faint,false,1);
        c.Text(a.Watts<0?L.BatteryOut:L.BatteryIn,199,186,150,24,13,p.Muted,true,1);
        c.Text(a.Watts.HasValue?Math.Abs(a.Watts.Value).ToString("0.0")+" W":L.Unavailable,198,211,152,42,a.Watts.HasValue?23:17,p.Accent,true,1);
        c.Text(L.NetPower,198,253,152,24,11,p.Faint,false,1);
        c.Text(a.Input.HasValue?L.MeterCache:L.NoSplit,21,299,330,24,12,p.Muted,false,1);
        c.Card(16,335,340,128);
        c.Text(L.ExtMeter,32,345,180,24,13,p.Ink,true);
        c.Text(L.Once,229,345,110,24,11.5f,p.Faint,false,2);
        c.Rect(32,377,171,35,9,p.Chip);
        c.Text("W",172,378,26,32,14,p.Muted,true,1,true);
        if(external!=null){
            var f=ScaleUI*14;
            if(Math.Abs(external.Font.Size-f)>.05 || external.Font.Unit!=GraphicsUnit.Pixel)external.Font=new Font("Segoe UI",f,FontStyle.Regular,GraphicsUnit.Pixel);
            external.BackColor=p.Chip;external.ForeColor=p.Ink;
            var box=new Rectangle((int)(40*ScaleUI),(int)(394.5f*ScaleUI-external.PreferredHeight/2f),(int)(124*ScaleUI),external.PreferredHeight);
            if(external.Bounds!=box)external.Bounds=box;
        }
        bool hot=Zone(216,377,123,35,CalculateOnce);
        c.Rect(216,377,123,35,9,hot?Palette.Mix(p.Green,p.Ink,.1f):p.Green);
        c.Text(L.Calculate,216,377,123,35,12.5f,p.Dark?p.Back:Color.White,true,1);
        c.Text(result.Length==0?L.RealInput:result,25,419,322,32,11.5f,p.Muted,false,1);
        c.Text(L.Temp,28,480,135,24,13,p.Ink,true);
        c.Text(Fmt(a.Temp,"0.0"," °C",L.Unavailable),180,480,162,24,13,p.Muted,true,2);
        c.Text(a.Temp.HasValue?L.TempFrom:L.NoTemp,28,508,316,24,12,p.Muted);
        c.Text(a.Temp.HasValue?L.SeeTemp:L.NotCpu,28,531,316,24,12,p.Muted);
    }
}
}
