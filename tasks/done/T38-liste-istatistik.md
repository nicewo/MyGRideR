---
model: sonnet
max_turns: 50
---
# Sürüş listesini tarihe göre grupla, haftalık ve aylık istatistik

Kaynak: `docs/TASKS.md` görev 22'nin kalan kısmı ve görev 23.

- Liste: Bugün / Bu hafta / ay adı ve yılı grupları. Satırda mesafe, süre, ortalama ve azami hız. "⋯" menüsü (ad ver, sil) ve satıra dokununca detay açılması bozulmaz.
- `src/MYG.RideR.Application/Trips/StatisticsCalculator.cs`: `ListHeadersAsync` başlıklarından bu hafta, bu ay ve toplam için km, sürüş sayısı, süre; en uzun ve en hızlı sürüş. Hafta pazartesi başlar, yerel saat kullanılır.
- İstatistik sayfası: bu değerler + son 8 haftanın km çubuk grafiği (`GraphicsView`, `LineChartDrawable` örnek alınır). Kayıt yoksa anlaşılır boş durum. En uzun/en hızlı sürüşe dokununca detayı açılır.
- Testler: gün/hafta/ay/yıl sınırları, boş liste, grup sırası.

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


## Result (2026-12-26 00:24, sonnet)
Local build: dotnet ok

STATUS: SUCCESS
Files changed:
- `src/MYG.RideR.Application/Trips/StatisticsCalculator.cs` (yeni)
- `src/MYG.RideR.Application/Trips/TripGrouping.cs` (yeni)
- `src/MYG.RideR.Application/Trips/TripNaming.cs`
- `src/MYG.RideR.Mobile/Controls/BarChartDrawable.cs` (yeni)
- `src/MYG.RideR.Mobile/ViewModels/StatisticsViewModel.cs`
- `src/MYG.RideR.Mobile/ViewModels/TripsViewModel.cs`
- `src/MYG.RideR.Mobile/Views/StatisticsPage.xaml`
- `src/MYG.RideR.Mobile/Views/StatisticsPage.xaml.cs`
- `src/MYG.RideR.Mobile/Views/TripsPage.xaml`
- `tests/MYG.RideR.UnitTests/Trips/StatisticsCalculatorTests.cs` (yeni)
- `docs/TASKS.md`
Build/Test: `dotnet test tests/MYG.RideR.UnitTests --nologo -v q` → 255/255 geçti. `dotnet build src/MYG.RideR.Mobile/MYG.RideR.Mobile.csproj -f net10.0-android -c Debug --nologo -v q` → 0 hata, 6 CA1416 uyarısı (bu görevde dokunulmayan dosyalarda).
Remaining: Cihazda doğrulanmadı: grup başlıkları, "⋯" menüsü, satıra ve en uzun/en hızlı kartlarına dokununca detayın açılması, grafik, dikey ve yatay yerleşim.
