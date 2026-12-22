#!/usr/bin/env bash
# HydraMenu.dll derleme betigi (Linux/macOS, .NET SDK 6+ ve NuGet erisimi gerekir)
set -euo pipefail
cd "$(dirname "$0")"

CONFIG="${1:-Release}"

echo "==> dotnet restore"
dotnet restore src/HydraMenu.csproj

echo "==> dotnet build ($CONFIG)"
dotnet build src/HydraMenu.csproj -c "$CONFIG" --no-restore

echo "==> Hazir: src/bin/$CONFIG/net6.0/HydraMenu.dll"
echo "    BepInEx/plugins icine kopyalayin (orijinal Hydra.dll ile birlikte kullanmayin)."
echo "    Muzik calar icin NAudio.Core.dll, NAudio.Wasapi.dll, NAudio.WinMM.dll dosyalarini da ayni klasore kopyalayin."
