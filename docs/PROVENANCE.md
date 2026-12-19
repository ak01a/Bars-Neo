# Authorship and dependency inventory

## Initial implementation · 19 December 2026

Bars Neo was authored with Codex for ak01a in a fresh repository. The functional brief came from user requirements and the earlier project discussion. Earlier software had been inspected in this chat, so this is not a formally isolated clean-room process. The initial commit contains newly written C# and PowerShell. No source folders, binary helpers, icons, installer payloads or dependency trees were imported from the legacy apps. The name was requested by the user. Trademark availability has not been established.

| Component | Origin and purpose |
| --- | --- |
| Audio.cs | Local WASAPI COM declarations and a windowed 1024-point spectrum transform |
| Canvas.cs | WPF geometry, visualizations and information rendering |
| Data.cs | XML profiles, LRC parser, Windows media session, system metrics and optional weather |
| Desktop.cs | Explorer desktop hosting, click-through fallback and render scheduling |
| Studio.cs, Island.cs, IslandView.cs, Controls.cs, Entry.cs | WPF controls, gallery, island, lifecycle and test entry point |
| packaging/Icon.cs and Setup.cs | Locally generated four-stroke icon and separate per-user installer |
| build.ps1 and tests | Build, verification and reference comparison scripts |

## Runtime and tools

The application uses Microsoft Windows APIs and installed .NET Framework assemblies including WPF, Windows Forms, System.Drawing, System.Web.Extensions, the XML serializer and runtime Windows metadata. The Windows Script Host shortcut component is used at installation. These are system prerequisites. No framework assemblies, fonts, SDKs, player assets or stand-alone third-party packages are bundled. Runtime artwork and track data come from the current Windows media session. The project has no npm or NuGet package dependencies.

Python 3 is used only for the optional comparison script. LLVM clang-format was used as a development tool under Apache-2.0 with LLVM exceptions. Neither Python nor clang-format ships in the app.

## Data and attribution

Weather data by [Open-Meteo](https://open-meteo.com/) under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Current temperature and wind are reformatted for display. Saved coordinates and the request IP reach Open-Meteo on profile activation and refresh roughly every 30 minutes. Weather is disabled until configured. The free endpoint is for noncommercial use under the [service terms](https://open-meteo.com/en/terms). Review the service plan and attribution before commercial use.

Audio is processed in memory. Preferences, notes, file paths and coordinates are stored locally as plain XML under %LOCALAPPDATA%/BarsNeo. Avoid sensitive notes. Lyrics come from user-supplied local files. Users must have rights to the material they load. There is no packaged music, artwork or lyric database. No telemetry or update server is implemented.

For future commits record any new source, asset, provider or dependency here. Include its origin, version, license, required notices, and whether it ships in an installer. Review distribution rights before public or commercial release.

Alpha 2 adds WPF-drawn transport icons, fallback record artwork, slider and switch controls, and navigation symbols rendered with the installed Segoe MDL2 Assets font. No font or icon pack is redistributed.

Alpha 3 adds original WPF theme definitions, procedural ribbon previews, profile cards and color controls in Themes.cs and Showcase.cs. Custom colors are stored in the existing per-profile settings file. The optional picker uses the Windows Forms color dialog. No new external dependency or network service was added.
