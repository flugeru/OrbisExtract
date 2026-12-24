# Changelog

Português (Brasil): [CHANGELOG.pt-BR.md](CHANGELOG.pt-BR.md)

## 1.0.9

This release fixes a crash when resuming an extraction on Android and small interface issues introduced in 1.0.8.

### Fixed

- **Android:** resuming a single-PKG extraction with "Resume and verify existing files" crashed with a `KeyNotFoundException` when writing pending files inside already-existing folders.
- **Android:** pressing Back while the standalone-update confirmation dialog was open sent the app to the background instead of closing the dialog.
- **Settings:** the 5 GB and 20 GB comparison bars in **How extraction works** rendered at zero width on locales that use a comma as the decimal separator (such as Portuguese, Spanish, French, German, Italian, Russian, Turkish and Indonesian).
- **Extraction log:** failed extractions (`Falha na extração`) are now counted in the summary chips.
- **Android notifications:** stop the background progress timer before posting the completion, cancellation or error notification to avoid a late progress tick.

## 1.0.8

This release fixes slow extraction on Android.

### Fixed

- **Android:** extracting a single PKG into a folder chosen with the system picker was extremely slow on large games and could look stuck at 1%, because the folder got slower to query with every file written. Files are now written straight through the Android storage API, with one folder listing instead of a query per file. God of War III Remastered (47 GB, 6,241 files) extracts in about 21 minutes on a Xiaomi POCO X6 Pro.
- **Android:** the CPU is kept awake during an extraction, so it keeps running with the screen off or the app in the background.
- **Android:** the progress notification keeps updating with the app in the background, plays the notification sound when the extraction ends, and warns that background extractions are a bit slower.
- New **How extraction works** card in Settings, with a size and time comparison.

## 1.0.7

The way packages are read and extracted is unchanged. This release brings a new interface, a new Windows installer and 12 languages. On Android, extracting several PKGs at once into a folder chosen with the system picker is much faster.

### New

- **Performance meter:** CPU, memory and disk used by OrbisExtract during an extraction, with a 60-second graph.
- **12 interface languages:** English, Portuguese, Spanish, French, German, Italian, Russian, Japanese, Chinese (Simplified), Korean, Turkish and Indonesian. "Automatic" follows the system language.
- **Extraction log screen** and **Settings screen** (language, theme, About), replacing the pop-ups.
- **Night theme**, darker than the default.
- **New Windows installer look,** with the OrbisExtract mark, a dark theme and the 12 languages. It updates in place and carries the .NET runtime.

### Changed

- New look: Familjen Grotesk typeface, thin line icons, tighter spacing, a redesigned log panel and short animations.
- The window opens sized to fit your screen on first launch.
- Smaller Windows download: 201 MB to 99 MB, and the installer is about 33 MB (it was 51 MB).

### Fixed

- **Android:** extracting several PKGs at once into a folder chosen with the system picker no longer slows down as the folder fills up. God of War III Remastered (47 GB, 6,262 files) extracts in about 21 minutes on a Xiaomi POCO X6 Pro.
- The minimize, maximize and close buttons did not respond when clicked on their top edge.

