# Grup sürüşü: kararlar ve protokol

Telefon uygulaması ile rölenin ortak sözleşmesi budur. İki taraf da buna uyar; değişiklik önce burada yapılır.

## Kararlar
- Amaç: davetli küçük grup birbirini haritada canlı görür ve konumun ne kadar eski olduğunu anlar.
- **Ek ücret yok.** Röle Cloudflare Workers ücretsiz planında çalışır; hesaba kart eklenmez, ücretli plan açılmaz. Kota dolunca özellik o gün durur, başka servise geçiş kodu yazılmaz.
- **Konum sunucuda saklanmaz.** Röle son konumu yalnız açık bağlantının üzerinde (WebSocket attachment) tutar, bağlantı kapanınca gider. Depolamaya yalnız grubun açılış/bitiş zamanı yazılır. Konum ve takma ad loglanmaz.
- Geçmiş ve sürüş kayıtları telefonda kalır. Grup özelliği sürüş kaydını başlatmaz, durdurmaz, değiştirmez.
- Hesap yok: davet kodu + takma ad. Kodu bilen katılabilir; bu yüzden kod 8 karakterdir ve süresi dolar.
- Grup en çok **8 kişi**, ömrü **12 saat**.
- Uçtan uca şifreleme ilk sürümde yok: trafik TLS ile korunur, ama röle konumu iletirken görebilir. Arayüz "sunucu göremez" DEMEZ.
- İlk sürümde yok: sohbet, ortak rota, geride kaldı uyarısı, QR okuma.
- Röle adresi boşken uygulamada grup sürüşüne ait hiçbir düğme görünmez.

## HTTP / WebSocket
- `POST /v1/groups` → `201 {"code":"K7M4P2QX","exp":<unix sn>}`
- `GET /v1/groups/{code}/ws` + `Upgrade: websocket` → bağlantı
- `GET /v1/health` → `200 {"v":1,"enabled":true}`
- Hata: `4xx/5xx {"err":"<kod>"}`. Kapalıyken `503 {"err":"disabled"}`.
- Kod alfabesi `23456789ABCDEFGHJKMNPQRSTUVWXYZ` (0 O 1 I L yok), 8 karakter, kriptografik rastgele. Arayüzde `K7M4-P2QX` gösterilir; girişte küçük harf, boşluk ve tire kabul edilir.
- Kod, takma ad ve konum URL sorgu parametresine yazılmaz.

## Mesajlar
UTF-8 JSON metin, en çok 512 bayt (istemci → röle). Her istemci mesajında `v:1` ve `t` zorunlu.

İstemci → röle:
| t | Alanlar | Anlam |
|---|---|---|
| `hello` | `id` (GUID, bu gruba özel rastgele), `k` (GUID, gizli), `n` (takma ad 1–20), `c` (renk 0–7) | İlk mesaj. 10 sn içinde gelmezse bağlantı kapatılır |
| `loc` | `la`, `lo`, `s` (m/sn, isteğe bağlı), `h` (yön 0–360, isteğe bağlı) | Son konum. la/lo 5 ondalık |
| `stop` | - | Paylaşımı durdurdu, grupta kalıyor. Röle son konumunu siler |
| `bye` | - | Gruptan ayrıldı |

Röle → istemci:
| t | Alanlar |
|---|---|
| `welcome` | `exp`, `m`: diğer üyeler `[{id,n,c, loc?:{la,lo,s?,h?,a}}]`; `a` = konumun yaşı (sn) |
| `join` | `id`,`n`,`c` |
| `loc` | `id`,`la`,`lo`,`s?`,`h?` (gönderene geri yollanmaz) |
| `stop` | `id`: haritadan kaldır, listede "paylaşmıyor" |
| `left` | `id`: kendi isteğiyle ayrıldı, listeden kaldır |
| `off` | `id`: bağlantısı koptu; son konumu SİLİNMEZ, eskiyerek soluklaşır |
| `end` | - : grubun süresi doldu |
| `err` | `e`: `full`, `notfound`, `expired`, `disabled`, `version`, `bad`, `idtaken` |

- `k` hiçbir zaman başka üyeye gönderilmez. Aynı `id` bağlıyken yeni bağlantı aynı `k` ile gelirse eskisi kapatılıp yenisi geçer; `k` farklıysa `idtaken`.
- `err` ve `end` sonrası röle bağlantıyı kapatır. İstemci `full/notfound/expired/disabled/version/idtaken/end` sonrası yeniden denemez.
- Bilinmeyen `t` yok sayılır (ileri uyumluluk). Bozuk `loc` düşürülür.
- Konum yaşı alıcının kendi saatinden hesaplanır (geliş anı; `welcome`'da eksi `a`). Telefon saatleri karşılaştırılmaz.

## Gönderim ve tazelik
| Durum | Gönderim aralığı |
|---|---|
| Hız ≥ 40 km/sa | 5 sn |
| Hız < 40 km/sa | 10 sn |
| Duruyor (< 3 km/sa veya hız yok ve < 15 m yer değişimi) | 30 sn |

Tazelik: ≤ 45 sn **güncel**, ≤ 3 dk **eski** (soluk, "1 dk önce"), sonrası **bağlantı yok** (gri, son yer kalır).
Röle, üye başına 2 sn'den sık gelen `loc`'u iletmez; 10 sn'de 20'den fazla mesaj atan bağlantıyı kapatır.
Canlılık: `ClientWebSocket` ping/pong (30 sn). Uygulama düzeyinde ping mesajı YOK (kotadan yer).
Yeniden bağlanma: 2, 4, 8 … en çok 60 sn, ±%20 rastgele.

## Kota (26 Aralık 2026'da resmî sayfadan bakıldı)
https://developers.cloudflare.com/durable-objects/platform/pricing/ : günde 100.000 istek, 13.000 GB-sn; gelen 20 WebSocket mesajı 1 istek sayılır, giden mesaj sayılmaz; 00:00 UTC'de sıfırlanır.
- İstek sınırı, 8 kişi × 3 saat: 5 sn aralıkta grup başına ~864 istek (~115 grup/gün), 10 sn'de ~432 (~230 grup/gün).
- Süre sınırı daha dar olabilir: nesne mesajlar arasında uyumaya uygun değilse 13.000 GB-sn ≈ 28 saat/gün, yani 3 saatlik yalnız ~9 grup. Bu yüzden rölede `setInterval`/`setTimeout`, açık `fetch` veya bekleyen `await` bırakılmaz; yalnız Hibernation API ve alarm kullanılır.
- Gerçek tüketim yayından sonra Cloudflare panelinden ölçülür; ölçülmeden kapasite sözü verilmez.

## Telefonda denenecekler
Aşağıdakilerin hiçbiri cihazda doğrulanmadı. Röle yayınlandıktan sonra:
- [ ] İki telefon: kur, kodu sistem paylaşımıyla gönder, katıl; iki yönde konum, haritada üye, listede uzaklık ve yaş.
- [ ] Ekran kapalı 15 dk: iki telefonda konum akmaya devam ediyor, bildirim görünüyor.
- [ ] Tünel / internetsiz dönüş: üye "eski" ve "bağlantı yok" oluyor, internet gelince kendiliğinden bağlanıyor.
- [ ] Kayıt açık + paylaşım açık; kaydı durdur (paylaşım sürmeli); paylaşımı durdur (kayıt sürmeli); ikisi de kapalıyken bildirim ve GPS kapanıyor.
- [ ] Grup sayfası açıkken paylaşmadan uygulamayı arka plana al: GPS simgesi sönüyor, geri dönünce uzaklık yeniden görünüyor.
- [ ] Pil tüketimi: 1 saatlik sürüşte paylaşım açık ve kapalı karşılaştırması.
- [ ] Cloudflare paneli: aynı sürüş için istek sayısı ve Durable Objects GB-sn; "Kota" bölümündeki tahminle karşılaştır.
