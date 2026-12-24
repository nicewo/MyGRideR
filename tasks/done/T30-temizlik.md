# Yarım kalan düğme ve README
model: haiku
max_turns: 15

- `src/MYG.RideR.Mobile/Controls/BottomToolbar.xaml` ve `.xaml.cs`: "Fotoğraf Ekle" düğmesi yalnız "yakında" diyor. Düğmeyi ve işleyicisini kaldır, kalan düğmeler satıra eşit yayılsın.
- `src/MYG.RideR.Mobile/Controls/MapPanel.xaml.cs` ~109: "Katmanlar" iletisi CARTO diyor, harita OpenStreetMap kullanıyor. Metni koddaki gerçek karo kaynağına göre düzelt, "yakında" ifadesini kaldır.
- README: "Background recording is not yet implemented" ve "mock dashboard data provider" ifadelerini koda göre düzelt (`Platforms/Android/Services/RecordingForegroundService.cs`). Ekran kapalı kaydın gerçek sürüşte doğrulanmadığını yaz. GPX dışa aktarma ve sürüş ayrıntı sayfasını ekle.

## Ortak kurallar
- Arayüz metinleri Türkçe, mevcut tema ve stil kaynakları kullanılır. Yeni NuGet paketi yalnız görev açıkça isterse.
- Kayıtlı ayar ve dosya biçimleri geriye uyumlu kalır (yeni alanlar isteğe bağlı).
- Yeni mantık arayüzden ayrı bir sınıfta olur ve test edilir.
- Kullanıcıya görünen yeni özellik README'ye 1-2 satırla eklenir. Uydurma teknik veri (register, sipariş no, arıza kodu) yazılmaz.

## Verify
`dotnet test tests/MYG.RideR.UnitTests --nologo -v q`


## Result (2026-12-24 22:00, haiku)
Local build: dotnet ok

Üç madde de yapıldı ve unit testler geçti. Mobil projeyi derlemedim, XAML değişikliği yalnızca okunarak doğrulandı.
- **Fotoğraf Ekle:** düğme ve `PhotoClicked` işleyicisi kaldırıldı. Kalan dört düğme `*,*,*,*` ile eşit sütunlara yayıldı. Kayıt düğmesi artık tam ortada değil; ortada kalması istenirse düzen değişmeli, bunu sana bırakıyorum.
- **Katmanlar iletisi:** `MapStyles.CreateBaseLayer()` OpenStreetMap kullandığı için metin "Harita: OpenStreetMap (© OpenStreetMap contributors)." oldu, "yakında" kaldırıldı.
- **README:**
  - "Background recording" satırı, foreground service'i anlatan ve "donanimda dogrulanmadi" etiketli bir cümleyle değiştirildi.
  - `src` altında "mock" ifadesi yoktu. Yerine `ILocationService` üzerinden gelen canlı GPS verisi yazıldı.
  - Trip detail sayfası ile GPX 1.1 dışa aktarma/paylaşım kapsam listesine eklendi.
Kapsam dışı bıraktığım bir şey: README'deki Roadmap paragrafı hâlâ "real GPS acquisition, map rendering..." diyor. Bunlar artık tamam, ama görev yalnızca belirtilen ifadeleri istediği için dokunmadım.
STATUS: SUCCESS
Files changed: src/MYG.RideR.Mobile/Controls/BottomToolbar.xaml, src/MYG.RideR.Mobile/Controls/BottomToolbar.xaml.cs, src/MYG.RideR.Mobile/Controls/MapPanel.xaml.cs, README.md
Build/Test: `dotnet test tests/MYG.RideR.UnitTests --nologo -v q` → Başarılı 170, Başarısız 0. Mobil proje derlenmedi (Android/MAUI build çalıştırılmadı).
Remaining: README Roadmap paragrafı güncel değil (kapsam dışı). Kayıt düğmesi artık ortada değil (eşit dağılım tercih edildi). Ekran kapalı kayıt donanımda doğrulanmadı.
