param([string]$OutDir="$PSScriptRoot\bin")
$ErrorActionPreference='Stop'
$null=New-Item -ItemType Directory -Force -Path $OutDir
$dir=(Resolve-Path -LiteralPath $OutDir).Path
$compiler="$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
Push-Location "$PSScriptRoot\.."
try {
    foreach($arch in 'x86','x64'){
        if($arch -eq 'x64' -and ![Environment]::Is64BitOperatingSystem){continue}
        if($arch -eq 'x64'){$compiler=$compiler.Replace('\Framework\','\Framework64\')}
        "Testing $arch"
        & $compiler /utf8output /nologo /optimize+ "/platform:$arch" /r:System.Management.dll "/out:$dir\Checks-$arch.exe" src\Language.cs src\Strings.cs src\Native.cs src\Readings.cs src\PowerMeter.cs src\Engine.cs src\History.cs src\Activity.cs src\Trends.cs src\Options.cs tests\Checks.cs tests\TrendChecks.cs tests\LanguageChecks.cs
        if($LASTEXITCODE){throw '测试编译失败'}
        & "$dir\Checks-$arch.exe" $dir
        if($LASTEXITCODE){throw '断言失败'}
    }
}finally{Pop-Location}
