---
model: sonnet
max_turns: 60
---
# Adres arama ve rota çizme

Kaynak: `docs/TASKS.md` görev 26.

- `INavigationService` (Application) + `OsmNavigationService` (Infrastructure). Nominatim `/search` (User-Agent `MYG-RideR/<sürüm>`, istekler arası en az 1 sn, sonuç önbelleği, `accept-language=tr`). Yazarken otomatik arama YAPILMAZ, yalnız "Ara"ya basınca. OSRM `/route/v1/driving` (`overview=full&geometries=polyline6&steps=true`).
- Polyline6 çözücü Application'da, testli. Yanıt ayrıştırma örnek JSON ile test edilir; testler internete çıkmaz.
- Arayüz: haritada "Nereye?" düğmesi → arama sayfası → sonuç listesi → seçince rota çizgisi + toplam mesafe ve tahmini süre kartı + "Rotayı kapat". Kayıt çizgisinden farklı renk.
- Başlangıç GPS konumudur; yoksa T36'daki yaklaşık konum, o da yoksa anlaşılır ileti.
- İnternet yok, sonuç yok, sunucu meşgul durumları Türkçe ve kısa iletiyle anlatılır; uygulama donmaz.
- Arama sayfasında bir satır: "Aranan adres ve konumun OpenStreetMap ve OSRM sunucularına gönderilir." Kullanıcı arama yapmadıkça hiçbir şey gönderilmez.
- Sunucu adresleri Ayarlar > Gelişmiş altında değiştirilebilir (yalnız https). README'ye 1-2 satır.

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


## Result (2026-12-26 00:35, sonnet)
Local build: dotnet ok

Address search and route drawing are in place, and both verify commands pass. Nothing has been tried on the phone (donanimda dogrulanmadi), and nothing is committed or pushed.
- **Flow:** "Nereye?" on the map opens the search page. Picking a result draws a purple route, separate from the orange recording line, with a card showing distance, estimated time and "Rotayı kapat".
- **Servers:** search and routing only send data when you press "Ara" (or the keyboard's search key) or pick a result. Server addresses are under Ayarlar > Gelişmiş, https only.
- **Start point:** it is taken when you press "Nereye?". If there is no GPS or approximate position yet, you have to go back, wait for one and open the search again.
- **Limits:** the route is kept in memory only, so closing the app clears it. If the map card is hidden in the dashboard layout, the "Nereye?" button is hidden with it.
STATUS: SUCCESS
Files changed:
- New: `src/MYG.RideR.Application/Abstractions/INavigationService.cs`, `src/MYG.RideR.Application/Navigation/` (7 files), `src/MYG.RideR.Infrastructure/Navigation/` (2 files)
- New: `src/MYG.RideR.Mobile/Services/NavigationSettings.cs`, `ViewModels/RouteSearchViewModel.cs`, `Views/RouteSearchPage.xaml` and `.xaml.cs`, `tests/MYG.RideR.UnitTests/Navigation/` (3 files)
- Modified: `MauiProgram.cs`, `AppShell.xaml.cs`, `Controls/MapPanel.xaml` and `.xaml.cs`, `Controls/MapStyles.cs`, `ViewModels/DashboardViewModel.cs`, `ViewModels/SettingsViewModel.cs`, `Views/DashboardPage.xaml.cs`, `Views/SettingsPage.xaml`, `README.md`, `docs/TASKS.md`
Build/Test: `dotnet test tests/MYG.RideR.UnitTests --nologo -v q`: 315 passed, 0 failed. `dotnet build src/MYG.RideR.Mobile/MYG.RideR.Mobile.csproj -f net10.0-android -c Debug --nologo -v q`: succeeded, 0 errors, 6 CA1416 warnings in files this task did not touch.
Remaining: on-device check (donanimda dogrulanmadi): search and route against the live servers, the offline message, and the card and button layout in portrait and landscape.
