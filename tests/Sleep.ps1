$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot\.."
try{
    $out=Join-Path $PSScriptRoot ("bin\sleep-"+[guid]::NewGuid().ToString("N"))
    New-Item -ItemType Directory $out -Force | Out-Null
    & "$env:windir\Microsoft.NET\Framework\v4.0.30319\csc.exe" /nologo /platform:x86 /r:System.Management.dll /optimize+ /main:SleepChecks "/out:$out\SleepChecks.exe" /resource:PowerTasks.xml,PowerTasks.xml src\*.cs tests\SleepChecks.cs
    if($LASTEXITCODE){throw 'Test build failed'}
    & "$out\SleepChecks.exe" $out
    if($LASTEXITCODE){throw 'Checks failed'}
}finally{Pop-Location}
