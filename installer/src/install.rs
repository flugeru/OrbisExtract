//! Per-user installation: no elevation, everything under `%LOCALAPPDATA%\Programs\OrbisExtract`.
//! The user's library and settings live elsewhere and are never touched.

use crate::{
    i18n::{self, K},
    payload::Payload,
};
use liblzma::read::XzDecoder;
use std::{
    cell::Cell,
    fs,
    io::{self, Read},
    path::{Path, PathBuf},
    process::Command,
};
use windows::{
    Win32::{
        System::Com::{
            CLSCTX_INPROC_SERVER, COINIT_APARTMENTTHREADED, CoCreateInstance, CoInitializeEx,
            CoTaskMemFree, IPersistFile,
        },
        UI::Shell::{
            FOLDERID_Desktop, FOLDERID_Programs, IShellLinkW, KF_FLAG_DEFAULT,
            SHGetKnownFolderPath, ShellLink,
        },
    },
    core::{GUID, HSTRING, Interface},
};
use winreg::{RegKey, enums::HKEY_CURRENT_USER};

pub const VERSION: &str = env!("CARGO_PKG_VERSION");
pub const APPLICATION: &str = "OrbisExtract.App.Desktop.exe";
const UNINSTALLER: &str = "uninstall.exe";
/// Name prefix of the temporary copy that removes the installation.
const TEMPORARY: &str = "orbisextract-uninstall-";
/// Only folders carrying this file are ever replaced or removed.
const MARKER: &str = "orbisextract-install.txt";
const REGISTRY: &str = r"Software\Microsoft\Windows\CurrentVersion\Uninstall\OrbisExtract";

#[derive(Clone, Debug)]
pub struct Options {
    pub target: Option<PathBuf>,
    pub desktop: bool,
    /// Create shortcuts and the "installed apps" entry.
    pub system: bool,
}

impl Default for Options {
    fn default() -> Self {
        Self {
            target: None,
            desktop: true,
            system: true,
        }
    }
}

pub fn default_target() -> Option<PathBuf> {
    std::env::var_os("LOCALAPPDATA").map(|local| PathBuf::from(local).join(r"Programs\OrbisExtract"))
}

pub fn is_installed(target: &Path) -> bool {
    target.join(MARKER).is_file()
}

/// The earlier Inno Setup installation, made for all users. It is left alone.
pub fn previous_orbisextract() -> bool {
    std::env::var_os("ProgramFiles").is_some_and(|programs| {
        PathBuf::from(programs)
            .join(r"OrbisExtract\OrbisExtract.App.Desktop.exe")
            .is_file()
    })
}

fn shortcut_name() -> &'static str {
    if previous_orbisextract() {
        i18n::tr(K::ShortcutNew)
    } else {
        "OrbisExtract"
    }
}

fn text(error: impl std::fmt::Display) -> String {
    error.to_string()
}

fn sibling(target: &Path, suffix: &str) -> Result<PathBuf, String> {
    let mut name = target
        .file_name()
        .ok_or_else(|| i18n::tr(K::ErrInvalidFolder).to_string())?
        .to_os_string();
    name.push(suffix);
    Ok(target.with_file_name(name))
}

/// A folder this installer may replace: absent, empty, or one it created.
fn replaceable(folder: &Path) -> Result<(), String> {
    if !folder.exists() || is_installed(folder) {
        return Ok(());
    }
    if fs::read_dir(folder).map_err(text)?.next().is_none() {
        return Ok(());
    }
    Err(i18n::tr_with(K::ErrFolderExists, &folder.display().to_string()))
}

fn ensure_closed(target: &Path) -> Result<(), String> {
    for name in [APPLICATION] {
        let file = target.join(name);
        // A running executable or a loaded library cannot be opened for writing.
        if file.is_file() && fs::OpenOptions::new().write(true).open(&file).is_err() {
            return Err(i18n::tr(K::ErrAppOpen).into());
        }
    }
    Ok(())
}

struct Counted<'a, R> {
    inner: R,
    done: &'a Cell<u64>,
}

impl<R: Read> Read for Counted<'_, R> {
    fn read(&mut self, buffer: &mut [u8]) -> io::Result<usize> {
        let read = self.inner.read(buffer)?;
        self.done.set(self.done.get() + read as u64);
        Ok(read)
    }
}

/// Unpacks the payload into an empty folder; entries may not leave it.
pub fn unpack(
    packed: impl Read,
    unpacked: u64,
    folder: &Path,
    progress: &dyn Fn(f32),
) -> Result<(), String> {
    let done = Cell::new(0);
    let stream = Counted {
        inner: XzDecoder::new(packed),
        done: &done,
    };
    let mut archive = tar::Archive::new(stream);
    for entry in archive.entries().map_err(text)? {
        let mut entry = entry.map_err(text)?;
        let kind = entry.header().entry_type();
        if !(kind.is_file() || kind.is_dir()) {
            return Err(i18n::tr(K::ErrBadPackage).into());
        }
        if !entry.unpack_in(folder).map_err(text)? {
            return Err(i18n::tr(K::ErrBadPackage).into());
        }
        progress((done.get() as f32 / unpacked.max(1) as f32).min(1.));
    }
    // Reaching the end of the compressed stream verifies its checksum.
    io::copy(&mut archive.into_inner(), &mut io::sink()).map_err(text)?;
    Ok(())
}

pub fn install(payload: &Payload, options: &Options, progress: &dyn Fn(f32)) -> Result<(), String> {
    let target = options
        .target
        .clone()
        .ok_or_else(|| i18n::tr(K::ErrNoFolder).to_string())?;
    let staging = sibling(&target, ".novo")?;
    let previous = sibling(&target, ".antigo")?;
    replaceable(&target)?;
    ensure_closed(&target)?;
    for leftover in [&staging, &previous] {
        replaceable(leftover)?;
        if leftover.exists() {
            fs::remove_dir_all(leftover).map_err(text)?;
        }
    }
    remove_temporary_uninstallers(&std::env::temp_dir());
    let record = read_record(&target);
    fs::create_dir_all(&staging).map_err(text)?;
    let built = (|| {
        fs::write(staging.join(MARKER), format!("version={VERSION}\n")).map_err(text)?;
        unpack(payload.packed, payload.unpacked, &staging, progress)?;
        if ![APPLICATION, UNINSTALLER]
            .iter()
            .all(|name| staging.join(name).is_file())
        {
            return Err(i18n::tr(K::ErrIncomplete).to_string());
        }
        Ok(())
    })();
    if let Err(error) = built {
        let _ = fs::remove_dir_all(&staging);
        return Err(error);
    }
    if target.exists() {
        fs::rename(&target, &previous)
            .map_err(|_| i18n::tr(K::ErrAppOpen).to_string())?;
    }
    if let Err(error) = fs::rename(&staging, &target) {
        let _ = fs::rename(&previous, &target);
        let _ = fs::remove_dir_all(&staging);
        return Err(text(error));
    }
    let _ = fs::remove_dir_all(&previous);
    if options.system {
        register(&target, options, &record, payload)?;
    }
    progress(1.);
    Ok(())
}

/// Shortcuts recorded by an earlier installation.
fn read_record(target: &Path) -> Vec<PathBuf> {
    fs::read_to_string(target.join(MARKER))
        .unwrap_or_default()
        .lines()
        .filter_map(|line| line.strip_prefix("shortcut="))
        .map(PathBuf::from)
        .filter(|path| path.extension().is_some_and(|extension| extension == "lnk"))
        .collect()
}

pub fn had_desktop_shortcut(target: &Path) -> bool {
    known_folder(&FOLDERID_Desktop).is_ok_and(|desktop| {
        read_record(target)
            .iter()
            .any(|path| path.starts_with(&desktop))
    })
}

fn register(
    target: &Path,
    options: &Options,
    earlier: &[PathBuf],
    payload: &Payload,
) -> Result<(), String> {
    for shortcut in earlier {
        let _ = fs::remove_file(shortcut);
    }
    let name = format!("{}.lnk", shortcut_name());
    let mut shortcuts = vec![known_folder(&FOLDERID_Programs)?.join(&name)];
    if options.desktop {
        shortcuts.push(known_folder(&FOLDERID_Desktop)?.join(&name));
    }
    let mut record = format!("version={VERSION}\n");
    for shortcut in &shortcuts {
        create_shortcut(shortcut, &target.join(APPLICATION), target)?;
        record.push_str(&format!("shortcut={}\n", shortcut.display()));
    }
    fs::write(target.join(MARKER), record).map_err(text)?;

    let (key, _) = RegKey::predef(HKEY_CURRENT_USER)
        .create_subkey(REGISTRY)
        .map_err(text)?;
    let uninstall = format!("\"{}\" --uninstall", target.join(UNINSTALLER).display());
    let values = [
        ("DisplayName", "OrbisExtract".to_string()),
        ("DisplayVersion", VERSION.to_string()),
        ("Publisher", "flugeru".to_string()),
        (
            "DisplayIcon",
            target.join(APPLICATION).display().to_string(),
        ),
        ("InstallLocation", target.display().to_string()),
        ("QuietUninstallString", format!("{uninstall} --silent")),
        ("UninstallString", uninstall),
    ];
    for (value, data) in values {
        key.set_value(value, &data).map_err(text)?;
    }
    let kilobytes = (payload.unpacked / 1024).min(u32::MAX as u64) as u32;
    for (value, data) in [
        ("EstimatedSize", kilobytes),
        ("NoModify", 1),
        ("NoRepair", 1),
    ] {
        key.set_value(value, &data).map_err(text)?;
    }
    Ok(())
}

pub fn uninstall(target: &Path, system: bool) -> Result<(), String> {
    if !is_installed(target) {
        return Err(i18n::tr(K::ErrNotInstall).into());
    }
    // The uninstaller that started us may need a moment to exit.
    let mut closed = ensure_closed(target);
    for _ in 0..20 {
        if closed.is_ok() {
            break;
        }
        std::thread::sleep(std::time::Duration::from_millis(100));
        closed = ensure_closed(target);
    }
    closed?;
    let shortcuts = read_record(target);
    let removed = sibling(target, ".removido")?;
    replaceable(&removed)?;
    if removed.exists() {
        fs::remove_dir_all(&removed).map_err(text)?;
    }
    let mut renamed = fs::rename(target, &removed);
    for _ in 0..30 {
        if renamed.is_ok() {
            break;
        }
        std::thread::sleep(std::time::Duration::from_millis(100));
        renamed = fs::rename(target, &removed);
    }
    renamed.map_err(|_| i18n::tr(K::ErrAppOpen).to_string())?;
    fs::remove_dir_all(&removed).map_err(text)?;
    if system {
        for shortcut in shortcuts {
            let _ = fs::remove_file(shortcut);
        }
        let root = RegKey::predef(HKEY_CURRENT_USER);
        let ours = root
            .open_subkey(REGISTRY)
            .and_then(|key| key.get_value::<String, _>("InstallLocation"))
            .is_ok_and(|location| Path::new(&location) == target);
        if ours {
            root.delete_subkey_all(REGISTRY).map_err(text)?;
        }
    }
    Ok(())
}

pub fn launch(target: &Path) -> Result<(), String> {
    Command::new(target.join(APPLICATION))
        .current_dir(target)
        .spawn()
        .map(drop)
        .map_err(text)
}

pub fn relocate(executable: &Path, target: &Path, silent: bool, system: bool) -> io::Result<()> {
    let copy = std::env::temp_dir().join(format!("{TEMPORARY}{}.exe", std::process::id()));
    fs::copy(executable, &copy)?;
    let mut command = Command::new(&copy);
    command
        .current_dir(std::env::temp_dir())
        .arg("--uninstall")
        .arg("--relocated")
        .arg("--dir")
        .arg(target);
    if silent {
        command.arg("--silent");
    }
    if !system {
        command.arg("--no-system");
    }
    command.spawn().map(drop)
}

/// Copies left by earlier removals; a program cannot delete itself while it runs, and the next
/// installation (or Windows' own temporary file cleanup) removes them.
fn remove_temporary_uninstallers(folder: &Path) {
    for entry in fs::read_dir(folder).into_iter().flatten().flatten() {
        let name = entry.file_name();
        if name
            .to_str()
            .is_some_and(|name| name.starts_with(TEMPORARY) && name.ends_with(".exe"))
        {
            let _ = fs::remove_file(entry.path());
        }
    }
}

fn known_folder(id: &GUID) -> Result<PathBuf, String> {
    unsafe {
        let path = SHGetKnownFolderPath(id, KF_FLAG_DEFAULT, None).map_err(text)?;
        let folder = path.to_string().map(PathBuf::from).map_err(text);
        CoTaskMemFree(Some(path.0 as _));
        folder
    }
}

fn create_shortcut(shortcut: &Path, target: &Path, folder: &Path) -> Result<(), String> {
    unsafe {
        // Already initialized on this thread is fine.
        let _ = CoInitializeEx(None, COINIT_APARTMENTTHREADED);
        let link: IShellLinkW =
            CoCreateInstance(&ShellLink, None, CLSCTX_INPROC_SERVER).map_err(text)?;
        link.SetPath(&HSTRING::from(target)).map_err(text)?;
        link.SetWorkingDirectory(&HSTRING::from(folder))
            .map_err(text)?;
        link.SetDescription(&HSTRING::from("OrbisExtract"))
            .map_err(text)?;
        let file: IPersistFile = link.cast().map_err(text)?;
        file.Save(&HSTRING::from(shortcut), true).map_err(text)
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use liblzma::write::XzEncoder;
    use std::io::Write;

    fn package(files: &[(&str, &[u8])]) -> (Vec<u8>, u64) {
        let mut builder = tar::Builder::new(Vec::new());
        for (name, data) in files {
            let mut header = tar::Header::new_gnu();
            header.set_size(data.len() as u64);
            header.set_mode(0o644);
            builder.append_data(&mut header, name, *data).unwrap();
        }
        let tar = builder.into_inner().unwrap();
        let mut encoder = XzEncoder::new(Vec::new(), 1);
        encoder.write_all(&tar).unwrap();
        (encoder.finish().unwrap(), tar.len() as u64)
    }

    #[test]
    fn installs_updates_and_removes_only_its_own_folder() {
        let scratch = tempfile::tempdir().unwrap();
        let (packed, unpacked) = package(&[
            (APPLICATION, b"app"),
            (UNINSTALLER, b"remover"),
            ("Lib/a.txt", b"a"),
        ]);
        let found = Payload {
            packed: &packed,
            unpacked,
        };
        let target = scratch.path().join("OrbisExtract");
        let options = Options {
            target: Some(target.clone()),
            desktop: false,
            system: false,
        };
        install(&found, &options, &|_| {}).unwrap();
        assert_eq!(fs::read(target.join("Lib/a.txt")).unwrap(), b"a");
        assert_eq!(fs::read(target.join(UNINSTALLER)).unwrap(), b"remover");

        fs::write(target.join("stale.txt"), "old").unwrap();
        install(&found, &options, &|_| {}).unwrap();
        assert!(!target.join("stale.txt").exists());
        assert!(!scratch.path().join("OrbisExtract.antigo").exists());

        uninstall(&target, false).unwrap();
        assert!(!target.exists());

        let foreign = scratch.path().join("Documentos");
        fs::create_dir(&foreign).unwrap();
        fs::write(foreign.join("keep.txt"), "keep").unwrap();
        let options = Options {
            target: Some(foreign.clone()),
            ..options
        };
        assert!(install(&found, &options, &|_| {}).is_err());
        assert!(uninstall(&foreign, false).is_err());
        assert!(foreign.join("keep.txt").exists());
    }

    #[test]
    fn a_damaged_package_leaves_the_installation_untouched() {
        let scratch = tempfile::tempdir().unwrap();
        let (mut packed, unpacked) =
            package(&[(APPLICATION, &[7; 4096]), (UNINSTALLER, b"remover")]);
        let middle = packed.len() / 2;
        packed[middle] ^= 0xff;
        let found = Payload {
            packed: &packed,
            unpacked,
        };
        let target = scratch.path().join("OrbisExtract");
        let options = Options {
            target: Some(target.clone()),
            desktop: false,
            system: false,
        };
        assert!(install(&found, &options, &|_| {}).is_err());
        assert!(!target.exists() && !scratch.path().join("OrbisExtract.novo").exists());
    }

    #[test]
    fn only_old_temporary_uninstallers_are_cleared() {
        let scratch = tempfile::tempdir().unwrap();
        for name in [
            "orbisextract-uninstall-7.exe",
            "orbisextract-uninstall.txt",
            "other.exe",
        ] {
            fs::write(scratch.path().join(name), "x").unwrap();
        }
        remove_temporary_uninstallers(scratch.path());
        assert!(!scratch.path().join("orbisextract-uninstall-7.exe").exists());
        assert!(scratch.path().join("orbisextract-uninstall.txt").exists());
        assert!(scratch.path().join("other.exe").exists());
    }
}
