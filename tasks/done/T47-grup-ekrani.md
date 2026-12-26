---
model: sonnet
max_turns: 40
---
# Grup sürüşü 5/7: grup ekranı

Kaynak: `docs/TASKS.md` görev 33. T46 `tasks/done/` içinde değilse BLOCKED de.

- `GroupRidePage` + `GroupRideViewModel` (MVVM, `AppShell` rotası). Giriş: göstergedeki harita panelinde arama düğmesinin yanında grup simgesi. **Röle adresi boşsa düğme hiç görünmez.**
- Gruptayken değil: takma ad (saklanır), renk, "Grup kur", "Koda katıl" (yapıştırınca kod metinden ayıklanır). Büyük dokunma alanı, eldivenle kullanılabilir.
- Gruptayken: kod büyük yazıyla, "Kodu paylaş" (sistem paylaşımı; metin: `MYG RideR grup kodum: K7M4-P2QX`), bitiş saati, üye listesi (renk, ad, uzaklık, "40 sn önce", paylaşmıyor/bağlantı yok), "Paylaşımı başlat / durdur", "Gruptan ayrıl" (onaylı).
- Kurmak veya katılmak konumu kendiliğinden PAYLAŞMAZ. İlk "Paylaşımı başlat"ta bir kez açıklama: konumun gruptaki kişilere canlı gider; kodu bilen herkes gruba girebilir; konum sunucuda saklanmaz ama iletilirken röleden geçer; istediğin an durdurabilirsin. Vazgeçilebilir.
- Hata ve kota metinleri sade Türkçe: "Grup sürüşü bugünlük kapasiteye ulaştı ya da kapalı. Gösterge ve kayıt çalışmaya devam eder."
- Ayarlar'da mevcut sunucu alanlarının yanına "Grup sürüşü sunucusu" (`NavigationSettings` örneğindeki gibi, varsayılan boş, `https` zorunlu). Varsayılan adres tek bir sabitte durur; yayın sonrası oraya yazılacak.
- Görünüm mantığı (metin, hangi düğme görünür) test edilebilir bir sınıfta; testleri yazılır. Dikey ve yatayda (2364x1080) taşma olmaz.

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


## Result (2026-12-26 18:52, sonnet)
Local build: dotnet ok

- Changed: `src/MYG.RideR.Mobile/Controls/MapPanel.xaml`, `Controls/MapPanel.xaml.cs`, `Views/DashboardPage.xaml.cs`, `AppShell.xaml.cs`, `MauiProgram.cs`
- Changed: `src/MYG.RideR.Mobile/ViewModels/SettingsViewModel.cs`, `Views/SettingsPage.xaml`, `Themes/Colors.xaml` (8 rider colours)
- Tests: `tests/MYG.RideR.UnitTests/Groups/GroupScreenTests.cs` (new)
- Docs: `docs/TASKS.md` (task 33)
Build/Test:
- `dotnet test tests/MYG.RideR.UnitTests`: 497/497 passed.
- `dotnet build src/MYG.RideR.Mobile/MYG.RideR.Mobile.csproj -f net10.0-android -c Debug`: succeeded, 0 errors, 6 CA1416 warnings in files this task did not touch.
Remaining:
- **Cihazda doğrulanmadı:** portrait and landscape layout (including 2364x1080 overflow), the 👥 button on the map, the colour selection border, system share, permission prompts, and a real relay.
- **Button stays hidden:** the default relay address is empty, so enter it under Ayarlar → Gelişmiş, or set `GroupRelayOptions.DefaultAddress` after the relay is published.
- **Own decision, distances:** while the group page is open and you are in a group, it holds the same live location feed, even without sharing. No second GPS stream is opened.
- **Own decision, server change:** saving a different relay address leaves the current group first.
- **Own decision, route active:** the group button stays on the map, below the route card.
- **Protocol:** no new conflict with `docs/GroupRide.md`.
- **Cost:** this finishes a milestone, so you may want to run `/cost`.
