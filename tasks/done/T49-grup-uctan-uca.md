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


## Result (2026-12-26 18:59, sonnet)
Local build: dotnet ok

Grup sürüşünde telefon kodu yerel `wrangler dev` rölesine karşı çalıştırıldı: 6 uçtan uca test geçti. Protokol uyumsuzluğu çıkmadı ve `docs/GroupRide.md` ile çelişki görmedim.
**Bulunup düzeltilen sorun:** Grup sayfası açıkken uygulama arka plana alınırsa sayfa konumu bırakmıyordu, yani paylaşım kapalıyken de GPS açık kalabiliyordu. `GroupRidePage` artık pencere durunca konumu bırakıyor, dönünce yeniden alıyor. Bu davranış cihazda doğrulanmadı.
**Gözden geçirmede sorun çıkmayanlar:**
- Grup kodunda `k`, konum, takma ad veya davet kodu loga yazılmıyor.
- Rölede uyumayı engelleyen zamanlayıcı yok.
- Adres boşken grup düğmeleri görünmüyor. Ayarlar > Gelişmiş'teki "Grup sürüşü sunucusu" alanı ise görünüyor; adres oradan girildiği için bıraktım.
`e2e.test.ts` içindeki röle başlatma ve kapatma kodunu, yeni komutla ortak kullanmak için `relay-process.ts` dosyasına taşıdım. Yayın yapılmadı. Faz bittiği için `/cost` çalıştırabilirsin.
STATUS: SUCCESS
Files changed: tests/MYG.RideR.UnitTests/Groups/GroupRelayE2ETests.cs (yeni), server/relay/test/e2e-dotnet.ts (yeni), server/relay/test/relay-process.ts (yeni), server/relay/test/e2e.test.ts, server/relay/package.json, server/relay/README.md, src/MYG.RideR.Mobile/Views/GroupRidePage.xaml.cs, README.md, docs/GroupRide.md, docs/TASKS.md
Build/Test: `dotnet test tests/MYG.RideR.UnitTests` 514 geçti, 6 atlandı (röle testleri, `RIDER_RELAY_URL` yok); `npm --prefix server/relay test` tip denetimi + 18 + 7 geçti; `npm --prefix server/relay run e2e:dotnet` 6/6 geçti; Android Debug build 0 hata, 6 CA1416 uyarısı
Remaining: telefonda ve gerçek Cloudflare'de doğrulanmadı (donanimda dogrulanmadi), liste `docs/GroupRide.md` "Telefonda denenecekler" altında; röle yayınlanmadı
