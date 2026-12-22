# How to produce HydraMenu.dll

## Why the DLL could not be built here

The DLL cannot be produced in the environment this copy was authored in; there are three independent blockers:

1. **No .NET SDK.** `dotnet`, `msbuild` and `mono`/`mcs` are not installed, and the SDK can only be obtained from Microsoft's download hosts, which are unreachable there.
2. **No NuGet access.** The project needs `AmongUs.GameLibs.Steam 2026.9.29`, `BepInEx.Unity.IL2CPP 6.0.0-be.735` and `BepInEx.IL2CPP.MSBuild`; `api.nuget.org` and `nuget.bepinex.dev` are blocked from that environment. Without the game assemblies, thousands of types (`PlayerControl`, `ShipStatus`, ...) cannot be resolved.
3. **A GitHub Actions workflow could not be pushed.** The automation token has no `workflows` permission, so committing `.github/workflows/build.yml` is rejected with *"refusing to allow a GitHub App to create or update workflow ... without workflows permission"*.

A "prebuilt DLL" therefore ships with neither the workspace nor the repository. Either of the two paths below produces a real `HydraMenu.dll` in minutes.

## Path A — GitHub Actions (recommended, from the browser)

The workflow file is ready: `.github/workflows/build.yml`. You only have to add it yourself, because the automation token cannot push workflow files.

1. Open the repository on GitHub → **Add file → Create new file**.
2. File name: `.github/workflows/build.yml`
3. Paste the contents of `.github/workflows/build.yml` from the workspace unchanged → **Commit changes** (to `main`).
4. **Actions** tab → *Build HydraMenu* → **Run workflow** (or just push a branch, it triggers automatically).
5. Open the green run, download the **Artifacts → HydraMenu-dll** bundle and unpack it: it contains `HydraMenu.dll`. Copy it into `BepInEx/plugins`.

The workflow also attaches the DLL as a release asset whenever a tag matching `v*` is pushed.

> Note: once the workflow file is in the repository, tell me and I can trigger the run, read the compiler output and fix the source directly (the token is allowed to dispatch runs and read logs). Expect errors on the first build: the 101 modules have never been compiled, only syntax-checked.

## Path B — On your own machine

Requires Windows x64, a current [.NET SDK](https://dotnet.microsoft.com/download) and NuGet access:

```powershell
cd upstream-hydra
.\build-dll.ps1            # or: .\build-dll.ps1 -Configuration Release
# output: src\bin\Release\net6.0\HydraMenu.dll
```

Linux/macOS:

```bash
cd upstream-hydra
./build-dll.sh Release
# output: src/bin/Release/net6.0/HydraMenu.dll
```

The equivalent manual commands:

```powershell
dotnet restore .\src\HydraMenu.csproj
dotnet build   .\src\HydraMenu.csproj -c Release --no-restore
```

## Music player dependencies

The `HydraMusic` songs folder is created automatically when the plugin loads, so no manual folder setup is needed.

The music player decodes songs with **NAudio** (Windows Media Foundation). The three assemblies are **embedded inside `HydraMenu.dll`** by the build, so you only copy `HydraMenu.dll` - no extra files:

```
NAudio.Core.dll      -> embedded as a resource
NAudio.Wasapi.dll    -> embedded as a resource
NAudio.WinMM.dll     -> embedded as a resource
```

`Hydra.Load()` registers an `AssemblyResolve` handler that loads the embedded copies first, then looks in the plugin folder and finally walks the whole `BepInEx` tree. Without them the plugin still loads: the player falls back to the Windows MCI backend, which plays mp3/wav (and m4a only where a DirectShow decoder exists) and refuses ogg/flac.

## Installation

Copy `HydraMenu.dll` into the `BepInEx/plugins` folder of a compatible **BepInEx 6 IL2CPP (x64)** install. Nothing else is needed - the NAudio assemblies are inside it. The plugin id is the same as the original Hydra (`com.mrd.hydramenu`), so do not load both at once.

## If the first build fails

The source has never been compiled, so the first `dotnet build` may report errors. Send me the build output (especially the `error CS...` lines) and I will fix them one by one and update the branch. If you took Path A, I can read the run logs myself.
