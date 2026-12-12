//! Empacota a pasta preparada como o `tar.xz` embutido no instalador.
//! Uso: `cargo run --release --example pack -- <pasta> <saida.tar.xz>`; imprime o tamanho
//! descompactado, que o build do instalador usa na barra de progresso.

#[cfg(windows)]
fn main() {
    use liblzma::{
        stream::{Check, Filters, LzmaOptions, Stream},
        write::XzEncoder,
    };
    use std::{fs, io::Write, path::Path};

    fn files(folder: &Path, found: &mut Vec<std::path::PathBuf>) {
        let mut entries: Vec<_> = fs::read_dir(folder)
            .expect("pasta legível")
            .flatten()
            .map(|entry| entry.path())
            .collect();
        entries.sort();
        for path in entries {
            if path.is_dir() {
                files(&path, found);
            } else {
                found.push(path);
            }
        }
    }

    let mut arguments = std::env::args().skip(1);
    let (Some(stage), Some(out)) = (arguments.next(), arguments.next()) else {
        eprintln!("uso: pack <pasta> <saida.tar.xz>");
        std::process::exit(2);
    };
    let stage = Path::new(&stage);
    let mut paths = Vec::new();
    files(stage, &mut paths);

    let mut builder = tar::Builder::new(Vec::new());
    for path in &paths {
        let name = path.strip_prefix(stage).unwrap().to_string_lossy().replace('\\', "/");
        let data = fs::read(path).expect("arquivo legível");
        let mut header = tar::Header::new_gnu();
        header.set_size(data.len() as u64);
        header.set_mode(0o644);
        builder.append_data(&mut header, &name, &data[..]).expect("tar");
    }
    let tar = builder.into_inner().expect("tar");

    // O filtro x86 deixa os executáveis bem menores antes do LZMA2.
    let mut options = LzmaOptions::new_preset(9 | 0x8000_0000).expect("preset");
    options.dict_size(1 << 26);
    let mut filters = Filters::new();
    filters.x86().lzma2(&options);
    let stream = Stream::new_stream_encoder(&filters, Check::Crc64).expect("encoder");
    let mut encoder = XzEncoder::new_stream(Vec::new(), stream);
    encoder.write_all(&tar).expect("compressão");
    fs::write(out, encoder.finish().expect("compressão")).expect("saída");
    println!("{}", tar.len());
}

#[cfg(not(windows))]
fn main() {}
