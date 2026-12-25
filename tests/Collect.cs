using System;
using System.IO;
using System.Threading;
using PowerFlow;
class Collect {
    static void Main(string[] args){
        Console.OutputEncoding=System.Text.Encoding.UTF8;var e=new Engine();
        using(var db=new History(Path.Combine(args[0],"history.db"),e))
        using(var provider=new WindowsProvider()){
            Console.WriteLine("SQLite open="+db.Ready);
            for(int i=0;i<600 && !File.Exists(Path.Combine(args[0],"stop"));i++){
                var a=provider.Read();e.Add(a,0,i==0);db.Record(e);
                Console.WriteLine("{0:o} {1} {2} W {3}% {4}V {5}Wh {6} cycles {7} min dbError={8}",DateTimeOffset.Now,a.Source,a.Watts,a.Percent,a.Voltage,a.Wh,a.Cycles,e.Minutes,db.WriteFailed);
                Thread.Sleep(3000);
            }
        }
    }
}
