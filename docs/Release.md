# Android Release (imzalı AAB)

Anahtar ve şifreler **asla** repoya girmez; ortam değişkenlerinden okunur. `MYG_KEYSTORE` tanımsızsa Release build imzasız devam eder.

1. **Keystore üret** (bir kez):
   ```
   keytool -genkeypair -v -keystore myg-rider.keystore -alias myg-rider -keyalg RSA -keysize 2048 -validity 10000
   ```
   Keystore'u repo dışında sakla ve yedekle. Kaybı = mağazada güncelleme yapamamak.

2. **Ortam değişkenlerini ayarla** (PowerShell):
   ```powershell
   $env:MYG_KEYSTORE   = "C:\yol\myg-rider.keystore"
   $env:MYG_KEY_ALIAS  = "myg-rider"
   $env:MYG_STORE_PASS = "..."
   $env:MYG_KEY_PASS   = "..."
   ```

3. **Yayınla**:
   ```
   dotnet publish src/MYG.RideR.Mobile/MYG.RideR.Mobile.csproj -f net10.0-android -c Release
   ```

4. **Çıktı**: `src/MYG.RideR.Mobile/bin/Release/net10.0-android/publish/*.aab`

5. **Sürüm artır** (her yayında): `MYG.RideR.Mobile.csproj` içinde `ApplicationDisplayVersion` (görünen sürüm) ve `ApplicationVersion` (tamsayı, her yüklemede artmalı).

## Otomatik güncelleme (GitHub Releases)

- `main`'e kod içeren her push'ta CI imzalı APK üretir ve `build-<N>` etiketiyle Release yayınlar (`ApplicationVersion = N`, sürüm `1.0.N`). Release notu önceki `build-*` etiketinden bu yana commit başlıklarıdır.
- Sadece `*.md`, `docs/`, `assets/`, `tasks/`, `logs/`, `.claude/`, `.agents/` değişen push'lar **yayın yapmaz**. Elle yayın: Actions > CI > Run workflow.
- Uygulama (Release build, Android) açılışta, 6 saatte bir ve Ayarlar > "Güncellemeyi denetle" ile `releases/latest`'e bakar, yeni APK'yı arka planda indirir. Kurulum PackageInstaller session API ile yapılır.
- **İlk güncelleme:** Android bir kez "bilinmeyen uygulamaları yükle" iznini ister (izin verip dönünce hemen devam eder) ve kendi "Yükle" onayını gösterir.
- **Sonrakiler (Android 12+):** uygulama artık kendi kurucusu olduğu için güncelleme **onaysız** kurulur; uygulamadan çıkınca (arka plana geçince) kurulur, açıkken ekranı kapatmaz. Android 11 ve altında her güncellemede tek dokunuş onay kalır. Sessiz kurulum bir kez başarısız olursa bir sonraki açılışta normal onaylı kuruluma düşer.
- Sürüş kaydı sürerken hiçbir şey kurulmaz.
- Yerel debug build'ler (`ApplicationVersion = 1`, farklı imza) asla güncellenmez. İlk kurulumu Releases sayfasındaki APK ile yap; bundan sonra hepsi otomatik.
- Gerekli repo secret'ları: `MYG_KEYSTORE_B64` (keystore'un base64'ü), `MYG_KEY_ALIAS`, `MYG_STORE_PASS`, `MYG_KEY_PASS`. Keystore kaybolursa yüklü uygulama yeni APK'ları kabul etmez (kaldırıp yeniden kurmak gerekir) — yedekle.
