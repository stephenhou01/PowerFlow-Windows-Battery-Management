using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
namespace PowerFlow {
internal sealed partial class PanelWindow {
    int range;
    void Home(Canvas c){
        var p=c.P;var a=E.Current;
        Art.Logo(c.G,21,16,24);
        c.Text("PowerFlow",53,13,196,29,17,p.Ink,true,0,true);
        Button(c,"mini",277,11,33,33,()=>Host.ToggleMini(),Host.Options.Mini);
        Button(c,"gear",316,11,33,33,()=>Go(3));
        Color accent=E.Slow?p.Orange:p.Accent;
        string status=E.Slow?"充电速度下降":Reading.Label(a.State);
        c.Circle(30,68,4,accent);c.Text(status,41,56,198,23,13,accent,true);
        string watts=a.Watts.HasValue?Math.Abs(a.Watts.Value).ToString("0.0"):"—";
        float size=watts.Length>=5?47:56;
        float w=c.Text(watts,22,73,178,68,size,p.Ink,true,0,true);
        if(a.Watts.HasValue)c.Text("W",30+w,98,38,34,23,p.Muted,true,0,true);
        c.Icon("clock",25,150,16,p.Muted);
        c.Text(E.Forecast,48,144,211,27,12.2f,p.Muted);
        const float x=286,y=111,r=51;
        float progress=(float)Math.Min(1,Math.Max(0,a.GaugePercent.GetValueOrDefault()/100));
        using(var pen=new Pen(Palette.Mix(p.Back,p.Accent,.16f),8)){
            c.G.DrawEllipse(pen,x-r,y-r,2*r,2*r);
            pen.Color=accent;pen.StartCap=pen.EndCap=LineCap.Round;
            if(progress>0)c.G.DrawArc(pen,x-r,y-r,2*r,2*r,-90,360*progress*Reveal);
        }
        string level=a.GaugeLabel;
        float levelSize=a.ChargePercent.HasValue?(level.Length>8?17.5f:19.5f):25;
        c.Text(level,x-46,y-25,92,37,levelSize,p.Ink,true,1,true);
        c.Icon("battery",x-10,y+8,20,accent);
        if(progress>0)c.Rect(x-6.5f,y+15,Math.Max(2,11*progress),6,1,accent);
        RateCard(c);
        Simulator(c);
        Plot(c);
        c.Card(16,489,340,120);
        bool drain=a.State==Mode.Drain||a.State==Mode.OnACDrain;
        Pair(c,24,495,"电压",Fmt(a.Voltage,"0.00"," V"));
        Pair(c,190,495,"电流",Fmt(a.Amps,"0.00"," A"));
        Pair(c,24,519,drain?"本次放出":"本次充入",E.Seconds>0?E.Energy.ToString("0.00")+" Wh":"—");
        Pair(c,190,519,drain?"放电速度":"充电速度",Fmt(E.Speed,"0.00","%/分"));
        c.Line(31,548,341,548,p.Line);
        var saved=c.G.Save();c.G.TranslateTransform(0,102);
        Health(c,74,"heart","健康度",Fmt(a.Health,"0.0","%"));
        Health(c,186,"cycle","循环次数",a.Cycles.HasValue?a.Cycles+" 次":"暂不可用");
        Health(c,298,"temp","电池温度",Fmt(a.Temp,"0.0"," °C","暂不可用"));
        c.Line(130,458,130,495,p.Line);c.Line(242,458,242,495,p.Line);
        c.G.Restore(saved);
        if(Zone(250,550,95,57,()=>Go(4)))c.Line(271,602,325,602,p.Faint);
    }
    static string ShortTime(int? seconds){
        if(!seconds.HasValue)return "—";
        int n=seconds.Value;
        if(n>=3600)return n/3600+"时"+n%3600/60+"分";
        if(n<60)return n+"秒";
        return n/60+"分"+(n%60==0?"":(n%60)+"秒");
    }
    void RateCard(Canvas c){
        var p=c.P;
        c.Card(16,178,340,171);
        c.Text("充电换算",31,183,90,23,12.5f,p.Ink,true);
        string basis=E.WindowSeconds<3?"即时功率":"近 "+ShortTime(E.WindowSeconds)+" 均值";
        c.Text(E.Current.State==Mode.Charge && E.Average.HasValue?basis+"   "+Fmt(E.Average,"0.0"," W"):"等待充电读数",116,183,224,23,11.5f,p.Muted,false,2);
        if(!E.Gain(5).HasValue){
            c.Text(E.Current.State==Mode.Full?"电池已充满":E.Current.State==Mode.Charge?"暂无可换算的功率或容量":"开始充电后显示增量和所需时间",28,210,316,38,12,p.Muted,false,1);
            return;
        }
        string[] labels={"5 分钟","10 分钟","充 1%","充 5%"};
        string[] vals={Fmt(E.Gain(5),"+0.00","%"),Fmt(E.Gain(10),"+0.00","%"),ShortTime(E.SecondsFor(1)),ShortTime(E.SecondsFor(5))};
        for(int i=0;i<4;i++){
            float x=20+i*83;
            int k=i;
            if(Zone(x,205,83,47,()=>Choose(k<2,new[]{5,10,1,5}[k])))c.Rect(x+3,206,77,45,7,p.Chip);
            if(i>0)c.Line(x,212,x,249,p.Line);
            c.Text(labels[i],x,206,83,22,11.5f,p.Muted,false,1);
            c.Text(vals[i],x,224,83,28,vals[i].Length>6?12.5f:14,i<2?p.Green:p.Ink,true,1,i<2);
        }
    }

    internal static string Fmt(double? n,string fmt,string unit,string missing="—"){return n.HasValue?n.Value.ToString(fmt)+unit:missing;}
    void Footer(Canvas c){
        string[] names={"详细信息","功率流向","充电历史"},icons={"detail","bolt","history"};
        int[] pages={1,4,2};
        for(int i=0;i<3;i++){
            int page=pages[i],x=13+116*i;
            bool hot=Zone(x,616,113,37,()=>Go(page));
            if(hot||page==Page)c.Rect(x,616,113,37,10,page==Page?c.P.Tint:c.P.Chip);
            Color ink=page==Page||i==1?c.P.Green:c.P.Muted;
            c.Icon(icons[i],x+19,626,17,ink);c.Text(names[i],x+43,620,68,28,12.5f,ink,true);
        }
    }
    void Pair(Canvas c,float x,float y,string name,string value){
        c.Text(name,x+7,y,65,25,12,c.P.Muted);
        c.Text(value,x+68,y,84,25,13,c.P.Ink,true,2,true);
    }
    void Health(Canvas c,int x,string icon,string name,string value){
        float sx=x-(name.Length*11.5f+19)/2;
        c.Icon(icon,sx,455,15,icon=="heart"?c.P.Green:c.P.Muted);
        c.Text(name,sx+19,451,66,22,11.5f,c.P.Muted);
        bool valid=value!="暂不可用";
        c.Text(value,x-50,470,100,29,valid?16:12.5f,valid?c.P.Ink:c.P.Faint,valid,1,valid);
    }
    void Plot(Canvas c){
        var p=c.P;
        c.Card(16,358,340,122);
        c.Text("电池功率",31,365,83,27,13,p.Ink,true);
        Segments(c,112,366,230,25,new[]{"5 分钟","30 分钟","1 小时","本次"},range,i=>range=i,11);
        long end=E.Current.Time; if(end<=0)return;
        long start=range==3?E.Session:end-new long[]{300000,1800000,3600000}[range];
        if(start==end)start=end-1000;
        var data=E.Series.Where(d=>d.T>=start && d.T<=end && d.W.HasValue).ToList();
        if(data.Count==0){c.Text("等待有效功率读数",28,393,316,74,13,p.Muted,false,1);return;}
        long earliest=Math.Max(start,data[0].T);
        // Keep gaps visible. On first launch, fit to the observed interval.
        if(range!=3 && data.Count>1)start=Math.Max(start,Math.Min(earliest,end-30000));
        double min=data.Min(d=>d.W.Value), max=data.Max(d=>d.W.Value);
        double step=max-min<4?1:max-min<12?2:5;
        double lo=Math.Floor((min-step*.36)/step)*step,hi=Math.Ceiling((max+step*.36)/step)*step;
        if(min>=0)lo=Math.Max(0,lo);else if(max<=0)hi=Math.Min(0,hi);
        if(hi<=lo)hi=lo+1;
        const float left=71,right=334,top=407,bottom=447;
        for(int i=0;i<=2;i++){
            float yy=top+(bottom-top)*i/2;
            double v=hi-(hi-lo)*i/2;
            c.Text(v.ToString("0.#")+" W",23,yy-9,42,18,10.5f,p.Faint,false,2,true);
            using(var pen=new Pen(p.Line,.85f)){pen.DashPattern=new float[]{3,4};c.G.DrawLine(pen,left,yy,right,yy);}
            string t=i==2?"现在":Reading.Local(start+(end-start)*i/2).ToString(end-start<120000?"HH:mm:ss":"HH:mm");
            c.Text(t,left+(right-left)*i/2-i*29,453,58,20,10.5f,p.Faint,false,i);
        }
        var pts=new List<PointF>();
        var plotColor=p.Accent;
        Dot last=null;
        foreach(var d in data){
            float xx=left+(right-left)*(d.T-start)/(end-start), yy=bottom-(bottom-top)*(float)((d.W.Value-lo)/(hi-lo));
            if(last!=null && (d.T-last.T>16000 || d.Session!=last.Session)){
                Curve(c,pts,plotColor,bottom);pts.Clear();
            }
            plotColor=d.State==Mode.OnACDrain?p.Red:d.W<0?p.Blue:d.W>0?p.Green:p.Faint;
            if(pts.Count==0 || xx-pts[pts.Count-1].X>=.45f || d==data[data.Count-1])pts.Add(new PointF(xx,yy));
            last=d;
        }
        Curve(c,pts,plotColor,bottom);
        PointF tip=pts.Last();
        c.Circle(tip.X,tip.Y,6,Color.FromArgb(48,plotColor));c.Circle(tip.X,tip.Y,3,plotColor);
        if(mouse.X>=left && mouse.X<=right && mouse.Y>=top-3 && mouse.Y<=bottom+3){
            long search=start+(long)((end-start)*(mouse.X-left)/(right-left));
            var near=data.OrderBy(d=>Math.Abs(d.T-search)).First();
            float anchor=left+(right-left)*(near.T-start)/(end-start);
            c.Line(anchor,top,anchor,bottom,p.Muted);
            float tx=Math.Max(left,Math.Min(right-124,anchor-62));
            c.Rect(tx,413,124,24,7,p.Ink);
            c.Text(Reading.Local(near.T).ToString("HH:mm:ss")+"   "+near.W.Value.ToString("+0.00;-0.00;0")+" W",tx,413,124,24,11,p.Card,true,1,true);
        }
    }
    static void Curve(Canvas c,List<PointF> pts,Color color,float bottom){
        if(pts.Count==0)return;
        if(pts.Count==1){c.Circle(pts[0].X,pts[0].Y,2,color);return;}
        using(var path=new GraphicsPath()){
            for(int i=1;i<pts.Count;i++){
                var a=pts[i-1];var b=pts[i];float dx=(b.X-a.X)*.36f;
                path.AddBezier(a,new PointF(a.X+dx,a.Y),new PointF(b.X-dx,b.Y),b);
            }
            using(var area=(GraphicsPath)path.Clone())using(var fill=new LinearGradientBrush(new PointF(0,403),new PointF(0,bottom+1),Color.FromArgb(64,color),Color.FromArgb(3,color))){
                area.AddLine(pts.Last(),new PointF(pts.Last().X,bottom));area.AddLine(pts[0].X,bottom,pts[0].X,pts[0].Y);area.CloseFigure();c.G.FillPath(fill,area);
            }
            using(var pen=new Pen(color,1.95f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})c.G.DrawPath(pen,path);
        }
    }
}
}
