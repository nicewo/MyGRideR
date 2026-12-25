---
model: sonnet
max_turns: 45
---
# Sürüşte ekran açık kalsın, telefon kaydı öldürmesin

Motosiklet göstergesi olarak kullanılıyor; şu an kodda ekranı açık tutan hiçbir şey yok, sürüşte ekran kararıyor.

- Ayarlar'a "Ekranı açık tut" seçeneği: Kapalı / Kayıt sürerken (varsayılan) / Gösterge açıkken. `DeviceDisplay.KeepScreenOn` yalnız gösterge sayfası öndeyken uygulanır; sayfadan çıkınca, uygulama arka plana gidince ve kayıt bitince bırakılır. Kullanıcı güç tuşuyla ekranı yine kapatabilir.
- Pil kısıtlaması: uygulama pil iyileştirmesinden muaf değilse (`PowerManager.IsIgnoringBatteryOptimizations`) Ayarlar'da "Arka planda kayıt kısıtlı olabilir" satırı ve sistemin pil ayarı sayfasını açan düğme (`ACTION_IGNORE_BATTERY_OPTIMIZATION_SETTINGS`; ek izin isteme). Muafsa "Arka planda kayıt serbest" yazar. İlk kayıt başlatılırken en çok bir kez kısa bilgi verilir, kaydı engellemez.
- Karar mantığı (mod, kayıt, sayfa önde mi → açık/kapalı) arayüzden ayrı ve testli.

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


## Result (2026-12-26 00:21, sonnet)
Local build: dotnet ok

- src/MYG.RideR.Mobile/Platforms/Android/Services/AndroidBatteryOptimization.cs (yeni)
- src/MYG.RideR.Mobile/MauiProgram.cs
- src/MYG.RideR.Mobile/ViewModels/DashboardViewModel.cs
- src/MYG.RideR.Mobile/ViewModels/SettingsViewModel.cs
- src/MYG.RideR.Mobile/Views/DashboardPage.xaml.cs
- src/MYG.RideR.Mobile/Views/SettingsPage.xaml
- src/MYG.RideR.Mobile/Views/SettingsPage.xaml.cs
- tests/MYG.RideR.UnitTests/Dashboard/KeepScreenOnPolicyTests.cs (yeni)
- docs/TASKS.md
Build/Test:
- `dotnet test tests/MYG.RideR.UnitTests --nologo -v q`: 244/244 geçti.
- `dotnet build src/MYG.RideR.Mobile/MYG.RideR.Mobile.csproj -f net10.0-android -c Debug --nologo -v q`: 0 hata, 6 CA1416 uyarısı (`RecordingForegroundService.cs` ve `AndroidAppUpdater.cs`, bu görevde değiştirilmedi).
Remaining:
- Cihazda doğrulanmadı: ekranın açık kalması ve bırakılması, güç tuşu davranışı, pil ayarı sayfasının açılması, dönüşte durum satırının yenilenmesi, ilk kayıttaki toast, Ayarlar'ın dikey ve yatay yerleşimi.
- Pil bilgisi, telefon muaf değilken başlatılan ilk kayıtta bir kez gösterilir. Telefon ilk kayıtta muafsa ve kısıtlama sonradan açılırsa, sonraki ilk kısıtlı kayıtta gösterilir.
