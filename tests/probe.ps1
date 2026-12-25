param([string]$OutFile="$PSScriptRoot\hardware-$(Get-Date -Format yyyyMMdd-HHmmss).csv")
$ErrorActionPreference='Continue'
$null=[Windows.Devices.Power.Battery,Windows.Devices.Power,ContentType=WindowsRuntime]
$null=[Windows.Devices.Power.BatteryReport,Windows.Devices.Power,ContentType=WindowsRuntime]
$b=[Windows.Devices.Power.Battery]::AggregateBattery
$r=$b.GetReport(); $r | Format-List *
$sw=[Diagnostics.Stopwatch]::StartNew()
for($i=0;$i -le 66;$i++){
  $s=Get-CimInstance -Namespace root\wmi BatteryStatus
  $r=$b.GetReport()
  $row=[pscustomobject]@{Time=[DateTimeOffset]::Now.ToString('o');Seconds=[math]::Round($sw.Elapsed.TotalSeconds,3);AC=$s.PowerOnline;Charging=$s.Charging;Discharging=$s.Discharging;mW=$s.ChargeRate;OutmW=$s.DischargeRate;mV=$s.Voltage;mWh=$s.RemainingCapacity;RTstatus=[string]$r.Status;RTmW=$r.ChargeRateInMilliwatts;RTmWh=$r.RemainingCapacityInMilliwattHours;Full=$r.FullChargeCapacityInMilliwattHours;Design=$r.DesignCapacityInMilliwattHours}
  $row | Export-Csv -Path $OutFile -Append -NoTypeInformation -Encoding UTF8
  if($i%15 -eq 0){ $row | Format-Table -AutoSize }
  if($i -lt 66){Start-Sleep -Milliseconds ([math]::Max(1,1000*($i+1)-[int]$sw.ElapsedMilliseconds))}
}
