# Bars Neo

An independent music and desktop studio for Windows 11 x64. This private preview runs as a single WPF application. It can run alongside the earlier Bars applications. It has its own settings, installer and Start menu shortcut.

## Start here

1. Get **Bars-Neo-Setup.exe** from [private releases](https://github.com/ak01a/Bars-Neo/releases). Compare its SHA-256 digest with the release notes. The preview is unsigned.
2. Install for your Windows account and open **Bars Neo** from Start. The portable BarsNeo.exe is an alternative for testing.
3. Play music and turn on the switch on a Studio card. Click the preview for placement, opacity and any mode-specific controls. The gallery uses sample motion on silence. Desktop visualizations use loopback from your default multimedia output.
4. Open **Themes** for appearance. Open Settings for the display, frame rate, sensitivity and wallpaper fill. Enable Dynamic Island separately. Hover to peek, click to pin, and use the down arrow to close. Scroll over the open island or use its right-hand dots to change pages. Configure opening, closing and page animations in Dynamic Island. Drag along the seek bar and release to seek, or press Escape during a drag to cancel. Arrow keys step five seconds when the seek bar has focus. The player must support seeking.
5. Close the studio to keep widgets running. Double-click the tray icon to return. To update, exit through the tray and run the new installer. To remove, use Windows Settings → Apps → Installed apps. Profiles are retained.

## Appearance

The Themes tab offers Mint, Iris, Ember, Glacier, Minimalist, Dusk, Linen, Rose and Cloud. The first six are dark. The last three are light. Change profiles to restore a different theme and layout. Existing Ice and Paper profiles now display as Glacier and Minimalist.

Under **Themes → Visualizer colors**, switch off **Follow the studio theme** to pin a different preset or create your own gradient. Pick three swatches or enter six-digit hex values such as `#56A5E6`. Select **Use colors** to save the gradient for this profile. Custom colors are applied as entered, so pick contrasting colors for your wallpaper.

The island follows the studio colors by default. Switch off **Match studio colors** to choose a Graphite, Ocean or Plum finish. Legacy Ocean and Plum settings stay selected after upgrading. The finish adapts to the light or dark studio background.

Studio shows the current player above the gallery. With no player active, the play and pause button controls only the motion preview. Search filters the gallery. Press Escape in the search field to clear it.

## Library

15 visualizations include spectrum, mirrored and segmented bars, halo, waveform, aurora, orbit, vinyl, cascade, scope, fireflies, horizon, meters, ribbon and bloom. Nine information widgets cover clock, lyrics, playback, calendar, weather, system, storage, notes and track text. The island adds media controls, optional lyrics, calendar, weather, a focus timer, water tracking and a local shortcut shelf.

The Windows media API selects the current player. Spotify and other players choose which controls and timeline data they expose. For synced lyrics play the song, open Settings and import an authorized local LRC file with lines like `[00:06.50]First line`. The active profile stores one file link. There is no lyrics scraping or cloud catalog.

Optional weather uses Open-Meteo. Enter decimal latitude and longitude separated by a comma. Clear the field to stop requests. [Service, attribution and privacy details](docs/PROVENANCE.md).

## Development

Windows 11 x64 with .NET Framework 4.8, Windows runtime metadata and PowerShell. From the checkout run

```powershell
./build.ps1
./tests/verify.ps1
```

The system C# compiler builds the icon generator, the app and the installer. Output goes to build/. The installer test uses a separate per-user test identity, temporarily opens a widget and the island, writes local preview images to build/ and removes its test installation. Images may show the current player and should stay local. Test details and remaining gaps are in [verification](docs/VERIFICATION.md).

This is an early standalone preview. It does not import legacy profiles or promise full Bars 1.7 parity. No public distribution license is granted by this repository.
