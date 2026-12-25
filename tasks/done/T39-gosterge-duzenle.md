---
model: sonnet
max_turns: 60
---
# Göstergeyi kişiselleştirme: göster/gizle, sırala, boyut

Kaynak: `docs/TASKS.md` görev 24 ve 25. Karar: sürükle-bırak yerine basit ve sağlam bir düzenleme listesi.

- Kart modeli Application'da: `Id`, `Visible`, `Order`, `Size` (S/M/L). Ad çakışması: `Application/Dashboard/DashboardLayout.cs` T34'te yatay/dikey hesabı için kullanıldı, yeni modele başka ad ver (ör. `DashboardCards`).
- Kartlar: Harita, Mesafe, Süre, Ort. hız, Azami hız, İrtifa, Yön, Saat, GPS doğruluğu, Kilometre sayacı. Hız kadranı her zaman görünür ve en büyüktür, gizlenemez.
- JSON olarak `Preferences` `dashboard_cards_v1`. Bozuk ya da eksik JSON varsayılana döner; ileride eklenen kart eski kayıtta kaybolmaz.
- Ayarlar'da "Göstergeyi düzenle" sayfası: her satırda göster/gizle anahtarı, yukarı/aşağı düğmeleri, boyut düğmesi (S→M→L), altta "Varsayılana dön". Geri dönünce gösterge hemen güncellenir.
- Varsayılan düzen bugünkü görünümle aynıdır. Dikey ve yatay düzenin ikisinde de çalışır; harita denetimi gereksiz yere yeniden oluşturulmaz.
- Kayıt sürerken düzenleme açılıp kapanınca kayıt etkilenmez.
- Testler: JSON gidiş-dönüş, bozuk JSON, yeni kart birleştirme, sıralama sınırları.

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


## Result (2026-12-26 00:27, sonnet)
Local build: dotnet ok

Göstergeye kart göster/gizle, sıralama ve S/M/L boyutu eklendi. Birim testleri geçti (269/269), Android Debug derlemesi 0 hata verdi. Telefonda denenmedi (cihazda doğrulanmadı).
Görev metninin belirlemediği noktalarda verdiğim kararlar:
- **Kadranın yeri:** dikeyde her zaman ilk kart satırının altında; varsayılan düzende bugünkü yeriyle aynı. Yatayda eskisi gibi sol sütunda.
- **Boyutlar:** M bugünkü görünüm. L kartı tam genişlik yapar ve yazıyı büyütür, S yazıyı küçültür. Haritada boyut yüksekliği değiştirir (180/260/360). Harita, Kilometre sayacı ve İrtifa her zaman tam genişliktir.
- **GPS doğruluğu:** bugün ayrı kart olarak görünmediği için varsayılan olarak gizli.
- **Alttaki "Yön" yazısı:** İrtifa satırında kalıyor, Yön kartı gizlenince o da gizleniyor.
Commit ve push yapmadım.
STATUS: SUCCESS
Files changed: `src/MYG.RideR.Application/Dashboard/DashboardCards.cs` (yeni), `src/MYG.RideR.Application/Dashboard/DashboardLayout.cs`, `src/MYG.RideR.Mobile/Services/DashboardCardSettings.cs` (yeni), `src/MYG.RideR.Mobile/ViewModels/DashboardCardsViewModel.cs` (yeni), `src/MYG.RideR.Mobile/ViewModels/SettingsViewModel.cs`, `src/MYG.RideR.Mobile/Views/DashboardCardsPage.xaml` ve `.xaml.cs` (yeni), `src/MYG.RideR.Mobile/Views/DashboardPage.xaml` ve `.xaml.cs`, `src/MYG.RideR.Mobile/Views/SettingsPage.xaml`, `src/MYG.RideR.Mobile/AppShell.xaml.cs`, `src/MYG.RideR.Mobile/MauiProgram.cs`, `tests/MYG.RideR.UnitTests/Dashboard/DashboardCardsTests.cs` (yeni), `docs/TASKS.md`
Build/Test: `dotnet test tests/MYG.RideR.UnitTests --nologo -v q`: 269 geçti, 0 başarısız. `dotnet build src/MYG.RideR.Mobile/MYG.RideR.Mobile.csproj -f net10.0-android -c Debug --nologo -v q`: 0 hata, 6 CA1416 uyarısı (bu görevde dokunulmayan dosyalarda).
Remaining: Cihazda doğrulanmadı: dikey ve yatayda taşma, düzenlemeden dönünce güncellenme, gizlenip geri açılan haritanın davranışı, kayıt sürerken düzenleme.
