# HydraPlusPlus working copy

Source: [MrDiamond64/Hydra](https://github.com/MrDiamond64/Hydra), commit `b3c1a7dd0c124e3630490dd66546840fb9264a9d`. License: the GPL-3.0 `LICENSE` in this directory. See `README.md` for the original feature list and BepInEx installation.

## Changes

- Player ESP on the Visual tab: a marker drawn on the camera view with an optional name and the distance to the local player in world units on the XY plane. Colour, size and "include dead players" are configurable. Nothing is drawn during meetings or without a map, and there are no off-screen indicators. ESP is off by default and keeps drawing while the menu is closed.
- English/Turkish selector on the Menu tab. Tab names, the new ESP controls and some menu buttons are translated; the rest of Hydra stays English.
- These options are part of the existing configuration system. Use Menu > Save to persist them; older configs still load without the new fields.

## Building and status

The project targets `net6.0` and pins the Steam game API package `AmongUs.GameLibs.Steam` version `2026.9.29`. That is a build dependency, not an in-game compatibility guarantee. Building needs a current .NET SDK on Windows x64 and access to the NuGet feeds listed in the project file:

```powershell
dotnet restore .\src\HydraMenu.csproj
dotnet build .\src\HydraMenu.csproj -c Release --no-restore
```

On success, copy `src/bin/Release/net6.0/HydraMenu.dll` into `BepInEx/plugins` of a compatible BepInEx IL2CPP install. It uses the same plugin id as the original Hydra DLL, so do not load both at once.

**Verification status:** not compiled in the environment this copy was produced in (no .NET SDK there, NuGet feeds unreachable). Not tested in any game version (no Among Us install); compatibility and in-game behaviour are unknown. Run the build above first, then note your exact game version and check ESP in a private lobby across meetings, deaths, disconnects, camera and resolution changes. If something breaks, re-evaluate with the BepInEx log and the exact game version.

## V2 (build 3.1): script console + the three Hydralum v2.2.7 features

### Script console (new "Script" tab)
Hydralum ships its scripting as a **separate build** that compiles real C# at runtime, which only works because the Roslyn assemblies are packed inside it. You asked for the same thing *inside the mod with no extra DLL*, so this is an interpreted mini-language that lives in `HydraPlusPlus.dll` and drives the same actions the buttons use:

```
# yorum satiri
print "merhaba"
note "toast"
say "chat mesaji"
wait 1.5
let n = 3
kill host
kill all
tp nearest
tpall
fix
sabo
repeat 3 { say "gg" wait 1 }
for p in players { if p.impostor { print p.name } }
repeat 300 { if local.dead { fix } wait 2 }
```
- Values: `local`/`me`, `host`, `all`, `players`, `players.count`, `nearest`, `find("name")`, `player(3)`, `p.name/id/level/dead/impostor/role/color/x/y/distance/host/local`, `count(players)`, `min/max/abs/floor/round/random/time`.
- `{ }` blocks, `#` comments, `if/else`, `repeat N`, `for x in players`, arithmetic and comparisons.
- Runs one step per frame (`ScriptRuntime.Tick` from `MainUI.Update`), so `wait` never freezes the game and a runaway loop can only use its 4000-statement budget per frame instead of locking the round.
- Editor lives in the tab: snippet buttons (kill host, teleport to host, list impostors, repair while dead, ...), one-line-at-a-time editing (the game's own text field is stripped, so it reuses the mod's `TextInput`), output log, and save/load to `BepInEx/config/Hydra/Scripts/*.txt`.

### Kill Host (Hydralum v2.2.7)
Troll tab -> **Kill Host (force host out)**, console `killhost`. The vent-boot kick never works on the host (the host may send BootFromVent itself), so the host is flooded with packed `CheckShapeshift` requests until it trips its own shapeshift rate limit and the backend removes it. The RPCs are sent `GameDataTo` the host only, so nobody else is touched. Requires a server-authoritative lobby, exactly like Hydralum.

### Fix sabotages while dead (Hydralum v2.2.7)
Sabotage tab -> **Fix sabotages while dead (ghost repair)**, default keybind available in the Keys tab. Vanilla marks the sabotage panels "ignore ghosts", but a client may still send the repair updates a panel would send - so while you are a ghost the mod repairs every active sabotage (reactor, O2, comms, lights) on a configurable delay. `Only while dead` keeps it out of the way when alive, and the existing auto-fix module is untouched.

### Custom O2 code (Hydralum v2.2.7)
Sabotage tab -> **Custom O2 code** (console: `o2 12345`). Every client generates the code on the O2 note itself and checks the typed digits against its own copy, so changing it only changes what *you* see - both O2 keypads show the same number. Implemented as a `KeypadGame.Begin` prefix that rewrites `NoOxyTask.targetNumber`; the patch is installed by hand and wrapped in `try/catch`, so if a future game build renames that method only this module stays off instead of taking the mod's whole patch pass down.

Build line: `HydraPlusPlus 1.7 · … · build 3.1 · V2`.

## V2 start (build 3.0): the radar shows the real ship, plus a Target HUD

First pillar of the V2 line: real map geometry and a proximity panel, both client-side only
(nothing is sent to the server, so they are kick safe).

- **Radar V2 - real ship map.** `modules/esp/ShipMap.cs` reads the room rectangles from the live `ShipStatus` and `MapView.cs` projects world coordinates onto the panel, so the radar now draws Skeld / Mira / Polus / Airship / Fungle as a map of rooms instead of a blank circle. Works on modded maps too, because nothing is baked into a texture. All game members are read through reflection (`FastRooms` / `AllRooms` / `roomArea`), so a renamed member can never break the build - worst case the radar falls back to the old range circle.
  - "Whole map" mode: absolute positions for every player and dead body, own position as a white dot, room count in the footer.
  - Right-click teleport now uses the inverse projection, so the click lands exactly where you pointed (and still snaps to a nearby room/vent position to avoid teleporting into a wall).
  - "Follow me" mode keeps the old range circle with the crosshair and `range Nu` footer.
  - Optional names next to the dots, panel size up to 500 px.
- **Replay V2.** The replay panel draws the same map behind the trails and projects every recorded point onto it, so trails now line up with the rooms instead of a per-frame bounding box.
- **Target HUD (new module).** Top-left panel with the closest players, closest first: body colour, streamer-safe name, distance, level, role, optional platform and friend code, `[DEAD]` marker. Rows, range and font size are configurable on the ESP tab, and it has its own keybind.
- Version `3.0.0.0`, Menu tab line `HydraPlusPlus 1.7 · … · build 3.0 · V2`.

### V2 roadmap (next pillars)
1. Player intelligence: persistent history of everyone you meet (name, friend code, PUID, level, platform, notes, watchlist alerts when they join).
2. Meeting intelligence: a "who voted for whom" table and the chat archive while the meeting runs.
3. HUD V2: watermark, keybind cheat sheet, FPS graph and a compact session panel.
4. Host gamemode presets (Juggernaut / Shift & Seek / Zombies) with April Fools body types.

## Newest update: menu shows 1.7 again + five real bugs

- **Menu version:** the window header has always said `HydraPlusPlus 1.7 by bilo baba`, but the Menu tab printed the plugin version instead (`2.10`), which made it look like the wrong build. The tab now reads `HydraPlusPlus 1.7 · N modules · K keybind(s) · build 2.11`, so the 1.7 title is back and the build tag still tells you a freshly compiled DLL is loaded.
- **Keybinds died after typing:** closing the menu (or switching tabs / using the bound toggle) never released the text box focus, so `TextInput.IsTyping` stayed true forever and the whole keybind system - panic included - silently stopped firing. Hiding the menu, switching tabs and the "show / hide menu" binding now clear the focus.
- **Lost window:** the menu could be dragged completely off screen and was unrecoverable without restarting the game. The position is now clamped so at least 100 px of width and the full title bar always stay on screen, including after a UI scale or resolution change.
- **Player Tracers - same "one player only" bug as Box ESP:** the colour lookup used `player.Data.Color`, which throws for a player with a null `DefaultOutfit` and aborted the whole tracer loop. It now uses `EspColors`, every player/body has its own `try/catch`, and the tracers are removed when the module is turned off (the lines used to stay frozen on screen).
- **Player Tracers - "Bodies only":** with Crew/Impostors/Ghosts all off the update returned early after one second, which also skipped the dead body block, so body tracers vanished. Fixed.
- **Vision Range ESP:** reads `EspColors.IsDead` now, so one half-loaded player can no longer stop every circle.
- **Colour slider off by one:** the players/host colour pickers allowed the value `Palette.ColorNames.Length` (colour id 18, "Fortegreen"), an index `Palette.PlayerColors` does not contain. The slider is clamped to the last real colour.
- **Vent slider:** it compared the vent id against the vent count, so on any map whose ids are not exactly `0..N-1` the selection could jump to a vent that does not exist. It now slides over the sorted key index.
- **Notifications:** only the toasts that fit on screen were aged, so with "Max on screen" set the hidden ones stayed in the list at full lifetime and popped up later. Every toast ages now, and the progress bar is a passive bar instead of an interactive slider that could be dragged with the mouse.

## Newest update: Box ESP drew one box and stopped

- **Root cause:** the per-player colour lookup used `player.Data.Color`, which reads `DefaultOutfit`. A player who has not sent an outfit yet (joining, mid-load, a disconnected row that is still in the list) has a null `DefaultOutfit`, so the property throws. The loop was wrapped in a single `try`, so the exception escaped after the first player was drawn, the `catch` swallowed it, and the remaining players never got a box - "only one player has a box".
- **Fix:** new `ui/EspColors.cs` resolves the body colour from `Data.DefaultOutfit.ColorId` + `Palette.PlayerColors` with bounds and null checks and falls back to white, plus `IsImpostor`/`IsDead` helpers that cannot throw. Every player is now drawn inside **its own** `try/catch` in `BoxEsp`, `PlayerRadar` and `ReplayRecorder` (sampling and drawing), so one bad player can only lose its own box/dot/trail instead of everyone else's.
- Version `2.10.0.0`, build line `HydraPlusPlus 2.10`.

## Newest update: radar teleport used the wrong axis, Box ESP used a guessed width

Both were reported from an in-game screenshot where the overlay itself was working (`OVERLAY OK 3724 frames drawn`), so the remaining problems were in the maths, not in the drawing:

- **Radar right-click teleported mirrored.** The dots are drawn with `screenY = center.y - (worldY - localY) / range * radius`, i.e. world Y grows up while IMGUI Y grows down. The click handler converted the mouse offset back with `worldDelta = direction * range` and never flipped Y again, so every click landed on the **opposite side of the local player**. It now uses `worldDelta = (direction.x, -direction.y) * range`, which is exactly the inverse of the dot mapping. The target is also snapped to the nearest premade room/vent position when one is within 3 units, because dropping into wall geometry makes the game push the body out and looks like "it teleported somewhere random" as well.
- **Box ESP guessed the box width.** The old code projected only the feet and the head and then used `width = height * 0.62`, so the rectangle drifted off the body as soon as the player was off-centre or the camera was zoomed (`box esp bozuk`). It now projects **both opposite corners** of the body rectangle (`x ± 0.33`, `y - 0.05 .. 0.88`) and takes min/max of the four projected coordinates, which is exact for the game's orthographic camera. Boxes smaller than 5x8 px or taller than 90% of the screen are skipped instead of being clamped to a fake size, and the name is only drawn when the box is at least 18 px wide.
- **Radar polish:** a faint crosshair marks the panel centre, the bottom edge now says `range Nu` so the scale is readable before clicking, and the local player is a solid dot instead of a tiny one.
- Menu title bumped to `HydraPlusPlus 1.7 by bilo baba`, plugin `2.9.0.0`, build line `HydraPlusPlus 2.9`.

## Newest update: overlay reliability (Box ESP / Radar / Replay actually draw)

The three overlay features were reported as "nothing on screen". Two concrete causes were found and fixed, both by comparing with how MalumMenu/Hydralum draw their HUD overlays:

- **`GUI.DrawTexture` is not safe in this game.** `ui/OverlayDraw.cs` painted boxes and trail segments with `GUI.DrawTexture(rect, texture)`. That is the same stripped-interop family as `GUI.DoTextField` (which is why the chat input had to be rewritten earlier): the call throws inside the feature's `RenderEsp`, the feature's own `catch { }` swallows it, and **nothing is drawn** - for every frame, forever. Drawing now goes through `GUI.Box(rect, GUIContent.none, style)` with the engine built-in `Texture2D.whiteTexture` as the style background and `GUI.color` as the tint, which is exactly the path `GUIStylePreset`/`GuiDraw` in MalumMenu/Hydralum use (and which the menu itself already proved works here). `OverlayDraw.Line` restores `GUI.matrix` in a `finally`, so a bad segment can never skew the rest of the overlay.
- **One throwing feature killed every overlay after it.** `EspRenderer` called `espFeature.RenderEsp()` in a bare loop. Any module throwing (null target, missing component, a stripped call) aborted the whole `OnGUI` pass, so radar/boxes/replay - which are dispatched after it - stopped drawing for the rest of the session. Every feature is now called inside its own `try/catch` and the first failure is kept in `EspRenderer.LastError`. `NametagManager.Render()` and the marker ESP (`PlayerEsp`) are guarded the same way.
- **ESP tab diagnostics.** The top of the ESP tab now shows `Overlay pass: N frames · last error: ...` plus an **Overlay test rectangle** toggle that paints a red "OVERLAY OK" box in the top-left corner. If the counter does not move or the rectangle never appears, the overlay pass itself is not running (old DLL / OnGUI aborting) - which separates "feature is off" from "code never ran".
- **Radar has its own enable switch.** The `Player Radar` module could only be enabled from the old "World Overlays" list while its new settings sat in a separate `Radar` block, so it was easy to change settings with the radar switched off. The block now starts with `Player Radar (bottom-left panel)` and the duplicate entry was removed.
- Box ESP / Radar / Replay remain at the top of the ESP tab, and the build line in the Menu tab now reads `HydraPlusPlus 2.8 · N modules · M keybind(s)` so a stale DLL is visible at a glance.

## Newest update: keybinds, console, themes and toast layout

- **Keybind system (new Keys tab).** 44 actions can be bound to a key: every important module toggle (Box ESP, radar, replay, tracers, fullbright, no clip, freecam, invisibility, chaos, sabotage helpers, chat/protection/task modules) plus three actions - menu, console and panic. Click the key button on a row, press the new key, Esc cancels; conflicts with another binding are printed under the row. Bindings are polled with `Input.GetKeyDown` in `MainUI.Update`, so they work while the menu is closed, they are skipped while a text box or the console owns the keyboard, and they are saved in the config (`Bindings`, a `bindingId -> KeyCode` map) with `Reset to defaults` and `Clear all` buttons.
  - **Panic mode** (`End` by default) turns every module off and hides the menu in one key press.
- **Console (F8).** A command line over the game with a scrolling 300-line output buffer, re-focused after every command so a whole session can be typed without clicking the box. Commands: `help`, `clear`, `version`, `modules [filter]`, `on/off/toggle <module>`, `players`, `tp <player|x y|location>`, `vent <index>`, `vents`, `repair`, `sabotage`, `panic`, `lang <index>`, `fps <30-999>`, `binds`, `map`. Module lookup is exact-name first, then substring, and every command reports what it did (or why it refused) instead of failing silently. Opening the console hides the menu so the two never fight for the same corner of the screen.
- **Accent themes (Menu tab > Theme).** `Solid` keeps the old behaviour (the colour picked by the Primary Color slider). `Gradient` blends that colour into a second palette colour with `Mathf.PingPong` so the loop has no hard jump, and `RGB cycle` walks the hue wheel; both have a speed slider. Everything animated is painted from one accent texture that `Styles.AccentTexture()` rebuilds in place only when the colour actually changed, so an animated theme costs a `SetPixel`+`Apply` on changed frames instead of leaking a `Texture2D` per frame. The active tab, active player row and the console title all follow the theme.
- **Toast layout (Menu tab > Notifications).** Notifications can stack from any of the four corners (`BottomRight`, `BottomLeft`, `TopRight`, `TopLeft`) and the maximum number on screen can be capped (1-12, `auto` = as many as fit). Colours and text are unchanged; only the anchor moves, so Extra HUD / music / replay panels can be kept clear.
- **Build line (Menu tab).** A grey line above the search box now reads `HydraPlusPlus 2.7 · N modules · M keybind(s)`. It answers the "did the new DLL actually load?" question at a glance: if the line is missing, the old DLL is still installed.
- `TextInput` gained `IsTyping`, `Focus(id)` and a `Draw(..., out bool submitted)` overload, which is what the console needs to submit on Enter and keep the caret in the box. `ui/Themes.cs`, `ui/Keybinds.cs`, `ui/ConsolePanel.cs` and `ui/sections/KeysSection.cs` are new files; `Keybinds` is also part of the config save/load path.

## Newest update: box ESP, interactive radar, replay and cosmetics copy

- **Box ESP (ESP tab).** `BoxEsp` draws a rectangle around every visible body on the camera view. The box is sized from the projected feet and head of that body (0.9 world units apart), so it scales with the camera zoom and the player's screen height instead of being a fixed pixel size. Options: line thickness (1 - 4 px), name above the box, include dead players, role colours (red = impostor, cyan = crew) instead of body colours. Drawn with four thin bars from `ui/OverlayDraw.cs`, so the inside of the box stays see-through. Hidden in meetings and without a `ShipStatus`.
- **Interactive radar (ESP tab > Radar).** The bottom-left radar is now usable instead of read-only:
  - **Right-click inside the panel** teleports the local player to that point of the map (clamped to the panel radius, keeps your Z, single self snap - no RPC for anybody else).
  - **Position locked** (default on) keeps the panel at its corner; switch it off and the panel can be dragged with the left mouse button. The offset is stored in the config, and **Reset radar position** puts it back in the corner.
  - **Show border** off draws a translucent panel without the window frame, **Role icons** switches the dots for `▲`/`■`/`x`/`✚`, and size/range and "hide during meetings" are adjustable.
  - Input is read in `OnUpdate` from `Input.*`, because the overlay only draws on the Repaint pass where IMGUI never delivers mouse events.
- **Replay (ESP tab > Replay).** `ReplayRecorder` samples every player's position 10 times a second into a per-player ring of `Seconds * 10` points (5 - 30 s, max 300) and draws the trails on a small panel in the top-right corner: older segments fade, the newest sample is a solid dot, impostors can be drawn red, dead players grey, players that leave or stop reporting are dropped after 5 s. Bounds come from the recorded points themselves (minimum 6 units), so no map asset is needed and it works on every map. Trails are cleared on meetings by default, the panel can be hidden in meetings, and **Clear replay** wipes the buffer.
- **Copy cosmetics (Players tab).** Two new buttons next to Teleport: **Copy Cosmetics** takes the selected player's current outfit (colour, hat, visor, skin, pet, nameplate) and puts it on yourself, and **Save as Outfit** stores that look as a preset in `BepInEx/config/HydraPlusPlus/Outfits` (the same folder the Menu tab cosmetics use). Both go through `OutfitPresets.Apply`, which only queues RPCs for the local player, so they stay legal without host rights. New helpers: `OutfitPresets.CaptureFrom`, `CopyFrom`, `SaveFrom`.

## Newest update: search, save system, mimic and streamer mode

- **Global search (Menu tab).** A search box sits at the top of the Menu tab. Type a few letters (`fps`, `chaos`, `nickname`, `kick`, `mimic`, `cosmetic`, ...) and it lists matching features with the tab they live in; clicking a row switches to that tab. The index is a hand-written keyword table in `ui/MenuSearch.cs`, so a feature can be found by words that never appear in its label; picking a result only changes tabs, it never flips a setting.
- **Save system with rollback.** `ConfigManager` now keeps the previous file of every config in `BepInEx/config/Hydra/Backups/<config>_<timestamp>.json` (the newest 15 per config are kept), so a bad save can be undone. The Menu tab has two new buttons next to the config row: **Restore Previous Session** (loads the newest backup of the current config, and backs up the current state first so the restore itself can be undone) and **Reset All Settings** (two clicks - the second one confirms; turns every module off, resets accent colour, opacity, UI scale, language, streamer mode and notifications, and keeps a backup of the old state).
- **Mimic (Players tab).** Select a player and press **Mimic**: their position is sampled 30 times a second into a short history and your body is snapped to the sample that is `Delay` seconds old, so you walk the exact path they walked a moment ago instead of being glued to them. `Delay` is a 0.1 - 1 s slider and defaults to **0.3 s**. Turning it off or changing the target clears the history.
- **Streamer mode (Menu tab).** A switch that replaces every player name the mod draws with `Player <slot>` - ESP nametags, the Players tab list and the player info block, and the `[ChatLogger]` lines in the log file. The game's own streamer setting only hides friend codes and PUIDs, which is why the mod needs its own switch. The state is stored in the config.
- **Kinetic: "Glitch".** A new motion next to `f*ck` in the Self tab's Kinetic list. Instead of travelling along a path it jumps to a random point inside the radius on every tick, so the body teleports around the target as if the connection were broken.
- **Real Chaos sabotage now shows.** The sabotage flicker used to fire and repair in the same frame, so the map did not visibly change. Every sabotage is still fired at once, but the repair now runs **0.5 s later** through a coroutine (`Effects.Wait`), which leaves the emergency on screen for a moment. If the coroutine cannot start (or throws), the repair still runs immediately so no real sabotage is ever left running.
- **FPS cap stops at 999.** The top of the Self tab slider used to read 1000/unlimited and the engine reported it as `inf`. The cap is now clamped to 30 - 999 in the module property setter as well, the slider validates its float value (`float.IsFinite`) before it is stored and cannot produce a NaN/inf int cast, and the label shows `(max 999)`.
- **Level filter sweeps everyone.** `BlockLowLevels` returned out of the loop after the first player it examined, so enabling it with several low-level players in the lobby only ever evaluated one of them; it now `continue`s and checks every player.

## 101 new features ported from Hydralum

This branch adds **101 new modules** taken from the `Hydra-main`, `HydralumScripting` and `MalumMenuPlus` sources in [NewTabGames/Hydralum](https://github.com/NewTabGames/Hydralum) (a Hydra + MalumMenu combination). Each module is a single file under `src/modules/`, has a field plus a `moduleList` entry in `ModuleManager`, and is toggled from its tab with `Controls.FeatureToggle`. The 61 pre-existing modules and 13 routines were not re-ported (see "Not ported" below).

Four new tabs were added: **ESP**, **Chat**, **Logging**, **Anti-Bot**. The remaining modules live in the existing tabs (General, Host, Roles, Self, Troll, Sabotage, Spoofer).

### Distribution

| Category | Count | Modules |
|---|---|---|
| ESP | 18 | SeeRoles, SeePlayerInfo, NameTagColors, ShowFriendCode, KillCooldownEsp, GaProtectCooldownEsp, AdvancedRoleCooldownEsp, SeeVanishedPhantom, PlayerTracers, TaskArrows, VentEsp, VisionRangeEsp, PlayerRadar, RevealVotes, ShowFps, ShowPing, ShowClock, SchizoColors — plus the `NametagManager`/`EspNametagHelper` infrastructure |
| Roles | 23 | EndlessBattery, EndlessShapeshiftDuration, EndlessTracking, EndlessVentTime, IgnoreImpostorTargets, ImpostorTasks, InfiniteMessageRange, InfiniteProtectRange, InterrogateReach, JudgeImmune, JudgeNoTasks, KillAnyone, KillReach, NoInterrogateCooldown, NoProtectCooldown, NoShapeshiftCooldown, NoTrackingCooldown, NoTrackingDelay, NoVentCooldown, NoVitalsCooldown, PhantomVanish, ShowTasksMenu, TrackReach |
| Self | 13 | Invisibility, SelfDisco, NoClip, InvertControls, MoonWalk, TeleportToCursor, FreeCam, CameraZoomOut, AutoCompleteTasks, FreeMedbayScan, HandAnimations, FpsUnlocker, ColorSniper |
| Logging | 12 | LogJoins, LogDisconnects, LogDeaths, LogMeetings, LogVotes, LogVotekicks, LogShapeshifts, LogVents, LogSabotages, LogTasks, LogGameState, LogGuardianProtect |
| Chat | 11 | EnableChat, UnlockExtraCharacters, UnlockClipboard, UnlockEosFeatures, BypassUrlBlock, LowerRateLimits, ChatDarkMode, ChatTimestamps, ChatExtras, ChatSpam, RecordChat |
| Troll | 9 | KillAllCrew, KillAllImps, DoorSpam, MushroomMixup, TriggerAllSpores, PlatformTroller, RoomLock, ShapeshiftSpam, JailVent |
| Sabotage | 7 | VoteDuringDiscussion, UnfixableLights, UnfixableComms, AutoMovingSwitches, AutoFixCriticalSabotages, CustomSabotageTimer, VentRange |
| Misc | 4 | FreeCosmetics, UnlockAchievements, OpenDoorsOnUse, LobbyTimerEstimate |
| Host | 3 | AntiBot, NoOptionsLimits, SkipMeeting |
| Spoofer | 1 | SpoofAprilFoolsDate |

## Music player, HUD and quality-of-life (latest+1)

- **Local music player.** `General > Open Music Player` opens a draggable floating panel (it keeps working while the menu is closed). The panel is drawn with `GUI.Box` + `GUILayout.BeginArea` and dragged manually from `Event.current`, because `GUI.Window` cannot take a managed method group as its `WindowFunction` in IL2CPP (CS1503). Tracks are read from `<BepInEx>/plugins/HydraMusic` (created on first use, opened with the "Open folder" button); `.mp3`, `.ogg` and `.wav` are supported. Controls: play/pause, stop, previous, next (skip), seek slider, `mm:ss / mm:ss` time display, volume, loop playlist, shuffle, playlist list with one-click jumping, refresh and a "Notify when the track changes" toggle. Files are decoded through `UnityWebRequestMultimedia` on a `file://` URL (`AudioType.MPEG` / `OGGVORBIS` / `WAV`), so no extra decoder DLL is required, and playback runs on its own 2D `AudioSource` that survives scene changes. The window is driven from `MainUI.OnGUI` (`MusicPlayer.Tick()` is frame-guarded) because `Update` has no `Event.current`.
- **Folder lookup (fixed).** The player no longer relies on a single hardcoded path. It looks for `HydraMusic` in `<BepInEx>/plugins` (created automatically), next to `HydraMenu.dll`, in `<BepInEx>/config` and in the game root, uses the first one that contains audio files, and — if all of them are empty — scans the whole `plugins` tree recursively. Subfolders inside `HydraMusic` are scanned too, uppercase extensions (`.MP3`) count, and the list refreshes once per second while it is empty. Everything is logged to the BepInEx log as `[Music] folder=... tracks=...` and the panel shows the resolved path, the status and a `Copy path` button so you can paste it into Explorer.
- **Playback engine rewritten the way OnyxMenu does it.** NAudio decodes the file to raw float samples on a worker thread (`WaveFileReader` for wav, `MediaFoundationReader` for mp3/m4a/mp4/aac/wma - `Mp3FileReader` is not used because it lives in the NAudio meta assembly, which is not referenced), then the samples are pushed into a Unity `AudioClip` (`AudioClip.Create` + `SetData`) and played by a normal `AudioSource`. Time, length, volume and seek all come from Unity, so no MCI, no COM, no WinRT and no per-format player quirks. The previous MCI backend is gone (it could never open m4a: no DirectShow AAC decoder on modern Windows).
- **NAudio is embedded in HydraMenu.dll (no copying).** `NAudio.Core.dll`, `NAudio.Wasapi.dll` and `NAudio.WinMM.dll` (2.2.1, taken straight from the NuGet cache at evaluation time with a `Condition="Exists(...)"` check and `LogicalName` = file name) are manifest resources of `HydraMenu.dll`. `NaudioLoader.Preload()` runs at plugin load and `Assembly.Load(byte[])`s each one, listing every embedded resource in the log first, and `AppDomain.AssemblyResolve` stays as the fallback (embedded bytes -> plugin folder -> BepInEx tree). The build now fails with an explicit `Error` if the NAudio DLLs are missing, instead of producing a silently broken DLL.
- **New Cosmetics tab.** Avatar controls (randomize avatar / randomize color / restore your saved outfit) moved here from the Self tab, plus a wardrobe built from the game's own item list: sliders for hat, visor, skin, pet and nameplate, "Apply wardrobe", "Nothing equipped" and "Refresh item list" (no hardcoded product ids, so new cosmetic packs show up on their own). "Randomize my outfit at every round start" is a `IUpdatableFeature` module - no Harmony patch on the spawn code - with an extra switch for randomizing the color.
- **Cosmetics live at the bottom of the Menu tab** (no tab of their own) **and have a search box.** Typing in it filters the hat / visor / skin / pet / nameplate lists (`party hat`, `partyHat` and `party_hat` all find `hat_partyHat`), and the match counts are shown above the wardrobe.
- **Kinetic (bottom of the Movement tab).** Pick another player, pick one of 14 motion patterns (`Spin`, `Orbit (wide/tight)`, `f*ck`, `Pendulum`, `Figure 8`, `Helix`, `Bounce`, `Zigzag`, `Pulse`, `Dizzy wobble`, `Shoulder`, `Above head`, `Follow behind`), then enable it: your body is snapped onto that pattern around the target, and the pattern frame re-anchors whenever the target changes. Radius, speed and updates-per-second (10-60, higher = smoother but more RPCs) are adjustable; it runs from `IUpdatableFeature`, so no Harmony patch is involved and disabling it stops the RPCs immediately.
- **Outfit presets.** "Save current outfit" writes `BepInEx/config/HydraPlusPlus/Outfits/<name>.txt` as plain `key=value` lines (no JSON dependency at runtime, still hand-editable). Each preset can be applied with **Load** (you), **Give all** (every player in the lobby, host) or deleted with **X**. The list is snapshotted on the Layout pass, so adding/removing a preset can never throw the IMGUI "getting control N's position" error.
- **Kidnap (Players tab).** The vent slider in the Players tab now drives a **Kidnap (me + player)** button next to Teleport: the selected vent is the meeting point, both the selected player and you are snapped onto it, and a notification names the vent. Teleport still only moves the other player.
- **Anti-Bot merged into General.** The separate Anti-Bot tab is gone; its controls are drawn at the bottom of the General tab through `AntiBotSection.RenderBody()`, so the tab list is one entry shorter.
- **Chaos, both flavours, in the Troll tab.** *Non-Host Chaos* is the kick-safe half: a non-host may only author RPCs for its own player, so every burst just hops **your** player into a random vent and gives you a random look. Moving other players or firing sabotages as a non-host gets the sender kicked, which is why the sabotage switch is off by default and labelled risky. *Real Chaos* is host-only: everybody is booted into a different vent, everybody shapeshifts into a random other player, everybody gets a random color plus random hat/visor/skin/pet, and a sabotage is fired and repaired in the same burst so the map flickers instead of leaving a real emergency running. Both run from `IUpdatableFeature` with an interval slider and a **Chaos now!** button.
- **Twenty UI languages.** Ten new tables next to the existing ones: Arabic, Chinese, Korean, Dutch, Hindi, Ukrainian, Czech, Romanian, Greek and Swedish. The language grid in the Menu tab now lays out as many rows as needed instead of a hardcoded two.
- **Radar moved to the bottom-left corner** of the screen (`PlayerRadar`), so it reads as a HUD element instead of overlapping the top-right HUD.
- **Chat input no longer crashes the menu.** Every Unity text-field overload ends in `GUI.DoTextField`, which cannot be called from IL2CPP here (`Method unstripping failed`), and the exception unbalanced the GUIClips, which is why the tabs below Chat vanished. The chat spam message box is now a hand-written input (box + label + `Event.current` KeyDown handling: printable characters, Backspace, Enter/Esc), so no Unity text field is involved at all.
- **Tab list fits the window again.** With 19 tabs (the new Music tab plus an unlocked joke tab) the fixed 25px rows pushed the last tabs out of the window, which also dragged the whole pane with them. `MainUI` now counts the visible (non-hidden) tabs, sets `tabHeight = min(25 * scale, listHeight / visibleTabs)` and advances a running slot index, so the list always fits, hidden tabs leave no gap, and clicking still selects the right section.
- **Chat tab no longer crashes (`Method unstripping failed`).** `GUILayout.TextField(text)` goes through the `Il2CppReferenceArray<GUILayoutOption>` overload, which cannot be called from IL2CPP; it threw `NotSupportedException` inside `GUI.DoTextField` and left GUIClips unbalanced (the "pushing more GUIClips than you are popping" spam). The chat spam message box now uses `GUILayoutUtility.GetRect` + `GUI.TextField(Rect, string)`, which has no options array.
- **Zero setup.** The music folder is created when the plugin loads (`MusicPlayer.Initialize()` from `Hydra.Load`), together with a `README.txt` explaining what to drop where, and the path is written to the log as `[Music] folder ready: ...`. The `AssemblyResolve` handler for NAudio now searches the plugin folder, the plugins folder and the whole BepInEx tree recursively, so placing `NAudio*.dll` anywhere under `BepInEx` is enough - no manual copying into one exact spot.
- **Music tab.** The player now has its own `Music` tab (between General and Self): transport, seek bar, volume, loop/shuffle, HUD toggle, folder path with `Copy path`/`Open folder`/`Refresh list`, the playlist and the status/backend lines. The General tab only keeps a pointer to the folder. The floating panel was removed, and the now-playing line stays in the bottom-right corner of the screen.
- **NAudio backend with MCI fallback (fixed m4a).** MCI could not open the `.m4a` file (`open ... type mpegvideo` fails on modern Windows because there is no DirectShow AAC decoder). Playback now uses **NAudio** (`MediaFoundationReader` + `WaveOutEvent`, three NuGet packages: `NAudio.Core`, `NAudio.Wasapi`, `NAudio.WinMM`), which decodes mp3, m4a/aac/mp4, wma, wav, ogg and flac through Windows Media Foundation and gives real seeking/duration/volume. Copy `NAudio.Core.dll`, `NAudio.Wasapi.dll` and `NAudio.WinMM.dll` next to `HydraMenu.dll`; `Hydra.Load` registers an `AssemblyResolve` handler that loads them from the plugin folder, and if they are missing the player silently falls back to the MCI backend (mp3/wav only, ogg/flac report "needs NAudio"). The Music tab shows the backend in use next to the time.
- **MCI fallback (kept).** Unity's runtime audio loading needs `DownloadHandlerAudioClip(string, AudioType)`, and that constructor does not exist in the Among Us interop assemblies - playback failed with `Method not found: Void UnityEngine.Networking.DownloadHandlerAudioClip..ctor(System.String, UnityEngine.AudioType)`. The player therefore talks to the system media interface through `winmm.dll` (`mciSendStringW`): `open "<file>" type mpegvideo|waveaudio alias hydramusic`, `play/pause/resume/seek/close`, `setaudio ... volume to`, and `status ... position|length|mode` for the time display and end-of-track detection. mp3, m4a/mp4/aac/wma and wav are decoded by the Windows codecs; ogg and flac are listed as unsupported with a clear message (convert them to mp3). Volume control is unavailable for plain wav files (the waveaudio device has no software volume) and that is detected once and logged.
- **Format detection is content based.** Songs downloaded from Telegram/Discord often have no usable extension, so the player now checks the file header: `ID3`/MPEG frame sync -> `AudioType.MPEG`, `OggS` -> `OGGVORBIS`, `RIFF` -> `WAV`, `....ftyp` -> `ACC` (m4a/mp4 audio). Extensions `.mp3 .ogg .wav .m4a .m4b .aac .mp4 .aiff .aif` are supported directly; FLAC is rejected with a log line because Unity cannot decode it at runtime. Every scanned file is logged as `[Music] found <name> -> <type>` or `[Music] skipped (not audio): <name>`, the panel shows how many files were skipped plus one example name, and the one-second auto-rescan backs off to 15 s when the whole plugins tree had to be scanned.
- **Now-playing HUD.** The bottom-right corner shows `♪ track  time / length` while a track is loaded (`MusicPlayer.ShowHud`). It is drawn from `MainUI.OnGUI`, so it is visible with the menu closed.
- **Extra HUD** (`ExtraHud` module, ESP tab > HUD): coordinates of the local player, movement speed in units/second, player counts (total / alive / dead) and the current map name, with a font-size slider. Read-only, stacked bottom-right above the music line.
- **FPS Unlocker** now allows up to **1000** FPS (was 240); the slider on the Self tab matches.
- **Auto Fix Sabotages** (`AutoFixSabotages`, Sabotage tab): repairs every active sabotage of the current map as soon as it starts (`Sabotage.IsSabotageActive` + `Sabotage.FixSabotage`), with a `Reaction delay` slider (0.1 - 5 s), "Only reactor/oxygen", "Also unlock doors" and a notification toggle. It does not run in the lobby or during meetings, and it only sends vanilla repair RPCs.
- **Sussy tab:** two new harmless joke buttons, `say gex` and `born goy oy po-------` (notification only), both also added to the random "sussy mode" line pool.

## ESP and self-tuning options

- **Camera Zoom Out is now adjustable.** Three new settings on the Self tab: `Zoom step` (0.5 - 3 per scroll notch), `Max zoom` (6 - 30) and a `Zoom level` slider that applies an exact orthographic size together with a `Reset Zoom` button. The floor stays at the vanilla 3f, both cameras (main and UI) are kept in sync, and `ResolutionManager::ResolutionChanged` is still invoked after every change.
- **Player Tracers are fully configurable from the ESP tab.** The existing props are now exposed in the menu: Crewmates, Impostors, Ghosts, Dead bodies, use-player-colours, colour-by-distance and hide-in-lobby. A new `LineWidth` setting (0.02 - 0.3) replaces the hardcoded `0.02f` start/end width for both ends of every tracer.
- **Only show impostors.** A new filter on the Visual tab (`OnlyImpostors`) hides every non-impostor from the marker ESP; it is persisted in the config and ignored when roles are not available yet (lobby).
- **Dead Body ESP (bodies only).** New `BodyEsp` module on the ESP tab: it draws a marker with the victim's name and the distance for every *unreported* body only, and never for living players. Bodies are found through the vanilla `DeadBody` tag, so reported bodies disappear by themselves. Options: show victim name, show distance.
- **Auto Evade Teleport.** New `AutoEvadeTeleport` module on the Self tab: it watches the nearest *living impostor* and, once one is closer than `Danger radius` (1 - 10 u), snaps the local player to the map teleport point farthest from that impostor. Settings: danger radius, `Cooldown` (0.5 - 10 s), `Notify when evading`, `Only while alive`. Uses `Teleporter.GetTeleportLocations()`/`Teleporter.TeleportTo()` so it works on every map, throttles its scan to 0.1 s, does nothing during meetings or without a `ShipStatus`, and only ever moves the local player (a single `SnapTo` RPC).

## Menu customization

- **Header:** the window title now reads `HydraPlusPlus 1.4 by bilo baba` instead of the assembly name/version.
- **General tab:** the long welcome paragraph was replaced with the project Discord invite (`https://discord.gg/S4CtykDc2`, clickable plus a "Copy Link" button), a `hydra menu plus cool` tagline, and a credit line linking the original Hydra by MrDiamond64 (`https://github.com/MrDiamond64/Hydra`).
- **Ten UI languages:** English, Türkçe, Deutsch, Español, Français, Italiano, Português, Русский, Polski, 日本語. The selector lives on the Menu tab and translates every tab name plus the menu labels (language, notifications, apply, eject, save, load, new config, open config folder, primary colour, opacity, UI scale). English is the source language; missing keys fall back to English, and the choice is stored in the config.
- **Secret tab:** a hidden joke tab (`Sussy`) that does nothing but fire notifications — "sussy baka text", "have fun with cybrleek", "leak GTA 7", "hydra menu plus cool", a fake sus detector, a random compliment and an optional "sussy mode" that pops a joke notification every 3 s.
  - Unlock (any of these, repeat to hide again):
    - press **Ctrl+Shift+S** — works even while the menu is closed,
    - click the faint **?** drawn in the bottom-right corner of the menu window (20x20 px, 20% alpha),
    - click the window title five times,
    - type **sussy** while the menu is open.
  - The General tab shows a one-line hint pointing at the corner, and the tab lists all four triggers.
  - The unlocked state is part of the config, so it survives a restart.

### Infrastructure changes

- Added `src/features/IUpdatableFeature.cs`, `IEspFeature.cs` and `INametagContributor.cs`, plus `src/ui/EspRenderer.cs` and `src/ui/NametagManager.cs`. `MainUI.OnGUI` now runs the ESP pass and then the combined nametag pass on Repaint; `ModuleManager.Update` ticks every enabled `IUpdatableFeature` each frame.
- Nametag layer: rebuilt every 0.1 s, lines separated by `"\r\n"`, colour-blind-safe name lift with a body-colour fallback. Contributors: SeeRoles, SeePlayerInfo, KillCooldownEsp, GaProtectCooldownEsp, AdvancedRoleCooldownEsp, SeeVanishedPhantom, ShowFriendCode.
- `ModuleManager` gained 101 new `public static` fields with matching `moduleList` entries and four `using` directives (chat/esp/logging/sabotage). Malum toggles that Hydra already covers were not duplicated under new names; the existing infrastructure is used instead (see below).

### Known limitations / caveats

- **AntiBot:** the Hydralum `Blacklist.AutoFlag` call was removed because this repo has no Blacklist system; downloading, detection, host ban and the non-host chat alert all work. The bot list is downloaded from `augl.net/SpamBots`.
- **RecordChat:** messages are kept in memory (max 5000) and written to `BepInEx/config/TextLogs` as a `.txt` through "Export Chat Log" in the Logging tab; Malum's in-window chat log UI was not ported.
- **VentRange:** while `VentAsCrewmate` makes `Vent.CanUse` return false, the range multiplier only matters once venting is already allowed.
- **AdvancedRoleCooldownEsp:** while enabled it suppresses KillCooldownEsp's own label, so a player line never shows two cooldowns.
- Excluded from scope: Malum's menu cosmetics (rgbMode, tab layout), replay recording, its own ForceHost/VotekickHandler loops, and spoofs such as ForceName/CustomName.

### Not ported (already present / overlapping)

The 61 existing modules and 13 routines were not re-ported, nor were their Malum equivalents: RpcCheck validators (SendChat/AddVote/SetHatStr), SpoofDevice/Level/Version, ForceName/CustomName, `unlockVents` (VentAsCrewmate), `kickVents` (DisableVents), VotekickProtection (AntiKick), `avoidPenalties`, LogChat (ChatLogger), the one-shot sabotage/door buttons, Kill While Vanished (NoKillChecks.KillAsPhantom), No Kill Cooldown (NoKillChecks.NoKillCooldown), and the five Malum protection toggles that nothing ever consumes.

### Verification status (this version)

- Not compiled: the build environment has no `dotnet` and no access to the NuGet feeds (`api.nuget.org`, `nuget.bepinex.dev`, `nuget.samboy.dev`).
- Syntax: all 260 `.cs` files under `src/` parse cleanly with the tree-sitter C# parser; `ModuleManager` fields and `moduleList` entries match one-to-one, and every `ModuleManager.<field>` reference in the menu resolves.
- In-game behaviour is unverified: Among Us is not installed, so no feature was tested. After building, exercise the ESP/nametag, Logging and Anti-Bot tabs separately in a private lobby.

See `BUILD-DLL.md` for the build guide and the helper scripts `build-dll.ps1` / `build-dll.sh`.
