# Changelog

Português (Brasil): [CHANGELOG.pt-BR.md](CHANGELOG.pt-BR.md)

## 1.0.7

How packages are read did not change in this version. On Android, writing into a folder chosen with the system picker is much faster. This release is about the interface, the installer and the languages.

### New

- **Performance meter** on the main screen. While an extraction runs it shows the CPU, memory, disk read and disk write used by OrbisExtract itself, with a 60-second graph and the average, peak and total. Pausing stops the clock. A one-line summary is added to the log and to the extraction history.
- **12 interface languages:** English, Portuguese, Spanish, French, German, Italian, Russian, Japanese, Chinese (Simplified), Korean, Turkish and Indonesian. "Automatic" follows the system language and falls back to English. Release notes shown inside the app follow the same rule.
- **Extraction log screen**, replacing the pop-up. One card per extraction with its result, date, duration, file count and size, an expandable report, counters at the top, a "Clear log" button that asks twice, and an empty state.
- **Settings screen**, replacing the pop-ups for language and About. It holds the language, the theme, the About block (version, repository and author links, update check, license summary) and Esc goes back.
- **Night theme**, darker than the default. Themes switch instantly from Settings and are remembered.
- **New look for the Windows installer.** Still built with Inno Setup, now with the OrbisExtract mark in the wizard, a dark theme, and the same 12 languages as the app, chosen from the Windows language. It updates an existing installation in place, carries the .NET runtime so nothing else has to be installed, and offers a desktop shortcut.

### Changed

- **Typeface:** Familjen Grotesk on every platform, replacing Inter.
- **Icons:** new thin line icons for the log, settings, back, check, warning, delete and links. Icon buttons lost their outline and get a round highlight when hovered or pressed.
- **Spacing:** smaller margins, buttons, corner radii and headings, so the screen is less heavy. Android keeps the larger touch targets.
- **Buttons** have proper hover, pressed and disabled states.
- **Log panel:** compact monospaced rows with time, a colored level and selectable text, on a darker background, with a wider monitor column.
- **Motion:** short entrance animations for screens and cards, and a progress bar that glides instead of jumping. Everything is skipped when Windows has animation effects turned off.
- **First launch:** the window opens sized to fit the screen and centered. If the screen is too small, it opens maximized.
- **Title bar** shows the app icon next to the name.
- **Smaller downloads:** the Windows build went from 201 MB to 99 MB by dropping debug symbols and unused language resources, and the installer is about 33 MB (it was 51 MB).

### Fixed

- **Android:** extracting into a folder chosen with the system picker was extremely slow on large games, because every file created in a big folder cost more than the previous one. Files are now created straight through the Android storage API at a constant cost. God of War III Remastered (47 GB, 6,262 files) extracts in about 21 minutes on a Xiaomi POCO X6 Pro.
- **Android:** the Back button and the edge-swipe gesture closed the app from Settings and from the extraction log. They now return to the main screen, and only leave the app from there.
- The minimize, maximize and close buttons did not respond when clicked on their top edge. The resize area above the window was covering them.

### Removed

- The Inter font package.
