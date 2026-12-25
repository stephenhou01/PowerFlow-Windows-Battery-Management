using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace PowerFlow {
internal enum Mode { Unknown, Charge, Drain, Paused, Full, OnACDrain, Protected, OnBattery }
internal sealed class Reading {
    public long Time;
    public double? Watts, Voltage, Wh, Full, Design, Temp, Percent, Input;
    public static double? LoadWithLosses(double? input,double? battery){
        if(!input.HasValue || !battery.HasValue || input<=0 || battery>input || double.IsNaN(input.Value) || double.IsInfinity(input.Value))return null;
        return input-battery;
    }
    public int? Cycles, Limit, Life;
    public int Packs;
    public bool? AC;
    public bool Charging, Discharging, Relative;
    public string PackKey;
    string source;
    public string Source {
        get{return source==null?L.NoSensor:source=="Win32.Power"?L.SystemPower:source;}
        set{source=value;}
    }
    public double? Amps {get {return Voltage>0 && Watts.HasValue ? Math.Abs(Watts.Value)/Voltage : null;}}
    public double? Health {get {return Design>0 ? Full*100/Design : null;}}
    public int DisplayPct {get {return Percent.HasValue?Math.Min(100,Math.Max(0,(int)Math.Round(Percent.Value,MidpointRounding.AwayFromZero))):-1;}}
    // The OS gauge is commonly an integer. Only derive extra digits from
    // absolute energy reported for this sample. Never extrapolate between reads.
    public double? ChargePercent {
        get {
            if(State!=Mode.Charge || Relative || !(Full>0) || !(Wh>=0) || Wh>Full || double.IsInfinity(Full.Value))return null;
            return 100.0*Wh.Value/Full.Value;
        }
    }
    public double? GaugePercent {get{return ChargePercent??Percent;}}
    public string GaugeLabel {
        get {
            double? value=ChargePercent;
            if(value.HasValue)return value.Value.ToString("0.0000",System.Globalization.CultureInfo.CurrentCulture)+"%";
            return DisplayPct>=0?DisplayPct+"%":"—";
        }
    }
    public Mode State {
        get {
            if(Watts<0 || (Discharging && !(Watts>0))) return AC==true?Mode.OnACDrain:Mode.Drain;
            if(Watts>0 || Charging) return Mode.Charge;
            if(AC==true && Percent>=99.5) return Mode.Full;
            if(AC==true && Limit.HasValue && Percent>=Limit.Value-0.5) return Mode.Protected;
            if(!Percent.HasValue && !Watts.HasValue) return Mode.Unknown;
            return AC==true?Mode.Paused:AC==false?Mode.OnBattery:Mode.Unknown;
        }
    }
    public static string Label(Mode m){
        switch(m){
            case Mode.Charge:return L.Charging;
            case Mode.Drain:return L.Draining;
            case Mode.OnACDrain:return L.PlugDrain;
            case Mode.Full:return L.Full;
            case Mode.Protected:return L.LimitReached;
            case Mode.Paused:return L.Paused;
            case Mode.OnBattery:return L.Mobile;
            default:return L.NoReading;
        }
    }
    public static long Now {get{return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();}}
    public static DateTime Local(long ms){return DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime;}
    public static double? Unit(int? n, bool zero){return n.HasValue && (zero?n>=0:n>0) && n<10000000 ? n/1000.0:null;}
    public static double? Rate(int? n){return n.HasValue && Math.Abs((long)n.Value)<1000000 ? n/1000.0 : null;}
    public static double? Temperature(int? n){return n>=2232&&n<=3932 ? Math.Round(n.Value/10.0-273.15,1,MidpointRounding.AwayFromZero):(double?)null;}
    public static Reading Total(List<Reading> all){
        if(all.Count==0)return null;
        var a=all[0]; a.Packs=all.Count;
        if(a.Cycles<=0)a.Cycles=null;
        if(all.Count==1)return a;
        a.PackKey=all.All(b=>!string.IsNullOrEmpty(b.PackKey)) ? string.Join("-",all.Select(b=>b.PackKey).OrderBy(s=>s,StringComparer.Ordinal)):null;
        // Never sum voltages or report the cycle count of just one pack as the total.
        foreach(var b in all.Skip(1)){
            a.Relative|=b.Relative;
            a.Watts+=b.Watts; a.Wh+=b.Wh; a.Full+=b.Full; a.Design+=b.Design;
            a.AC=a.AC==true||b.AC==true; a.Charging|=b.Charging; a.Discharging|=b.Discharging;
            a.Voltage=null; a.Temp=null; a.Cycles=null;
        }
        return a;
    }
}
internal interface IBatteryProvider:IDisposable { Reading Read(); }
internal sealed class DriverProvider : IBatteryProvider {
    List<SafeFileHandle> handles;
    long nextScan;
    readonly Dictionary<SafeFileHandle,KeyValuePair<int,string>> keys=new Dictionary<SafeFileHandle,KeyValuePair<int,string>>();
    public void Dispose(){ if(handles!=null)foreach(var h in handles)h.Dispose(); handles=null; }
    public Reading Read(){
        if(handles==null || Reading.Now>=nextScan){
            Dispose(); keys.Clear(); handles=Native.Open(); nextScan=Reading.Now+60000;
        }
        var packs=new List<Reading>();
        foreach(var h in handles){
            int t=Native.Tag(h); if(t==0)continue;
            var d=Native.Info(h,t,0);
            if(d==null){nextScan=0;return null;}
            if(d[0]>=0 || (d[0]&0x20000000)!=0)continue;
            var s=Native.Status(h,t);
            if(s==null){nextScan=0;return null;}
            var temp=Native.Info(h,t,2);
            bool rel=(d[0]&0x40000000)!=0;
            var a=new Reading{Source="Win32 · IOCTL",Relative=rel,AC=(s[0]&1)!=0,Charging=(s[0]&4)!=0,Discharging=(s[0]&2)!=0,
                Voltage=Reading.Unit(s[2],false),Cycles=d[8]>0?(int?)d[8]:null,Temp=temp==null?null:Reading.Temperature(temp[0])};
            if(!rel){
                a.Wh=Reading.Unit(s[1],true); a.Full=Reading.Unit(d[4],false);
                a.Design=Reading.Unit(d[3],false); a.Watts=Reading.Rate(s[3]);
            } else if(d[4]>0 && s[1]>=0)a.Percent=100.0*s[1]/d[4];
            if(!keys.ContainsKey(h) || keys[h].Key!=t)keys[h]=new KeyValuePair<int,string>(t,Native.PackKey(h,t));
            a.PackKey=keys[h].Value;
            packs.Add(a);
        }
        return Reading.Total(packs);
    }
}
internal sealed class RuntimeProvider:IBatteryProvider {
    object battery;
    Type type;
    public void Dispose(){battery=null;}
    public Reading Read(){
        if(battery==null){
            type=Type.GetType("Windows.Devices.Power.Battery, Windows.Devices.Power, ContentType=WindowsRuntime",true);
            battery=type.GetProperty("AggregateBattery").GetValue(null,null);
        }
        var r=type.GetMethod("GetReport").Invoke(battery,null);
        Func<string,object> get=key=>r.GetType().GetProperty(key).GetValue(r,null);
        string state=get("Status").ToString();
        if(state=="NotPresent")return null;
        return new Reading{Source="WinRT · BatteryReport",Charging=state=="Charging",Discharging=state=="Discharging",
            Watts=Reading.Rate((int?)get("ChargeRateInMilliwatts")), Wh=Reading.Unit((int?)get("RemainingCapacityInMilliwattHours"),true),
            Design=Reading.Unit((int?)get("DesignCapacityInMilliwattHours"),false),Full=Reading.Unit((int?)get("FullChargeCapacityInMilliwattHours"),false)};
    }
}
internal sealed class WmiProvider:IBatteryProvider {
    long next; Reading cached;
    public void Dispose(){}
    internal static List<Dictionary<string,object>> Rows(string ns,string cls){
        var list=new List<Dictionary<string,object>>();
        try{
            using(var query=new ManagementObjectSearcher(ns,"SELECT * FROM "+cls)){
                query.Options.Timeout=TimeSpan.FromSeconds(3);
                using(var rows=query.Get())foreach(ManagementObject r in rows)using(r){
                    var map=new Dictionary<string,object>(StringComparer.OrdinalIgnoreCase);
                    foreach(PropertyData p in r.Properties)map[p.Name]=p.Value;
                    list.Add(map);
                }
            }
        }catch(Exception){}
        return list;
    }
    internal static int? Field(Dictionary<string,object> row,string key){
        object o; int v;
        if(row!=null && row.TryGetValue(key,out o)){
            if(key=="Capabilities" && o is uint)return unchecked((int)(uint)o);
            if(int.TryParse(Convert.ToString(o),out v))return v;
        }
        return null;
    }
    public Reading Read(){
        if(Reading.Now<next)return cached==null?null:new Reading{Source=cached.Source,AC=cached.AC,Watts=cached.Watts,Wh=cached.Wh,Full=cached.Full,Design=cached.Design,Cycles=cached.Cycles,Temp=cached.Temp,Voltage=cached.Voltage,Charging=cached.Charging,Discharging=cached.Discharging,Packs=cached.Packs,Relative=cached.Relative};
        next=Reading.Now+15000; cached=null;
        const string root=@"root\wmi";
        var rows=Rows(root,"BatteryStatus"); if(rows.Count==0)return null;
        var packs=new List<Reading>();
        foreach(var row in rows){
            if(!row.ContainsKey("InstanceName"))continue;
            Func<string,string,int?> read=(cls,key)=>Field(Rows(root,cls).FirstOrDefault(r=>r.ContainsKey("InstanceName")&&Equals(r["InstanceName"],row["InstanceName"])),key);
            bool ch=Equals(row["Charging"],true), dis=Equals(row["Discharging"],true);
            var flags=read("BatteryStaticData","Capabilities");
            bool relative=(flags.GetValueOrDefault()&0x40000000)!=0;
            var a=new Reading{Source="WMI · BatteryStatus",Relative=relative,Charging=ch,Discharging=dis,
                AC=Equals(row["PowerOnline"],true), Voltage=Reading.Unit(Field(row,"Voltage"),false),
                Temp=Reading.Temperature(read("BatteryTemperature","Temperature")),Cycles=read("BatteryCycleCount","CycleCount")};
            if(!relative){
                a.Watts=Reading.Rate(dis?-Field(row,"DischargeRate"):Field(row,"ChargeRate"));
                a.Wh=Reading.Unit(Field(row,"RemainingCapacity"),true);
                a.Design=Reading.Unit(read("BatteryStaticData","DesignedCapacity"),false);
                a.Full=Reading.Unit(read("BatteryFullChargedCapacity","FullChargedCapacity"),false);
            }
            packs.Add(a);
        }
        cached=Reading.Total(packs); return cached;
    }
}
internal interface IVendor {int? ChargeStop();}
internal sealed class Lenovo:IVendor {
    public int? ChargeStop(){
        var rows=WmiProvider.Rows(@"root\Lenovo","Lenovo_Battery");
        if(rows.Count!=1)return null;
        var r=rows[0];
        foreach(string k in new[]{"StopChargingThreshold","ChargeStopThreshold","StopChargeThreshold"}){
            int? p=WmiProvider.Field(r,k);
            if(p>=40 && p<100 && !r.Any(f=>f.Key.IndexOf("Threshold",StringComparison.OrdinalIgnoreCase)>=0 && Equals(f.Value,false)))return p;
        }
        return null;
    }
}
internal sealed class WindowsProvider:IBatteryProvider {
    PowerMeter meter=new PowerMeter();
    DriverProvider driver=new DriverProvider();
    RuntimeProvider rt=new RuntimeProvider();
    WmiProvider wmi=new WmiProvider();
    IVendor vendor;
    int? limit;
    long retry;
    internal static string Bios(string name){try{return Convert.ToString(Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\BIOS",name,""));}catch{return "";}}
    internal static string Model {get {string f=Bios("SystemFamily");return (string.IsNullOrWhiteSpace(f)?Bios("SystemManufacturer"):f)+"  "+Bios("SystemProductName");}}
    public WindowsProvider(){if(Bios("SystemManufacturer").ToUpperInvariant().Contains("LENOVO"))vendor=new Lenovo();}
    public void Dispose(){driver.Dispose();rt.Dispose();wmi.Dispose();}
    static Reading Try(IBatteryProvider p){try{return p.Read();}catch{return null;}}
    public Reading Read(){
        Native.Power p; bool ok=Native.GetSystemPowerStatus(out p);
        Reading a=Try(driver);
        if(a==null){
            a=Try(rt);
            var extra=Try(wmi);
            if(a==null || (extra!=null && extra.Watts.HasValue)) {
                if(extra!=null && a!=null && !extra.Relative){extra.Design=extra.Design??a.Design;extra.Full=extra.Full??a.Full;}
                a=extra??a;
            }
            if(a!=null && extra!=null && a!=extra){a.Voltage=extra.Voltage;a.Cycles=extra.Cycles;a.Temp=extra.Temp;a.Packs=extra.Packs;}
        }else if(!a.Relative && (!a.Watts.HasValue || !a.Design.HasValue || !a.Full.HasValue || !a.Wh.HasValue)){
            var more=Try(rt);
            if(more!=null){
                a.Design=a.Design??more.Design;a.Full=a.Full??more.Full;a.Wh=a.Wh??more.Wh;
                if(a.Watts==null && more.Charging==a.Charging && more.Discharging==a.Discharging){a.Watts=more.Watts;a.Source+=" + WinRT";}
            }
        }
        if(a==null)a=new Reading();
        if(ok){
            if(p.AC<=1)a.AC=p.AC==1;
            if(p.Percent<=100 && p.Flags!=128){
                a.Percent=p.Percent;if(a.Packs==0 && !a.Wh.HasValue)a.Source="Win32.Power";
                if(p.Flags!=255 && (p.Flags&8)!=0 && !a.Watts.HasValue)a.Charging=true;
            }
            if(p.Life>0 && p.Life<604800)a.Life=(p.Life+59)/60;
        }
        if(!a.Percent.HasValue && a.Full>0)a.Percent=100*a.Wh/a.Full;
        if(a.Percent.HasValue)a.Percent=Math.Min(100,Math.Max(0,a.Percent.Value));
        if(vendor!=null && Reading.Now>=retry){retry=Reading.Now+600000;try{limit=vendor.ChargeStop();}catch{limit=null;}}
        a.Limit=limit; a.Input=meter.Read(a.AC); a.Time=Reading.Now;
        return a;
    }
}
}
