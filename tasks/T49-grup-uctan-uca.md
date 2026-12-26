---
model: sonnet
max_turns: 40
---
# Grup sürüşü 7/7: telefon kodu ile röle birlikte test + gözden geçirme

Kaynak: `docs/TASKS.md` görev 35. T44 ve T48 `tasks/done/` içinde değilse BLOCKED de.

- Uçtan uca test: gerçek `WebSocketGroupRelayClient` + `GroupRideService`, yerelde `wrangler dev` ile çalışan röleye bağlanır. `RIDER_RELAY_URL` ortam değişkeni yoksa test atlanır (CI ve normal test çalışması etkilenmez). `server/relay` içine röleyi başlatıp bu testi çalıştırıp kapatan `npm run e2e:dotnet` komutu.
- Senaryolar: kur + katıl, konum iki yönde, paylaşımı durdur, ayrıldıktan sonra konum gitmemesi, röle kapanıp açılınca yeniden bağlanma, 9. kişi, yanlış kod, `ENABLED=false`.
- Çıkan uyumsuzluklar `docs/GroupRide.md`'ye göre düzeltilir.
- Gözden geçir ve bulduğunu düzelt: feed/servis sızıntısı, gizli `k`'nin veya konumun loga gitmesi, röle adresi boşken görünen bir grup öğesi, rölede uyumayı engelleyen zamanlayıcı.
- `README.md`'ye kısa "Grup sürüşü" ve gizlilik bölümü. `docs/GroupRide.md` sonuna "Telefonda denenecekler" listesi: iki telefon, ekran kapalı 15 dk, tünel/internetsiz dönüş, kayıt açık/kapalı birleşimleri, pil tüketimi, Cloudflare panelinde istek ve GB-sn ölçümü.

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
`npm --prefix server/relay test`
`npm --prefix server/relay run e2e:dotnet`
