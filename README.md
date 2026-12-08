# Location Heat Map App (.NET MAUI / Android)

A sample Android app that records foreground GPS positions, stores them in SQLite, and displays the saved route with translucent heat circles on a .NET MAUI map.

## Important behavior and limitations

- Tracking runs only while the app is open and the user has started tracking.
- A GPS sample is saved immediately when tracking starts, then every 15 seconds.
- Data is stored locally in `location-history.db3` inside the app's private data directory.
- The map uses circles and a route polyline to provide a heat-map-style visualization. It is not a true raster/kernel-density heat map.
- Location history is not uploaded to a server.
- The map requires a valid Google Maps API key for Android. Do not commit a production key to a public GitHub repository.

## Requirements

- Windows 10/11
- Visual Studio 2026 with the .NET MAUI workload and Android SDK/emulator components
- .NET 10 SDK
- Android emulator with Google APIs/Google Play, or a physical Android device
- Google Maps Platform API key with Maps SDK for Android enabled and billing configured as required by Google

The project targets `net10.0-android`. If your Visual Studio installation does not offer .NET 10, update Visual Studio and install the .NET MAUI workload before opening the project.

## Configure Google Maps

1. Create/restrict a Google Maps Platform API key for Android.
2. Enable Maps SDK for Android for the associated project.
3. In `Platforms/Android/AndroidManifest.xml`, replace `YOUR_GOOGLE_MAPS_API_KEY` with your key.
4. Restrict the key to this app's package name and signing certificate for a real deployment.
5. Keep private keys out of public source control. For a classroom repository, consider using a local untracked manifest/key configuration and document the setup for the instructor.

Without a valid key, the app may launch but the map tiles may be blank.

## Emulator location testing

In Android Emulator, open the Extended Controls (`...`) > Location. Set a location or load a route if the emulator version supports it. Keep the app in the foreground while testing because this project intentionally does not request background location permission.

## Project structure

- `Models/LocationRecord.cs` — SQLite record model.
- `Services/LocationDatabase.cs` — SQLite initialization and CRUD operations.
- `MainPage.xaml` — map and controls.
- `MainPage.xaml.cs` — permission handling, GPS sampling, and map overlays.
- `Platforms/Android/AndroidManifest.xml` — Android location permissions and Google Maps key.
- `MauiProgram.cs` — MAUI Maps initialization and dependency injection.

## Data fields

| Field | Meaning |
|---|---|
| Id | SQLite auto-increment primary key |
| Latitude | GPS latitude in decimal degrees |
| Longitude | GPS longitude in decimal degrees |
| AccuracyMeters | Device-reported horizontal accuracy, if available |
| RecordedAtUtc | UTC date/time when the app saved the sample |

## Privacy and responsible use

Obtain the device user's informed permission before recording location. The app requests location only while in use and stores samples locally. Explain to users how to stop tracking and clear their history. Do not use this sample for covert tracking.

