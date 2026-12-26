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
