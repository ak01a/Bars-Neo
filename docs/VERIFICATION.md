# Preview verification · 19 December 2026

## Windows run

The x64 app and setup compiled on the development PC. Installation and same-version reinstallation under a dedicated test identity, Start shortcut creation, uninstall registration, installed executable hash and removal passed. The test used the external installer to remove its test copy. Normal interactive uninstall with the maintenance executable and upgrades across distinct versions still need verification.

The installed test app opened WASAPI output, reported an active Windows media session and attached its surface to Explorer. A synthetic tone, multiple LRC timestamps and XML profile round-trip passed. All 24 widget editors rendered. Six island layouts were built and opened programmatically. These checks do not prove visual correctness or that every interaction works.

In a short sample the app used 151 MiB private bytes with the gallery open and 171 MiB with the gallery hidden, one active spectrum and the island. A later reading after the render suite was 182 MiB. These process samples include the test harness and are neither a working-set comparison nor a long-duration leak test.

Still to verify manually include Spotify-specific live seek, output-device handoff, weather with real user coordinates, file launching, repeated Explorer restarts, mixed DPI, frame pacing and long sessions. Explorer hosting uses shell implementation details that can vary across Windows builds. The fallback is a click-through bottom window.

## Reference comparison

The local script tests SHA-256 equality and matching windows of 40 consecutive lexical tokens, ignoring whitespace. The initial scan covered ten Neo application, installer and build files. It compared source-oriented extensions in the installed Weyv 1.1.27 app archive and local private repository snapshots.

| Reference | Files examined | Identical files | Files with a matching window |
| --- | ---: | ---: | ---: |
| Weyv | 116 | 0 | 0 |
| Bars 1.7 | 124 | 0 | 0 |
| Bars 2.0 | 14 | 0 | 0 |

Re-run with Python 3 and authorized local references.

```
python tests/compare.py path/to/app.asar path/to/Bars path/to/Bars-2
```

Only aggregate counts are printed. The scan excludes dependency directories, compiled binaries, external assets and archive entries outside the packed data. It cannot detect all short, edited or translated passages, prove independent authorship, resolve brand ownership or establish legal clearance.

## Alpha 2 · 0.1.1

The isolated installation test passed, including the 24 editor render checks and an island collapse assertion. The rail checks cover bounds, midpoint, cancellation, and one commit per completed scrub using a local callback. They do not send a seek command to the real player. A second test rebuilt the first alpha from d08ea3a, installed it under the test identity, saved a test profile, then upgraded to Alpha 2. The app loaded the previous profile and note and used the default matching close motion. The test installation was removed.

The updated source comparison checked 12 Neo files against the same three references. No exact file matches or matching 40-token windows were detected. The original limitations still apply.

## Alpha 3 · 0.2.0

Verified all nine gallery layouts, valid and invalid hex inputs, custom palette persistence, profile independence and alias handling. The isolated Windows run passed install, reinstall, removal, 24 editor renders, audio and media initialization, island collapse, seek logic, lyrics parsing and saved settings. A separate upgrade from the prior 6d08ace build retained Ice and Paper identifiers, the Plum setting, a profile name and its note. No real Spotify seek or sustained performance test was performed.

The local source comparison examined 14 Neo files against 116 Weyv, 124 Bars and 14 Bars 2 files with zero identical files and zero matching 40-token windows. The original limitations still apply.
