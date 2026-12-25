param([int]$Samples=26,[string]$OutFile='observations.csv')
$ErrorActionPreference='Stop'
$proc=(Get-Process -Name PowerFlow | Select-Object -First 1)
$rows=for($i=0;$i -lt $Samples;$i++){
  $proc.Refresh()
  if($proc.HasExited){break}
  $s=Get-CimInstance -Namespace root\wmi BatteryStatus
  $net=@(& "$env:WINDIR\System32\netstat.exe" -ano | Where-Object {$_ -match ('\s'+$proc.Id+'\s*$')})
  [pscustomobject]@{At=[DateTimeOffset]::Now.ToString('o');PID=$proc.Id;Online=$s.PowerOnline;Charging=$s.Charging;Discharging=$s.Discharging;ChargeRate=$s.ChargeRate;DischargeRate=$s.DischargeRate;Remaining=$s.RemainingCapacity;NetworkEndpoints=$net.Count}
  if($i -lt $Samples-1){Start-Sleep -Milliseconds 2950}
}
$rows|Export-Csv -LiteralPath $OutFile -NoTypeInformation -Encoding UTF8
