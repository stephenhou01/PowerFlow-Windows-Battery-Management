using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
namespace PowerFlow {
internal sealed partial class PanelWindow {
    int taskGroup;
    TaskEntry taskDetail;
    static void TaskBox(Canvas c,float x,float y,float side,bool on,bool hot){
        var p=c.P;
        var tone=on||hot?p.Green:p.Muted;
        c.Rect(x,y,side,side,side*.29f,on?p.Green:hot?p.Tint:p.Card);
        using(var path=Art.Box(x,y,side,side,side*.29f))
        using(var pen=new Pen(tone,1.2f))c.G.DrawPath(pen,path);
        if(on){
            var ink=p.Dark?p.Back:Color.White;
            c.Line(x+.22f*side,y+.50f*side,x+.43f*side,y+.71f*side,ink,1.9f);
            c.Line(x+.43f*side,y+.71f*side,x+.8f*side,y+.27f*side,ink,1.9f);
        }
    }
    void TaskShortcut(Canvas c){
        var p=c.P;var book=Host.Tasks;
        bool hot=Zone(177,11,94,33,()=>Go(9));
        c.Rect(177,13,94,29,10,hot?p.Card:Palette.Mix(p.Card,p.Green,.095f));
        TaskBox(c,186,21,13,true,hot);
        c.Text(L.Tasks+(book.Error?"":"  "+book.Pending),203,12.5f,62,29,12,p.Green,true,1);
    }
    internal static string TaskCue(TaskEntry item,double? capacity){
        if(!(capacity>0))return item.Cue;
        double wh=capacity.Value;
        if(item.Id=="stage8"||item.Id=="stage6"){
            int w=item.Id=="stage8"?8:6;
            return "满充 "+wh.ToString("0.00")+" Wh，按 "+w+" W 估算约 "+(wh/w).ToString("0.0")+" 小时";
        }
        if(item.Id=="hours8"||item.Id=="hours10"){
            int h=item.Id=="hours8"?8:10;
            return "预留 5% 电量，平均功率上限约 "+(wh*.95/h).ToString("0.00")+" W";
        }
        return item.Cue;
    }
    void TaskPage(Canvas c){
        var p=c.P;var book=Host.Tasks;
        if(book.Error){
            c.Card(16,106,340,107);
            c.Text(L.TaskError,26,121,320,34,14,p.Red,true,1);
            c.Text(PowerTasks.FileName,26,155,320,33,12,p.Muted,false,1);
            return;
        }
        var group=book.Groups[taskGroup];
        if(taskDetail!=null){TaskDetails(c,taskDetail,group);return;}
        c.Card(16,103,340,76);
        c.Text(L.TaskFinished+"  "+book.Done+" / "+book.Count,31,108,193,25,13,p.Ink,true);
        c.Text(group.Name+"  "+group.Done+" / "+group.Items.Count,216,108,124,25,12,p.Green,true,2);
        c.Rect(31,138,309,5,2.5f,p.Chip);
        if(book.Done>0)c.Rect(31,138,309f*book.Done/book.Count,5,2.5f,p.Green);
        c.Text(group.Hint,31,147,309,25,11.8f,p.Muted);
        Segments(c,16,188,340,32,book.Groups.Select(g=>g.Name).ToArray(),taskGroup,i=>{taskGroup=i;focus=-1;},12);
        c.Card(16,230,340,10+57*group.Items.Count);
        for(int i=0;i<group.Items.Count;i++){
            var item=group.Items[i];int y=235+57*i;
            if(i>0)c.Line(31,y,341,y,p.Line);
            bool tick=Zone(20,y,41,56,()=>book.Toggle(item));
            bool open=Zone(61,y,290,56,()=>{taskDetail=item;focus=-1;});
            if(tick||open)c.Rect(21,y+2,330,52,10,p.Chip);
            TaskBox(c,32,y+19,17,item.Done,tick);
            c.Text(item.Title,62,y+3,258,27,13.2f,item.Done?p.Green:p.Ink,true);
            c.Text(TaskCue(item,E.Current.Full),62,y+27,263,23,11.45f,p.Muted);
            c.Icon("next",328,y+20,15,open?p.Green:p.Faint);
            if(item.Note.Length>0)c.Circle(319,y+16,2.6f,p.Blue);
        }
        if(taskGroup==2&&group.Items.Count==4&&E.Current.Full>0){
            double wh=E.Current.Full.Value;
            c.Card(16,478,340,103);
            c.Text("当前满充 "+wh.ToString("0.00")+" Wh  ·  预留 5% 时的功率上限",29,485,312,26,12,p.Ink,true);
            c.Line(186,517,186,569,p.Line);
            for(int k=0;k<2;k++){
                int n=k==0?8:10;
                c.Text(n+" 小时",26+k*163,512,155,24,12,p.Muted,false,1);
                c.Text((wh*.95/n).ToString("0.00")+" W",26+k*163,533,155,36,19,p.Green,true,1,true);
            }
        }
        c.Text(book.SaveFailed?L.NotSaved:L.TaskHelp,16,583,340,26,11.4f,book.SaveFailed?p.Red:p.Muted,false,1);
    }
    void TaskDetails(Canvas c,TaskEntry item,TaskGroup group){
        var p=c.P;var book=Host.Tasks;
        var steps=item.Steps;
        bool head=Zone(16,102,340,36,()=>Go(9));
        if(head)c.Rect(16,102,340,36,10,p.Chip);
        c.Icon("back",19,111,17,p.Green);
        c.Text(group.Name,40,102,130,36,12.5f,p.Green,true);
        c.Text(item.Done?L.TaskFinished+"  "+item.Time:"",162,102,186,36,11.5f,p.Muted,false,2);
        c.Card(16,144,340,222);
        c.Text(item.Title,31,154,309,32,16,p.Ink,true);
        c.Line(31,193,341,193,p.Line);
        for(int i=0;i<3;i++){
            int y=198+i*38;
            c.Circle(42,y+18,10,Palette.Mix(p.Card,p.Green,.12f));
            c.Text((i+1).ToString(),31,y+5,22,25,12,p.Green,true,1,true);
            c.Text(steps[i],60,y+1,285,34,12,p.Ink);
        }
        c.Text(L.TaskPass,31,312,308,21,11.4f,p.Muted);
        c.Text(item.Goal,31,332,311,26,12.1f,p.Green,true);
        c.Card(16,377,340,140);
        c.Text(L.TaskNote,31,389,171,29,13,p.Ink,true);
        SleepButton(c,233,387,108,L.TaskEdit,()=>EditResult(item));
        bool hover=Zone(26,423,316,83,()=>EditResult(item));
        if(hover)c.Rect(26,423,316,83,7,p.Chip);
        if(item.Note.Length==0)c.Text(L.TaskEmpty,32,437,302,52,13,p.Faint,false,1);
        else using(var f=new Font(L.Face,12.7f,FontStyle.Regular,GraphicsUnit.Pixel))
             using(var brush=new SolidBrush(p.Ink))
             using(var format=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.LineLimit})
            c.G.DrawString(item.Note,f,brush,new RectangleF(32,427,307,77),format);
        bool hot=Zone(16,530,340,44,()=>{if(book.Toggle(item))Go(9);});
        Color bg=item.Done?p.Chip:p.Green;
        c.Rect(16,530,340,44,11,hot?Palette.Mix(bg,p.Ink,.1f):bg);
        c.Text(item.Done?L.TaskUndo:L.TaskDone,25,530,322,44,14,item.Done?p.Ink:p.Dark?p.Back:Color.White,true,1);
        c.Text(book.SaveFailed?L.NotSaved:L.LocalOnly,17,582,338,26,11.5f,book.SaveFailed?p.Red:p.Muted,false,1);
    }
    void EditResult(TaskEntry item){
        Host.Applying=true;
        try{
            using(var form=new Form())
            using(var font=new Font(L.Face,10f)){
                form.Font=font;form.Text="PowerFlow · "+L.TaskNote;form.FormBorderStyle=FormBorderStyle.FixedDialog;
                form.MinimizeBox=false;form.MaximizeBox=false;form.ShowInTaskbar=false;form.TopMost=true;
                form.AutoScaleMode=AutoScaleMode.None;form.StartPosition=FormStartPosition.CenterParent;
                float k=ScaleUI;Func<int,int> px=x=>(int)Math.Round(x*k);
                form.ClientSize=new Size(px(344),px(278));
                var title=new Label{Text=item.Title,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,Bounds=new Rectangle(px(15),px(7),px(314),px(36))};
                var edit=new TextBox{MaxLength=1500,Multiline=true,AcceptsReturn=true,ScrollBars=ScrollBars.Vertical,Text=item.Note,AccessibleName=L.TaskNote,Bounds=new Rectangle(px(15),px(46),px(314),px(171))};
                var cancel=new Button{Text=L.TaskCancel,DialogResult=DialogResult.Cancel,Bounds=new Rectangle(px(123),px(231),px(99),px(33))};
                var save=new Button{Text=L.TaskSave,Bounds=new Rectangle(px(230),px(231),px(99),px(33))};
                save.Click+=(s,e)=>{if(Host.Tasks.Note(item,edit.Text))form.DialogResult=DialogResult.OK;else MessageBox.Show(form,L.NotSaved,"PowerFlow",MessageBoxButtons.OK,MessageBoxIcon.Warning);};
                form.CancelButton=cancel;form.AcceptButton=save;form.Controls.AddRange(new Control[]{title,edit,cancel,save});
                form.Shown+=(s,e)=>{edit.Select(edit.Text.Length,0);edit.Focus();};
                form.ShowDialog(this);
            }
        }finally{Host.Applying=false;Invalidate();}
    }
}
}
