using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Globalization;
using PowerFlow;

internal static class LanguageChecks {
    internal static void Run(string root,Action<string,bool> check){
        check("windows-english",L.Resolve("auto","en-GB")=="en");
        check("windows-chinese",L.Resolve(null,"zh-Hans-CN")=="zh" && L.Resolve("auto","zh-TW")=="zh");
        check("windows-french",L.Resolve("auto","fr-CA")=="fr");
        check("windows-spanish",L.Resolve("auto","es-MX")=="es");
        check("windows-japanese",L.Resolve("auto","ja-JP")=="ja");
        check("windows-unsupported",L.Resolve("auto","de-DE")=="en");
        check("override-wins",L.Resolve("fr","en-CA")=="fr");
        check("invalid-override",L.Resolve("bad-input","ja")=="ja");
        string dir=Path.Combine(root,"lang-"+Guid.NewGuid());Directory.CreateDirectory(dir);
        string path=Path.Combine(dir,"settings.ini");
        File.WriteAllLines(path,new[]{"theme=2","target=90","trackApps=0","mini=1"});
        var o=new Options(dir);
        check("legacy-automatic",o.Language=="auto" && o.Mini && !o.TrackApps);
        var e=new Engine();
        var r=new Reading{Time=Reading.Now,Watts=15,Full=50,Wh=25,Design=55,AC=true,Charging=true};
        e.Add(r,80,true);
        var sequence=new[]{"zh","en","fr","es","ja"};
        var labels=new[]{"正在充电","Charging","En charge","Cargando","充電中"};
        for(int i=0;i<sequence.Length;i++){
            string code=sequence[i];
            o.Language=code;o.Save();o=new Options(dir);
            check("save-"+code,o.Language==code && o.Theme==2 && o.Mini && !o.TrackApps && o.Target==90);
            L.Use(o.Language);
            check("label-"+code,Reading.Label(Mode.Charge)==labels[i] && e.Forecast.Contains("80") && e.Estimate==L.Instant);
            bool comma=code=="fr" || code=="es";
            check("gauge-"+code,r.GaugeLabel==(comma?"50,0000%":"50.0000%"));
            bool ok=true;
            foreach(var prop in typeof(L).GetProperties(BindingFlags.Static|BindingFlags.NonPublic)){
                if(prop.PropertyType!=typeof(string) || prop.Name=="TimeSpace" || prop.Name=="CurrentName")continue;
                string text=(string)prop.GetValue(null,null);
                if((String.IsNullOrEmpty(text)&&prop.Name!="CycleUnit") ||
                   (i>=1 && i<=3 && text.Any(c=>c>='\u4e00' && c<='\u9fff')))ok=false;
                string.Format(CultureInfo.InvariantCulture,text,"x","y","z");
            }
            check("catalog-"+code,ok);
            check("runtime-prediction-"+code,e.Minutes==60 && e.Forecast.Contains(e.When));
        }
        o.Language="auto";o.Save();check("restore-auto",new Options(dir).Language=="auto");
        string dbpath=Path.Combine(dir,"language.db");
        var t=Reading.Now;
        L.Use("fr");
        using(var db=new History(dbpath,new Engine())){
            db.Track(new Reading(),new Reading{Time=t,Full=47.125,Design=50.25},null,true);
            db.Flush();
        }
        L.Use("es");
        using(var db=new History(dbpath,new Engine())){
            db.Track(new Reading(),new Reading{Time=t+5,Full=47.25,Design=50.25},null,true);
            check("db-uses-invariant-values",Math.Abs(db.Wear(0).DeltaWh-.125)<.000001);
        }
        File.Delete(path);File.Delete(dbpath);
        if(File.Exists(dbpath+"-journal"))File.Delete(dbpath+"-journal");
        Directory.Delete(dir);
        L.Use("auto");
    }
}
