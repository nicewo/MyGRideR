---
model: sonnet
max_turns: 45
---
# Sesli Uyarı düğmesi gerçek hız uyarısı olsun

Sorun: `src/MYG.RideR.Mobile/Controls/BottomToolbar.xaml.cs` içindeki `AlertClicked` yalnızca bir alanı değiştirip "açık/kapalı" iletisi gösteriyor; hiçbir yerde ses çıkmıyor.

İstenen (tasarım kararları verildi):
- `src/MYG.RideR.Application/Dashboard/SpeedAlertMonitor.cs`: arayüzden bağımsız sınıf. Girdi: `LocationSample`, sınır (km/h). Çıktı: şimdi uyarı verilsin mi.
  - Hızı olmayan ya da `AccuracyMeters > TrackingThresholds.MaxAccuracyMeters` olan örnek yok sayılır.
  - Arka arkaya 2 geçerli örnek sınırın üstündeyse uyarır (tek GPS sıçramasında uyarmaz).
  - Hız üstte kaldıkça en fazla 30 saniyede bir tekrarlar. Hız `sınır - 5` altına inince sıfırlanır, sonraki aşımda hemen uyarır. Zaman, örneğin zaman damgasından alınır.
- Mobil tarafta singleton bir servis `ILiveLocationFeed.SampleReceived` olayını dinler; sayfaya veya sayfanın görünür olmasına bağlı DEĞİLDİR. Böylece ekran kapalı kayıtta da çalışır. Uygulama açılışında bir kez başlatılır, çift abonelik olmaz. Servis konum akışını kendisi açmaz (AcquireAsync çağırmaz).
- Ses: MAUI `TextToSpeech.Default`, varsa Türkçe ses. Metin: "Hız sınırı aşıldı. 95". Önceki konuşma bitmeden yenisi başlamaz. TTS hatası uygulamayı çökertmez, kaydı durdurmaz.
- `Platforms/Android/AndroidManifest.xml`: Android 11+ için `<queries><intent><action android:name="android.intent.action.TTS_SERVICE" /></intent></queries>` eklenir (varsa `queries` bloğuna).
- Ayarlar sayfası: "Sesli hız uyarısı" aç/kapa ve sınır seçimi (30–200 km/h, 5'er 5'er). `Preferences`: `speed_alert_enabled` (varsayılan false), `speed_alert_limit_kmh` (varsayılan 90). Ayrıca "Sesi dene" düğmesi: aynı metni hemen okur; ses motoru yoksa bunu Türkçe söyler.
- Alt çubuktaki düğme: dokununca açar/kapatır, ayar kalıcıdır. Yazısı durumu gösterir: "Uyarı 90" ya da "Uyarı kapalı". Ayarlar'da değişince de güncellenir. Eski ileti kutusu kaldırılır.
- Testler: tek sıçrama uyarmaz, 2 örnek uyarır, 30 sn tekrar, histerezis, düşük doğruluk ve hızsız örnek.
- README'ye 1-2 satır ekle.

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


## Result (2026-12-25 23:47, sonnet)
Local build: dotnet ok

STATUS: SUCCESS
Files changed: README.md, src/MYG.RideR.Application/Dashboard/SpeedAlertMonitor.cs (yeni), src/MYG.RideR.Application/Dashboard/SpeedAlertOptions.cs (yeni), src/MYG.RideR.Mobile/Services/SpeedAlertSettings.cs (yeni), src/MYG.RideR.Mobile/Services/SpeechService.cs (yeni), src/MYG.RideR.Mobile/Services/SpeedAlertService.cs (yeni), src/MYG.RideR.Mobile/MauiProgram.cs, src/MYG.RideR.Mobile/Controls/BottomToolbar.xaml, src/MYG.RideR.Mobile/Controls/BottomToolbar.xaml.cs, src/MYG.RideR.Mobile/ViewModels/SettingsViewModel.cs, src/MYG.RideR.Mobile/Views/SettingsPage.xaml (kart sığsın diye ScrollView eklendi), src/MYG.RideR.Mobile/Platforms/Android/AndroidManifest.xml, tests/MYG.RideR.UnitTests/Dashboard/SpeedAlertMonitorTests.cs (yeni)
Build/Test: `dotnet test tests/MYG.RideR.UnitTests --nologo -v q` 178/178 geçti; `dotnet build src/MYG.RideR.Mobile/MYG.RideR.Mobile.csproj -f net10.0-android -c Debug --nologo -v q` başarılı (0 hata, gösterilen 6 CA1416 uyarısı bu görevde değiştirilmeyen dosyalardan)
Remaining: Cihazda doğrulanmadı (donanimda dogrulanmadi): TTS sesi, ekran kapalıyken uyarı, düğme ve Ayarlar arayüzü. Uyarıda okunan sayıyı anlık hız olarak yorumladım; "Sesi dene" örnek olarak sınır + 5 okur (varsayılan ayarda 95).
