param([int]$Seconds=65,[string]$OutFile='perf.csv',[int]$ProcessId=(Get-Process -Name PowerFlow | Select-Object -First 1).Id)
$ErrorActionPreference='Stop'
if(-not ('ProcessMeter' -as [type])) {
Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class ProcessMeter {
 [DllImport("user32.dll", CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string c,string title);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr window);
 public static bool Visible(string name){return IsWindowVisible(FindWindow(null,name));}
 [DllImport("kernel32.dll")]static extern bool QueryProcessCycleTime(IntPtr p,out ulong value);
 [DllImport("kernel32.dll")]static extern bool GetProcessIoCounters(IntPtr p,[Out]ulong[] v);
 public static ulong Cycles(IntPtr h){ulong c;QueryProcessCycleTime(h,out c);return c;}
 public static ulong Writes(IntPtr h){ulong[] v=new ulong[6];GetProcessIoCounters(h,v);return v[4];}
}
"@
}
$logical=[Environment]::ProcessorCount
$p=Get-Process -Id $ProcessId
$baseCycles=[ProcessMeter]::Cycles($p.Handle)
$baseWrites=[ProcessMeter]::Writes($p.Handle)
$clock=[Diagnostics.Stopwatch]::StartNew()
$cpu=$p.TotalProcessorTime.TotalMilliseconds
$rows=for($i=0;$i -le $Seconds;$i++){
    $p.Refresh()
    if($p.HasExited){throw 'Process exited'}
    [pscustomobject]@{Local=[DateTimeOffset]::Now.ToString("o");Seconds=[math]::Round($clock.Elapsed.TotalSeconds,4);Pid=$p.Id;CPUms=[math]::Round($p.TotalProcessorTime.TotalMilliseconds-$cpu,5);Logical=$logical;WorkingMiB=[math]::Round($p.WorkingSet64/1MB,3);PrivateMiB=[math]::Round($p.PrivateMemorySize64/1MB,3);Handles=$p.HandleCount;Threads=$p.Threads.Count;Panel=[ProcessMeter]::Visible("PowerFlow");Mini=[ProcessMeter]::Visible("PowerFlow Mini");Cycles=([ProcessMeter]::Cycles($p.Handle)-$baseCycles);WriteBytes=([ProcessMeter]::Writes($p.Handle)-$baseWrites)}
    if($i -lt $Seconds){Start-Sleep -Milliseconds ([math]::Max(1,($i+1)*1000-[int]$clock.ElapsedMilliseconds))}
}
$rows | Export-Csv -NoTypeInformation -Encoding UTF8 -LiteralPath $OutFile
$rows[-1] | Format-List *
$rows | Measure-Object WorkingMiB -Minimum -Maximum -Average
"CPU: $([math]::Round($rows[-1].CPUms/10/$logical/$rows[-1].Seconds,5))%"
