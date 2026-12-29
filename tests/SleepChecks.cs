using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Diagnostics;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;
using System.Drawing;
using PowerFlow;
class SleepChecks {
 static void Verify(bool v,string label){if(!v)throw new Exception(label);Console.WriteLine("PASS "+label);}
 static SleepSample Sample(long n,string text){
    var s=new SleepSample{Time=n,Screen="0",Locked="1",Source="DC",Lid="1",Flags=1,Watts=-4.25,Pct=81.25,Idle=248};
    if(!SleepSource.Decode(text,s))throw new Exception("parse");return s;
 }
 const BindingFlags priv=BindingFlags.Instance|BindingFlags.NonPublic;
 static void Render(string root,SleepReport report,SleepSample point){
    L.Use("zh");Application.EnableVisualStyles();
    var type=typeof(Controller);
    type.GetField("home",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,root);
    using(var host=(Controller)Activator.CreateInstance(type,priv,null,new object[]{-1},null)){
        using(var panel=new PanelWindow(host)){
            panel.Go(8);var cls=typeof(PanelWindow);
            host.Sleep.Report=report;host.Sleep.Last=point;
            foreach(string lang in new[]{"zh","en","fr","es","ja"}){
                L.Use(lang);
                for(int i=0;i<6;i++){
                    cls.GetField("sleepSub",priv).SetValue(panel,i==3?2:i==4?1:i==5?0:i);
                    cls.GetField("spanDetail",priv).SetValue(panel,i==4?report.History[0]:null);
                    cls.GetField("sessionDetail",priv).SetValue(panel,i==3?report.Sessions[0]:null);
                    host.Sleep.Last=i==5?new SleepSample{Status="ADMIN",Time=Reading.Now}:point;
                    foreach(bool dark in new[]{false,true}){
                        host.Dark=dark;
                        using(var bmp=new Bitmap(372,662))using(var g=Graphics.FromImage(bmp)){
                           cls.GetMethod("OnPaint",priv).Invoke(panel,new object[]{new PaintEventArgs(g,new Rectangle(0,0,372,662))});
                           bmp.Save(Path.Combine(root,lang+i+(dark?"dark":"")+".png"));
                        }
                    }
                }
            }
        }
        var file=Path.Combine(root,"report.csv");host.Sleep.Export(file);
        string output=File.ReadAllText(file);
        Verify(output.Contains("SamplePlayer.exe")&&!output.Contains("HarddiskVolume")&&output.Contains("SYSTEM"),"CSV scope");
        type.GetMethod("Cleanup",priv).Invoke(host,null);
    }
 }
 [STAThread]static void Main(string[] args){
   string root=Path.GetFullPath(args[0]);Directory.CreateDirectory(root);
   string dir=Path.Combine(root,"SleepRequests");Directory.CreateDirectory(dir);
   var o=new Options(root);o.TrackSleep=false;o.Save();Verify(!new Options(root).TrackSleep,"opt out");o.TrackSleep=true;o.Save();
   string text="DISPLAY:\r\n[PROCESS] C:\\A B\\media.exe\r\n\r\nSYSTEM:\r\n[PROCESS] \\Device\\HarddiskVolume4\\Program Files\\Example\\Player\\bin\\SamplePlayer.exe\r\n[DRIVER] ExampleAudio (AUDIO\\secret)\r\n[SERVICE] C:\\Windows\\System32\\svchost.exe (DoSvc)\r\n\r\nAWAYMODE:\r\n无。\r\n\r\n执行:\r\n[PROCESS] C:\\Windows\\System32\\MoUsoCoreWorker.exe\r\nUSO Worker\r\n\r\nPERFBOOST:\r\n无。\r\n\r\nACTIVELOCKSCREEN:\r\n无。";
   long n=Reading.Now;var a=Sample(n,text);
   Verify(a.Requests.Count==5&&a.Requests.Count(x=>x.Primary)==4,"types");
   Verify(!a.Serialize().Contains("secret")&&!a.Serialize().Contains("Volume4")&&a.Requests[3].Name=="svchost.exe (DoSvc)","privacy & service");
   Verify(SleepSample.Parse(a.Serialize()).Serialize()==a.Serialize()&&SleepSample.Parse("partial")==null,"locale safe & torn row");
   Verify(!SleepSource.Decode("Access denied",new SleepSample()),"permission failure isn't empty");
   string none="DISPLAY:\r\nNone.\r\n\r\nSYSTEM:\r\nNone.\r\n\r\nAWAYMODE:\r\nNone.\r\n";
   Verify(Sample(n,none).Requests.Count==0,"empty");
   var seq=new[]{a,Sample(n+30000,text),Sample(n+62000,none),Sample(n+84000,text),Sample(n+187000,text),new SleepSample{Status="ADMIN"},Sample(n+190000,text)};
   var spans=SleepSpan.Group(seq);
   Verify(spans.Count==20&&spans.Count(s=>s.Seconds==30)==5,"no merging across gaps/errors/cleared requests");
   var fake=SleepSession.Parse("<Event><EventData><Data Name='DurationInUs'>510000000</Data><Data Name='ScreenOffDurationInUs'>220000000</Data><Data Name='SleepDurationInUs'>290000000</Data><Data Name='SleepEntered'>true</Data><Data Name='PowerStateAc'>false</Data><Data Name='SleepEnergyCapacityAtStart'>38970</Data><Data Name='SleepEnergyCapacityAtEnd'>38950</Data><Data Name='DripsResidencyInUs'>278000000</Data></EventData></Event>",DateTime.Now);
   Verify(fake.Entered&&fake.Delay==220&&fake.Asleep==290&&fake.SleepWh==.02&&!fake.WaitWh.HasValue,"kernel session");
   var snap=new SleepSample();SleepSource.Read(snap);Console.WriteLine("OS request read status: "+snap.Status);
   var saved=new List<SleepSample>{a};
   string path=Path.Combine(dir,"requests-"+DateTime.UtcNow.ToString("yyyyMMdd")+".tsv");
   File.WriteAllLines(path,saved.Select(s=>s.Serialize()),new UTF8Encoding(false));
   var report=SleepReport.Load(dir);
   Console.WriteLine("Sessions "+report.Sessions.Count+" History "+report.History.Count+" read error "+report.EventsFailed);
   if(report.Sessions.Count==0)report.Sessions.Add(fake);
   Render(root,report,saved.First());
   Console.WriteLine("PASS render 5 languages x 2 themes x 6 states");
 }
}
