---
model: sonnet
max_turns: 40
---
# Grup sürüşü 2/7: Cloudflare röle (server/relay)

Kaynak: `docs/TASKS.md` görev 30. Yalnız `server/relay/` klasörü. C# koduna dokunma.

- TypeScript + `wrangler` (güncel sürüm, yalnız devDependency). Çalışma zamanı bağımlılığı yok. `package-lock.json` commitlenir, `node_modules/` ve `.wrangler/` commitlenmez (`.gitignore`'da var, kontrol et).
- `wrangler.jsonc`: ad `myg-rider-relay`, bir Durable Object sınıfı `GroupRoom`, ücretsiz planın şartı olan **SQLite** sınıfı (`new_sqlite_classes` migration), `vars.ENABLED="true"`, gözlem/log örneklemesi kapalı. Hesap no, anahtar, ücretli özellik yazılmaz.
- Her grup `idFromName(kod)` ile bir nesne. Oluşturma: kod üret, nesnede kayıt varsa yeni kod dene (en çok 5).
- Durable Object **WebSocket Hibernation API** kullanır (`ctx.acceptWebSocket`, `webSocketMessage/Close/Error`). Üye bilgisi ve son konum `serializeAttachment` ile bağlantıda tutulur, bellekteki değişkene güvenilmez (uyanınca kaybolur). `setInterval/setTimeout` kullanma: nesneyi uyanık tutar ve kotayı yer.
- 10 sn `hello` sınırı ve 12 saat ömür tek `alarm` ile. Alarm yazımını azalt: her mesajda alarm kurma. Süre dolunca `end`, bağlantılar kapanır, `deleteAll`.
- Oluşturulmamış kodda depolama yazılmaz, `notfound` döner. Hız sınırı, 8 kişi sınırı, `idtaken` ve `k` gizliliği sözleşmedeki gibi. `hello` göndermemiş bağlantı üye sayılmaz ama nesne başına en çok 16 açık bağlantı olur.
- `ENABLED` "true" değilse her yol `disabled`.
- Mantık (doğrulama, hız sınırı, üye kuralları) Cloudflare API'sinden ayrı saf modülde olsun; testi `node --test` ile.
- `npm test`: tip denetimi (`tsc --noEmit`) + saf testler + yerel uçtan uca test. Uçtan uca test `wrangler dev`'i yerelde boş bir portta başlatır (hesap gerekmez) ve Node'un `WebSocket`'i ile dener: oluştur, iki üye, konum iletimi, gönderene geri gelmemesi, `stop/bye/off`, 9. kişiye `full`, yanlış kodda `notfound`, `k`'nin sızmaması. Bittiğinde alt süreçleri Windows'ta da kapatır.
- `server/relay/README.md` (Türkçe, kısa): yerelde çalıştırma; sahibinin yapacağı yayın adımları (ücretsiz hesap aç, **kart ekleme**, `npx wrangler login`, `npx wrangler deploy`), çıkan adresi nereye yazacağı, `ENABLED` ile kapatma, panelden kota izleme.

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
`npm --prefix server/relay ci`
`npm --prefix server/relay test`


## Result (2026-12-26 18:38, sonnet)
Local build: dotnet ok

STATUS: SUCCESS
Files changed: `server/relay/` (`package.json`, `package-lock.json`, `tsconfig.json`, `wrangler.jsonc`, `README.md`, `src/index.ts`, `src/room.ts`, `src/rules.ts`, `test/rules.test.ts`, `test/room.test.ts`, `test/e2e.test.ts`), `docs/TASKS.md` (görev 30)
Build/Test: `npm --prefix server/relay ci` geçti (0 açık; `esbuild` ve `workerd` kurulum betikleri npm tarafından engellendi uyarısı var, testler yine çalıştı). `npm --prefix server/relay test` geçti: tip denetimi, 18 birim testi, 7 yerel uçtan uca testi.
Remaining:
- Yayın yapılmadı; gerçek Cloudflare'de ve telefonda doğrulanmadı. 12 saatlik süre dolumu yalnız sahte saatle test edildi.
- Sözleşmedeki belirsizlik: WebSocket yolunda `notfound`, `expired` ve 16 bağlantı aşımı (`full`), HTTP 4xx yerine soket üzerinden `err` mesajıyla bildiriliyor, çünkü telefon başarısız el sıkışmanın gövdesini okuyamaz. `disabled` sözleşmedeki gibi HTTP 503; T45 istemcisi bunu durum kodundan anlamalı.
- Yerel `wrangler dev`, hiç mesaj göndermemiş bir soketi 10. saniyede kapattığında TCP bağlantısını yaklaşık 10 sn sonra düşürüyor. Kapatma çerçevesi zamanında geliyor ve test bunu ölçüyor. Cloudflare'de de böyle olup olmadığı bilinmiyor.
- `typescript`, `@types/node` ve `@cloudflare/workers-types` de yalnız devDependency olarak eklendi (tip denetimi için). Testler Node 22.18 veya üstünü ister.
