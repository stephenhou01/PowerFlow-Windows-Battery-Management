using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using PowerFlow;
class TaskChecks {
    const BindingFlags Priv=BindingFlags.NonPublic|BindingFlags.Instance;
    static void Assert(bool ok,string label){if(!ok)throw new Exception(label);Console.WriteLine("PASS "+label);}
    static void Draw(PanelWindow w,string name,float k=1){
        typeof(Surface).GetField("ScaleUI",Priv).SetValue(w,k);
        using(var b=new Bitmap((int)(372*k),(int)(662*k)))using(var g=Graphics.FromImage(b)){
            typeof(PanelWindow).GetMethod("OnPaint",Priv).Invoke(w,new object[]{new PaintEventArgs(g,new Rectangle(0,0,b.Width,b.Height))});
            if(name!=null)b.Save(Path.Combine(path,name+".png"),System.Drawing.Imaging.ImageFormat.Png);
        }
    }
    static void Click(PanelWindow w,int x,int y){
        typeof(PanelWindow).GetMethod("OnMouseUp",Priv).Invoke(w,new object[]{new MouseEventArgs(MouseButtons.Left,1,x,y,0)});
        Draw(w,null);
    }
    static string path;
    [STAThread]static void Main(string[] args){
        path=Path.GetFullPath(args[0]);Directory.CreateDirectory(path);
        var initial=new PowerTasks(path);
        Assert(!initial.Error&&initial.Groups.Count==3&&initial.Count==16&&initial.Pending==16,"new checklist");
        L.Use("zh");
        var targets=initial.Groups[2].Items;
        Assert(PanelWindow.TaskCue(targets[0],44.00).Contains("5.5 小时")&&PanelWindow.TaskCue(targets[1],44.00).Contains("7.3 小时"),"runtime calculation");
        Assert(PanelWindow.TaskCue(targets[2],44.00).Contains("5.23 W")&&PanelWindow.TaskCue(targets[3],44.00).Contains("4.18 W"),"reserve calculation");
        Assert(PanelWindow.TaskCue(targets[2],40).Contains("4.75 W")&&PanelWindow.TaskCue(targets[2],null)==targets[2].Cue,"capacity changes and missing readings");
        var s=initial.Groups[0].Items[0];
        Assert(initial.Toggle(s)&&initial.Done==1,"complete setup");
        string note="测试备注。保留换行和特殊字符。";
        Assert(initial.Note(s,note),"store note");
        var again=new PowerTasks(path);
        Assert(again.Pending==15&&again.Groups[0].Items[0].Note==note,"reload");
        var it=again.Groups[1].Items[2];
        Assert(again.Note(it,"X < 2 & Y\r\n3瓦 ⚡")&&new PowerTasks(path).Groups[1].Items[2].Note.Contains("3瓦 ⚡"),"roundtrip special chars");
        Assert(again.Note(it,""),"clear");
        string temp=Path.Combine(path,"bad");Directory.CreateDirectory(temp);
        string bad=Path.Combine(temp,PowerTasks.FileName);
        File.WriteAllText(bad,"<bad>");
        Assert(new PowerTasks(temp).Error&&File.ReadAllText(bad)=="<bad>","damaged file protected");
        Application.EnableVisualStyles();
        var type=typeof(Controller);
        type.GetField("home",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,path);
        using(var host=(Controller)Activator.CreateInstance(type,Priv,null,new object[]{-1},null)){
            host.Engine.Add(new Reading{Time=Reading.Now,Full=44.00,Design=50.00,AC=false,Watts=-10.50,Wh=32.65,Percent=74},0,true);
            using(var w=new PanelWindow(host)){
                var h=w.Handle;
                L.Use("zh");host.Dark=false;
                w.Go(0);Draw(w,"home");Click(w,221,24);
                Assert(w.Page==9,"home to tasks");
                Draw(w,"tasks");
                Click(w,36,315);Assert(host.Tasks.Done==2,"check row");
                Click(w,36,315);Assert(host.Tasks.Done==1,"uncheck row");
                Click(w,115,262);Draw(w,"result");Click(w,34,28);
                Assert(w.Page==9,"detail back");
                Click(w,149,362);Draw(w,"detail");
                Click(w,174,550);Assert(host.Tasks.Done==2,"mark complete on details");Click(w,38,364);
                Assert(new PowerTasks(path).Pending==15,"restore and reload");
                Click(w,174,207);Draw(w,"power");
                Click(w,298,205);Draw(w,"goals");
                w.Go(6);Draw(w,null);Click(w,311,71);Assert(w.Page==9,"observe tab");
                w.Go(2);
                typeof(PanelWindow).GetMethod("OnKeyDown",Priv).Invoke(w,new object[]{new KeyEventArgs(Keys.F9)});
                Assert(w.Page==9,"F9");
                foreach(string lang in new[]{"zh","en","ja","es","fr"}){
                    L.Use(lang);
                    foreach(bool dark in new[]{false,true}){
                        host.Dark=dark;
                        foreach(float scale in new[]{1f,1.25f,1.5f,2f}){
                            w.Go(9);
                            for(int i=0;i<3;i++){
                                typeof(PanelWindow).GetField("taskGroup",Priv).SetValue(w,i);
                                Draw(w,lang=="zh"&&scale==1.5f&&dark&&i==0?"dark":null,scale);
                            }
                        }
                    }
                }
                L.Use("zh");
                foreach(var group in host.Tasks.Groups)foreach(var item in group.Items){
                    typeof(PanelWindow).GetField("taskDetail",Priv).SetValue(w,item);Draw(w,null);
                }
                Assert(true,"16 details and all groups, five languages, four scales, both themes");
            }
            type.GetMethod("Cleanup",Priv).Invoke(host,null);
        }
    }
}
