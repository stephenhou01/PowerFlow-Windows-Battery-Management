using System;
using System.Management;
using System.Collections.Generic;
namespace PowerFlow {
// Optional whole-system input meter. A battery meter, a power budget and a
// USB-PD contract cannot be used as a measurement of adapter input.
internal sealed class PowerMeter {
    long next;
    double? last;
    public double? Read(bool? ac){
        if(ac!=true){last=null;next=0;return null;}
        long now=Reading.Now;
        if(now<next && next-now<=600000)return last;
        next=now+600000;last=null;
        try{
            using(var search=new ManagementObjectSearcher(@"root\CIMV2\power","SELECT * FROM Win32_PowerMeter")){
                search.Options.Timeout=TimeSpan.FromSeconds(2);
                using(var rows=search.Get()){
                    var accepted=new List<double>();
                    foreach(ManagementObject m in rows)using(m){
                        if(m["MeterType"]==null || Convert.ToInt32(m["MeterType"])!=0 || m["CurrentReading"]==null || m["UnitModifier"]==null)continue;
                        if(Convert.ToString(m["DeviceID"]).IndexOf("PNP0C0A",StringComparison.OrdinalIgnoreCase)>=0)continue;
                        bool system=false;
                        using(var related=m.GetRelated("Win32_ComputerSystem"))foreach(ManagementObject item in related)using(item){system=true;}
                        if(!system)continue;
                        int exponent=Convert.ToInt32(m["UnitModifier"]);
                        double power=Convert.ToDouble(m["CurrentReading"])*Math.Pow(10,exponent);
                        if(power>0 && power<2000)accepted.Add(power);
                    }
                    if(accepted.Count==1){last=accepted[0];next=now+10000;}
                }
            }
        }catch{}
        return last;
    }
}
}
