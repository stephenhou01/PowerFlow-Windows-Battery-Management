using System;
using System.Runtime.InteropServices;
using PowerFlow;
class Inspect {
static void Row(string n,int[] d){ Console.WriteLine(n+" "+(d==null?"unavailable win32="+Marshal.GetLastWin32Error():string.Join(" ",d))); }
static void Main(){
 Native.Power p; Native.GetSystemPowerStatus(out p);
 Console.WriteLine(DateTimeOffset.Now.ToString("o")+" AC="+p.AC+" Flags="+p.Flags+" Percent="+p.Percent+" Life="+p.Life);
 foreach(var h in Native.Open())using(h){int t=Native.Tag(h); Console.WriteLine("tag "+t);Row("info",Native.Info(h,t,0));Row("status",Native.Status(h,t));Row("temperature",Native.Info(h,t,2));Row("life",Native.Info(h,t,3));}
 try{var t=Type.GetType("Windows.Devices.Power.Battery, Windows.Devices.Power, ContentType=WindowsRuntime",true);
 object b=t.GetProperty("AggregateBattery").GetValue(null,null); object r=t.GetMethod("GetReport").Invoke(b,null);
 foreach(var a in r.GetType().GetProperties()) Console.WriteLine(a.Name+" "+a.GetValue(r,null));} catch(Exception ex){Console.WriteLine(ex);}
}
}
