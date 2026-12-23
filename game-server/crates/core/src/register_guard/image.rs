//! Vẽ ảnh mã xác nhận và ghi PNG, không cần thư viện ảnh (docs/rules/register-guard.md#ảnh-mã).
//!
//! Mỗi chữ là một ô lưới 5 × 7; các ô kề nhau nối bằng nét tròn đầu, nên chữ nét liền và mượt. Mỗi chữ xoay, nghiêng, to
//! nhỏ, lệch dòng khác nhau, cả ảnh uốn sóng, thêm chấm nhiễu và hai đường cong cắt qua chữ. Màu chữ đậm trên nền sáng để
//! người đọc dễ, còn máy đọc chữ đơn giản thì khó tách chữ.

use crate::rng::Rng;

/// Cao của ảnh; rộng theo số ký tự (`width`).
pub const HEIGHT: usize = 60;
/// Khoảng cách tâm hai chữ.
const ADVANCE: f64 = 28.0;
const MARGIN: f64 = 14.0;
/// Nửa bề dày nét chữ, tính theo ô lưới.
const STROKE: f64 = 0.5;

/// Ảnh RGB 8 bit, hàng trên trước.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Canvas {
    pub width: usize,
    pub height: usize,
    pub rgb: Vec<u8>,
}

type Rgb = [f64; 3];

/// Màu chữ: đậm, đủ khác nền.
const INKS: [Rgb; 6] = [
    [31.0, 58.0, 107.0],
    [122.0, 30.0, 30.0],
    [30.0, 90.0, 46.0],
    [75.0, 39.0, 33.0],
    [61.0, 42.0, 107.0],
    [16.0, 74.0, 82.0],
];

/// Rộng của ảnh mã `length` ký tự.
pub fn width(length: usize) -> usize {
    (MARGIN * 2.0 + ADVANCE * length as f64).round() as usize
}

/// Lưới 5 × 7 của ký tự (`#` là ô có nét); `None` khi ký tự không có trong `ALPHABET`.
fn glyph(c: u8) -> Option<[&'static str; 7]> {
    Some(match c {
        b'A' => [
            ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#",
        ],
        b'B' => [
            "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####.",
        ],
        b'C' => [
            ".###.", "#...#", "#....", "#....", "#....", "#...#", ".###.",
        ],
        b'D' => [
            "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####.",
        ],
        b'E' => [
            "#####", "#....", "#....", "####.", "#....", "#....", "#####",
        ],
        b'F' => [
            "#####", "#....", "#....", "####.", "#....", "#....", "#....",
        ],
        b'G' => [
            ".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".###.",
        ],
        b'H' => [
            "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#",
        ],
        b'J' => [
            "..###", "...#.", "...#.", "...#.", "...#.", "#..#.", ".##..",
        ],
        b'K' => [
            "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#",
        ],
        b'M' => [
            "#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#",
        ],
        b'N' => [
            "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#",
        ],
        b'P' => [
            "####.", "#...#", "#...#", "####.", "#....", "#....", "#....",
        ],
        b'Q' => [
            ".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#",
        ],
        b'R' => [
            "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#",
        ],
        b'S' => [
            ".####", "#....", "#....", ".###.", "....#", "....#", "####.",
        ],
        b'T' => [
            "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#..",
        ],
        b'U' => [
            "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###.",
        ],
        b'V' => [
            "#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#..",
        ],
        b'W' => [
            "#...#", "#...#", "#...#", "#.#.#", "#.#.#", "#.#.#", ".#.#.",
        ],
        b'X' => [
            "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#",
        ],
        b'Y' => [
            "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#..",
        ],
        b'Z' => [
            "#####", "....#", "...#.", "..#..", ".#...", "#....", "#####",
        ],
        b'2' => [
            ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####",
        ],
        b'3' => [
            "####.", "....#", "....#", ".###.", "....#", "....#", "####.",
        ],
        b'4' => [
            "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#.",
        ],
        b'5' => [
            "#####", "#....", "####.", "....#", "....#", "#...#", ".###.",
        ],
        b'6' => [
            "..##.", ".#...", "#....", "####.", "#...#", "#...#", ".###.",
        ],
        b'7' => [
            "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#...",
        ],
        b'8' => [
            ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###.",
        ],
        b'9' => [
            ".###.", "#...#", "#...#", ".####", "....#", "...#.", ".##..",
        ],
        _ => return None,
    })
}

/// Nét của ký tự: đoạn thẳng nối tâm các ô kề nhau (ngang, dọc; chéo khi không có đường vuông góc), toạ độ ô.
fn strokes(rows: [&str; 7]) -> Vec<[f64; 4]> {
    let on = |r: i32, c: i32| {
        (0..7).contains(&r)
            && (0..5).contains(&c)
            && rows[r as usize].as_bytes()[c as usize] == b'#'
    };
    let mut out = Vec::new();
    for r in 0..7 {
        for c in 0..5 {
            if !on(r, c) {
                continue;
            }
            let (x, y) = (c as f64, r as f64);
            let mut linked = false;
            for (dr, dc) in [(0, 1), (1, 0)] {
                if on(r + dr, c + dc) {
                    out.push([x, y, x + dc as f64, y + dr as f64]);
                    linked = true;
                }
            }
            for dc in [-1, 1] {
                if on(r + 1, c + dc) && !on(r, c + dc) && !on(r + 1, c) {
                    out.push([x, y, x + dc as f64, y + 1.0]);
                    linked = true;
                }
            }
            let linked_above = on(r - 1, c)
                || on(r, c - 1)
                || (on(r - 1, c - 1) && !on(r - 1, c) && !on(r, c - 1))
                || (on(r - 1, c + 1) && !on(r - 1, c) && !on(r, c + 1));
            if !linked && !linked_above {
                out.push([x, y, x, y]);
            }
        }
    }
    out
}

fn segment_distance(px: f64, py: f64, s: &[f64; 4]) -> f64 {
    let (dx, dy) = (s[2] - s[0], s[3] - s[1]);
    let len2 = dx * dx + dy * dy;
    let t = if len2 == 0.0 {
        0.0
    } else {
        (((px - s[0]) * dx + (py - s[1]) * dy) / len2).clamp(0.0, 1.0)
    };
    let (qx, qy) = (s[0] + t * dx - px, s[1] + t * dy - py);
    (qx * qx + qy * qy).sqrt()
}

struct Placed {
    strokes: Vec<[f64; 4]>,
    cx: f64,
    cy: f64,
    cell: f64,
    cos: f64,
    sin: f64,
    shear: f64,
    ink: Rgb,
}

impl Placed {
    /// Độ phủ (0–1) của chữ tại điểm ảnh `(x, y)`.
    fn coverage(&self, x: f64, y: f64) -> f64 {
        let (dx, dy) = (x - self.cx, y - self.cy);
        // Ngược phép xoay rồi phép nghiêng, đổi ra toạ độ ô (tâm chữ ở ô (2, 3)).
        let (rx, ry) = (
            dx * self.cos + dy * self.sin,
            -dx * self.sin + dy * self.cos,
        );
        let gx = (rx - self.shear * ry) / self.cell + 2.0;
        let gy = ry / self.cell + 3.0;
        if !(-1.5..=5.5).contains(&gx) || !(-1.5..=7.5).contains(&gy) {
            return 0.0;
        }
        let d = self
            .strokes
            .iter()
            .map(|s| segment_distance(gx, gy, s))
            .fold(f64::MAX, f64::min);
        ((STROKE - d) * self.cell + 0.5).clamp(0.0, 1.0)
    }
}

fn blend(px: &mut Rgb, ink: Rgb, a: f64) {
    for k in 0..3 {
        px[k] += (ink[k] - px[k]) * a;
    }
}

fn between(rng: &mut Rng, lo: f64, hi: f64) -> f64 {
    lo + (hi - lo) * rng.next_f64()
}

/// Vẽ `answer` (ký tự trong `ALPHABET`; ký tự khác bỏ trống chỗ đó).
pub fn render(answer: &str, rng: &mut Rng) -> Canvas {
    let (w, h) = (width(answer.len()), HEIGHT);
    let first_ink = rng.below(INKS.len());
    let placed: Vec<Placed> = answer
        .bytes()
        .enumerate()
        .map(|(i, c)| {
            let angle = between(rng, -0.3, 0.3);
            Placed {
                strokes: glyph(c).map(strokes).unwrap_or_default(),
                cx: MARGIN + ADVANCE * (i as f64 + 0.5) + between(rng, -2.5, 2.5),
                cy: h as f64 / 2.0 + between(rng, -4.0, 4.0),
                cell: between(rng, 4.5, 5.2),
                cos: angle.cos(),
                sin: angle.sin(),
                shear: between(rng, -0.2, 0.2),
                ink: INKS[(first_ink + i * 2 + rng.below(2)) % INKS.len()],
            }
        })
        .collect();
    // Nền: hai màu sáng chuyển ngang.
    let bg_a = [
        between(rng, 236.0, 248.0),
        between(rng, 232.0, 244.0),
        between(rng, 220.0, 236.0),
    ];
    let bg_b = [
        between(rng, 220.0, 236.0),
        between(rng, 232.0, 244.0),
        between(rng, 238.0, 250.0),
    ];
    let wave = (
        between(rng, 1.8, 3.0),
        between(rng, 0.09, 0.15),
        between(rng, 0.0, std::f64::consts::TAU),
        between(rng, 2.0, 3.2),
        between(rng, 0.035, 0.06),
        between(rng, 0.0, std::f64::consts::TAU),
    );
    let mut px: Vec<Rgb> = Vec::with_capacity(w * h);
    for _ in 0..h {
        for x in 0..w {
            let t = x as f64 / (w - 1).max(1) as f64;
            let mut c = [0.0; 3];
            for k in 0..3 {
                c[k] = bg_a[k] + (bg_b[k] - bg_a[k]) * t;
            }
            px.push(c);
        }
    }
    // Chấm nhiễu dưới chữ.
    for _ in 0..(w * h / 14) {
        let (x, y) = (rng.below(w), rng.below(h));
        let ink = INKS[rng.below(INKS.len())];
        blend(&mut px[y * w + x], ink, between(rng, 0.15, 0.45));
    }
    // Chữ, qua phép uốn sóng của cả ảnh.
    for y in 0..h {
        for x in 0..w {
            let (fx, fy) = (x as f64 + 0.5, y as f64 + 0.5);
            let sx = fx + wave.0 * (fy * wave.1 + wave.2).sin();
            let sy = fy + wave.3 * (fx * wave.4 + wave.5).sin();
            for g in &placed {
                let a = g.coverage(sx, sy);
                if a > 0.0 {
                    blend(&mut px[y * w + x], g.ink, a);
                }
            }
        }
    }
    // Hai đường cong cắt qua chữ, màu như chữ.
    for _ in 0..2 {
        let ink = INKS[rng.below(INKS.len())];
        let (y0, amp, f, ph) = (
            between(rng, 18.0, 42.0),
            between(rng, 6.0, 14.0),
            between(rng, 0.02, 0.05),
            between(rng, 0.0, std::f64::consts::TAU),
        );
        let half = between(rng, 0.7, 1.1);
        for x in 0..w {
            let cy = y0 + amp * (x as f64 * f + ph).sin();
            for y in 0..h {
                let a = (half + 0.5 - (y as f64 + 0.5 - cy).abs()).clamp(0.0, 1.0);
                if a > 0.0 {
                    blend(&mut px[y * w + x], ink, a * 0.9);
                }
            }
        }
    }
    let rgb = px
        .iter()
        .flat_map(|c| c.map(|v| v.round().clamp(0.0, 255.0) as u8))
        .collect();
    Canvas {
        width: w,
        height: h,
        rgb,
    }
}

fn crc32(chunks: &[&[u8]]) -> u32 {
    let mut crc = 0xFFFF_FFFFu32;
    for bytes in chunks {
        for &b in *bytes {
            crc ^= u32::from(b);
            for _ in 0..8 {
                crc = if crc & 1 != 0 {
                    (crc >> 1) ^ 0xEDB8_8320
                } else {
                    crc >> 1
                };
            }
        }
    }
    !crc
}

fn chunk(out: &mut Vec<u8>, kind: &[u8; 4], data: &[u8]) {
    out.extend_from_slice(&(data.len() as u32).to_be_bytes());
    out.extend_from_slice(kind);
    out.extend_from_slice(data);
    out.extend_from_slice(&crc32(&[kind, data]).to_be_bytes());
}

/// PNG RGB 8 bit, không nén (khối deflate "stored"): ảnh mã nhỏ (≈ 30 KB), không cần thư viện nén.
pub fn encode_png(c: &Canvas) -> Vec<u8> {
    let mut raw = Vec::with_capacity((c.width * 3 + 1) * c.height);
    for row in c.rgb.chunks(c.width * 3) {
        raw.push(0);
        raw.extend_from_slice(row);
    }
    let mut z = vec![0x78, 0x01];
    let blocks: Vec<&[u8]> = raw.chunks(65_535).collect();
    for (i, block) in blocks.iter().enumerate() {
        z.push(u8::from(i + 1 == blocks.len()));
        let n = block.len() as u16;
        z.extend_from_slice(&n.to_le_bytes());
        z.extend_from_slice(&(!n).to_le_bytes());
        z.extend_from_slice(block);
    }
    let (mut a, mut b) = (1u32, 0u32);
    for &v in &raw {
        a = (a + u32::from(v)) % 65_521;
        b = (b + a) % 65_521;
    }
    z.extend_from_slice(&((b << 16) | a).to_be_bytes());
    let mut ihdr = Vec::with_capacity(13);
    ihdr.extend_from_slice(&(c.width as u32).to_be_bytes());
    ihdr.extend_from_slice(&(c.height as u32).to_be_bytes());
    ihdr.extend_from_slice(&[8, 2, 0, 0, 0]);
    let mut out = b"\x89PNG\r\n\x1a\n".to_vec();
    chunk(&mut out, b"IHDR", &ihdr);
    chunk(&mut out, b"IDAT", &z);
    chunk(&mut out, b"IEND", &[]);
    out
}
