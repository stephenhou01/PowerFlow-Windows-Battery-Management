using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
namespace PowerFlow {
internal sealed partial class PanelWindow {
    TextBox external;
    string result="";
    void FlowVisibility(){
        result="";
        if(Page==4 && external==null){
            external=new TextBox{Multiline=false,MaxLength=7,BorderStyle=BorderStyle.None,TextAlign=HorizontalAlignment.Center,AccessibleName="外接功率计的实测输入瓦数"};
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
            result="请输入外部功率计的实际读数，单位 W。";
        }else if(a.AC!=true || !a.Watts.HasValue || Reading.Now-a.Time>10000){
            result="请连接电源并等待有效的电池功率。";
        }else{
            var rem=Reading.LoadWithLosses(input,a.Watts);
            result=rem.HasValue?Reading.Local(a.Time).ToString("HH:mm:ss")+"  ·  使用及损耗约 "+rem.Value.ToString("0.0")+" W  ·  电池 "+a.Watts.Value.ToString("+0.0;-0.0;0")+" W":"输入低于充入功率，请核对采样时刻。";
        }
        Invalidate();
    }
    void FlowPage(Canvas c){
        var p=c.P; var a=E.Current;
        var use=Reading.LoadWithLosses(a.Input,a.Watts);
        c.Card(16,63,340,81);
        c.Icon("bolt",33,79,21,p.Green);
        c.Text("电源输入",61,76,120,26,14,p.Ink,true);
        c.Text(a.AC==true?"已连接外部电源":a.AC==false?"外部电源未连接":"供电状态暂不可用",34,105,183,23,12,p.Muted);
        c.Text(a.AC==false?"未接电":Fmt(a.Input,"0.0"," W","暂不可用"),180,76,156,50,a.Input.HasValue?24:17,a.Input.HasValue?p.Ink:p.Faint,true,2);
        Color branch=Palette.Mix(p.Muted,p.Card,.45f);
        c.Line(186,144,186,158,branch,1.5f);c.Line(98,158,274,158,branch,1.5f);
        c.Line(98,158,98,174,branch,1.5f);c.Line(274,158,274,174,branch,1.5f);
        c.Card(16,174,164,116);c.Card(192,174,164,116);
        c.Circle(98,174,3,branch);c.Circle(274,174,3,p.Accent);
        c.Text("电脑使用",25,186,146,24,13,p.Muted,true,1);
        c.Text(Fmt(use,"0.0"," W","暂不可用"),20,211,156,42,use.HasValue?23:17,use.HasValue?p.Ink:p.Faint,true,1);
        c.Text(use.HasValue?"估算，含转换损耗":"缺少独立功耗读数",20,253,156,24,11,p.Faint,false,1);
        c.Text(a.Watts<0?"电池放出":"充入电池",199,186,150,24,13,p.Muted,true,1);
        c.Text(a.Watts.HasValue?Math.Abs(a.Watts.Value).ToString("0.0")+" W":"暂不可用",198,211,152,42,a.Watts.HasValue?23:17,p.Accent,true,1);
        c.Text("电池端净功率",198,253,152,24,11,p.Faint,false,1);
        c.Text(a.Input.HasValue?"输入采用系统级功率计读数，最多缓存 10 秒。":"本机未提供有效的输入功率，无法自动拆分。",21,299,330,24,12,p.Muted,false,1);
        c.Card(16,335,340,128);
        c.Text("外接功率计换算",32,345,180,24,13,p.Ink,true);
        c.Text("单次计算",229,345,110,24,11.5f,p.Faint,false,2);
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
        c.Text("计算使用功率",216,377,123,35,12.5f,p.Dark?p.Back:Color.White,true,1);
        c.Text(result.Length==0?"填入此刻实测输入瓦数，请勿填充电器额定值。":result,25,419,322,32,11.5f,p.Muted,false,1);
        c.Text("电池温度",28,480,135,24,13,p.Ink,true);
        c.Text(Fmt(a.Temp,"0.0"," °C","暂不可用"),180,480,162,24,13,p.Muted,true,2);
        c.Text(a.Temp.HasValue?"温度来自电池传感器。":"系统未返回独立的电池温度读数。",28,508,316,24,12,p.Muted);
        c.Text(a.Temp.HasValue?"可在主面板查看实时温度。":"主板热区和 CPU 的温度不能代替电池温度。",28,531,316,24,12,p.Muted);
    }
}
}
