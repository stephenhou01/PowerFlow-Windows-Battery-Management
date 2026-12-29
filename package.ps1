param([string]$Destination="$PSScriptRoot\dist",[ValidateSet('x86','x64','anycpu')][string]$Platform='x86')
$ErrorActionPreference='Stop'
$null=New-Item -ItemType Directory -Path $Destination -Force
$root=(Resolve-Path -LiteralPath $Destination).Path
& "$PSScriptRoot\build.ps1" -Platform $Platform
$stage=Join-Path $PSScriptRoot "bin\portable"
$null=New-Item -ItemType Directory -Path $stage -Force
Copy-Item "$PSScriptRoot\bin\PowerFlow.exe" -Destination $root -Force
Copy-Item "$PSScriptRoot\bin\PowerFlow.exe" -Destination $stage -Force
Copy-Item "$PSScriptRoot\docs\quickstart.md" -Destination "$stage\README.md" -Force
'Keep this marker for portable data in .\Data. Extract to a writable folder.' | Set-Content -LiteralPath "$stage\portable.txt" -Encoding UTF8
Compress-Archive -LiteralPath "$stage\PowerFlow.exe","$stage\README.md","$stage\portable.txt" -DestinationPath "$root\PowerFlow-Portable.zip" -Force
Copy-Item "$PSScriptRoot\bin\PowerFlow-Setup.exe" -Destination $root -Force
$hashes=Get-FileHash "$root\PowerFlow.exe","$root\PowerFlow-Portable.zip","$root\PowerFlow-Setup.exe" -Algorithm SHA256

$hashes | ForEach-Object { $_.Hash.ToLowerInvariant()+'  '+[IO.Path]::GetFileName($_.Path) } | Set-Content -LiteralPath "$root\SHA256SUMS.txt" -Encoding ASCII
$hashes