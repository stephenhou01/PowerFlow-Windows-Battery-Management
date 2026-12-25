using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;
namespace PowerFlow {
internal sealed class Palette {
    internal bool Dark;
    internal Color Ink,Muted,Faint,Back,Card,Line,Chip,Green,Blue,Orange,Red,Tint,Accent;
    static Color C(int i){return Color.FromArgb(i>>16,(i>>8)&255,i&255);}
    public Palette(bool dark,Mode m){
        Dark=dark;
        Ink=C(dark?0xf2f7f8:0x152930); Muted=C(dark?0xadc0c5:0x50646c);Faint=C(dark?0x91a5ae:0x6b7e84);
        Back=C(dark?0x11191e:0xf3f6f7);Card=C(dark?0x1c272e:0xffffff); Line=C(dark?0x2e3c43:0xe2e9ec);Chip=C(dark?0x29383f:0xeff3f5);
        Green=C(dark?0x48dfaa:0x008660); Blue=C(dark?0x75bbff:0x1672cf);Orange=C(dark?0xffbc65:0xb4620b);Red=C(dark?0xff8585:0xc93f47);
        Accent=m==Mode.Charge||m==Mode.Full?Green:m==Mode.Drain||m==Mode.OnBattery?Blue:m==Mode.OnACDrain?Red:m==Mode.Unknown?Muted:Orange;
        Tint=Mix(Back,Accent,dark?.13f:.09f);
    }
    public static Color Mix(Color from,Color to,float part){
        return Color.FromArgb((int)(from.R+(to.R-from.R)*part),(int)(from.G+(to.G-from.G)*part),(int)(from.B+(to.B-from.B)*part));
    }
}
internal static class Art {
    internal static GraphicsPath Box(float x,float y,float w,float h,float radius){
        var p=new GraphicsPath();float d=2*radius;
        p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
        p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
    }
    public static void Logo(Graphics g,float x,float y,float size){
        var st=g.Save(); g.TranslateTransform(x,y);g.ScaleTransform(size/32,size/32);
        using(var p=Box(0,0,32,32,9))using(var b=new LinearGradientBrush(new PointF(2,0),new PointF(29,30),Color.FromArgb(18,198,149),Color.FromArgb(0,124,98)))g.FillPath(b,p);
        using(var p=new Pen(Color.White,3.1f)){
            p.LineJoin=LineJoin.Round;p.StartCap=p.EndCap=LineCap.Round;
            g.DrawLines(p,new PointF[]{new PointF(5.5f,17),new PointF(11,17),new PointF(15,8),new PointF(18,24),new PointF(21.5f,15),new PointF(26.5f,15)});
        }
        g.Restore(st);
    }
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
    internal static Icon Glyph(string s,Color color){
        using(var bitmap=new Bitmap(32,32,PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(bitmap)){
                g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                if(s==null)Logo(g,0,0,32);
                else{
                    using(var p=Box(0,1,32,30,8))using(var b=new SolidBrush(color))g.FillPath(b,p);
                    using(var f=new Font("Segoe UI",s.Length>2?17:23,FontStyle.Bold,GraphicsUnit.Pixel))
                    using(var sf=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
                        g.DrawString(s,f,Brushes.White,new RectangleF(-3,-1,38,32),sf);
                }
            }
            IntPtr raw=bitmap.GetHicon();
            try{return (Icon)Icon.FromHandle(raw).Clone();}finally{DestroyIcon(raw);}
        }
    }
}
internal sealed class Canvas {
    public readonly Graphics G;
    public readonly Palette P;
    public Canvas(Graphics g,Palette p,float scale){
        G=g;P=p;
        G.SmoothingMode=SmoothingMode.AntiAlias;G.PixelOffsetMode=PixelOffsetMode.HighQuality;
        G.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        G.ScaleTransform(scale,scale);
    }
    public void Rect(float x,float y,float w,float h,float rad,Color color){
        using(var b=new SolidBrush(color))using(var path=Art.Box(x,y,w,h,rad))G.FillPath(b,path);
    }
    public void Card(float x,float y,float w,float h){
        Rect(x,y+1.5f,w,h,16,Color.FromArgb(P.Dark?18:8,10,38,45));
        Rect(x,y,w,h,16,P.Card);
        using(var line=new Pen(P.Line,.7f))using(var p=Art.Box(x,y,w,h,16))G.DrawPath(line,p);
    }
    public void Line(float x,float y,float x2,float y2,Color c,float width=.75f){
        using(var pen=new Pen(c,width))G.DrawLine(pen,x,y,x2,y2);
    }
    public void Circle(float x,float y,float r,Color c){
        using(var b=new SolidBrush(c))G.FillEllipse(b,x-r,y-r,2*r,2*r);
    }
    static Font TextFont(string text,float size,bool bold,bool latin){
        string face=latin?(bold?"Segoe UI Semibold":"Segoe UI"):L.Face;
        if(text=="日本語")face="Yu Gothic UI";
        if(text=="简体中文")face="Microsoft YaHei UI";
        return new Font(face,size,bold&&!latin?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
    }
    public float WidthOf(string text,float size,bool bold=false){
        using(var font=TextFont(text,size,bold,false))using(var fmt=new StringFormat(StringFormat.GenericTypographic))
            return G.MeasureString(text,font,1000,fmt).Width;
    }
    public float Text(string s,float x,float y,float w,float h,float size,Color color,bool bold=false,int align=0,bool latin=false){
        G.TextRenderingHint=latin||bold?TextRenderingHint.AntiAliasGridFit:TextRenderingHint.AntiAlias;
        using(var f=TextFont(s,size,bold,latin))
        using(var sf=new StringFormat(StringFormat.GenericTypographic){LineAlignment=StringAlignment.Center,Alignment=(StringAlignment)align,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter})
        using(var b=new SolidBrush(color)){
            float measured=G.MeasureString(s,f,3000,sf).Width;
            float ratio=measured>0?Math.Min(1,(w-.8f)/measured):1;
            #if CHECKLAYOUT
            if(ratio<.91f)System.Console.WriteLine("FIT "+L.Code+" "+ratio.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)+" "+s);
            #endif
            // Fit short localized labels. Keep very long program names legible by eliding.
            if(ratio<1f && ratio>=.79f){
                using(var adjusted=TextFont(s,Math.Max(9.5f,size*ratio),bold,latin))
                    G.DrawString(s,adjusted,b,new RectangleF(x,y,w,h),sf);
                return w;
            }
            if(!latin && L.Code=="zh" && size<13 && (!bold || size<12) && s!="日本語"){
                using(var shape=new GraphicsPath()){
                    shape.AddString(s,f.FontFamily,(int)f.Style,size,new RectangleF(x,y,w,h),sf);
                    G.FillPath(b,shape);
                }
            }else G.DrawString(s,f,b,new RectangleF(x,y,w,h),sf);
            return measured;
        }
    }
    public void Icon(string type,float x,float y,float size,Color c){
        var s=G.Save();G.TranslateTransform(x,y);G.ScaleTransform(size/24,size/24);
        using(var p=new Pen(c,1.85f))using(var b=new SolidBrush(c)){
            p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
            Action<float[]> path=arr=>{
                var pts=new PointF[arr.Length/2];
                for(int i=0;i<pts.Length;i++)pts[i]=new PointF(arr[2*i],arr[2*i+1]);
                G.DrawLines(p,pts);
            };
            switch(type){
                case "bolt":G.FillPolygon(b,new PointF[]{new PointF(14,1),new PointF(3,14),new PointF(10,14),new PointF(9,23),new PointF(21,9),new PointF(14,9)});break;
                case "down":path(new float[]{5,12,12,19,19,12});G.DrawLine(p,12,4,12,18);break;
                case "gear":
                    G.DrawEllipse(p,4.5f,4.5f,15,15);G.DrawEllipse(p,9,9,6,6);
                    for(int i=0;i<8;i++){double t=i*Math.PI/4;float a=(float)Math.Cos(t),d=(float)Math.Sin(t);p.Width=2.9f;G.DrawLine(p,12+7.8f*a,12+7.8f*d,12+9.6f*a,12+9.6f*d);}break;
                case "mini":using(var box=Art.Box(2,4,20,16,3))G.DrawPath(p,box);G.FillRectangle(b,11,11,8,6);break;
                case "clock":G.DrawEllipse(p,2.5f,2.5f,19,19);path(new float[]{12,6.5f,12,12,16,14});break;
                case "history":G.DrawArc(p,3,3,18,18,215,300);path(new float[]{2,4,2,9,7,9});path(new float[]{12,7,12,12,15.5f,14});break;
                case "back":path(new float[]{14,5,7,12,14,19});break;
                case "next":path(new float[]{9,5,16,12,9,19});break;
                case "detail":p.Width=2.5f;G.DrawLine(p,5,19,5,12);G.DrawLine(p,12,19,12,4);G.DrawLine(p,19,19,19,8);break;
                case "cycle":G.DrawArc(p,3,3,18,18,202,132);G.DrawArc(p,3,3,18,18,22,132);path(new float[]{15,8,21,8,21,2});path(new float[]{9,16,3,16,3,22});break;
                case "temp":G.DrawArc(p,7,12,10,10,-60,300);G.DrawArc(p,9.5f,2,5,5,180,180);G.DrawLine(p,9.5f,4.5f,9.5f,13);G.DrawLine(p,14.5f,4.5f,14.5f,13);G.FillEllipse(b,10,15,4,4);break;
                case "heart":
                    G.DrawBezier(p,12,20,-9,6,7,-1,12,7);G.DrawBezier(p,12,20,33,6,17,-1,12,7);break;
                case "battery":using(var box=Art.Box(1.5f,6,18,12,2.5f))G.DrawPath(p,box);G.DrawLine(p,22,10,22,14);break;
                case "pause":p.Width=3;G.DrawLine(p,8,6,8,18);G.DrawLine(p,16,6,16,18);break;
            }
        }
        G.Restore(s);
    }
}
}
