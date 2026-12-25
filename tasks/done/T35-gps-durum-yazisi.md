---
model: haiku
max_turns: 20
---
# "GPS yok" yazısı gerçek durumu söylesin

Gerçek telefonda görüldü: GPS açık, izin var, 34 uydu görülüyor ama içeride sinyal zayıf olduğu için konum yok. Uygulama "GPS yok" diyor; kullanıcı arıza sanıyor.

`src/MYG.RideR.Mobile/ViewModels/DashboardViewModel.cs` (`GpsStatus`, ~366) ve `Controls/TopStatusBar.xaml.cs`:
- Konum izni yok → "Konum izni yok"
- Telefonun konumu kapalı → "Konum kapalı"
- Açık ama henüz konum alınamadı → "Uydu aranıyor" (turuncu, uyarı rengi; kırmızı değil)
- 60 saniyeden uzun aranıyorsa → "Sinyal zayıf, açık alana çık"
- Konum alınıyorsa bugünkü kalite yazıları aynen kalır. Alınırken kesilirse yine "Uydu aranıyor" olur.
- Yazı dikey ekranda üst çubuğa sığar, taşmaz.
- Durum seçimi `src/MYG.RideR.Application/Dashboard/` altında arayüzden ayrı bir fonksiyondur ve test edilir.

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


## Result (2026-12-26 00:15, sonnet)
Local build: dotnet ok

STATUS: SUCCESS
Files changed: src/MYG.RideR.Application/Dashboard/GpsStatusPolicy.cs, src/MYG.RideR.Application/Dashboard/GpsStatusTracker.cs, src/MYG.RideR.Mobile/Interfaces/ILocationAvailability.cs, src/MYG.RideR.Mobile/Platforms/Android/Services/AndroidLocationAvailability.cs, src/MYG.RideR.Mobile/Services/MauiLocationAvailability.cs, src/MYG.RideR.Mobile/MauiProgram.cs, src/MYG.RideR.Mobile/ViewModels/DashboardViewModel.cs, src/MYG.RideR.Mobile/Controls/TopStatusBar.xaml, src/MYG.RideR.Mobile/Controls/TopStatusBar.xaml.cs, tests/MYG.RideR.UnitTests/Dashboard/GpsStatusPolicyTests.cs, tests/MYG.RideR.UnitTests/Dashboard/GpsStatusTrackerTests.cs
Build/Test: `dotnet test tests/MYG.RideR.UnitTests --nologo -v q`: 218/218 passed. `dotnet build src/MYG.RideR.Mobile/MYG.RideR.Mobile.csproj -f net10.0-android -c Debug --nologo -v q`: succeeded, 0 errors, 6 CA1416 warnings in files this task did not change.
Remaining: cihazda doğrulanmadı (durum yazıları, konum açma/kapama ve izin verme sonrası otomatik yeniden başlama, üst çubukta yazının iki satıra sığması). Sabit kalite dışında bir varsayım eklendi: 10 saniye boyunca konum gelmezse "Uydu aranıyor"a dönülür.
