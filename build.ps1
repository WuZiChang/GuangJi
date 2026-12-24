$ErrorActionPreference = "Stop"

$projectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$msbuild = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe"
$project = Join-Path $projectRoot "WallpaperJournal.csproj"

& $msbuild $project /p:Configuration=Release /p:Platform=AnyCPU /p:DebugType=None /p:DebugSymbols=false /v:minimal

if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE."
}

$compiledExe = Join-Path $projectRoot "bin\Release\WallpaperJournal.exe"
$launcherExe = Join-Path $projectRoot "光迹·壁纸日记.exe"

Copy-Item -LiteralPath $compiledExe -Destination $launcherExe -Force

Write-Host "Built: $launcherExe"

