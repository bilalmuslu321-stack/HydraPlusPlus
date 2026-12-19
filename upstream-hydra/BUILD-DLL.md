# HydraMenu.dll nasıl üretilir

## Neden burada derleyemiyorum

Bu çalışma ortamında DLL üretilemiyor; üç bağımsız engel var:

1. **.NET SDK yok.** `dotnet`, `msbuild`, `mono`/`mcs` kurulu değil ve SDK yalnızca Microsoft indirme sunucularından (bu ortamda erişilemez) temin edilebiliyor.
2. **NuGet erişimi kapalı.** Proje `AmongUs.GameLibs.Steam 2026.9.29`, `BepInEx.Unity.IL2CPP 6.0.0-be.735` ve `BepInEx.IL2CPP.MSBuild` paketlerine ihtiyaç duyuyor; `api.nuget.org` ve `nuget.bepinex.dev` bu ortamdan erişilemiyor. Oyun derlemeleri olmadan `PlayerControl`, `ShipStatus` gibi binlerce tip çözümlenemez.
3. **GitHub Actions iş akışı bu hesapla push edilemiyor.** Arena'nın GitHub App token'ında `workflows` izni yok: `.github/workflows/build.yml` dosyasını commit'leyip push etmek "refusing to allow a GitHub App to create or update workflow ... without workflows permission" hatasıyla reddediliyor.

Dolayısıyla "derlenmiş DLL" şu an ne workspace'e ne de repoya konabiliyor. Aşağıdaki iki yol, dakikalar içinde gerçek `HydraMenu.dll` verir.

## Yol A — GitHub Actions ile (önerilen, tarayıcıdan)

Workflow dosyası hazır: `.github/workflows/build.yml` (workspace içinde). Sadece deponuza eklemeniz gerekiyor, çünkü bu token workflow dosyası push edemiyor.

1. GitHub'da depoyu açın → **Add file → Create new file**.
2. Dosya adı: `.github/workflows/build.yml`
3. Workspace'teki `.github/workflows/build.yml` dosyasının içeriğini olduğu gibi yapıştırın → **Commit changes** (`main` dalına).
4. **Actions** sekmesi → *Build HydraMenu* → **Run workflow** (veya dalı push edin, otomatik çalışır).
5. Yeşil çalışmanın altındaki **Artifacts → HydraMenu-dll** indirip açın: içinde `HydraMenu.dll` var. `BepInEx/plugins` içine koyun.

İş akışı aynı zamanda `v*` etiketi push edildiğinde DLL'i release asset olarak ekler.

> Not: Workflow dosyasını repoya ekledikten sonra bana söylerseniz, çalışmayı ben tetikleyip derleme hatalarını okuyup kaynakta düzeltebilirim (bu token'la run tetikleme/ log okuma yetkisi var). İlk derlemede hata çıkması normaldir: 101 modül hiç derlenmedi, yalnızca sözdizimi denetlendi.

## Yol B — Kendi makinenizde

Windows x64, güncel [.NET SDK](https://dotnet.microsoft.com/download) ve NuGet erişimi gerekir:

```powershell
cd upstream-hydra
.\build-dll.ps1            # veya: .\build-dll.ps1 -Configuration Release
# çıktı: src\bin\Release\net6.0\HydraMenu.dll
```

Linux/macOS:

```bash
cd upstream-hydra
./build-dll.sh Release
# çıktı: src/bin/Release/net6.0/HydraMenu.dll
```

Elle eşdeğeri:

```powershell
dotnet restore .\src\HydraMenu.csproj
dotnet build   .\src\HydraMenu.csproj -c Release --no-restore
```

## Kurulum

`HydraMenu.dll` dosyasını uyumlu **BepInEx 6 IL2CPP (x64)** kurulumunun `BepInEx/plugins` klasörüne kopyalayın. Eklenti kimliği orijinal Hydra ile aynıdır (`com.mrd.hydramenu`), ikisini birlikte yüklemeyin.

## İlk derlemede hata çıkarsa

Kaynak hiç derlenmediği için ilk `dotnet build` çıktısında hata görmeniz olası. Derleme çıktısını (özellikle `error CS...` satırlarını) bana iletin; hataları tek tek düzeltip dalı güncellerim. Yol A'yı seçtiyseniz çalışma loglarına ben de erişebilirim.
