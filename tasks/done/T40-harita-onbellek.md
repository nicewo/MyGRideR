---
model: sonnet
max_turns: 45
---
# Harita karoları diskte saklansın

Kaynak: `docs/TASKS.md` görev 28. Kapsam daraltıldı: OpenStreetMap karo kullanım kuralları toplu/önceden indirmeyi yasaklıyor. **Rota boyunca ya da bölge olarak önceden indirme YAPILMAZ.**

- Ekranda görülen karolar uygulama önbellek klasörüne yazılır, internet yokken oradan gösterilir. Karo en az 7 gün saklanır; sunucunun önbellek başlığı daha uzunsa ona uyulur.
- Sınır 300 MB, aşılınca en uzun süredir kullanılmayan silinir. Bozuk ya da yarım yazılmış dosya uygulamayı çökertmez.
- İstekte uygulamaya özel bir User-Agent bulunur (`MYG-RideR/<sürüm>`); kitaplığın varsayılanı kullanılmaz. "© OpenStreetMap contributors" yazısı kalır.
- Ayarlar: "Harita önbelleği: X MB" ve onaylı "Temizle". Sürüş kayıtlarına dokunmaz.
- Sınır/silme mantığı Application ya da Infrastructure'da ve testli.

## Ortak kurallar
- Arayüz metinleri Türkçe, mevcut tema ve stil kaynakları kullanılır. Yeni NuGet paketi eklenmez.
- Kayıtlı ayar ve veritabanı biçimi geriye uyumlu kalır; kullanıcının mevcut sürüş kayıtları asla kaybolmaz.
- Yeni mantık arayüzden ayrı bir sınıfta olur ve test edilir.
- Yayın etiketi biçimi (`build-<no>`) ve `.github/workflows/ci.yml` DEĞİŞTİRİLMEZ: telefondaki uygulama güncellemeyi bu etiketten tanır.
- Telefonda denenmemiş davranış "cihazda doğrulanmadı" diye raporlanır.
- Sürüş kaydı (`TripRecorder`, foreground service) davranışı değişmez. Yarım özellik kullanıcıya gösterilmez.
- Sabit renk/ölçü yerine tema kaynakları; dikeyde ve yatayda (2364x1080 piksel telefon, T34 düzeni) taşma olmaz.
- Biten işin `docs/TASKS.md` satırı güncellenir.

## Verify
`dotnet test tests/MYG.RideR.UnitTests --nologo -v q`
`dotnet build src/MYG.RideR.Mobile/MYG.RideR.Mobile.csproj -f net10.0-android -c Debug --nologo -v q`

Android derlemesi birkaç dakika sürebilir; komuta uzun süre sınırı (10 dk) ver.


## Result (2026-12-26 00:30, sonnet)
Local build: dotnet ok

Files changed:
- `src/MYG.RideR.Application/Abstractions/IMapTileCache.cs` (yeni)
- `src/MYG.RideR.Application/Dashboard/MapCacheText.cs` (yeni)
- `src/MYG.RideR.Infrastructure/Maps/DiskTileCache.cs` (yeni)
- `src/MYG.RideR.Infrastructure/Maps/TileCacheHandler.cs` (yeni)
- `src/MYG.RideR.Mobile/Controls/MapStyles.cs`
- `src/MYG.RideR.Mobile/MauiProgram.cs`
- `src/MYG.RideR.Mobile/ViewModels/SettingsViewModel.cs`
- `src/MYG.RideR.Mobile/Views/SettingsPage.xaml`
- `tests/MYG.RideR.UnitTests/Maps/TileCacheTests.cs` (yeni)
- `docs/TASKS.md`
Build/Test: `dotnet test tests/MYG.RideR.UnitTests --nologo -v q`: 282 geçti, 0 hata. `dotnet build src/MYG.RideR.Mobile/MYG.RideR.Mobile.csproj -f net10.0-android -c Debug --nologo -v q`: 0 hata, 6 CA1416 uyarısı (dokunulmayan dosyalarda).
Remaining (cihazda doğrulanmadı):
- Mapsui'nin karoları verilen `HttpClient` üzerinden çektiği yalnız kitaplık dokümanına dayanıyor. Telefonda haritayı gezip Ayarlar'da MB değerinin arttığını, sonra uçak modunda haritanın göründüğünü kontrol edin.
- Uygulama önbellek klasörünü Android, depolama daralınca kendisi boşaltabilir.
