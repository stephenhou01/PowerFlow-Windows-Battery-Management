using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace PowerFlow {
// An owner-drawn list. Windows can request the complete text of a row in
// one operation. Rendering and scrolling never query the underlying counters.
internal sealed class LiveRanking : ListBox {
    internal sealed class Entry {
        internal string Name,Summary;
        internal string[] Values;
        public override string ToString(){return Summary;}
    }
    readonly Palette palette;
    readonly int pad;
    static readonly int[] edge={0,162,236,310,383,524};
    readonly string[] labels={LabText.S("app"),LabText.S("sec"),LabText.S("part"),"GPU",LabText.S("engine")};
    internal string SelectedName {get{var r=SelectedItem as Entry;return r==null?null:r.Name;}}
    internal LiveRanking(Palette p,float scale) {
        palette=p;
        pad=(int)Math.Round(6*scale);
        IntegralHeight=false;
        BorderStyle=BorderStyle.None;
        DrawMode=DrawMode.OwnerDrawFixed;
        ItemHeight=(int)Math.Round(35*scale);
        ScrollAlwaysVisible=true;
        BackColor=p.Card;
        ForeColor=p.Ink;
        AccessibleName=LabText.S("live");
    }
    internal void SetRows(LabTotals totals) {
        var rows=new List<Entry>();
        var name=SelectedName;
        int first=TopIndex;
        foreach(var j in totals.Ranked) {
            var values=new[]{j.Display,j.Cpu.ToString("0.00"),totals.Busy>0?(j.Cpu*100/totals.Busy).ToString("0.0")+"%":"—",
                j.Gpu.HasValue?j.Gpu.Value.ToString("0.0")+"%":"—",j.Engine??"—"};
            var summary=j.Name==Activity.SystemRest?j.Display:j.Name;
            for(int i=1;i<values.Length;i++)summary+="   "+labels[i]+" "+values[i];
            rows.Add(new Entry{Name=j.Name,Values=values,Summary=summary});
        }
        BeginUpdate();
        try{
            Items.Clear();Items.AddRange(rows.ToArray());
            if(rows.Count!=0){
                int selected=rows.FindIndex(r=>r.Name==name);
                if(selected<0)selected=rows.FindIndex(r=>r.Name!=Activity.SystemRest && r.Name!="powerflow.exe");
                SelectedIndex=Math.Max(0,selected);
                TopIndex=Math.Max(0,Math.Min(first,rows.Count-1));
            }
        }finally{EndUpdate();}
    }
    internal void DrawHeader(Graphics g,Rectangle bounds) {
        using(var b=new SolidBrush(palette.Chip))g.FillRectangle(b,bounds);
        bounds.Width=ClientSize.Width;
        DrawCells(g,bounds,labels,palette.Muted);
    }
    void DrawCells(Graphics g,Rectangle rect,string[] values,Color color){
        for(int i=0;i<values.Length;i++){
            int x=rect.Left+edge[i]*rect.Width/524, end=rect.Left+edge[i+1]*rect.Width/524;
            var bounds=new Rectangle(x+(i==0?pad:0),rect.Top,end-x-(i==0?pad:0),rect.Height);
            var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|
                TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding|(i==0?TextFormatFlags.Left:TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(g,values[i],Font,bounds,color,flags);
        }
    }
    protected override void OnDrawItem(DrawItemEventArgs e){
        if(e.Index<0||e.Index>=Items.Count)return;
        using(var b=new SolidBrush((e.State&DrawItemState.Selected)!=0?palette.Tint:palette.Card))e.Graphics.FillRectangle(b,e.Bounds);
        DrawCells(e.Graphics,e.Bounds,((Entry)Items[e.Index]).Values,palette.Ink);
        using(var pen=new Pen(palette.Line))e.Graphics.DrawLine(pen,e.Bounds.Left,e.Bounds.Bottom-1,e.Bounds.Right,e.Bounds.Bottom-1);
        if((e.State&DrawItemState.Focus)!=0)e.DrawFocusRectangle();
        base.OnDrawItem(e);
    }
}
}
