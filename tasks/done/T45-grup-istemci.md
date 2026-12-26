---
model: sonnet
max_turns: 40
---
# Grup sürüşü 3/7: röle istemcisi ve GroupRideService

Kaynak: `docs/TASKS.md` görev 31. T43 `tasks/done/` içinde değilse BLOCKED de. Arayüz ve Android kodu yok.

- `Application/Abstractions/IGroupRelayClient.cs`: grup oluştur, bağlan, gönder, mesaj olayı, kopma olayı (neden ile), kapat.
- `Application/Abstractions/IGroupRideService.cs`: `CreateAsync`, `JoinAsync(kod)`, `StartSharingAsync`, `StopSharingAsync`, `LeaveAsync`, üyeler (değişmez anlık kopya), `Changed` olayı, durum: kapalı / bağlanıyor / bağlı / yeniden bağlanıyor / bitti + kullanıcıya gösterilecek neden (kota doldu ya da kapalı, grup dolu, kod yok, süresi doldu, internet yok).
- `Application/Groups/GroupRideService.cs`:
  - Paylaşım açılınca feed `AcquireAsync`, kapanınca/ayrılınca/bitince tam bir kez `ReleaseAsync`. Acquire `false` dönerse paylaşım açılmaz, neden söylenir.
  - Feed olayından ağ beklenmez: son örnek tutulur, tek gönderici döngü yollar; yavaş ağda kuyruk birikmez, yalnız en yeni konum gider.
  - Kopunca sözleşmedeki aralıkla yeniden bağlanır; aynı `id`/`k` ile `hello`. Kalıcı hatada denemez. Kopukken üyeler silinmez.
  - Eşzamanlı ve tekrarlı çağrılar güvenli (iki kez ayrıl, bağlanırken ayrıl). Ayrıldıktan sonra konum GİTMEZ.
  - Grup hatası sürüş kaydını ve göstergeyi etkilemez, istisna sızmaz.
- `Infrastructure/Groups/WebSocketGroupRelayClient.cs`: `ClientWebSocket` (`KeepAliveInterval` 30 sn ve `KeepAliveTimeout`), parçalı mesaj birleştirme, 16 KB gelen sınırı, bağlanma zaman aşımı 15 sn. HTTP hata gövdesindeki `err` ve 429/503/1027 → "bugünlük kapasite doldu veya hizmet kapalı".
- `GroupRelayOptions` (adres). Boş = özellik kapalı. `https` zorunlu; yalnız `localhost`/`127.0.0.1` için `http` kabul (test).
- DI kaydı katmanların kendi uzantı metotlarına.
- Testler: sahte relay + `FakeTimeProvider` benzeri mevcut yöntemle; feed dengesi, ayrıldıktan sonra gönderim yok, aralık, yeniden bağlanma, kalıcı hatada durma, en yeni konumun gitmesi.
- `docs/Architecture.md`'ye 3–4 satır.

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


## Result (2026-12-26 18:44, sonnet)
Local build: dotnet ok

T45 yazıldı: röle istemcisi (`WebSocketGroupRelayClient`) ve `GroupRideService`. 460 birim testinin tamamı geçti. Gerçek röleyle ve telefonda **cihazda doğrulanmadı**; Android projesi derlenmedi.
Kendi verdiğim kararlar:
- **429/503:** kalıcı hata saydım, yeniden denenmiyor.
- **İlk bağlantı başarısızsa:** tekrar denemeden "internet yok" veya ilgili nedenle bitiyor. Yeniden bağlanma yalnız gruba bir kez girildikten sonra çalışıyor.
- **Yeniden bağlanırken `notfound`:** "süresi doldu" olarak gösteriliyor.
- **İmza:** `CreateAsync` ve `JoinAsync` takma ad ile rengi parametre olarak alıyor.
- **`welcome` gelmezse:** 15 sn sonra bağlantı kopmuş sayılıyor.
Sözleşmeyle farklar:
- `docs/GroupRide.md` hataları `4xx/5xx {"err":...}` olarak tanımlıyor. Röle ise WebSocket isteğini reddederken bağlantıyı açıp `err` mesajı gönderiyor. İstemci iki durumu da karşılıyor.
- Başarısız WebSocket yükseltmesinde HTTP gövdesi okunamıyor, yalnız durum koduna bakılıyor. `err` ve 1027 gövdesi yalnız grup oluştururken okunuyor.
STATUS: SUCCESS
Files changed: `src/MYG.RideR.Application/Abstractions/IGroupRelayClient.cs`, `src/MYG.RideR.Application/Abstractions/IGroupRideService.cs`, `src/MYG.RideR.Application/Groups/GroupRideService.cs`, `src/MYG.RideR.Application/Groups/GroupRideState.cs`, `src/MYG.RideR.Application/Groups/GroupRelayOptions.cs`, `src/MYG.RideR.Application/DependencyInjection/ApplicationServiceCollectionExtensions.cs`, `src/MYG.RideR.Infrastructure/Groups/WebSocketGroupRelayClient.cs`, `src/MYG.RideR.Infrastructure/DependencyInjection/InfrastructureServiceCollectionExtensions.cs`, `tests/MYG.RideR.UnitTests/Groups/GroupRideServiceTests.cs`, `tests/MYG.RideR.UnitTests/Groups/WebSocketGroupRelayClientTests.cs`, `tests/MYG.RideR.UnitTests/Groups/ManualTimeProvider.cs`, `docs/Architecture.md`, `docs/TASKS.md`
Build/Test: `dotnet test tests/MYG.RideR.UnitTests --nologo -v q` → 460 geçti, 0 başarısız
Remaining: Cihazda ve gerçek röleyle doğrulanmadı; Android derlemesi çalıştırılmadı. Commit ve push yapılmadı (görev kuralı).
