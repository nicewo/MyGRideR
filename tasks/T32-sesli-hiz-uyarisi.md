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
