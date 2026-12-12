<div align="center">

<img src="docs/assets/icon.png" alt="OrbisExtract logo" width="112" />

# OrbisExtract

Extract PS4 PKG files on Windows, Linux and Android.<br>
Select a game and its updates together, get the updated game in one folder.

[![Release](https://img.shields.io/github/v/release/flugeru/OrbisExtract)](https://github.com/flugeru/OrbisExtract/releases/latest)
[![License](https://img.shields.io/github/license/flugeru/OrbisExtract)](LICENSE)

English · [Português (Brasil)](README.pt-BR.md)

<br>

<img src="docs/assets/screenshots/en/god-of-war-3-04-completed.png" alt="OrbisExtract after extracting God of War III Remastered with its v1.02 patch" width="860" />

</div>

## What it does

OrbisExtract opens PS4 `.pkg` files and writes what is inside to a folder. It never changes the PKG itself, it works offline, and it shows the title, version, Content ID and cover art before you extract anything.

The useful part is updates. If you select the base game and its patches in the same go, OrbisExtract reads their versions, works out the order and applies each one on top of the base. The run in the screenshot is God of War III Remastered (base `CUSA01623` plus the `v1.02` patch): 6,262 files, 47.4 GB, about 9 minutes on a 12-thread CPU with an NVMe drive.

Besides that:

- Several games can be extracted at once, each one with its own updates.
- You can pause or cancel at any point.
- Every extraction is saved to a local log with its report.
- A small meter shows how much CPU, memory and disk OrbisExtract itself is using while it works.
- The interface comes in 12 languages and has a dark and a night theme.

## Download

[Latest release](https://github.com/flugeru/OrbisExtract/releases/latest) · [All releases](https://github.com/flugeru/OrbisExtract/releases) · [Test builds](https://github.com/flugeru/OrbisExtract/actions/workflows/android-apk.yml)

| Platform | Format |
|---|---|
| Windows x64 | Installer or portable zip |
| Linux x64 | AppImage |
| Android 7.0+ | APK |

The Windows installer updates an existing installation in place and carries everything the app needs, so there is no separate .NET to install. It asks for administrator rights, as installing under Program Files requires.

[Website](https://flugeru.github.io/OrbisExtract/en.html) · [Support](https://flugeru.github.io/OrbisExtract/support-en.html) · [Privacy](https://flugeru.github.io/OrbisExtract/privacy-policy-en.html) · [Terms](https://flugeru.github.io/OrbisExtract/terms-en.html)

## Using it

Open the app, choose your `.pkg` files, choose an output folder and press Extract. For a game with updates, pick the base game and every update in the same selection. The drop-down under the list switches the preview between the packages you picked.

<p align="center"><img src="docs/assets/screenshots/en/god-of-war-3-02-packages.png" alt="Base game and patch selected, with the base game's cover and metadata" width="760" /></p>

While it runs you get progress, a step-by-step log and the performance meter. The base game is extracted first and the update is applied afterwards, in the same destination.

<p align="center"><img src="docs/assets/screenshots/en/god-of-war-3-03-extracting.png" alt="Extraction in progress at 17 percent" width="760" /></p>

When it finishes, the folder holds the game with the update already applied. The list icon at the top right opens the extraction log.

<details>
<summary>Extraction log</summary>

<p align="center"><img src="docs/assets/screenshots/en/god-of-war-3-05-history.png" alt="Extraction log with two completed runs" width="760" /></p>

</details>

## What it does not do

- Binary delta updates are not supported. They have to be rebuilt, so they cannot be applied as plain files.
- Encrypted PKGs that need a passcode are not supported in this version.
- Updates need distinct, valid versions so the order can be worked out.
- Use dumps of games you own.

Tested with [GRport](https://github.com/qnfn/GRport) (Gravity Rush 2) and the God of War III port.

## Building from source

Desktop and tests need the .NET SDK 8. Android needs the .NET SDK 10, the `android` workload, Java 17 and Android SDK 36.

```sh
dotnet restore OrbisExtract.sln
dotnet build OrbisExtract.sln -c Release
dotnet test OrbisExtract.sln -c Release --no-restore
python tests/check_android_updates.py
```

| Output | Command |
|---|---|
| Windows | `powershell -ExecutionPolicy Bypass -File scripts/publish-windows.ps1` |
| Windows installer | `powershell -ExecutionPolicy Bypass -File scripts/build-installer.ps1` (needs Inno Setup 6 and publishes the app first; the older Rust installer is `scripts/build-installer-rust.ps1`) |
| Linux | `bash scripts/publish-linux.sh` |
| AppImage, after the Linux build | `bash scripts/build-appimage.sh` (needs `appimagetool`) |
| Android | `bash scripts/publish-android.sh` |

## Scans, credits and license

VirusTotal reports for the [1.0.7 release](https://github.com/flugeru/OrbisExtract/releases/tag/1.0.7) files:

| File | Report |
|---|---|
| Windows x64 installer (`.exe`) | [View report](https://www.virustotal.com/gui/file/d5d7bf929991049530d33cf7e686d8cca6685df29e5e6f9c0cfb69fe138638a1) |
| Windows x64 portable (`.zip`) | [View report](https://www.virustotal.com/gui/file/a0b676e64b9b03064d734be0b2bc426fff03f48f4f598580e3588da1ef38fb79) |
| Linux x64 (`.AppImage`) | [View report](https://www.virustotal.com/gui/file/d7c2ca16bddf81ad991c85a7e72af16e413c4fddb73c1346e30bba7facb7fd74) |
| Android (`.apk`) | [View report](https://www.virustotal.com/gui/file/9f923796c20c17b0877e76f0362118a3f0e45f7dfd31bd57839410d1c22426ca) |

- [OpenOrbis/LibOrbisPkg](https://github.com/OpenOrbis/LibOrbisPkg) reads the packages. It is included with local changes in `vendor/LibOrbisPkg/` under LGPL-3.0.
- [Avalonia UI](https://avaloniaui.net) draws the interface (MIT).
- The interface uses Familjen Grotesk (SIL OFL).

The project is licensed under [GPL-3.0-only](LICENSE). See also the [third-party notices](THIRD-PARTY-NOTICES.md) and the [prior MIT notice](PRIOR-MIT-LICENSE-NOTICE.md).

[Contributing](CONTRIBUTING.md) · [Security](SECURITY.md)
