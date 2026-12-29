param([ValidateSet('x86','x64','anycpu')][string]$Platform='x86',[string]$Destination = "$PSScriptRoot\bin")
$ErrorActionPreference='Stop'
$compiler="$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if ($Platform -ne 'x86' -and [Environment]::Is64BitOperatingSystem) { $compiler=$compiler.Replace('\Framework\','\Framework64\') }
if(!(Test-Path $compiler)){throw '需要 Windows .NET Framework 4.8 的 C# 编译器'}
$null=New-Item -ItemType Directory -Force -Path $Destination
$dir=(Resolve-Path -LiteralPath $Destination).Path
Push-Location $PSScriptRoot
try {
    $common=@('/nologo','/utf8output','/optimize+','/codepage:65001','/warn:4','/r:System.Management.dll')
    & $compiler @common /target:exe "/out:$dir\MakeIcon.exe" tools\MakeIcon.cs src\Drawing.cs src\Language.cs src\Strings.cs src\Native.cs src\Readings.cs src\PowerMeter.cs
    if($LASTEXITCODE){throw '图标编译失败'}
    & "$dir\MakeIcon.exe" "$dir\PowerFlow.ico"
    if($LASTEXITCODE){throw '图标生成失败'}
    & $compiler @common /target:winexe "/platform:$Platform" "/win32icon:$dir\PowerFlow.ico" /win32manifest:src\PowerFlow.manifest /resource:PowerTasks.xml,PowerTasks.xml "/out:$dir\PowerFlow.exe" src\*.cs
    if($LASTEXITCODE){throw '编译失败'}
    & $compiler @common /target:winexe "/platform:$Platform" "/win32icon:$dir\PowerFlow.ico" /win32manifest:src\PowerFlow.manifest "/resource:$dir\PowerFlow.exe,PowerFlow.exe" "/out:$dir\PowerFlow-Setup.exe" Setup.cs
    if($LASTEXITCODE){throw 'Setup build failed'}
    Get-Item -LiteralPath "$dir\PowerFlow.exe" | Select-Object FullName,Length
} finally {Pop-Location}
