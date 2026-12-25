---
model: haiku
max_turns: 15
---
# "Rota" düğmesi "Sürüşler" olsun, kalan İngilizce metinler Türkçe olsun

- `src/MYG.RideR.Mobile/Controls/BottomToolbar.xaml`: "Rota" düğmesi kayıtlı sürüşler listesini açıyor, yazısı yanıltıcı. Yazıyı "Sürüşler" yap. Olay işleyicisinin adı `RouteClicked` yerine `TripsClicked` olsun (`BottomToolbar.xaml.cs` ile birlikte).
- `Views/TripsPage.xaml` ve `ViewModels/TripsViewModel.cs`: "Trips" → "Sürüşler", "No trips yet." → "Henüz kayıtlı sürüş yok."
- `Views/StatisticsPage.xaml` ve `ViewModels/StatisticsViewModel.cs`: "Statistics" ve diğer İngilizce görünen metinler → Türkçe ("İstatistikler" vb.).
- `AppShell.xaml` içinde görünen İngilizce başlık varsa Türkçeleştir. Route adları ve `nameof(...)` kayıtları değişmez.
- `README.md` Roadmap paragrafı güncel değil (GPS, harita, kayıt, istatistik, GPX yapıldı). `docs/TASKS.md` tablosunda "bekliyor" olan işlere göre düzelt.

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


## Result (2026-12-25 23:45, haiku)
Local build: dotnet ok

STATUS: SUCCESS
Files changed:
- src/MYG.RideR.Mobile/Controls/BottomToolbar.xaml (düğme yazısı "Sürüşler", olay `TripsClicked`)
- src/MYG.RideR.Mobile/Controls/BottomToolbar.xaml.cs (`RouteClicked` → `TripsClicked`)
- src/MYG.RideR.Mobile/Views/TripsPage.xaml (Başlık ve başlık etiketi "Sürüşler", boş durum "Henüz kayıtlı sürüş yok.")
- src/MYG.RideR.Mobile/ViewModels/TripsViewModel.cs (Title "Sürüşler")
- src/MYG.RideR.Mobile/Views/StatisticsPage.xaml (Başlık "İstatistikler"; etiketler Sürüş/Mesafe/Süre/Ortalama/Azami)
- src/MYG.RideR.Mobile/ViewModels/StatisticsViewModel.cs (Title "İstatistikler")
- README.md (Roadmap paragrafı: yapılanlar ve bekleyenler)
- docs/TASKS.md (Uygulama sırası satırı: kalan 22→28, bitenler 0–21)
AppShell.xaml'de görünen İngilizce metin yoktu, değiştirilmedi. Route adları ve `nameof` kayıtları aynen duruyor. Yeni mantık, NuGet, CI ve `build-<no>` etiketi değişmedi.
Build/Test:
- `dotnet test tests/MYG.RideR.UnitTests --nologo -v q`: 170 başarılı, 0 başarısız.
- `dotnet build src/MYG.RideR.Mobile/MYG.RideR.Mobile.csproj -f net10.0-android -c Debug --nologo -v q`: 0 hata, 6 uyarı (CA1416, `RecordingForegroundService.cs` ve `AndroidAppUpdater.cs`; bu görevde dokunulmadı).
Remaining: Telefonda görsel kontrol ve dokunma davranışı yapılmadı: cihazda doğrulanmadı. Settings sayfası ve TripDetail'de kalan Türkçe-dışı metin taranmadı, kapsam dışıydı. `docs/TASKS.md` içindeki görev 1 ve 4 durumları, sayılan "bitenler" aralığı dışında bırakıldı.
