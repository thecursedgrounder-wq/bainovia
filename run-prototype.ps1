# Bainovia prototype - build & run helper
# Usage:  powershell -ExecutionPolicy Bypass -File .\run-prototype.ps1
# Requires: Unity 6000.5.6f1 installed and signed in once via Unity Hub (Personal license).

$ErrorActionPreference = "Stop"

$ProjectPath = Join-Path $PSScriptRoot "bainovia-unity"
$UnityVersion = "6000.5.6f1"
$LogPath = Join-Path $PSScriptRoot "build.log"
$ExePath = Join-Path $ProjectPath "Builds\Windows\Bainovia.exe"

function Find-Unity {
    $candidates = @(
        "C:\Program Files\Unity\Hub\Editor\$UnityVersion\Editor\Unity.exe",
        "C:\Program Files\Unity Hub\Editor\$UnityVersion\Editor\Unity.exe",
        "$env:LOCALAPPDATA\Programs\Unity\Hub\Editor\$UnityVersion\Editor\Unity.exe",
        "C:\Users\ismai\UnityEditors\$UnityVersion\Editor\Unity.exe",
        "C:\Users\ismai\UnityEditors\Editor\Unity.exe"
    )
    foreach ($c in $candidates) { if (Test-Path $c) { return $c } }
    $found = Get-ChildItem "C:\Program Files\Unity\Hub\Editor","C:\Program Files\Unity Hub\Editor","C:\Users\ismai\UnityEditors" -Directory -ErrorAction SilentlyContinue |
             Where-Object Name -eq $UnityVersion |
             ForEach-Object { Join-Path $_.FullName "Editor\Unity.exe" } |
             Where-Object { Test-Path $_ } |
             Select-Object -First 1
    return $found
}

$unity = Find-Unity
if (-not $unity) {
    Write-Host "Unity $UnityVersion not found." -ForegroundColor Red
    Write-Host "Install it from Unity Hub (Installs > Add > $UnityVersion), sign in once, then re-run this script."
    exit 1
}
Write-Host "Unity: $unity" -ForegroundColor Cyan

if (Test-Path $LogPath) { Remove-Item $LogPath -Force }

Write-Host "Building prototype scene + Windows player (this can take several minutes)..." -ForegroundColor Yellow
& $unity -batchmode -quit -nographics `
    -projectPath $ProjectPath `
    -executeMethod BainoviaSceneBuilder.FullBuild `
    -logFile $LogPath
$code = $LASTEXITCODE

if (Test-Path $LogPath) {
    Select-String -Path $LogPath -Pattern "BAINOVIA BUILD SUCCEEDED|BUILD FAILED|error CS|Build result" |
        Select-Object -Last 20 | ForEach-Object { $_.Line }
}

if ($code -ne 0 -or -not (Test-Path $ExePath)) {
    Write-Host "Build failed (exit $code). See $LogPath" -ForegroundColor Red
    exit 1
}

Write-Host "Launching $ExePath" -ForegroundColor Green
Start-Process -FilePath $ExePath -WorkingDirectory (Split-Path $ExePath)
