param([Parameter(Mandatory=$true)][string]$Exe)
$ErrorActionPreference='Stop'
$exePath=(Resolve-Path -LiteralPath $Exe).Path
if(Get-Process -Name PowerFlow -ErrorAction SilentlyContinue){throw '已运行 PowerFlow，请先从托盘退出后再单独测量启动。'}
$timer=[Diagnostics.Stopwatch]::StartNew()
$p=Start-Process $exePath -WindowStyle Hidden -PassThru
$ready=$p.WaitForInputIdle(8000)
$start=$timer.ElapsedMilliseconds
Start-Sleep -Milliseconds 1400
$p.Refresh()
[pscustomobject]@{Time=[DateTimeOffset]::Now.ToString('o');Pid=$p.Id;Idle=$ready;FirstIdleMs=$start;Alive=(-not $p.HasExited);WorkingMiB=[math]::Round($p.WorkingSet64/1MB,3);PrivateMiB=[math]::Round($p.PrivateMemorySize64/1MB,3)}
