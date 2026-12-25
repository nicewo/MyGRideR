---
model: sonnet
max_turns: 45
---
# Harita karoları diskte saklansın

Kaynak: `docs/TASKS.md` görev 28. Kapsam daraltıldı: OpenStreetMap karo kullanım kuralları toplu/önceden indirmeyi yasaklıyor. **Rota boyunca ya da bölge olarak önceden indirme YAPILMAZ.**

- Ekranda görülen karolar uygulama önbellek klasörüne yazılır, internet yokken oradan gösterilir. Karo en az 7 gün saklanır; sunucunun önbellek başlığı daha uzunsa ona uyulur.
- Sınır 300 MB, aşılınca en uzun süredir kullanılmayan silinir. Bozuk ya da yarım yazılmış dosya uygulamayı çökertmez.
- İstekte uygulamaya özel bir User-Agent bulunur (`MYG-RideR/<sürüm>`); kitaplığın varsayılanı kullanılmaz. "© OpenStreetMap contributors" yazısı kalır.
- Ayarlar: "Harita önbelleği: X MB" ve onaylı "Temizle". Sürüş kayıtlarına dokunmaz.
- Sınır/silme mantığı Application ya da Infrastructure'da ve testli.

## Ortak kurallar
- Arayüz metinleri Türkçe, mevcut tema ve stil kaynakları kullanılır. Yeni NuGet paketi eklenmez.
- Kayıtlı ayar ve veritabanı biçimi geriye uyumlu kalır; kullanıcının mevcut sürüş kayıtları asla kaybolmaz.
- Yeni mantık arayüzden ayrı bir sınıfta olur ve test edilir.
- Yayın etiketi biçimi (`build-<no>`) ve `.github/workflows/ci.yml` DEĞİŞTİRİLMEZ: telefondaki uygulama güncellemeyi bu etiketten tanır.
- Telefonda denenmemiş davranış "cihazda doğrulanmadı" diye raporlanır.
- Sürüş kaydı (`TripRecorder`, foreground service) davranışı değişmez. Yarım özellik kullanıcıya gösterilmez.
- Sabit renk/ölçü yerine tema kaynakları; dikeyde ve yatayda (2364x1080 piksel telefon, T34 düzeni) taşma olmaz.
- Biten işin `docs/TASKS.md` satırı güncellenir.

## Verify
`dotnet test tests/MYG.RideR.UnitTests --nologo -v q`
`dotnet build src/MYG.RideR.Mobile/MYG.RideR.Mobile.csproj -f net10.0-android -c Debug --nologo -v q`

Android derlemesi birkaç dakika sürebilir; komuta uzun süre sınırı (10 dk) ver.
