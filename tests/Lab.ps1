$ErrorActionPreference='Stop'
Push-Location -LiteralPath "$PSScriptRoot\.."
try{
    $dir=Join-Path $PSScriptRoot ('bin\lab-'+[guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $dir -Force | Out-Null
    $cc="$env:windir\Microsoft.NET\Framework\v4.0.30319\csc.exe"
    foreach($target in 'LabChecks','LabUI'){
        & $cc /nologo /optimize+ /codepage:65001 /platform:x86 /r:System.Management.dll /define:CHECKLAYOUT /resource:PowerTasks.xml,PowerTasks.xml "/main:$target" "/out:$dir\$target.exe" src\*.cs "tests\$target.cs"
        if($LASTEXITCODE){throw "Compiler error in $target"}
        & "$dir\$target.exe" $dir
        if($LASTEXITCODE){throw "$target failed"}
    }
    Write-Output $dir
}finally{Pop-Location}
