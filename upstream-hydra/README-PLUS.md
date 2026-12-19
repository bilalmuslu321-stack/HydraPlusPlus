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
