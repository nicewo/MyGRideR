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
