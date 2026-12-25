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
