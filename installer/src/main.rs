//! OrbisExtract's Windows installer. The release script builds it with the compressed application
//! inside; built without it, it is the uninstaller kept in the installed folder.
//!
//! Options: `--silent`, `--dir <folder>`, `--no-desktop`, `--no-system` (no shortcuts or
//! registry entry), `--uninstall`.
#![cfg_attr(windows, windows_subsystem = "windows")]

#[cfg(windows)]
mod i18n;
#[cfg(windows)]
mod install;
#[cfg(windows)]
mod payload;
#[cfg(windows)]
mod window;

#[cfg(windows)]
fn main() {
    std::process::exit(run());
}

#[cfg(not(windows))]
fn main() {
    eprintln!("O instalador do OrbisExtract é apenas para Windows.");
}

#[cfg(windows)]
fn run() -> i32 {
    use std::path::PathBuf;

    i18n::set(i18n::detect());
    let mut options = install::Options::default();
    let (mut silent, mut uninstall, mut relocated) = (false, false, false);
    let mut arguments = std::env::args_os().skip(1);
    while let Some(argument) = arguments.next() {
        match argument.to_str() {
            Some("--silent") => silent = true,
            Some("--uninstall") => uninstall = true,
            Some("--relocated") => relocated = true,
            Some("--no-desktop") => options.desktop = false,
            Some("--no-system") => options.system = false,
            Some("--dir") => match arguments.next() {
                Some(folder) => options.target = Some(PathBuf::from(folder)),
                None => return 2,
            },
            _ => return 2,
        }
    }
    let Ok(executable) = std::env::current_exe() else {
        return 1;
    };
    let payload = payload::bundled();
    let uninstall = uninstall || payload.is_none();
    let target = match options.target.clone() {
        Some(target) => target,
        // The uninstaller lives in the folder it removes.
        None if payload.is_none() => match executable.parent() {
            Some(parent) => parent.to_path_buf(),
            None => return 1,
        },
        None => match install::default_target() {
            Some(target) => target,
            None => return 1,
        },
    };
    let Ok(target) = std::path::absolute(&target) else {
        return 1;
    };
    options.target = Some(target.clone());
    // A running executable cannot delete itself: continue from a temporary copy.
    if uninstall && !relocated && executable.starts_with(&target) {
        return match install::relocate(&executable, &target, silent, options.system) {
            Ok(()) => 0,
            Err(_) => 1,
        };
    }
    let task = if uninstall {
        window::Task::Uninstall
    } else {
        window::Task::Install(payload.expect("install mode has a payload"))
    };
    if silent {
        let outcome = match &task {
            window::Task::Install(payload) => install::install(payload, &options, &|_| {}),
            window::Task::Uninstall => install::uninstall(&target, options.system),
        };
        match outcome {
            Ok(()) => 0,
            Err(error) => {
                let _ = std::fs::write(std::env::temp_dir().join("orbisextract-setup-error.log"), error);
                1
            }
        }
    } else {
        window::show(task, options)
    }
}
