using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using PowerFlow;
class LabUI {
    static void Check(bool ok,string text){if(!ok)throw new Exception(text);Console.WriteLine("PASS "+text);}
    static readonly string[] company={"browser.exe","editor.exe","media.exe","shell.exe","reader.exe","notes.exe","player.exe","sync.exe","mail.exe","terminal.exe","paint.exe"};
    static void Feed(LabWindow lab,int n,bool present,double power){
        var read=new Reading{AC=false,Time=Reading.Now+n*1000,Full=46,Design=50,Wh=34,Watts=-power,Percent=74};
        var cpu=new CpuSet{Time=read.Time,Busy=n*20000000L};
        var gpu=new Dictionary<string,long>();
        for(int i=0;i<company.Length;i++){
            if(!present&&i==0)continue;
            cpu.Names.Add(company[i]);
            cpu.Jobs[i]=new CpuValue{Name=company[i],Created=1,Ticks=(long)(n*6500000.0/(i+1))};
            gpu[i+"|0|"+(i==2?"VideoDecode":"3D")]=(long)(n*1100000.0/(i+1));
        }
        lab.Receive(read,new LabSnapshot{Cpu=cpu,Gpu=gpu},false);
    }
    static void Shot(LabWindow lab,string id){
        lab.Refresh();
        using(var b=new Bitmap(lab.Width,lab.Height)){
            lab.DrawToBitmap(b,new Rectangle(0,0,b.Width,b.Height));
            b.Save(Path.Combine(root,id+".png"),System.Drawing.Imaging.ImageFormat.Png);
        }
    }
    static string root;
    [STAThread]static void Main(string[] args){
        root=Path.GetFullPath(args[0]);Directory.CreateDirectory(root);
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        var type=typeof(Controller);const BindingFlags priv=BindingFlags.Instance|BindingFlags.NonPublic;
        type.GetField("home",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,root);
        using(var host=(Controller)Activator.CreateInstance(type,priv,null,new object[]{-1},null)){
            L.Use("zh");host.Dark=false;
            host.Engine.Add(new Reading{AC=false,Time=Reading.Now,Full=46,Wh=34,Watts=-12,Percent=74},0,true);
            host.Engine.Seconds=600;host.Engine.Energy=2;
            using(var lab=new LabWindow(host)){
                Check(Screen.FromControl(lab).WorkingArea.Contains(lab.Bounds),"window fits work area");
                lab.StartPosition=FormStartPosition.Manual; lab.Location=new Point(-16000,-16000);lab.Show();
                for(int i=0;i<=60;i+=3)Feed(lab,i,true,12);
                Check(lab.LiveGrid.Items.Count==12,"live ranking and residual");
                Check(lab.LiveGrid.Items[0].ToString().Contains("browser.exe") && lab.LiveGrid.Items[0].ToString().Contains("GPU") && lab.ShowingLive,"accessible row and sampler");
                Shot(lab,"live");
                lab.LiveGrid.SelectedIndex=0;
                lab.LaunchTest.PerformClick();
                Check(lab.SelectedApp==company[0],"choose target from activity");
                lab.LengthBox.SelectedIndex=0;lab.StartTest.PerformClick();
                Check(lab.Trial.Measuring,"start from controls");
                Check(lab.WindowState==FormWindowState.Minimized && lab.NeedsCounters && !lab.ShowingLive,"background measurement by default");
                lab.WindowState=FormWindowState.Normal;
                lab.View(0);Check(!lab.ShowingLive && lab.NeedsCounters && lab.LiveGrid.Items.Count==0,"no live ranking during paired test");lab.View(1);
                for(int i=63;i<=261;i+=3){
                    Feed(lab,i,true,12);
                    if(i==210)Shot(lab,"during");
                }
                Check(lab.Trial.Step==TrialStep.Change&&!lab.StartTest.Enabled,"wait for real exit");
                Shot(lab,"switch");
                Feed(lab,264,false,9);lab.MinimizeTest.Checked=false;lab.StartTest.PerformClick();
                Check(lab.Trial.Measuring,"second phase only after exit");
                Check(lab.WindowState==FormWindowState.Normal,"can keep test in foreground");
                for(int i=267;i<=465;i+=3)Feed(lab,i,false,9);
                Check(lab.Trial.Step==TrialStep.Complete&&Math.Abs(lab.Trial.Pair.Percent-25)<.001&&!lab.Unsaved,"saved 25 percent comparison");
                Shot(lab,"result");
                lab.View(2);Check(lab.RoundGrid.Rows.Count==1,"archive and detail");
                Check(!lab.NeedsCounters,"no process scan in idle archive");
                lab.RepeatTest.PerformClick();
                Check(lab.SelectedApp==company[0]&&lab.LengthBox.SelectedIndex==0,"repeat with closed app");
                lab.StartTest.PerformClick();Check(!lab.Trial.RequireOn,"reversed order");
                lab.Interrupt();Check(!lab.Trial.Active&&lab.Trial.Step==TrialStep.Interrupted,"suspend or lock invalidates pair");
                lab.View(2);Check(lab.RoundGrid.Rows.Count==1,"no partial records");
                lab.Close();
            }
            for(int i=0;i<4;i++)host.History.SavePair(new EnergyPair{App=company[i<2?0:i],Seconds=180,OnFirst=i!=0,Time=Reading.Now-(86400000L*(6-i)),OnWh=.60+i*.004,OffWh=.45+i*.002,Full=46});
            foreach(var code in new[]{"zh","en","fr","es","ja"})foreach(var dark in new[]{true,false}){
                L.Use(code);host.Dark=dark;
                using(var lab=new LabWindow(host)){
                    lab.StartPosition=FormStartPosition.Manual; lab.Location=new Point(-16000,-16000);lab.Show();
                    Feed(lab,0,true,10);Feed(lab,5,true,10);
                    lab.View(0);Shot(lab,"activity-"+code+dark);
                    lab.View(1);Shot(lab,"test-"+code+dark);
                    lab.View(2);Shot(lab,"archive-"+code+dark);
                    Check(lab.ProfileGrid.Rows.Count==3 && lab.RoundGrid.Rows.Count==3 && lab.ProfileGrid.Enabled,"aggregate "+code+" "+dark);
                    lab.Close();
                }
            }
            type.GetMethod("Cleanup",priv).Invoke(host,null);
        }
    }
}
