using System;
using System.IO;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using PowerFlow;
// Dedicated off-screen layout exercise. Real sensors, separate data directory.
class Layout {
    [STAThread]static void Main(string[] args){
        var dir=Path.GetFullPath(args[0]);Directory.CreateDirectory(dir);
        Application.EnableVisualStyles();
        const BindingFlags priv=BindingFlags.NonPublic|BindingFlags.Instance;
        var type=typeof(Controller);
        type.GetField("home",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,dir);
        using(var host=(Controller)Activator.CreateInstance(type,priv,null,new object[]{-1},null)){
            using(var provider=new WindowsProvider()){
                var a=provider.Read();host.Engine.Add(a,0,true);host.History.Track(new Reading(),a,null,true);
                Console.WriteLine("Real driver sample: "+a.Time+" "+a.Watts+" W");
            }
            using(var panel=new PanelWindow(host)){
                panel.MaximumSize=new Size(2600,1600);var _=panel.Handle;
                foreach(var zoom in new[]{100,125,150,175,200}){
                    float k=zoom/100f;
                    var area=Screen.PrimaryScreen.WorkingArea;
                    typeof(Surface).GetMethod("Fit",priv).Invoke(panel,new object[]{k,area});
                    if(panel.Height>area.Height||panel.Width>area.Width)throw new Exception("Does not fit working area");
                    // A 1324px window cannot be physically hosted on a 1080px display. Paint the full layout off-screen as well.
                    typeof(Surface).GetField("ScaleUI",priv).SetValue(panel,k);
                    int width=(int)Math.Round(372*k),height=(int)Math.Round(662*k);
                    foreach(int i in new[]{0,1,2,3,4,6,7}){
                        panel.Go(i);
                        using(var b=new Bitmap(width,height))using(var g=Graphics.FromImage(b)){
                            typeof(PanelWindow).GetMethod("OnPaint",priv).Invoke(panel,new object[]{new PaintEventArgs(g,new Rectangle(0,0,width,height))});
                            b.Save(Path.Combine(dir,"dpi"+zoom+"-"+i+".png"),System.Drawing.Imaging.ImageFormat.Png);
                        }
                    }
                    Console.WriteLine("PASS "+zoom+"% "+panel.Width+"x"+panel.Height+" fitted; offscreen "+width+"x"+height+" 7 pages");
                }
            }
            type.GetMethod("Cleanup",priv).Invoke(host,null);
        }
    }
}
