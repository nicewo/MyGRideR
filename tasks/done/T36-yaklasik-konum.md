---
model: sonnet
max_turns: 45
---
# GPS bulunana kadar haritada yaklaşık konum göster

Sorun: `src/MYG.RideR.Mobile/Platforms/Android/Services/AndroidLocationService.cs` yalnız `LocationManager.GpsProvider` dinliyor. İçeride uydu sinyali yokken harita dünya görünümünde kalıyor; oysa telefon Wi-Fi ve baz istasyonundan yerini hemen biliyor.

İstenen (tasarım kararları verildi):
- Android 12+ (API 31) ve `LocationManager.FusedProvider` varsa o, yoksa `NetworkProvider` yaklaşık konum için kullanılır. Yeni paket ve Google Play Services bağımlılığı eklenmez.
- Açılışta son bilinen yaklaşık konum en çok 10 dakika eskiyse hemen gösterilir, sonra güncel olanı istenir.
- Yaklaşık konum AYRI bir olay/arayüzdür. `ILiveLocationFeed.SampleReceived` ve `ILocationService.LocationChanged` akışına ASLA karışmaz: kayda, mesafeye, hıza, azami hıza, GPX'e ve hız uyarısına girmez. Bunlar yalnız GPS ile çalışır.
- Haritada yaklaşık konum: soluk işaret + doğruluk yarıçapı kadar yarı saydam daire; harita oraya yakınlaşır. İlk GPS konumu gelince normal işarete geçilir ve yaklaşık dinleme kapatılır (pil). GPS 30 saniyeden uzun kesilirse yeniden açılır.
- Üst durum yazısı (T35'teki durum fonksiyonu varsa ona eklenir): yaklaşık konum varken "Yaklaşık konum · uydu aranıyor". Hız 0/boş kalır, uydurulmaz.
- GPS dinleme ayarları (1 sn, 0 m) değişmez. Yalnız gösterge açıkken çalışır; uygulama arka plandayken yaklaşık dinleme kapalıdır.
- Hangi kaynağın gösterileceği kararı arayüzden ayrı, test edilen bir sınıfta olur. Testler: yaklaşık konumun sürüş kaydına girmediği, GPS gelince devreden çıktığı, GPS kesilince döndüğü.
- README'ye 1 satır ekle.

## Ortak kurallar
- Arayüz metinleri Türkçe, mevcut tema ve stil kaynakları kullanılır. Yeni NuGet paketi eklenmez.
- Kayıtlı ayar ve veritabanı biçimi geriye uyumlu kalır; kullanıcının mevcut sürüş kayıtları asla kaybolmaz.
- Yeni mantık arayüzden ayrı bir sınıfta olur ve test edilir.
- Yayın etiketi biçimi (`build-<no>`) ve `.github/workflows/ci.yml` DEĞİŞTİRİLMEZ: telefondaki uygulama güncellemeyi bu etiketten tanır.
- Telefonda denenmemiş davranış "cihazda doğrulanmadı" diye raporlanır.

## Verify
`dotnet test tests/MYG.RideR.UnitTests --nologo -v q`
`dotnet build src/MYG.RideR.Mobile/MYG.RideR.Mobile.csproj -f net10.0-android -c Debug --nologo -v q`

Android derlemesi birkaç dakika sürebilir; komuta uzun süre sınırı (10 dk) ver.


## Result (2026-12-26 00:20, sonnet)
Local build: dotnet ok

GPS bulunana kadar haritada soluk bir işaret ve doğruluk yarıçapı kadar yarı saydam bir daire gösteriliyor. Birim testleri (226/226) ve Android derlemesi geçti; telefonda denenmedi (cihazda doğrulanmadı).
- **Kaynak:** Android 12+ cihazda FusedProvider, yoksa NetworkProvider kullanılıyor. Yeni paket eklenmedi.
- **Kayıttan ayrım:** yaklaşık konum `LocationSample` değil, ayrı bir türdür; kayda, mesafeye, GPX'e ve hız uyarısına giremez.
- **Ne zaman dinlenir:** yalnız gösterge açık, uygulama ön planda ve GPS 30 saniyedir konum vermemişken (ya da hiç vermemişken). Bu karar `ApproximatePositionCoordinator` sınıfında ve test ediliyor.
- **Hız:** yaklaşık konum gösterilirken 0 yazıyor; kayıt sırasında da eski GPS hızı gösterilmiyor.
- **Üst yazı:** "Yaklaşık konum · uydu aranıyor".
`tasks/` altında T37–T42 dosyaları izlenmeyen olarak görünüyor; onları ben oluşturmadım ve dokunmadım. Commit ve push yapılmadı.
STATUS: SUCCESS
Files changed: README.md, src/MYG.RideR.Application/Abstractions/IApproximateLocationService.cs, src/MYG.RideR.Application/Location/ApproximatePositionCoordinator.cs, src/MYG.RideR.Application/Dashboard/GpsStatusPolicy.cs, src/MYG.RideR.Application/Dashboard/GpsStatusTracker.cs, src/MYG.RideR.Mobile/Platforms/Android/Services/AndroidApproximateLocationService.cs, src/MYG.RideR.Mobile/Services/NoOpApproximateLocationService.cs, src/MYG.RideR.Mobile/MauiProgram.cs, src/MYG.RideR.Mobile/ViewModels/DashboardViewModel.cs, src/MYG.RideR.Mobile/Views/DashboardPage.xaml.cs, src/MYG.RideR.Mobile/Controls/MapPanel.xaml.cs, src/MYG.RideR.Mobile/Controls/MapStyles.cs, tests/MYG.RideR.UnitTests/Location/ApproximatePositionCoordinatorTests.cs, tests/MYG.RideR.UnitTests/Dashboard/GpsStatusTrackerTests.cs
Build/Test: `dotnet test tests/MYG.RideR.UnitTests --nologo -v q`: 226/226 passed. `dotnet build src/MYG.RideR.Mobile/MYG.RideR.Mobile.csproj -f net10.0-android -c Debug --nologo -v q`: succeeded, 0 errors, 6 CA1416 warnings in files this task did not change.
Remaining: cihazda doğrulanmadı (yaklaşık konumun gelmesi, dairenin görünümü ve yakınlaştırma, GPS'e geçiş, arka plana alınca dinlemenin kapanması).
