# HydraPlusPlus çalışma kopyası

Kaynak: [MrDiamond64/Hydra](https://github.com/MrDiamond64/Hydra), commit `b3c1a7dd0c124e3630490dd66546840fb9264a9d`. Lisans: bu dizindeki GPL-3.0 `LICENSE`. Orijinal özellikler ve BepInEx kurulumu için `README.md` dosyasına bakın.

## Değişiklikler

- Visual sekmesinde oyuncu ESP: kamera ekranında işaret, isteğe bağlı isim ve yerel oyuncuya XY düzleminde dünya birimi cinsinden mesafe. Renk, boyut ve ölü oyuncuları dahil etme seçilebilir. Toplantıda ve harita yokken çizilmez; ekran dışında gösterge yoktur. ESP varsayılan olarak kapalıdır ve menü kapalıyken de çizer.
- Menu sekmesinde İngilizce/Türkçe seçimi. Sekme adları, yeni ESP kontrolleri ve bazı menü düğmeleri çevrilmiştir; Hydra'nın geri kalanı İngilizcedir.
- Bu seçenekler mevcut yapılandırma sistemine dahildir. Kalıcı hale getirmek için Menu > Save kullanın; eski yapılandırmalar yeni alanlar olmadan yüklenebilir.

## Derleme ve durum

Proje `net6.0` hedefler ve kaynak proje dosyası Steam oyun API paketini `AmongUs.GameLibs.Steam` sürüm `2026.9.29` olarak sabitler. Bu bir derleme bağımlılığıdır, oyun içi uyumluluk doğrulaması değildir. Windows x64 üzerinde güncel bir .NET SDK ve proje dosyasındaki NuGet kaynaklarına erişim gerekir:

```powershell
dotnet restore .\src\HydraMenu.csproj
dotnet build .\src\HydraMenu.csproj -c Release --no-restore
```

Derleme başarılı olursa `src/bin/Release/net6.0/HydraMenu.dll` dosyasını uyumlu BepInEx IL2CPP kurulumunda `BepInEx/plugins` içine koyun. Orijinal Hydra DLL ile aynı eklenti kimliğini kullandığından ikisini birlikte yüklemeyin.

**Doğrulama durumu:** Bu çalışma ortamında .NET SDK bulunmadığı ve NuGet kaynaklarına erişilemediği için derlenmedi. Among Us ve oyun dosyaları bulunmadığından hiçbir oyun sürümünde test edilmedi; uyumluluk ve özelliklerin oyun içindeki davranışı bilinmiyor. Önce yukarıdaki derlemeyi çalıştırın; sonra tam oyun sürümünü kaydedip özel bir lobide ESP'nin toplantı, ölüm, ayrılma, kamera ve çözünürlük değişimlerinde davranışını kontrol edin. Bir hata varsa BepInEx günlüğü ve tam oyun sürümüyle yeniden değerlendirin.

## Hydralum'dan port edilen 101 yeni özellik

Bu dal, [NewTabGames/Hydralum](https://github.com/NewTabGames/Hydralum) (Hydra + MalumMenu birleşimi) deposundaki `Hydra-main`, `HydralumScripting` ve `MalumMenuPlus` kaynaklarından **101 yeni modül** ekler. Her modül `src/modules/` altında tek dosyadır, `ModuleManager` içinde alan + `moduleList` kaydı vardır ve kendi sekmesinden `Controls.FeatureToggle` ile açılır/kapanır. Mevcut 61 modül ve 13 routine yeniden port edilmedi (aşağıdaki "Port edilmeyenler" listesi).

Menüye 4 yeni sekme eklendi: **ESP**, **Chat**, **Logging**, **Anti-Bot**. Kalan modüller mevcut sekmelere yerleştirildi (General, Host, Roles, Self, Troll, Sabotage, Spoofer).

### Dağılım

| Kategori | Adet | Modüller |
|---|---|---|
| ESP | 18 | SeeRoles, SeePlayerInfo, NameTagColors, ShowFriendCode, KillCooldownEsp, GaProtectCooldownEsp, AdvancedRoleCooldownEsp, SeeVanishedPhantom, PlayerTracers, TaskArrows, VentEsp, VisionRangeEsp, PlayerRadar, RevealVotes, ShowFps, ShowPing, ShowClock, SchizoColors + `NametagManager`/`EspNametagHelper` altyapısı |
| Roles | 23 | EndlessBattery, EndlessShapeshiftDuration, EndlessTracking, EndlessVentTime, IgnoreImpostorTargets, ImpostorTasks, InfiniteMessageRange, InfiniteProtectRange, InterrogateReach, JudgeImmune, JudgeNoTasks, KillAnyone, KillReach, NoInterrogateCooldown, NoProtectCooldown, NoShapeshiftCooldown, NoTrackingCooldown, NoTrackingDelay, NoVentCooldown, NoVitalsCooldown, PhantomVanish, ShowTasksMenu, TrackReach |
| Self | 13 | Invisibility, SelfDisco, NoClip, InvertControls, MoonWalk, TeleportToCursor, FreeCam, CameraZoomOut, AutoCompleteTasks, FreeMedbayScan, HandAnimations, FpsUnlocker, ColorSniper |
| Logging | 12 | LogJoins, LogDisconnects, LogDeaths, LogMeetings, LogVotes, LogVotekicks, LogShapeshifts, LogVents, LogSabotages, LogTasks, LogGameState, LogGuardianProtect |
| Chat | 11 | EnableChat, UnlockExtraCharacters, UnlockClipboard, UnlockEosFeatures, BypassUrlBlock, LowerRateLimits, ChatDarkMode, ChatTimestamps, ChatExtras, ChatSpam, RecordChat |
| Troll | 9 | KillAllCrew, KillAllImps, DoorSpam, MushroomMixup, TriggerAllSpores, PlatformTroller, RoomLock, ShapeshiftSpam, JailVent |
| Sabotage | 7 | VoteDuringDiscussion, UnfixableLights, UnfixableComms, AutoMovingSwitches, AutoFixCriticalSabotages, CustomSabotageTimer, VentRange |
| Misc | 4 | FreeCosmetics, UnlockAchievements, OpenDoorsOnUse, LobbyTimerEstimate |
| Host | 3 | AntiBot, NoOptionsLimits, SkipMeeting |
| Spoofer | 1 | SpoofAprilFoolsDate |

### Altyapı değişiklikleri

- `src/features/IUpdatableFeature.cs`, `IEspFeature.cs`, `INametagContributor.cs` ve `src/ui/EspRenderer.cs`, `src/ui/NametagManager.cs` eklendi. `MainUI.OnGUI` artık Repaint geçişinde önce ESP çizimini, sonra toplu nametag katmanını çağırır; `ModuleManager.Update` etkin `IUpdatableFeature`'ları her karede dolaşır.
- Nametag katmanı: 0.1 sn'de bir yeniden kurulur, satırlar `"\r\n"` ile ayrılır, renk körlüğü uyumlu isim yükseltmesi ve gövde rengine düşüş vardır. Katkı verenler: SeeRoles, SeePlayerInfo, KillCooldownEsp, GaProtectCooldownEsp, AdvancedRoleCooldownEsp, SeeVanishedPhantom, ShowFriendCode.
- `ModuleManager`'a 101 yeni `public static` alan + `moduleList` girdisi, 4 yeni `using` (chat/esp/logging/sabotage) eklendi. `KillWhileVanished`/`NoKillCooldown` ve `KillAllCrew`/`KillAllImps` gibi örtüşen Malum kopyaları yerine mevcut Hydra altyapısı (NoKillChecks, Host > Kill Everyone) kullanılır; `VentRange` mevcut `VentAsCrewmate` prefix'i false dönerken etkisiz olduğu için README'de uyarı olarak not edildi.

### Bilinen sınırlamalar / dikkat

- **AntiBot:** Hydralum'un `Blacklist` sistemine yapılan `AutoFlag` çağrısı bu depoda Blacklist olmadığı için çıkarıldı; indirme, tespit, host ban ve host olmayan sohbet uyarısı çalışır. Bot listesi `augl.net/SpamBots` adresinden indirilir.
- **RecordChat:** mesajlar bellekte tutulur (en fazla 5000) ve Logging sekmesindeki "Export Chat Log" ile `BepInEx/config/TextLogs` altına `.txt` olarak yazılır; Malum'un pencere içi sohbet günlüğü UI'si port edilmedi.
- **VentRange:** `VentAsCrewmate` açıkken `Vent.CanUse` false döndürdüğü için mesafe çarpanı yalnızca vent kullanımı zaten izinliyken etkilidir.
- **AdvancedRoleCooldownEsp:** açıkken KillCooldownEsp'in kendi etiketi bastırılır (çift satır olmasın diye).
- Malum'un menü kozmetikleri (rgbMode, sekme düzeni), replay kaydı, kendi ForceHost/VotekickHandler döngüleri ve ForceName/CustomName gibi spoof'ları kapsam dışı bırakıldı.

### Port edilmeyenler (zaten var / örtüşüyor)

Mevcut 61 modül + 13 routine yeniden port edilmedi: RpcCheck doğrulayıcıları (SendChat/AddVote/SetHatStr), SpoofDevice/Level/Version, ForceName/CustomName, `unlockVents` (VentAsCrewmate), `kickVents` (DisableVents), VotekickProtection (AntiKick), `avoidPenalties`, LogChat (ChatLogger), tek kullanımlık sabotaj/kapı düğmeleri, Kill While Vanished (NoKillChecks.KillAsPhantom), No Kill Cooldown (NoKillChecks.NoKillCooldown), ve Malum'un hiçbir yerden çağrılmayan 5 koruma anahtarı.

### Doğrulama durumu (bu sürüm)

- Derlenmedi: bu ortamda `dotnet` yok ve NuGet kaynakları (`api.nuget.org`, `nuget.bepinex.dev`, `nuget.samboy.dev`) erişilemez durumda.
- Sözdizimi: `src/` altındaki 252 `.cs` dosyası tree-sitter C# ayrıştırıcısıyla hatasız ayrıştırıldı; `ModuleManager` alanları ile `moduleList` girdileri birebir eşleşiyor ve menüdeki tüm `ModuleManager.<alan>` referansları çözülüyor.
- Oyun içi davranış doğrulanmadı: Among Us kurulu olmadığı için hiçbir özellik test edilmedi. Derleme sonrası özel bir lobide ESP/nametag, Logging ve Anti-Bot sekmeleri ayrı ayrı denenmelidir.
