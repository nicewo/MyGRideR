---
model: sonnet
max_turns: 45
---
# GPS bulunana kadar haritada yaklaşık konum göster

Sorun: `src/MYG.RideR.Mobile/Platforms/Android/Services/AndroidLocationService.cs` yalnız `LocationManager.GpsProvider` dinliyor. İçeride uydu sinyali yokken harita dünya görünümünde kalıyor; oysa telefon Wi-Fi ve baz istasyonundan yerini hemen biliyor.

İstenen (tasarım kararları verildi):
- Android 12+ (API 31) ve `LocationManager.FusedProvider` varsa o, yoksa `NetworkProvider` yaklaşık konum için kullanılır. Yeni paket ve Google Play Services bağımlılığı eklenmez.
- Açılışta son bilinen yaklaşık konum en çok 10 dakika eskiyse hemen gösterilir, sonra güncel olanı istenir.
- Yaklaşık konum AYRI bir olay/arayüzdür. `ILiveLocationFeed.SampleReceived` ve `ILocationService.LocationChanged` akışına ASLA karışmaz: kayda, mesafeye, hıza, azami hıza, GPX'e ve hız uyarısına girmez. Bunlar yalnız GPS ile çalışır.
- Haritada yaklaşık konum: soluk işaret + doğruluk yarıçapı kadar yarı saydam daire; harita oraya yakınlaşır. İlk GPS konumu gelince normal işarete geçilir ve yaklaşık dinleme kapatılır (pil). GPS 30 saniyeden uzun kesilirse yeniden açılır.
- Üst durum yazısı (T35'teki durum fonksiyonu varsa ona eklenir): yaklaşık konum varken "Yaklaşık konum · uydu aranıyor". Hız 0/boş kalır, uydurulmaz.
- GPS dinleme ayarları (1 sn, 0 m) değişmez. Yalnız gösterge açıkken çalışır; uygulama arka plandayken yaklaşık dinleme kapalıdır.
- Hangi kaynağın gösterileceği kararı arayüzden ayrı, test edilen bir sınıfta olur. Testler: yaklaşık konumun sürüş kaydına girmediği, GPS gelince devreden çıktığı, GPS kesilince döndüğü.
- README'ye 1 satır ekle.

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
