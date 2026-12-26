---
model: sonnet
max_turns: 40
---
# Grup sürüşü 6/7: üyeler haritada

Kaynak: `docs/TASKS.md` görev 34. T47 `tasks/done/` içinde değilse BLOCKED de.

- `MapPanel`'e ayrı "Group" katmanı: üye noktası (kendi rengi), altında takma ad, yön varsa ok. Güncel: dolu; eski: soluk + "2 dk önce"; bağlantı yok: gri, son yerde kalır. Paylaşımı durduran veya ayrılan haritadan kalkar. Kendi konum noktam ve rota çizgisi grup katmanının üstünde kalır.
- Üye güncellemesi haritayı kendiliğinden kaydırmaz, `_follow` davranışını bozmaz. "Grubu göster" düğmesi (yalnız gruptayken) herkesi ekrana sığdırır; konum düğmesi beni takibe döndürür.
- Tazelik görüntüsü mesaj gelmese de ilerler (gösterge açıkken en sık 5 sn'de bir). Sayfa kapanınca zamanlayıcı ve olay abonelikleri bırakılır.
- Üye noktasına dokununca ad, uzaklık ve hız kısa bilgisi.
- Göstergede grup varken küçük durum rozeti: "Grup 4/5" ve paylaşım açık/kapalı. Hız rakamını kapatmaz.
- Sığdırma, uzaklık ve durum metni hesapları Application'da ve testli.

## Ortak kurallar
- Önce `docs/GroupRide.md` oku; protokol, sınır ve süreler oradadır, değiştirme. Çelişki görürsen raporda yaz.
- Bu görev `docs/AI_RULES.md`'nin istediği açık kapsamdır; kapsam dışına çıkma.
- Arayüz metinleri Türkçe, tema kaynakları kullanılır. Yeni NuGet paketi eklenmez.
- `TripRecorder`, kayıtlı sürüşler, ayar ve veritabanı biçimi değişmez. İkinci GPS akışı açılmaz; konum yalnız `ILiveLocationFeed`'den gelir.
- `.github/workflows/ci.yml` ve `build-<no>` etiketi DEĞİŞTİRİLMEZ.
- Konum, takma ad ve davet kodu hiçbir loga ve çökme kaydına yazılmaz.
- Telefonda denenmeyen davranış "cihazda doğrulanmadı" diye raporlanır. Yayın/deploy YAPILMAZ.
- Biten işin `docs/TASKS.md` satırı güncellenir.

## Verify
`dotnet test tests/MYG.RideR.UnitTests --nologo -v q`
`dotnet build src/MYG.RideR.Mobile/MYG.RideR.Mobile.csproj -f net10.0-android -c Debug --nologo -v q`

Android derlemesi birkaç dakika sürebilir; komuta uzun süre sınırı (10 dk) ver.


## Result (2026-12-26 18:56, sonnet)
Local build: dotnet ok

STATUS: SUCCESS
Files changed: `src/MYG.RideR.Application/Groups/GroupMap.cs` (yeni), `tests/MYG.RideR.UnitTests/Groups/GroupMapTests.cs` (yeni), `src/MYG.RideR.Mobile/Controls/MapPanel.xaml`, `src/MYG.RideR.Mobile/Controls/MapPanel.xaml.cs`, `src/MYG.RideR.Mobile/Controls/MapStyles.cs`, `src/MYG.RideR.Mobile/Views/DashboardPage.xaml`, `src/MYG.RideR.Mobile/Views/DashboardPage.xaml.cs`, `docs/TASKS.md` (görev 34)
Build/Test: `dotnet test tests/MYG.RideR.UnitTests` 514/514 geçti; `dotnet build src/MYG.RideR.Mobile/MYG.RideR.Mobile.csproj -f net10.0-android -c Debug` başarılı, 0 hata, bu görevde dokunulmayan dosyalarda 6 CA1416 uyarısı.
Remaining:
- **Cihazda doğrulanmadı:** harita katmanı, üyeye dokunma, "Grubu göster" sığdırması, 5 sn tazelik ilerlemesi, rozet ve düğme yerleşimi (dikey ve yatay). Ok ve etiket konumu yalnız masaüstünde Mapsui 5.1.0 ile çizdirilerek kontrol edildi.
- **Kendi kararım, rozet sayısı:** "Grup 4/5" sen dahil iletişimdeki / toplam üye sayısıdır. Bağlantısı kopan veya paylaştığı konum 3 dakikadan eski olan sayılmaz. Yeniden bağlanırken sayı yerine "Grup yeniden bağlanıyor" yazar.
- **Kendi kararım, yerleşim:** rozet haritada değil, dönüş kartının üstünde kendi satırında. Harita kartı gizlense de görünür.
- **Kendi kararım, konum düğmesi:** "Grubu göster"den sonra konum düğmesi takibe dönerken sürüş yakınlığını da geri getirir.
- **Harita kartı gizliyse:** üyeler ve "Grubu göster" düğmesi de görünmez.
- **Protokol:** `docs/GroupRide.md` ile çelişki görmedim.
- **Geçici klasör:** `%TEMP%\myg-mapsui-probe` çizim denemesinden kaldı; silme izni verilmedi, elle silebilirsin.
