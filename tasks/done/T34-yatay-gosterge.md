---
model: sonnet
max_turns: 45
---
# Yatay ekranda hız göstergesi kesiliyor

Gerçek telefonda görüldü (TECNO LK7k, Android 16, yatay pencere 2364x1080 piksel, sürüm 1.0.35): gösterge panelinde saat ve pusula kartları üst satırı kaplıyor, hız kadranının alt yarısı alt çubuğun arkasında kalıyor. **Hız rakamı ve "km/h" hiç okunmuyor.** Dikeyde sorun yok.

İstenen (`src/MYG.RideR.Mobile/Views/DashboardPage.xaml` ve `.xaml.cs`, gerekirse ilgili `Controls`):
- Genişlik yükseklikten büyükse iki sütunlu düzen: solda hız kadranı, kullanılabilir yüksekliğe tamamen sığar ve kaydırma gerektirmez; sağda süre, mesafe, ortalama, azami hız ve altında harita.
- Yatayda saat ve pusula kartları küçülür ya da sağ sütuna taşınır; hız her zaman ekranın en büyük ve kesilmeyen öğesidir.
- Alt çubuk içeriğin üstüne binmez. Yatayda daha alçak olabilir; BAŞLAT/DURDUR eldivenle basılacak kadar büyük kalır (en az 56 birim).
- Dikey düzen bugünkü gibi kalır. Kayıt sürerken telefon döndürülünce kayıt, süre ve rota kesilmez (bugün kesilmiyor, bozma). Harita denetimi her dönüşte yeniden oluşturulmaz.
- Çentik ve gezinme çubuğu boşluklarına uyulur. 800x360 birimlik yatay ekranda da sığar.
- Yatay/dikey kararı ve kadran boyutu hesabı arayüzden ayrı, test edilen küçük bir sınıfta olur.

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


## Result (2026-12-26 00:12, sonnet)
Local build: dotnet ok

Yatay ekran için iki sütunlu düzen eklendi. Telefonda denemedim, **cihazda doğrulanmadı**.
- **Yatay düzen:** Kadran solda, kaydırma alanının dışında, ve boyutu yüksekliğe göre hesaplanıyor. Sağda küçültülmüş saat ve pusula, istatistikler ve harita var; sağ sütun kaydırılabilir.
- **Alt ve üst çubuk:** Yatayda ikisi de daha alçak. BAŞLAT/DURDUR 56 birim.
- **Harita ve kayıt:** Döndürmede yalnızca kadran yer değiştiriyor, harita denetimi yeniden oluşturulmuyor. Kayıt mantığına dokunulmadı.
- **Dikey düzen:** Ölçüler eskisiyle aynı.
- **Çentik ve gezinme çubuğu:** Güvenli alan boşluğu yalnızca yatayda açılıyor.
STATUS: SUCCESS
Files changed: `src/MYG.RideR.Application/Dashboard/DashboardLayout.cs` (yeni), `tests/MYG.RideR.UnitTests/Dashboard/DashboardLayoutTests.cs` (yeni), `src/MYG.RideR.Mobile/Views/DashboardPage.xaml`, `DashboardPage.xaml.cs`, `src/MYG.RideR.Mobile/Controls/SpeedGauge.xaml`, `SpeedGauge.xaml.cs`, `GaugeDrawable.cs`, `BottomToolbar.xaml`, `BottomToolbar.xaml.cs`
Build/Test: `dotnet test tests/MYG.RideR.UnitTests --nologo -v q`: 204/204 geçti. `dotnet build src/MYG.RideR.Mobile/MYG.RideR.Mobile.csproj -f net10.0-android -c Debug --nologo -v q`: başarılı, 0 hata, 6 CA1416 uyarısı (dokunmadığım dosyalarda).
Remaining: Cihazda doğrulanmadı. Telefonda bakılacaklar: yatayda kadran ve hız rakamı, döndürme sırasında harita ve kayıt, çentik ve gezinme çubuğu boşlukları, ölçeklenen kadran yazıları. 800x360 birimlik ekranda sağ sütunda haritayı görmek için kaydırmak gerekir.
