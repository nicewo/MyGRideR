# Grup sürüşü rölesi

Cloudflare Workers + Durable Objects. Sözleşme: `docs/GroupRide.md`. Konum saklanmaz ve loglanmaz.

## Yerelde çalıştırma
Node 22.18 veya üstü gerekir; hesap gerekmez.

```
npm ci
npm run dev     # http://127.0.0.1:8787/v1/health
npm test        # tip denetimi, birim testleri, yerel uçtan uca test
npm run e2e:dotnet  # telefon kodu + yerel röle (.NET SDK gerekir)
```

## Yayın (sahibi yapar)
1. https://dash.cloudflare.com adresinde ücretsiz hesap aç. **Ödeme kartı ekleme**, ücretli plan açma.
2. Bu klasörde `npx wrangler login`.
3. `npx wrangler deploy`.
4. Çıktıdaki `https://myg-rider-relay.<alt-alan>.workers.dev` adresini uygulamadaki `GroupRelayOptions` adres ayarına yaz (görev 31 ile gelir). Adres boşken uygulamada grup sürüşü görünmez.

## Kapatma
`wrangler.jsonc` içinde `"ENABLED": "false"` yapıp `npx wrangler deploy`. Bütün yollar `disabled` döner.

## Kota izleme
Cloudflare paneli → Workers & Pages → `myg-rider-relay` → Metrics (istek sayısı) ve Durable Objects → Metrics (istek, GB-sn). Sınırlar 00:00 UTC'de sıfırlanır; dolunca özellik o gün durur. Gerçek tüketim ölçülmeden kapasite sözü verilmez.
