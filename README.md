<div align="center">
  <a href="https://myusufgultekin.web.app/"><img src="./assets/myg-project-banner.svg" alt="MYG RIDER — MYG Tech" width="100%"></a>
  <p><img src="https://img.shields.io/badge/.NET%20MAUI-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET MAUI"> <img src="https://img.shields.io/badge/C%23-MVVM-239120?style=for-the-badge&logo=csharp&logoColor=white" alt="C sharp"> <img src="https://img.shields.io/badge/ANDROID-iOS-WINDOWS-2563EB?style=for-the-badge" alt="Platforms"></p>
  <p><a href="https://myusufgultekin.web.app/">MYG TECH</a> · <a href="https://github.com/nicewo">GitHub Profile</a></p>
</div>

---

<p align="center"><img src="assets/logo.png" alt="MYG RideR" width="220" /></p>

# MYG RideR

![CI](https://github.com/nicewo/MyGRideR/actions/workflows/ci.yml/badge.svg)

[![.NET MAUI](https://img.shields.io/badge/.NET%20MAUI-10.0-512BD4?logo=dotnet&logoColor=white)](https://learn.microsoft.com/dotnet/maui/)  
[![C#](https://img.shields.io/badge/C%23-MVVM-239120?logo=csharp&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)  
[![Platform](https://img.shields.io/badge/platform-Android%20%7C%20iOS%20%7C%20Windows-blue)](#)

**MYG RideR** is a dark-themed motorcycle dashboard and ride-tracking app foundation built with .NET MAUI and C#. The solution is organized with Clean Architecture and MVVM to keep UI, application logic, and infrastructure concerns separate.

> **Project status:** Early development. The dashboard uses real GPS, trips are persisted in SQLite, and the map is rendered with Mapsui. Screen-off recording uses an Android foreground service (`RecordingForegroundService`), but it is **not verified on a real ride (donanimda dogrulanmadi)**.

## Current scope

- Dashboard, Trips, Statistics, and Settings pages
- Trip detail page with route map, summary cards, and speed/altitude charts
- GPX 1.1 export and share, for a single trip or for all trips
- Rename and delete saved trips from the trip list (not verified on a device, donanimda dogrulanmadi)
- Spoken speed-limit alert (Turkish TTS, limit 30-200 km/h, off by default); it works only while the location feed is running and is **not verified on a device (donanimda dogrulanmadi)**
- Approximate (network/fused) position on the dashboard map until GPS has a fix; never recorded (not verified on a device, donanimda dogrulanmadi)
- Address search ("Nereye?" on the map, Nominatim) and route line with distance and estimated time (OSRM). The query and your position are sent to those servers only when you search; server addresses can be changed under Ayarlar > Gelişmiş (https only). Not verified on a device (donanimda dogrulanmadi)
- Reusable speed gauge, map panel, status bar, statistic cards, and bottom toolbar
- Dark-first design tokens for colors, typography, and spacing
- MVVM view models and dependency injection setup
- Clock service and live dashboard data feed from the platform GPS (`ILocationService`; Android uses the GPS provider directly)
- Separate Core, Application, Infrastructure, Shared, and Mobile projects

## Technology

- C# / .NET 10
- .NET MAUI (MauiVersion 10.0)
- CommunityToolkit.Maui
- CommunityToolkit.Mvvm
- Dependency Injection
- Clean Architecture and MVVM
- Map: Mapsui + OpenStreetMap (free, no API key; OSM tile usage policy must be followed)

## Solution structure

```text
MYG.RideR.sln
src/
  MYG.RideR.Core/           # Domain primitives and shared core logic
  MYG.RideR.Application/    # Application services and use cases
  MYG.RideR.Infrastructure/ # Infrastructure integrations
  MYG.RideR.Shared/         # Shared constants and contracts
  MYG.RideR.Mobile/         # MAUI UI, views, controls, and view models
docs/
  Architecture.md
  Roadmap.md
  AI_RULES.md
```

## Requirements

- .NET 10 SDK
- .NET MAUI workload
- Android SDK/emulator or a configured Android device for Android development
- On Windows, the appropriate Windows SDK for Windows-targeted builds

## Build

Run from the repository root:

```powershell
dotnet workload restore
dotnet restore MYG.RideR.sln
dotnet build MYG.RideR.sln --no-restore
```

To build specifically for Android:

```powershell
dotnet build src/MYG.RideR.Mobile/MYG.RideR.Mobile.csproj -f net10.0-android
```

Platform builds may require platform-specific workloads, SDKs, signing configuration, and—in the case of iOS/macOS—Apple development tooling.

## Roadmap

Done: real GPS acquisition, map rendering, trip recording and persistence (SQLite), statistics derived from recorded trips, GPX 1.1 export/share, trip detail page, and an Android foreground service for recording with the screen off.

Pending (see [docs/TASKS.md](docs/TASKS.md)): trip list grouping, weekly/monthly statistics, customizable dashboard widgets, turn-by-turn guidance, and offline map tiles. See [docs/Roadmap.md](docs/Roadmap.md) for the project roadmap.

## Grup sürüşü

Davet koduyla en çok 8 kişi, 12 saat boyunca birbirini haritada canlı görür. Hesap gerekmez. Röle (`server/relay`, Cloudflare Workers ücretsiz plan) henüz **yayınlanmadı**; röle adresi boşken uygulamada grup sürüşü görünmez. Sözleşme ve sınırlar: [docs/GroupRide.md](docs/GroupRide.md). Gerçek telefonda ve gerçek Cloudflare'de doğrulanmadı.

Uçtan uca test (telefon kodu + yerel röle): `server/relay` içinde `npm ci` ve `npm run e2e:dotnet`.

### Grup sürüşü ve gizlilik
- Konum yalnız paylaşımı sen başlatınca gönderilir; durdurunca ya da gruptan ayrılınca kesilir.
- Röle konumu saklamaz ve loglamaz; son konum yalnız açık bağlantı süresince bellekte durur. Depolamaya yalnız grubun açılış ve bitiş zamanı yazılır.
- Trafik TLS ile korunur. Uçtan uca şifreleme yoktur: röle, ilettiği konumu görebilir.
- Davet kodunu bilen gruba katılabilir; kodu yalnız güvendiğin kişilerle paylaş.
- Grup özelliği sürüş kaydını başlatmaz, durdurmaz, değiştirmez.

## Privacy note

Location history is sensitive personal data. Before enabling real tracking or cloud sync, define clear permissions, local retention, export/delete behavior, and secure handling of any synchronized data.
