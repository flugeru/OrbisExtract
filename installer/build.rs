//! Embeds the OrbisExtract icon, version and an `asInvoker` per-monitor DPI manifest with the SDK's
//! `rc.exe`, like the application itself.

use std::{env, path::PathBuf, process::Command};

fn main() {
    println!("cargo:rerun-if-changed=build.rs");
    println!("cargo:rerun-if-changed=app.manifest");
    println!("cargo:rerun-if-changed=assets/orbisextract.ico");
    // The release script packages the application by building a second time with these set.
    println!("cargo::rustc-check-cfg=cfg(packaged)");
    println!("cargo:rerun-if-env-changed=ORBIS_PAYLOAD");
    println!("cargo:rerun-if-env-changed=ORBIS_PAYLOAD_SIZE");
    if let Some(payload) = env::var_os("ORBIS_PAYLOAD") {
        println!(
            "cargo:rerun-if-changed={}",
            PathBuf::from(payload).display()
        );
        println!("cargo:rustc-cfg=packaged");
    }
    if env::var("CARGO_CFG_TARGET_OS").as_deref() != Ok("windows") {
        return;
    }
    let out = PathBuf::from(env::var("OUT_DIR").unwrap());
    let manifest = PathBuf::from(env::var("CARGO_MANIFEST_DIR").unwrap());
    let slashes = |path: PathBuf| path.display().to_string().replace('\\', "/");
    let version = env::var("CARGO_PKG_VERSION").unwrap();
    let numbers = format!("{},0", version.replace('.', ","));
    let (original, description) = if env::var_os("ORBIS_PAYLOAD").is_some() {
        (
            format!("OrbisExtract-Setup-{version}-x64.exe"),
            "Instalador do OrbisExtract",
        )
    } else {
        ("uninstall.exe".to_string(), "Desinstalador do OrbisExtract")
    };
    let source = format!(
        "1 ICON \"{icon}\"\n\
         1 24 \"{app}\"\n\
         1 VERSIONINFO FILEVERSION {numbers} PRODUCTVERSION {numbers} FILEOS 0x40004 FILETYPE 0x1\n\
         BEGIN\n  BLOCK \"StringFileInfo\"\n  BEGIN\n    BLOCK \"040904b0\"\n    BEGIN\n\
         VALUE \"CompanyName\", \"flugeru\"\n VALUE \"FileDescription\", \"{description}\"\n\
         VALUE \"InternalName\", \"OrbisExtract\"\n VALUE \"OriginalFilename\", \"{original}\"\n\
         VALUE \"LegalCopyright\", \"GPL-3.0-only, flugeru\"\n\
         VALUE \"ProductName\", \"OrbisExtract\"\n\
         VALUE \"FileVersion\", \"{version}\"\n VALUE \"ProductVersion\", \"{version}\"\n\
         END\n  END\n  BLOCK \"VarFileInfo\"\n  BEGIN\n    VALUE \"Translation\", 0x409, 1200\n  END\nEND\n",
        icon = slashes(manifest.join("assets/orbisextract.ico")),
        app = slashes(manifest.join("app.manifest")),
    );
    let script = out.join("installer.rc");
    std::fs::write(&script, source).unwrap();
    let compiled = out.join("installer.res");
    let compiler = resource_compiler().expect("rc.exe from the Windows SDK is required");
    let status = Command::new(compiler)
        .arg("/nologo")
        .arg("/fo")
        .arg(&compiled)
        .arg(&script)
        .status()
        .expect("rc.exe runs");
    assert!(status.success(), "rc.exe failed");
    println!("cargo:rustc-link-arg-bins={}", compiled.display());
    println!("cargo:rustc-link-arg-bins=/MANIFEST:NO");
}

fn resource_compiler() -> Option<PathBuf> {
    if let Some(rc) = env::var_os("RC") {
        return Some(rc.into());
    }
    let programs = env::var_os("ProgramFiles(x86)")?;
    let bin = PathBuf::from(programs).join("Windows Kits/10/bin");
    let mut versions: Vec<PathBuf> = std::fs::read_dir(bin)
        .ok()?
        .filter_map(|entry| entry.ok())
        .map(|entry| entry.path().join("x64/rc.exe"))
        .filter(|path| path.is_file())
        .collect();
    versions.sort();
    versions.pop()
}
