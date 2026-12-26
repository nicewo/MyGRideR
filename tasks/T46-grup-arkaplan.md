---
model: sonnet
max_turns: 40
---
# Grup sürüşü 4/7: ekran kapalıyken paylaşım

Kaynak: `docs/TASKS.md` görev 32. T45 `tasks/done/` içinde değilse BLOCKED de.

Sorun: `RecordingForegroundService` yalnız kayıt için açılıyor ve `AndroidRecordingKeepAlive.StopAsync` servisi doğrudan durduruyor. Grup paylaşımı sürerken kayıt bitince servis kapanır ve ekran kapalıyken konum durur; tersi de olur.

- Application'da `KeepAliveCoordinator`: "kayıt" ve "grup" nedenlerini ayrı tutar; ilk neden gelince servis açılır, son neden gidince kapanır. `IRecordingKeepAlive` sözleşmesi ve `TripRecorder` DEĞİŞMEZ. Grup için ayrı arayüz (ör. `IGroupKeepAlive`). Android tarafı tek bir platform arayüzünün arkasında kalır.
- Neden değişince bildirim yazısı güncellenir: "Sürüş kaydediliyor", "Konumun grupla paylaşılıyor", ikisi birden. Konum paylaşımı bildirimde her zaman açıkça yazar. İkinci servis veya ikinci bildirim açılmaz.
- `GroupRideService` paylaşım başlarken/biterken grup nedenini ekler/çıkarır. Android 14+ kuralı: servis yalnız kullanıcı düğmeye basıp uygulama öndeyken başlatılır; başlatılamazsa paylaşım açılmaz ve neden söylenir. Yeniden bağlanma servisi yeniden başlatmaz.
- Yeni Android izni eklenmez (gerekenler manifestte var).
- Testler: kayıt+grup sırasıyla açma/kapamanın bütün sıraları, çift durdurma, açılış hatası.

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
