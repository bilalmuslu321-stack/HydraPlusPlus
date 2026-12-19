# HydraPlusPlus

A working copy of [MrDiamond64/Hydra](https://github.com/MrDiamond64/Hydra) (commit `b3c1a7dd0c124e3630490dd66546840fb9264a9d`, GPL-3.0) extended with **101 features ported from [NewTabGames/Hydralum](https://github.com/NewTabGames/Hydralum)** — a Hydra + MalumMenu combination — plus the supporting rendering/nametag infrastructure.

- **Mod:** BepInEx 6 IL2CPP plugin for Among Us, plugin id `com.mrd.hydramenu`, assembly `HydraMenu.dll`, `net6.0`.
- **New tabs:** ESP, Chat, Logging, Anti-Bot. The ported modules also fill the existing General/Host/Roles/Self/Troll/Sabotage/Spoofer tabs.
- **Docs:** [`upstream-hydra/README-PLUS.md`](upstream-hydra/README-PLUS.md) — full scope, per-category feature list, dedupe rules, known limitations and verification status.
- **Building:** [`upstream-hydra/BUILD-DLL.md`](upstream-hydra/BUILD-DLL.md) — build guide and helpers (`build-dll.ps1`, `build-dll.sh`).

## Build

```powershell
cd upstream-hydra
.\build-dll.ps1
# output: src\bin\Release\net6.0\HydraMenu.dll  ->  copy into BepInEx/plugins
```

Requires a current .NET SDK and access to the NuGet feeds pinned in `src/HydraMenu.csproj`. Do not load this DLL together with the original Hydra DLL — they share the same plugin id.

## Status

Source-complete and syntax-checked (all 252 `.cs` files parse cleanly), but **never compiled or tested in-game** in the environment it was produced in: no .NET SDK and no NuGet access there. Run the build above and verify features in a private lobby before using it anywhere else. See `README-PLUS.md` for the exact status and known caveats.

The original upstream Hydra feature list and BepInEx installation instructions are in [`upstream-hydra/README.md`](upstream-hydra/README.md).
https://discord.gg/Qswg5DtzQ join gng
