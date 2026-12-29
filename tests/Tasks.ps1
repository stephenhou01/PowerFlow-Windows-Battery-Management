$ErrorActionPreference='Stop'
Push-Location -LiteralPath "$PSScriptRoot\.."
try {
    $root=Join-Path (Get-Location).Path ('testoutput\tasks-'+[guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $root -Force | Out-Null
    & "$env:windir\Microsoft.NET\Framework\v4.0.30319\csc.exe" /nologo /codepage:65001 /platform:x86 /r:System.Management.dll /optimize+ /define:CHECKLAYOUT /main:TaskChecks "/out:$root\TaskChecks.exe" /resource:PowerTasks.xml,PowerTasks.xml src\*.cs tests\TaskChecks.cs
    if($LASTEXITCODE){throw 'Task build failed'}
    & "$root\TaskChecks.exe" $root
    if($LASTEXITCODE){throw 'Task tests failed'}
    Write-Output $root
}finally{Pop-Location}
