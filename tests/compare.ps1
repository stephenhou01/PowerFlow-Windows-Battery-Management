param([string]$OutFile="$PSScriptRoot\compare-$(Get-Date -Format yyyyMMdd-HHmmss).csv")
$compiler="$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
& $compiler /nologo /utf8output /optimize+ "/out:$PSScriptRoot\Inspect.exe" "$PSScriptRoot\Inspect.cs" "$PSScriptRoot\..\src\Native.cs"
if($LASTEXITCODE){throw '检测工具编译失败'}
for($i=0;$i -lt 42;$i++){
    $data=& "$PSScriptRoot\Inspect.exe"
    $w=Get-CimInstance -Namespace root\wmi BatteryStatus
    $status=($data -match '^status ')[0].Split(' ')
    [pscustomobject]@{Time=$data[0].Split(' ')[0]; IOmW=$status[4]; IOmWh=$status[2]; IOmV=$status[3]; WmW=$w.ChargeRate-$w.DischargeRate; WmWh=$w.RemainingCapacity; WmV=$w.Voltage; RTmW=($data -match '^ChargeRate')[0].Split(' ')[1]; RTmWh=($data -match '^RemainingCapacity')[0].Split(' ')[1]} | Export-Csv $OutFile -NoTypeInformation -Append -Encoding UTF8
    Start-Sleep -Milliseconds 2800
}
