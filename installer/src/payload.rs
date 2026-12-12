//! The application carried by a packaged installer, compiled in as an ordinary read-only section
//! so the executable stays a well-formed PE that can be signed. A build without it is the
//! uninstaller.

#[derive(Clone, Copy, Debug)]
pub struct Payload<'a> {
    /// `tar.xz` of the installation folder, uninstaller included.
    pub packed: &'a [u8],
    pub unpacked: u64,
}

pub fn bundled() -> Option<Payload<'static>> {
    #[cfg(packaged)]
    {
        Some(Payload {
            packed: include_bytes!(env!("ORBIS_PAYLOAD")),
            unpacked: env!("ORBIS_PAYLOAD_SIZE")
                .parse()
                .expect("numeric payload size"),
        })
    }
    #[cfg(not(packaged))]
    {
        None
    }
}
