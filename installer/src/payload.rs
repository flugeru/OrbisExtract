
#[derive(Clone, Copy, Debug)]
pub struct Payload<'a> {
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
