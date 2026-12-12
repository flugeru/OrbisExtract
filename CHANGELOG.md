# Changelog

Português (Brasil): [CHANGELOG.pt-BR.md](CHANGELOG.pt-BR.md)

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

