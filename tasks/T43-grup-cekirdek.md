---
model: sonnet
max_turns: 40
---
# Grup sürüşü 1/7: modeller, protokol ve hesaplar (ağsız)

Kaynak: `docs/TASKS.md` görev 29. Yalnız saf kod ve test; ağ, arayüz, Android kodu yok.

- `src/MYG.RideR.Core/Domain/GroupRide.cs`: `GroupMember` (id, takma ad, renk 0–7, son `LocationSample?`, `LastSeen`, paylaşıyor mu, bağlı mı) ve sınır sabitleri.
- `src/MYG.RideR.Application/Groups/`:
  - `GroupCode`: normalleştir (küçük harf, boşluk, tire), doğrula, `K7M4-P2QX` biçiminde göster.
  - `GroupProtocol`: gelen/giden mesajların `System.Text.Json` source generator ile çevrimi. Sayılar kültürden bağımsız (Türkçe telefonda ondalık virgül çıkmamalı). Aralık dışı/NaN koordinat, aşırı uzun ad, eksik alan, bozuk JSON istisna atmaz, mesaj reddedilir. Gelen takma addaki kontrol ve yön değiştirme karakterleri temizlenir.
  - `GroupSendPolicy`: son gönderilen konum + yeni örnek + zaman → gönder/gönderme. `TimeProvider` ile.
  - `GroupFreshness`: güncel/eski/bağlantı yok + metin ("şimdi", "40 sn önce", "2 dk önce").
  - `GroupMemberList`: `welcome/join/loc/stop/left/off` mesajlarını üye listesine uygular. `off` son konumu silmez; yeniden bağlanınca gelen `welcome` listeyi tazeler, henüz dönmemiş üyenin son konumu korunur; sıra kararlıdır.
- Testler: `tests/MYG.RideR.UnitTests/Groups/`. tr-TR kültüründe ondalık testi, her ret durumu, aralık sınırları, tazelik eşikleri, `off` sonrası konumun kalması dahil.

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
