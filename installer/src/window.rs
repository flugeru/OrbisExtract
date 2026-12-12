//! The installer window: a borderless, self-drawn surface with OrbisExtract's tokens (dark surface,
//! Familjen Grotesk, the ring mark), so it needs no toolkit and stays small.

use crate::{
    i18n::{self, K},
    install,
    payload::Payload,
};
use fontdue::{Font, FontSettings};
use std::{
    cell::RefCell,
    path::PathBuf,
    sync::{Arc, Mutex},
};
use tiny_skia::{
    Color, FillRule, FilterQuality, LineCap, LineJoin, Paint, Path, PathBuilder, Pixmap,
    PixmapPaint, Stroke, Transform,
};
use windows::{
    Win32::{
        Foundation::{HWND, LPARAM, LRESULT, POINT, RECT, WPARAM},
        Graphics::{
            Dwm::{DWMWA_WINDOW_CORNER_PREFERENCE, DWMWCP_ROUND, DwmSetWindowAttribute},
            Gdi::{
                BI_RGB, BITMAPINFO, BITMAPINFOHEADER, BeginPaint, DIB_RGB_COLORS, EndPaint,
                InvalidateRect, PAINTSTRUCT, ScreenToClient, SetDIBitsToDevice,
            },
        },
        System::LibraryLoader::GetModuleHandleW,
        UI::{
            HiDpi::{
                DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2, GetDpiForSystem,
                SetProcessDpiAwarenessContext,
            },
            Input::KeyboardAndMouse::{
                ReleaseCapture, SetCapture, TME_LEAVE, TRACKMOUSEEVENT, TrackMouseEvent, VK_ESCAPE,
                VK_RETURN, VK_SPACE,
            },
            WindowsAndMessaging::*,
        },
    },
    core::{PCWSTR, w},
};

const WIDTH: f32 = 480.;
const HEIGHT: f32 = 540.;
const MARGIN: f32 = 32.;
const DRAG_HEIGHT: f32 = 56.;
const PROGRESSED: u32 = WM_APP + 1;
const MOUSE_LEFT: u32 = 0x02a3;

const BACKGROUND: u32 = 0x0b0f14;
const CARD: u32 = 0x151b24;
const OUTLINE: u32 = 0x2b3542;
const TONAL: u32 = 0x1d2530;
const TONAL_HOVER: u32 = 0x273142;
const PRIMARY: u32 = 0xb9a7ff;
const PRIMARY_HOVER: u32 = 0xcbbeff;
const ON_PRIMARY: u32 = 0x1a1033;
const TEXT: u32 = 0xf5f7fa;
const SECONDARY: u32 = 0xaab4c3;
const TERTIARY: u32 = 0x8793a5;
const DISABLED: u32 = 0x667181;
const ERROR: u32 = 0xff8a8a;
const ACCENT: u32 = 0xb9a7ff;

pub enum Task {
    Install(Payload<'static>),
    Uninstall,
}

#[derive(Clone, Debug, PartialEq)]
enum Stage {
    Ready,
    Working(f32),
    Done,
    Failed(String),
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
enum Hit {
    Close,
    Desktop,
    Primary,
    Secondary,
}

#[derive(Clone, Copy)]
enum Weight {
    Regular,
    Semibold,
    Bold,
}

struct Painter {
    fonts: [Font; 3],
    /// Fontes do sistema para o que a Familjen Grotesk não cobre (cirílico, japonês, chinês,
    /// coreano): cada par é (regular, negrito).
    fallbacks: Vec<[Font; 2]>,
    logo: Pixmap,
}

/// Carrega uma fonte do Windows; arquivos .ttc usam a primeira face.
fn system_font(name: &str) -> Option<Font> {
    let folder = std::env::var_os("windir")
        .map(PathBuf::from)
        .unwrap_or_else(|| PathBuf::from(r"C:\Windows"))
        .join("Fonts");
    let bytes = std::fs::read(folder.join(name)).ok()?;
    Font::from_bytes(bytes, FontSettings::default()).ok()
}

fn system_fallbacks() -> Vec<[Font; 2]> {
    let pairs = [
        ("segoeui.ttf", "segoeuib.ttf"),
        ("msyh.ttc", "msyhbd.ttc"),
        ("YuGothR.ttc", "YuGothB.ttc"),
        ("malgun.ttf", "malgunbd.ttf"),
    ];
    pairs
        .iter()
        .filter_map(|(regular, bold)| {
            let regular_font = system_font(regular)?;
            let bold_font = system_font(bold).or_else(|| system_font(regular))?;
            Some([regular_font, bold_font])
        })
        .collect()
}

impl Painter {
    /// A fonte da marca quando ela tem o caractere; senão a primeira fonte do sistema que tenha.
    fn font_for(&self, weight: Weight, c: char) -> &Font {
        let primary = &self.fonts[weight as usize];
        if c.is_whitespace() || primary.lookup_glyph_index(c) != 0 {
            return primary;
        }
        let bold = usize::from(!matches!(weight, Weight::Regular));
        self.fallbacks
            .iter()
            .map(|pair| &pair[bold])
            .find(|font| font.lookup_glyph_index(c) != 0)
            .unwrap_or(primary)
    }

    fn new() -> Self {
        let font = |bytes: &[u8]| {
            Font::from_bytes(bytes, FontSettings::default()).expect("bundled Familjen Grotesk font")
        };
        Self {
            fallbacks: system_fallbacks(),
            fonts: [
                font(include_bytes!("../assets/FamiljenGrotesk-Regular.ttf")),
                font(include_bytes!("../assets/FamiljenGrotesk-SemiBold.ttf")),
                font(include_bytes!("../assets/FamiljenGrotesk-Bold.ttf")),
            ],
            logo: Pixmap::decode_png(include_bytes!("../assets/logo.png"))
                .expect("bundled brand mark"),
        }
    }
}

/// What a frame shows.
struct View {
    uninstall: bool,
    update: bool,
    previous: bool,
    desktop: bool,
    target: String,
    stage: Stage,
    hover: Option<Hit>,
}

struct Canvas<'a> {
    painter: &'a Painter,
    pixmap: Pixmap,
    scale: f32,
    hits: Vec<([f32; 4], Hit)>,
}

fn color(value: u32) -> Color {
    Color::from_rgba8((value >> 16) as u8, (value >> 8) as u8, value as u8, 255)
}

fn paint(value: u32) -> Paint<'static> {
    let mut paint = Paint::default();
    paint.set_color(color(value));
    paint.anti_alias = true;
    paint
}

fn rounded(x: f32, y: f32, w: f32, h: f32, r: f32) -> Option<Path> {
    let r = r.min(w / 2.).min(h / 2.);
    let k = r * 0.447_715;
    let mut path = PathBuilder::new();
    path.move_to(x + r, y);
    path.line_to(x + w - r, y);
    path.cubic_to(x + w - k, y, x + w, y + k, x + w, y + r);
    path.line_to(x + w, y + h - r);
    path.cubic_to(x + w, y + h - k, x + w - k, y + h, x + w - r, y + h);
    path.line_to(x + r, y + h);
    path.cubic_to(x + k, y + h, x, y + h - k, x, y + h - r);
    path.line_to(x, y + r);
    path.cubic_to(x, y + k, x + k, y, x + r, y);
    path.close();
    path.finish()
}

impl Canvas<'_> {
    fn transform(&self) -> Transform {
        Transform::from_scale(self.scale, self.scale)
    }

    fn fill(&mut self, [x, y, w, h]: [f32; 4], radius: f32, value: u32) {
        if let Some(path) = rounded(x, y, w, h, radius) {
            let transform = self.transform();
            self.pixmap
                .fill_path(&path, &paint(value), FillRule::Winding, transform, None);
        }
    }

    fn outline(&mut self, [x, y, w, h]: [f32; 4], radius: f32, width: f32, value: u32) {
        if let Some(path) = rounded(x, y, w, h, radius) {
            self.stroke(&path, width, value);
        }
    }

    fn stroke(&mut self, path: &Path, width: f32, value: u32) {
        let stroke = Stroke {
            width,
            line_cap: LineCap::Round,
            line_join: LineJoin::Round,
            ..Stroke::default()
        };
        let transform = self.transform();
        self.pixmap
            .stroke_path(path, &paint(value), &stroke, transform, None);
    }

    fn polyline(&mut self, points: &[(f32, f32)], width: f32, value: u32) {
        let mut builder = PathBuilder::new();
        for (index, &(x, y)) in points.iter().enumerate() {
            if index == 0 {
                builder.move_to(x, y);
            } else {
                builder.line_to(x, y);
            }
        }
        if let Some(path) = builder.finish() {
            self.stroke(&path, width, value);
        }
    }

    fn measure(&self, weight: Weight, size: f32, text: &str) -> f32 {
        text.chars()
            .map(|c| {
                self.painter
                    .font_for(weight, c)
                    .metrics(c, size * self.scale)
                    .advance_width
            })
            .sum::<f32>()
            / self.scale
    }

    /// Draws one line with its left edge at `x`.
    fn text(&mut self, weight: Weight, size: f32, value: u32, x: f32, baseline: f32, text: &str) {
        let painter = self.painter;
        let (width, height) = (self.pixmap.width() as i32, self.pixmap.height() as i32);
        let mut pen = x * self.scale;
        let baseline = (baseline * self.scale).round() as i32;
        let channels = [(value >> 16) as u8, (value >> 8) as u8, value as u8];
        let data = self.pixmap.data_mut();
        for c in text.chars() {
            let font = painter.font_for(weight, c);
            let (metrics, coverage) = font.rasterize(c, size * self.scale);
            let left = pen.round() as i32 + metrics.xmin;
            let top = baseline - metrics.ymin - metrics.height as i32;
            for row in 0..metrics.height as i32 {
                for column in 0..metrics.width as i32 {
                    let (px, py) = (left + column, top + row);
                    let alpha = coverage[(row * metrics.width as i32 + column) as usize] as u32;
                    if alpha == 0 || px < 0 || py < 0 || px >= width || py >= height {
                        continue;
                    }
                    let at = ((py * width + px) * 4) as usize;
                    for (index, &channel) in channels.iter().enumerate() {
                        let below = data[at + index] as u32;
                        data[at + index] =
                            ((channel as u32 * alpha + below * (255 - alpha) + 127) / 255) as u8;
                    }
                }
            }
            pen += metrics.advance_width;
        }
    }

    fn centered(&mut self, weight: Weight, size: f32, value: u32, baseline: f32, text: &str) {
        let x = (WIDTH - self.measure(weight, size, text)) / 2.;
        self.text(weight, size, value, x, baseline, text);
    }

    /// Centered text wrapped at word boundaries; returns the baseline after the last line.
    fn paragraph(&mut self, size: f32, value: u32, mut baseline: f32, text: &str) -> f32 {
        let limit = WIDTH - 2. * MARGIN - 16.;
        let by_character = i18n::breaks_by_character(i18n::lang());
        let tokens: Vec<String> = if by_character {
            text.chars().map(String::from).collect()
        } else {
            text.split_whitespace().map(String::from).collect()
        };
        let mut line = String::new();
        for token in tokens {
            let mut candidate = line.clone();
            if !by_character && !candidate.is_empty() {
                candidate.push(' ');
            }
            candidate.push_str(&token);
            if !line.is_empty() && self.measure(Weight::Regular, size, &candidate) > limit {
                self.centered(Weight::Regular, size, value, baseline, &line);
                baseline += size * 1.6;
                line = token;
            } else {
                line = candidate;
            }
        }
        self.centered(Weight::Regular, size, value, baseline, &line);
        baseline + size * 1.6
    }

    /// Keeps the end of a long path readable.
    fn shortened(&self, size: f32, limit: f32, text: &str) -> String {
        if self.measure(Weight::Regular, size, text) <= limit {
            return text.to_string();
        }
        let characters: Vec<char> = text.chars().collect();
        for start in 1..characters.len() {
            let tail: String = std::iter::once('…')
                .chain(characters[start..].iter().copied())
                .collect();
            if self.measure(Weight::Regular, size, &tail) <= limit {
                return tail;
            }
        }
        "…".to_string()
    }

    fn button(&mut self, y: f32, label: &str, hit: Hit, hover: Option<Hit>) {
        let area = [MARGIN, y, WIDTH - 2. * MARGIN, 48.];
        let hovered = hover == Some(hit);
        let (back, front) = match (hit, hovered) {
            (Hit::Primary, false) => (PRIMARY, ON_PRIMARY),
            (Hit::Primary, true) => (PRIMARY_HOVER, ON_PRIMARY),
            (_, false) => (TONAL, TEXT),
            (_, true) => (TONAL_HOVER, TEXT),
        };
        self.fill(area, 12., back);
        self.centered(Weight::Semibold, 15., front, y + 29.5, label);
        self.hits.push((area, hit));
    }

    fn badge(&mut self, y: f32, success: bool) {
        let x = WIDTH / 2.;
        self.fill([x - 28., y - 28., 56., 56.], 28., TONAL);
        if success {
            self.polyline(
                &[(x - 11., y + 1.), (x - 3., y + 9.), (x + 12., y - 8.)],
                3.,
                PRIMARY,
            );
        } else {
            self.polyline(&[(x, y - 11.), (x, y + 3.)], 3.5, ERROR);
            self.polyline(&[(x, y + 11.), (x, y + 11.1)], 4., ERROR);
        }
    }
}

fn render<'a>(painter: &'a Painter, view: &View, scale: f32) -> Canvas<'a> {
    let pixmap = Pixmap::new(
        (WIDTH * scale).round() as u32,
        (HEIGHT * scale).round() as u32,
    )
    .expect("window surface");
    let mut canvas = Canvas {
        painter,
        pixmap,
        scale,
        hits: Vec::new(),
    };
    canvas.pixmap.fill(color(BACKGROUND));
    canvas.outline([0.5, 0.5, WIDTH - 1., HEIGHT - 1.], 8., 1., TONAL_HOVER);

    let working = matches!(view.stage, Stage::Working(_));
    let close = [WIDTH - 48., 12., 36., 36.];
    if view.hover == Some(Hit::Close) && !working {
        canvas.fill(close, 10., TONAL_HOVER);
    }
    let (cx, cy) = (close[0] + 18., close[1] + 18.);
    let ink = if working { DISABLED } else { SECONDARY };
    canvas.polyline(&[(cx - 5., cy - 5.), (cx + 5., cy + 5.)], 1.6, ink);
    canvas.polyline(&[(cx + 5., cy - 5.), (cx - 5., cy + 5.)], 1.6, ink);
    if !working {
        canvas.hits.push((close, Hit::Close));
    }
    canvas.text(Weight::Semibold, 12., TERTIARY, 20., 34., i18n::tr(K::Installer));

    let size = 108.;
    let factor = size * scale / painter.logo.width() as f32;
    canvas.pixmap.draw_pixmap(
        0,
        0,
        painter.logo.as_ref(),
        &PixmapPaint {
            quality: FilterQuality::Bicubic,
            ..PixmapPaint::default()
        },
        Transform::from_row(
            factor,
            0.,
            0.,
            factor,
            (WIDTH - size) / 2. * scale,
            64. * scale,
        ),
        None,
    );
    canvas.centered(Weight::Bold, 32., TEXT, 218., "OrbisExtract");
    canvas.centered(
        Weight::Regular,
        13.,
        TERTIARY,
        244.,
        &i18n::tr_with(K::Version, install::VERSION),
    );

    let hover = view.hover;
    match &view.stage {
        Stage::Ready if view.uninstall => {
            canvas.paragraph(
                14.,
                SECONDARY,
                306.,
                i18n::tr(K::RemovePrompt),
            );
            canvas.button(412., i18n::tr(K::Uninstall), Hit::Primary, hover);
            canvas.button(468., i18n::tr(K::Cancel), Hit::Secondary, hover);
        }
        Stage::Ready => {
            let row = [MARGIN, 284., WIDTH - 2. * MARGIN, 64.];
            canvas.fill(
                row,
                16.,
                if hover == Some(Hit::Desktop) {
                    TONAL
                } else {
                    CARD
                },
            );
            canvas.text(
                Weight::Semibold,
                14.,
                TEXT,
                MARGIN + 18.,
                321.,
                i18n::tr(K::DesktopShortcut),
            );
            let check = [WIDTH - MARGIN - 40., 305., 22., 22.];
            if view.desktop {
                canvas.fill(check, 7., PRIMARY);
                let (x, y) = (check[0], check[1]);
                canvas.polyline(
                    &[(x + 5.5, y + 11.5), (x + 9.5, y + 15.), (x + 16.5, y + 7.5)],
                    2.2,
                    ON_PRIMARY,
                );
            } else {
                canvas.outline(check, 7., 1.6, DISABLED);
            }
            canvas.hits.push((row, Hit::Desktop));
            let folder = canvas.shortened(12., WIDTH - 2. * MARGIN - 80., &view.target);
            canvas.centered(
                Weight::Regular,
                12.,
                TERTIARY,
                376.,
                &i18n::tr_with(K::InstallsAt, &folder),
            );
            canvas.centered(
                Weight::Regular,
                12.,
                TERTIARY,
                398.,
                i18n::tr(K::PerUser),
            );
            let label = if view.update {
                i18n::tr(K::Update)
            } else {
                i18n::tr(K::Install)
            };
            canvas.button(440., label, Hit::Primary, hover);
            canvas.outline([MARGIN, 284., WIDTH - 2. * MARGIN, 64.], 16., 1., OUTLINE);
        }
        Stage::Working(progress) => {
            let label = if view.uninstall {
                i18n::tr(K::Removing)
            } else {
                i18n::tr(K::Installing)
            };
            canvas.centered(Weight::Semibold, 15., TEXT, 326., label);
            let width = WIDTH - 2. * MARGIN;
            canvas.fill([MARGIN, 350., width, 6.], 3., TONAL_HOVER);
            if !view.uninstall {
                canvas.fill([MARGIN, 350., (width * progress).max(6.), 6.], 3., ACCENT);
                let percent = format!("{}%", (progress * 100.).floor() as u32);
                canvas.centered(Weight::Regular, 12., TERTIARY, 384., &percent);
            }
        }
        Stage::Done if view.uninstall => {
            canvas.badge(304., true);
            canvas.centered(Weight::Semibold, 15., TEXT, 368., i18n::tr(K::Removed));
            canvas.button(468., i18n::tr(K::Close), Hit::Primary, hover);
        }
        Stage::Done => {
            canvas.badge(298., true);
            canvas.centered(Weight::Semibold, 15., TEXT, 354., i18n::tr(K::AllDone));
            if view.previous {
                canvas.paragraph(
                    12.,
                    TERTIARY,
                    376.,
                    i18n::tr(K::PreviousKept),
                );
            }
            canvas.button(412., i18n::tr(K::OpenApp), Hit::Primary, hover);
            canvas.button(468., i18n::tr(K::Close), Hit::Secondary, hover);
        }
        Stage::Failed(error) => {
            canvas.badge(298., false);
            canvas.paragraph(13., ERROR, 352., error);
            canvas.button(412., i18n::tr(K::TryAgain), Hit::Primary, hover);
            canvas.button(468., i18n::tr(K::Close), Hit::Secondary, hover);
        }
    }
    canvas
}

struct App {
    painter: Painter,
    task: Arc<Task>,
    options: install::Options,
    target: PathBuf,
    update: bool,
    previous: bool,
    stage: Arc<Mutex<Stage>>,
    hover: Option<Hit>,
    pressed: Option<Hit>,
    hits: Vec<([f32; 4], Hit)>,
    scale: f32,
}

enum Effect {
    None,
    Close,
}

impl App {
    fn view(&self) -> View {
        View {
            uninstall: matches!(*self.task, Task::Uninstall),
            update: self.update,
            previous: self.previous,
            desktop: self.options.desktop,
            target: self.target.display().to_string(),
            stage: self.stage.lock().unwrap().clone(),
            hover: self.hover,
        }
    }

    fn at(&self, lparam: LPARAM) -> Option<Hit> {
        let x = (lparam.0 & 0xffff) as i16 as f32 / self.scale;
        let y = ((lparam.0 >> 16) & 0xffff) as i16 as f32 / self.scale;
        self.hit(x, y)
    }

    fn hit(&self, x: f32, y: f32) -> Option<Hit> {
        self.hits
            .iter()
            .find(|([left, top, w, h], _)| x >= *left && y >= *top && x < left + w && y < top + h)
            .map(|(_, hit)| *hit)
    }

    fn activate(&mut self, hit: Hit, window: HWND) -> Effect {
        let stage = self.stage.lock().unwrap().clone();
        if matches!(stage, Stage::Working(_)) {
            return Effect::None;
        }
        match hit {
            Hit::Close | Hit::Secondary => return Effect::Close,
            Hit::Desktop => self.options.desktop = !self.options.desktop,
            Hit::Primary => match (stage, &*self.task) {
                (Stage::Done, Task::Uninstall) => return Effect::Close,
                (Stage::Done, Task::Install(_)) => match install::launch(&self.target) {
                    Ok(()) => return Effect::Close,
                    Err(error) => *self.stage.lock().unwrap() = Stage::Failed(error),
                },
                _ => self.start(window),
            },
        }
        Effect::None
    }

    fn start(&mut self, window: HWND) {
        *self.stage.lock().unwrap() = Stage::Working(0.);
        let (task, stage) = (self.task.clone(), self.stage.clone());
        let (options, target) = (self.options.clone(), self.target.clone());
        let window = window.0 as isize;
        std::thread::spawn(move || {
            let notify = move || unsafe {
                let window = HWND(window as _);
                let _ = PostMessageW(Some(window), PROGRESSED, WPARAM(0), LPARAM(0));
            };
            let outcome = match &*task {
                Task::Install(payload) => {
                    let shown = Mutex::new(0u32);
                    install::install(payload, &options, &|progress| {
                        let percent = (progress * 100.) as u32;
                        let mut shown = shown.lock().unwrap();
                        if percent != *shown {
                            *shown = percent;
                            *stage.lock().unwrap() = Stage::Working(progress);
                            notify();
                        }
                    })
                }
                Task::Uninstall => install::uninstall(&target, options.system),
            };
            *stage.lock().unwrap() = match outcome {
                Ok(()) => Stage::Done,
                Err(error) => Stage::Failed(error),
            };
            notify();
        });
    }
}

thread_local! {
    static APP: RefCell<Option<App>> = const { RefCell::new(None) };
}

fn with<T>(action: impl FnOnce(&mut App) -> T) -> Option<T> {
    APP.with(|app| app.try_borrow_mut().ok()?.as_mut().map(action))
}

fn redraw(window: HWND) {
    unsafe {
        let _ = InvalidateRect(Some(window), None, false);
    }
}

fn act(window: HWND, hit: Hit) {
    let effect = with(|app| app.activate(hit, window));
    if let Some(Effect::Close) = effect {
        unsafe {
            let _ = DestroyWindow(window);
        }
    }
    redraw(window);
}

fn busy() -> bool {
    with(|app| matches!(*app.stage.lock().unwrap(), Stage::Working(_))).unwrap_or(false)
}

fn draw(window: HWND) {
    unsafe {
        let mut paint = PAINTSTRUCT::default();
        let context = BeginPaint(window, &mut paint);
        with(|app| {
            let view = app.view();
            let canvas = render(&app.painter, &view, app.scale);
            let (width, height) = (canvas.pixmap.width(), canvas.pixmap.height());
            let mut pixels = canvas.pixmap.data().to_vec();
            for pixel in pixels.as_chunks_mut::<4>().0 {
                pixel.swap(0, 2);
            }
            let info = BITMAPINFO {
                bmiHeader: BITMAPINFOHEADER {
                    biSize: size_of::<BITMAPINFOHEADER>() as u32,
                    biWidth: width as i32,
                    // Negative: rows run from the top.
                    biHeight: -(height as i32),
                    biPlanes: 1,
                    biBitCount: 32,
                    biCompression: BI_RGB.0,
                    ..Default::default()
                },
                ..Default::default()
            };
            SetDIBitsToDevice(
                context,
                0,
                0,
                width,
                height,
                0,
                0,
                0,
                height,
                pixels.as_ptr().cast(),
                &info,
                DIB_RGB_COLORS,
            );
            app.hits = canvas.hits;
        });
        let _ = EndPaint(window, &paint);
    }
}

unsafe extern "system" fn procedure(
    window: HWND,
    message: u32,
    wparam: WPARAM,
    lparam: LPARAM,
) -> LRESULT {
    match message {
        WM_PAINT => draw(window),
        WM_ERASEBKGND => return LRESULT(1),
        PROGRESSED => redraw(window),
        WM_NCHITTEST => {
            let mut point = POINT {
                x: (lparam.0 & 0xffff) as i16 as i32,
                y: ((lparam.0 >> 16) & 0xffff) as i16 as i32,
            };
            unsafe {
                let _ = ScreenToClient(window, &mut point);
            }
            let caption = with(|app| {
                let (x, y) = (point.x as f32 / app.scale, point.y as f32 / app.scale);
                y < DRAG_HEIGHT && app.hit(x, y).is_none()
            })
            .unwrap_or(false);
            return LRESULT(if caption { HTCAPTION } else { HTCLIENT } as isize);
        }
        WM_MOUSEMOVE => {
            let changed = with(|app| {
                let hover = app.at(lparam);
                let changed = hover != app.hover;
                app.hover = hover;
                changed
            });
            let mut track = TRACKMOUSEEVENT {
                cbSize: size_of::<TRACKMOUSEEVENT>() as u32,
                dwFlags: TME_LEAVE,
                hwndTrack: window,
                dwHoverTime: 0,
            };
            unsafe {
                let _ = TrackMouseEvent(&mut track);
            }
            if changed == Some(true) {
                redraw(window);
            }
        }
        MOUSE_LEFT => {
            with(|app| app.hover = None);
            redraw(window);
        }
        WM_SETCURSOR => {
            if with(|app| app.hover.is_some()).unwrap_or(false) {
                unsafe {
                    if let Ok(hand) = LoadCursorW(None, IDC_HAND) {
                        SetCursor(Some(hand));
                        return LRESULT(1);
                    }
                }
            }
            return unsafe { DefWindowProcW(window, message, wparam, lparam) };
        }
        WM_LBUTTONDOWN => {
            with(|app| app.pressed = app.at(lparam));
            unsafe {
                SetCapture(window);
            }
        }
        WM_LBUTTONUP => {
            unsafe {
                let _ = ReleaseCapture();
            }
            let hit = with(|app| {
                let hit = app.at(lparam);
                app.pressed.take().filter(|pressed| Some(*pressed) == hit)
            })
            .flatten();
            if let Some(hit) = hit {
                act(window, hit);
            }
        }
        WM_KEYDOWN => match wparam.0 as u16 {
            key if key == VK_RETURN.0 => act(window, Hit::Primary),
            key if key == VK_ESCAPE.0 => act(window, Hit::Close),
            key if key == VK_SPACE.0 => act(window, Hit::Desktop),
            _ => {}
        },
        WM_CLOSE if busy() => {}
        WM_DESTROY => unsafe { PostQuitMessage(0) },
        _ => return unsafe { DefWindowProcW(window, message, wparam, lparam) },
    }
    LRESULT(0)
}

/// Runs the window until closed; returns the process exit code.
pub fn show(task: Task, mut options: install::Options) -> i32 {
    let target = options.target.clone().unwrap_or_default();
    let update = install::is_installed(&target);
    // An update keeps the earlier choice about the desktop shortcut.
    if update && options.system && !install::had_desktop_shortcut(&target) {
        options.desktop = false;
    }
    unsafe {
        let _ = SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
        let scale = GetDpiForSystem() as f32 / 96.;
        let Ok(module) = GetModuleHandleW(None) else {
            return 1;
        };
        let class = w!("OrbisExtractSetup");
        let registered = RegisterClassW(&WNDCLASSW {
            style: CS_DROPSHADOW,
            lpfnWndProc: Some(procedure),
            hInstance: module.into(),
            hIcon: LoadIconW(Some(module.into()), PCWSTR(1 as _)).unwrap_or_default(),
            hCursor: LoadCursorW(None, IDC_ARROW).unwrap_or_default(),
            lpszClassName: class,
            ..Default::default()
        });
        if registered == 0 {
            return 1;
        }
        let stage = Arc::new(Mutex::new(Stage::Ready));
        APP.set(Some(App {
            painter: Painter::new(),
            task: Arc::new(task),
            previous: install::previous_orbisextract(),
            options,
            target,
            update,
            stage: stage.clone(),
            hover: None,
            pressed: None,
            hits: Vec::new(),
            scale,
        }));
        let (width, height) = (
            (WIDTH * scale).round() as i32,
            (HEIGHT * scale).round() as i32,
        );
        let mut area = RECT::default();
        let _ = SystemParametersInfoW(
            SPI_GETWORKAREA,
            0,
            Some((&mut area as *mut RECT).cast()),
            SYSTEM_PARAMETERS_INFO_UPDATE_FLAGS(0),
        );
        let Ok(window) = CreateWindowExW(
            WS_EX_APPWINDOW,
            class,
            w!("Instalador do OrbisExtract"),
            WS_POPUP | WS_MINIMIZEBOX | WS_SYSMENU,
            area.left + (area.right - area.left - width) / 2,
            area.top + (area.bottom - area.top - height) / 2,
            width,
            height,
            None,
            None,
            Some(module.into()),
            None,
        ) else {
            return 1;
        };
        let preference = DWMWCP_ROUND;
        let _ = DwmSetWindowAttribute(
            window,
            DWMWA_WINDOW_CORNER_PREFERENCE,
            (&preference as *const _ as *const core::ffi::c_void).cast(),
            size_of_val(&preference) as u32,
        );
        let _ = ShowWindow(window, SW_SHOW);
        let _ = SetForegroundWindow(window);
        let mut message = MSG::default();
        while GetMessageW(&mut message, None, 0, 0).as_bool() {
            let _ = TranslateMessage(&message);
            DispatchMessageW(&message);
        }
        let outcome = stage.lock().unwrap().clone();
        APP.set(None);
        i32::from(matches!(outcome, Stage::Failed(_)))
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    /// `ORBIS_PREVIEW_DIR=<folder> cargo test -- --ignored` writes every screen as PNG.
    #[test]
    #[ignore]
    fn previews() {
        let folder = PathBuf::from(std::env::var_os("ORBIS_PREVIEW_DIR").unwrap());
        if let Some(code) = std::env::var_os("ORBIS_PREVIEW_LANG") {
            let lang = match code.to_str().unwrap_or("en") {
                "pt" => i18n::Lang::Pt,
                "es" => i18n::Lang::Es,
                "fr" => i18n::Lang::Fr,
                "de" => i18n::Lang::De,
                "it" => i18n::Lang::It,
                "ru" => i18n::Lang::Ru,
                "ja" => i18n::Lang::Ja,
                "zh" => i18n::Lang::Zh,
                "ko" => i18n::Lang::Ko,
                "tr" => i18n::Lang::Tr,
                "id" => i18n::Lang::Id,
                _ => i18n::Lang::En,
            };
            i18n::set(lang);
        }
        let painter = Painter::new();
        let screens = [
            ("ready", false, Stage::Ready),
            ("working", false, Stage::Working(0.62)),
            ("done", false, Stage::Done),
            (
                "failed",
                false,
                Stage::Failed("O OrbisExtract está aberto. Feche-o e tente novamente.".into()),
            ),
            ("remove", true, Stage::Ready),
            ("removed", true, Stage::Done),
        ];
        for (name, uninstall, stage) in screens {
            let view = View {
                uninstall,
                update: false,
                previous: true,
                desktop: true,
                target: r"C:\Users\Pessoa\AppData\Local\Programs\OrbisExtract".into(),
                stage,
                hover: None,
            };
            let canvas = render(&painter, &view, 1.5);
            canvas
                .pixmap
                .save_png(folder.join(format!("{name}.png")))
                .unwrap();
        }
    }
}
