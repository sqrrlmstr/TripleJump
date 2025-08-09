param(
    [string]$ValheimDir
)

$ErrorActionPreference = 'Stop'

if (-not $ValheimDir -or -not (Test-Path $ValheimDir)) {
    if ($env:VALHEIM_DIR -and (Test-Path $env:VALHEIM_DIR)) {
        $ValheimDir = $env:VALHEIM_DIR
    } else {
        $candidates = @(
            "$Env:ProgramFiles(x86)\Steam\steamapps\common\Valheim",
            "$Env:ProgramFiles\Steam\steamapps\common\Valheim",
            "$Env:ProgramFiles(x86)\Steam\steamapps\common\Valheim Dedicated Server"
        )
        foreach ($c in $candidates) {
            if (Test-Path $c) { $ValheimDir = $c; break }
        }
    }
}

if (-not $ValheimDir -or -not (Test-Path $ValheimDir)) {
    Write-Host "Could not determine Valheim install path. Pass -ValheimDir or set VALHEIM_DIR env var." -ForegroundColor Yellow
    exit 1
}

Write-Host "Using Valheim directory: $ValheimDir" -ForegroundColor Cyan

$project = Join-Path $PSScriptRoot '..\src\TripleJump\TripleJump.csproj'

& dotnet build $project -c Release -p:VALHEIM_DIR="$ValheimDir"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$built = Join-Path $PSScriptRoot '..\src\TripleJump\bin\Release\TripleJump.dll'
if (Test-Path $built) {
    $dest = Join-Path $ValheimDir 'BepInEx\plugins\TripleJump.dll'
    New-Item -ItemType Directory -Force -Path (Split-Path $dest) | Out-Null
    Copy-Item $built $dest -Force
    Write-Host "Copied to $dest" -ForegroundColor Green
    # Also copy into the package layout
    $pkgDest = Join-Path $PSScriptRoot '..\package\BepInEx\plugins\TripleJump.dll'
    New-Item -ItemType Directory -Force -Path (Split-Path $pkgDest) | Out-Null
    Copy-Item $built $pkgDest -Force
    Write-Host "Copied to package: $pkgDest" -ForegroundColor Green
} else {
    Write-Host "Build succeeded but DLL not found at $built" -ForegroundColor Yellow
}
