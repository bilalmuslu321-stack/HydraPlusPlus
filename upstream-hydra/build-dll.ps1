# HydraMenu.dll derleme betigi (Windows, .NET SDK 6+ ve NuGet erisimi gerekir)
param([string]$Configuration = "Release")

$ErrorActionPreference = "Stop"
$proj = Join-Path $PSScriptRoot "src\HydraMenu.csproj"

Write-Host "==> dotnet restore" -ForegroundColor Cyan
dotnet restore $proj
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "==> dotnet build ($Configuration)" -ForegroundColor Cyan
dotnet build $proj -c $Configuration --no-restore
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$dll = Join-Path $PSScriptRoot "src\bin\$Configuration\net6.0\HydraMenu.dll"
if (Test-Path $dll) {
    Write-Host "==> Hazir: $dll" -ForegroundColor Green
    Write-Host "    BepInEx/plugins icine kopyalayin (orijinal Hydra.dll ile birlikte kullanmayin)."
    Write-Host "    Muzik calar icin NAudio.Core.dll, NAudio.Wasapi.dll, NAudio.WinMM.dll dosyalarini da ayni klasore kopyalayin."
} else {
    Write-Warning "Derleme basarili gorunuyor ama DLL bulunamadi: $dll"
    exit 1
}
