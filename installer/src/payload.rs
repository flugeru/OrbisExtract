//! The application carried by a packaged installer, appended to the end of the executable the way
//! Inno Setup, NSIS and 7-Zip self-extractors do, so the program itself stays a small, well-formed
//! PE that can be signed (the signature covers the appended data). A build without it is the
//! uninstaller.
//!
//! Layout of the end of the file: `[payload tar.xz][magic: 8][packed length: u64 LE][unpacked length: u64 LE]`.

use std::{
    fs::File,
    io::{Read, Seek, SeekFrom},
    sync::OnceLock,
};

#[derive(Clone, Copy, Debug)]
pub struct Payload<'a> {
    /// `tar.xz` of the installation folder, uninstaller included.
    pub packed: &'a [u8],
    pub unpacked: u64,
}

pub const MAGIC: &[u8; 8] = b"ORBISPK1";
pub const TRAILER: u64 = 24;

static CARRIED: OnceLock<Option<(Vec<u8>, u64)>> = OnceLock::new();

pub fn bundled() -> Option<Payload<'static>> {
    let carried = CARRIED.get_or_init(|| read_appended().ok().flatten());
    carried.as_ref().map(|(packed, unpacked)| Payload {
        packed,
        unpacked: *unpacked,
    })
}

fn read_appended() -> std::io::Result<Option<(Vec<u8>, u64)>> {
    let mut file = File::open(std::env::current_exe()?)?;
    let length = file.metadata()?.len();
    if length < TRAILER {
        return Ok(None);
    }
    let mut trailer = [0u8; TRAILER as usize];
    file.seek(SeekFrom::Start(length - TRAILER))?;
    file.read_exact(&mut trailer)?;
    if &trailer[..8] != MAGIC {
        return Ok(None);
    }
    let packed = u64::from_le_bytes(trailer[8..16].try_into().unwrap());
    let unpacked = u64::from_le_bytes(trailer[16..24].try_into().unwrap());
    if packed == 0 || packed > length - TRAILER {
        return Ok(None);
    }
    let mut data = vec![0u8; packed as usize];
    file.seek(SeekFrom::Start(length - TRAILER - packed))?;
    file.read_exact(&mut data)?;
    Ok(Some((data, unpacked)))
}
