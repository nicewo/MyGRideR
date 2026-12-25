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
