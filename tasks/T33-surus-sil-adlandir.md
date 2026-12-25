---
model: sonnet
max_turns: 45
---
# Sürüş listesi: silme ve yeniden adlandırma

Kaynak: `docs/TASKS.md` görev 22 (yalnızca silme ve adlandırma; tarih gruplama bu görevde yok).

- `ITripRepository` + `src/MYG.RideR.Infrastructure/Persistence/SqliteTripRepository.cs`:
  - `Trips` tablosuna boş olabilen `Name` sütunu. Mevcut göç yöntemi izlenir (`SqliteTripRepositoryMigrationTests` örnektir); eski veritabanı açılınca kayıtlar aynen kalır.
  - `RenameAsync(Guid id, string? name)`: kırpılır, boşsa NULL olur, en çok 60 karakter.
  - `DeleteAsync(Guid id)`: sürüş ve örnekleri tek transaction içinde silinir.
  - Var olan bir sürüşü yeniden kaydeden yollar (`SaveAsync`, `CompleteAsync`) adı SİLMEZ.
- `TripHeader`'a `Name` eklenir. Listede ad varsa başlık addır ve tarih ayrıntı satırına geçer; yoksa başlık bugünkü gibi tarihtir. `TripDetailPage` başlığı da aynı kuralı izler.
- `TripsPage`: her satırda "⋯" düğmesi → "Yeniden adlandır", "Sil". Silmede onay sorulur: hangi sürüş olduğu (ad/tarih, km) ve geri alınamayacağı yazılır. İşlemden sonra liste yenilenir. Satıra dokununca detay açılması bozulmaz.
- Kaydı süren sürüş silinemez: `ITripRecorder` üzerindeki etkin sürüşse "Önce kaydı durdur." iletisi verilir.
- Silme sonrası toplam km sayacı ve istatistikler kalan sürüşlerden hesaplanır.
- Testler: eski şemadan göç, ad ver/temizle, adın kayıt tamamlanınca korunması, silinen sürüşün örneklerinin de gitmesi, diğer sürüşlerin etkilenmemesi.
- `docs/TASKS.md` görev 22 satırına yapılan kısmı yaz. README'ye 1 satır ekle.

## Ortak kurallar
- Arayüz metinleri Türkçe, mevcut tema ve stil kaynakları kullanılır. Yeni NuGet paketi eklenmez.
- Kayıtlı ayar ve veritabanı biçimi geriye uyumlu kalır; kullanıcının mevcut sürüş kayıtları asla kaybolmaz.
- Yeni mantık arayüzden ayrı bir sınıfta olur ve test edilir.
- Yayın etiketi biçimi (`build-<no>`) ve `.github/workflows/ci.yml` DEĞİŞTİRİLMEZ: telefondaki uygulama güncellemeyi bu etiketten tanır.
- Telefonda denenmemiş davranış "cihazda doğrulanmadı" diye raporlanır.

## Verify
`dotnet test tests/MYG.RideR.UnitTests --nologo -v q`
`dotnet build src/MYG.RideR.Mobile/MYG.RideR.Mobile.csproj -f net10.0-android -c Debug --nologo -v q`

Android derlemesi birkaç dakika sürebilir; komuta uzun süre sınırı (10 dk) ver.
