---
model: sonnet
max_turns: 60
---
# Rota takibi: sıradaki dönüş ve sapınca yeniden hesaplama

Kaynak: `docs/TASKS.md` görev 27. T41 `tasks/done/` içinde değilse BLOCKED de.

- Rotaya en yakın nokta, kalan mesafe, sıradaki manevra ve ona uzaklık hesabı Application'da, arayüzsüz ve testli (dönüşe yaklaşma, geçilen dönüş, kendi üstünden geçen rota, varış).
- Yalnız GPS konumu kullanılır; yaklaşık konum (T36) rota takibine girmez.
- Göstergede dönüş kartı: ok, "300 m sonra sağa", cadde adı, kalan km. Hız rakamını kapatmaz, dikey ve yatayda okunur.
- Rotadan 50 m'den fazla ve en az 10 sn sapılırsa yeniden rota; en çok 30 sn'de bir. İnternet yoksa eski rota kalır, tekrar tekrar ileti çıkmaz.
- Sesli dönüş uyarısı (300 m ve 50 m kala) mevcut `SpeechService` ile. Ayarlar'da aç/kapa, varsayılan kapalı. Hız uyarısıyla üst üste konuşmaz.
- Varışa 30 m kala rota biter. Rota takibi kaydı başlatmaz ve durdurmaz.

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


## Result (2026-12-26 00:41, sonnet)
Local build: dotnet ok

STATUS: SUCCESS
Files changed:
- New: `src/MYG.RideR.Application/Navigation/RouteGuide.cs`, `RouteTracker.cs`, `TurnText.cs`, `src/MYG.RideR.Mobile/Services/RouteGuidanceService.cs`, `RouteVoiceSettings.cs`, `tests/MYG.RideR.UnitTests/Navigation/RouteGuideTests.cs`
- Modified: `Navigation/NavigationModels.cs`, `Navigation/RoutePlanner.cs`, `OsmResponseParser.cs`, `MapPanel.xaml.cs`, `MauiProgram.cs`, `SpeechService.cs` (a second warning now waits up to 6 s instead of being dropped), `SettingsViewModel.cs`, `SettingsPage.xaml`, `DashboardPage.xaml` and `.xaml.cs`, `OsmNavigationServiceTests.cs`, `docs/TASKS.md`
Build/Test: `dotnet test tests/MYG.RideR.UnitTests --nologo -v q`: 323 passed, 0 failed. `dotnet build src/MYG.RideR.Mobile/MYG.RideR.Mobile.csproj -f net10.0-android -c Debug --nologo -v q`: succeeded, 0 errors, 6 CA1416 warnings in files this task did not change.
Remaining: not tried on the phone (donanimda dogrulanmadi): turn card layout in portrait and landscape, arrow glyphs, voice timing, and rerouting on a real ride and without internet. Route following only runs while the GPS feed is open (dashboard visible or recording).
