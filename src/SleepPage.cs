using System;
using System.Linq;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
namespace PowerFlow {
internal sealed partial class PanelWindow {
    int sleepSub,sleepOffset;
    SleepSpan spanDetail;
    SleepSession sessionDetail;
    string sleepNote;
    long sleepNoteUntil;
    static string SourceLabel(string ac){return ac=="DC"?"DC":ac=="AC"?"AC":"—";}
    static string KindName(string k){return k=="SYSTEM"?L.SleepSystem:k=="DISPLAY"?L.SleepDisplay:k;}
    void SleepButton(Canvas c,int x,int y,int w,string label,Action act){
        bool hover=Zone(x,y,w,30,act);
        c.Rect(x,y,w,30,8,hover?c.P.Tint:c.P.Chip);
        c.Text(label,x+3,y,w-6,30,12,hover?c.P.Green:c.P.Ink,true,1);
    }
    void SleepExportDialog(){
        Host.Applying=true;
        try{
            using(var dlg=new SaveFileDialog{Filter="CSV (*.csv)|*.csv",FileName="PowerFlow-Sleep-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".csv",DefaultExt="csv",OverwritePrompt=true,RestoreDirectory=true}){
                if(dlg.ShowDialog(this)!=DialogResult.OK)return;
                Host.Sleep.Export(dlg.FileName);
                sleepNote=L.SleepWritten;sleepNoteUntil=Reading.Now+4000;
            }
        }catch(Exception ex){MessageBox.Show(this,ex.Message,"PowerFlow",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        finally{Host.Applying=false;}
    }
    static string At(long t){return Reading.Local(t).ToString(L.ShortDate+" HH:mm:ss");}
    static string DurationLabel(double seconds){
        int n=(int)Math.Round(seconds);
        return n>=3600?(n/3600)+"h "+(n/60%60)+"m":n>=60?(n/60)+"m "+(n%60)+"s":n+"s";
    }
    static string SleepEnergy(double? wh,double sec){
        if(!wh.HasValue||sec<=0)return "—";
        return Energy(wh.Value)+(wh>0&&sec>=30?"  ·  ≈"+(3600*wh.Value/sec).ToString("0.00")+" W":"");
    }
    static string Deep(SleepSession s){
        return s.Drips<0||s.Total<=0||s.Drips>s.Total?"—":(100*s.Drips/s.Total).ToString("0.0")+"%";
    }
    void Info(Canvas c,int y,string name,string value,Color ink){
        c.Text(name,30,y,131,24,11.5f,c.P.Muted);
        c.Text(value,163,y,177,24,12,ink,true,2);
    }
    void SleepPage(Canvas c){
        var p=c.P;var monitor=Host.Sleep;var a=monitor.Last;var report=monitor.Report;
        bool on=Host.Options.TrackSleep,ok=on&&a!=null&&a.Status=="OK",denied=on&&a!=null&&a.Status=="ADMIN";
        int blockers=ok?a.Requests.Count(r=>r.Primary):0;
        string title=!on?L.SleepPause:a==null?L.SleepRead:denied?L.SleepDenied:!ok?L.SleepFailed:blockers>0?blockers+" "+L.SleepRequests:L.SleepNone;
        Color ink=!on||a==null?p.Muted:!ok||blockers>0?p.Orange:p.Green;
        c.Card(16,104,340,76);c.Circle(35,127,4,ink);
        c.Text(title,46,110,214,33,14.5f,ink,true);
        SleepButton(c,263,112,81,L.SleepCheck,()=>{monitor.Refresh();Host.Cadence();});
        string detail=denied?L.SleepHelp:a==null||!on?L.SleepData:
            Reading.Local(a.Time).ToString("HH:mm:ss")+"   ·   "+SourceLabel(a.Source)+"   ·   "+(a.Locked=="1"?L.SleepLock+"   ·   ":"")+
            L.SleepIdle+" "+(a.Idle<0?"—":DurationLabel(a.Idle))+(a.Watts.HasValue?"   ·   "+Math.Abs(a.Watts.Value).ToString("0.0")+" W":"");
        c.Text(detail,30,142,310,29,11.8f,p.Muted);
        Segments(c,16,191,340,32,L.SleepSections,sleepSub,i=>{sleepSub=i;sleepOffset=0;spanDetail=null;sessionDetail=null;});
        c.Card(16,234,340,218);
        string hint=sleepSub==0?L.SleepEvidence:sleepSub==1?L.SleepInterval:L.SleepSessionHint;
        bool drill=spanDetail!=null||sessionDetail!=null;
        int count=sleepSub==0?(ok?a.Requests.Count:0):report==null?0:sleepSub==1?report.History.Count:report.Sessions.Count;
        int pages=Math.Max(1,(count+3)/4);sleepOffset=Math.Min(sleepOffset,pages-1);
        if(spanDetail!=null){
            var r=spanDetail;
            c.Text(r.Request.Name,30,243,310,30,15,p.Ink,true);
            c.Text(r.Request.Origin+"   ·   "+KindName(r.Request.Kind)+"   ·   "+r.Last.Source,30,273,313,24,12,p.Blue);
            c.Line(30,305,341,305,p.Line);
            Info(c,311,L.SleepSpanStart,At(r.First.Time),p.Ink);
            Info(c,337,L.SleepSpanEnd,At(r.Last.Time),p.Ink);
            Info(c,363,L.SleepSpanHint,r.Samples+"  ·  "+DurationLabel(r.Seconds),p.Ink);
            Info(c,389,L.SleepAbsence,r.AwayCount+" / "+r.Samples,p.Blue);
            Info(c,415,L.Power,r.Last.Watts.HasValue?Math.Abs(r.Last.Watts.Value).ToString("0.00")+" W":"—",p.Ink);
            hint=r.Last.Status=="IMPORT"?L.SleepReplay+"   ·   "+L.SleepDescription:L.SleepDescription;
        }else if(sessionDetail!=null&&report!=null){
            var s=sessionDetail;
            c.Text(At(s.Start)+" – "+Reading.Local(s.End).ToString("HH:mm:ss")+"     "+s.Source,29,240,312,27,13,p.Ink,true);
            Info(c,270,L.SleepWait+"  "+DurationLabel(s.Delay),SleepEnergy(s.WaitWh,s.Delay),p.Orange);
            Info(c,297,s.Entered?L.SleepYes+"  "+DurationLabel(s.Asleep):L.SleepNo,SleepEnergy(s.SleepWh,s.Asleep),p.Green);
            Info(c,324,L.SleepDeep,(s.Drips>=0&&s.Drips<=s.Total?DurationLabel(s.Drips)+" / "+DurationLabel(s.Total)+"   ·   ":"")+Deep(s),p.Blue);
            c.Line(30,356,341,356,p.Line);
            var names=report.DuringWait(s).Select(x=>x.Request.Name).Distinct().ToList();
            c.Text(L.SleepMatch+"  ·  "+names.Count,30,362,310,22,11.5f,p.Muted);
            c.Text(names.Count==0?L.SleepNoMatch:names[0],30,385,310,26,13,names.Count>0?p.Orange:p.Muted,true);
            if(names.Count>1)c.Text(names[1]+(names.Count>2?"   +"+(names.Count-2):""),30,412,310,24,12.5f,p.Ink);
            hint=L.SleepEvidence;
        }else if(count==0){
            c.Icon("history",170,269,32,p.Blue);
            c.Text(sleepSub==0?title:report==null?L.SleepRead:sleepSub==2&&report.EventsFailed?L.SleepEventsFailed:L.SleepEmpty,26,317,320,31,15,p.Ink,true,1);
            c.Text(denied?L.SleepHelp:sleepSub==0?L.SleepData:L.SleepEvidence,27,354,318,26,11.5f,p.Muted,false,1);
        }else for(int i=0;i<4&&sleepOffset*4+i<count;i++){
            int j=sleepOffset*4+i,y=240+i*52;
            if(i>0)c.Line(32,y,340,y,p.Line);
            string name,tag,sub;Color color;
            if(sleepSub==2){
                var r=report.Sessions[j];
                bool hot=Zone(22,y,329,51,()=>sessionDetail=r);if(hot)c.Rect(23,y+1,326,50,8,p.Chip);
                name=At(r.Start)+"   ·   "+r.Source;
                tag=DurationLabel(r.Total)+"  ›";
                int hits=report.DuringWait(r).Select(q=>q.Request.Name).Distinct().Count();
                sub=L.SleepWait+" "+DurationLabel(r.Delay)+"    ·    "+(r.Entered?"DRIPS "+Deep(r):L.SleepNo)+(hits>0?"    ·    "+hits+" "+L.SleepRequests:"");
                color=hits>0?p.Orange:p.Blue;
            }else{
                var item=sleepSub==0?a.Requests[j]:report.History[j].Request;
                name=item.Name;tag=KindName(item.Kind);color=item.Primary?p.Orange:p.Muted;
                var span=sleepSub==0?new SleepSpan{Request=item,First=a,Last=a,Samples=1,AwayCount=a.Away?1:0}:report.History[j];
                bool hot=Zone(22,y,329,51,()=>spanDetail=span);
                if(hot)c.Rect(23,y+1,326,50,8,p.Chip);
                sub=sleepSub==0?item.Origin+"    ·    "+item.Kind+"    ·    "+At(a.Time):
                   At(span.First.Time)+"   ·   "+(span.Samples>1?DurationLabel(span.Seconds):L.SleepOne)+"   ·   "+SourceLabel(span.Last.Source)+(span.Last.Status=="IMPORT"?"   ·   "+L.SleepReplay:"")+(span.AwayCount>0?"   ·   "+L.SleepIdle:"");
            }
            c.Text(name,30,y+2,205,26,13.4f,p.Ink,true);
            c.Text(tag,236,y+2,104,26,11.5f,color,true,2);
            c.Text(sub,30,y+26,311,22,11.6f,p.Muted);
        }
        c.Text(hint,18,456,336,24,11.6f,p.Muted,false,1);
        if(drill)SleepButton(c,16,488,90,"‹  "+L.SleepBack,()=>{spanDetail=null;sessionDetail=null;});
        else{
            if(sleepOffset>0)Button(c,"back",16,488,29,30,()=>sleepOffset--);
            c.Text((sleepOffset+1)+" / "+pages,41,488,67,30,11.5f,p.Muted,false,1);
            if(sleepOffset+1<pages)Button(c,"next",105,488,29,30,()=>sleepOffset++);
        }
        SleepButton(c,145,488,106,L.SleepFolder,()=>{
            try{System.Diagnostics.Process.Start("explorer.exe","\""+monitor.Folder+"\"");}catch{}
        });
        SleepButton(c,258,488,98,L.SleepExport,SleepExportDialog);
        c.Card(16,530,340,76);Switch(c,533,L.SleepToggle,on,()=>{Host.Options.TrackSleep=!on;monitor.Enable(!on);spanDetail=null;sessionDetail=null;});
        bool err=monitor.IoError||!Host.Options.Stored||report!=null&&report.Incomplete;
        string note=err?L.SaveError:Reading.Now<sleepNoteUntil?sleepNote:report!=null&&report.Missing>0?L.SleepMissing+" · 30 d":L.SleepData;
        c.Text(note,32,569,307,25,11.7f,err?p.Red:p.Muted);
    }
}
}
