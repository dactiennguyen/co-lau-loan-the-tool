//! Luật bàn cờ match-3, chép từ `games/Assets/Games/Core/Match3` (C#) để server và client tính giống nhau.
//! Đổi luật thì đổi cả hai bên; các ca test dưới đây giống `Match3Tests` bên C#.
//!
//! 1. đổi chỗ hai ô kề nhau, hợp lệ khi tạo được ít nhất một đoạn ≥ 3;
//! 2. mọi đoạn ngang/dọc ≥ 3 cùng loại bị xoá trong cùng một đợt; viên đặc biệt bị xoá thì nổ thêm 3×3, nổ lan;
//! 3. trong mỗi cột, viên còn lại rơi xuống đáy;
//! 4. lấp ô trống từng cột trái → phải, trong cột từ ô trống dưới cùng lên;
//! 5. còn đoạn mới thì lặp lại 2–4;
//! 6. có đoạn ≥ 4 ở bất kỳ đợt nào thì được thêm lượt.

use std::collections::VecDeque;

use crate::rng::Rng;

/// Mã viên. Viên thường 0..5, vàng 70. Viên đặc biệt 10..69 có loại = mã % 10 (10 là kiếm lửa), ăn chung với
/// viên thường cùng loại và khi bị ăn thì nổ thêm 3×3. Ô trống là -1.
pub mod piece {
    pub const SWORD: i16 = 0;
    pub const HEART: i16 = 1;
    pub const YIN_YANG: i16 = 2;
    pub const PEACH: i16 = 3;
    pub const DROP: i16 = 4;
    pub const STAR: i16 = 5;
    pub const GOLD: i16 = 70;
    pub const FIRE_SWORD: i16 = 10;
    pub const EMPTY: i16 = -1;

    /// Các loại viên thường theo thứ tự dùng cho đếm và trọng số (vàng ở cuối).
    pub const KINDS: [i16; 7] = [SWORD, HEART, YIN_YANG, PEACH, DROP, STAR, GOLD];

    pub fn kind(v: i16) -> i16 {
        if is_special(v) {
            v % 10
        } else {
            v
        }
    }

    pub fn is_special(v: i16) -> bool {
        (10..GOLD).contains(&v)
    }

    /// Vị trí của loại trong `KINDS`, `None` nếu không phải viên.
    pub fn kind_index(v: i16) -> Option<usize> {
        match kind(v) {
            GOLD => Some(6),
            k @ 0..=5 => Some(k as usize),
            _ => None,
        }
    }
}

pub const SIZE: usize = 8;
pub const MIN_RUN: usize = 3;
pub const EXTRA_TURN_RUN: usize = 4;

/// Một nước đổi chỗ hai ô kề nhau, toạ độ (hàng, cột), hàng 0 ở trên.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Move {
    pub r1: usize,
    pub c1: usize,
    pub r2: usize,
    pub c2: usize,
}

impl Move {
    pub fn new(r1: usize, c1: usize, r2: usize, c2: usize) -> Self {
        Move { r1, c1, r2, c2 }
    }

    pub fn is_adjacent(&self) -> bool {
        self.r1.abs_diff(self.r2) + self.c1.abs_diff(self.c2) == 1
    }

    /// Cùng hai ô, không kể thứ tự.
    pub fn same(&self, o: &Move) -> bool {
        (self.r1, self.c1, self.r2, self.c2) == (o.r1, o.c1, o.r2, o.c2)
            || (self.r1, self.c1, self.r2, self.c2) == (o.r2, o.c2, o.r1, o.c1)
    }
}

/// Bàn 8×8 lưu theo hàng: chỉ số = hàng × 8 + cột.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Board {
    pub cells: [i16; SIZE * SIZE],
}

impl Board {
    pub fn empty() -> Self {
        Board {
            cells: [piece::EMPTY; SIZE * SIZE],
        }
    }

    pub fn get(&self, r: usize, c: usize) -> i16 {
        self.cells[r * SIZE + c]
    }

    pub fn set(&mut self, r: usize, c: usize, v: i16) {
        self.cells[r * SIZE + c] = v;
    }

    pub fn swap(&mut self, m: &Move) {
        self.cells.swap(m.r1 * SIZE + m.c1, m.r2 * SIZE + m.c2);
    }

    pub fn is_full(&self) -> bool {
        self.cells.iter().all(|&v| v >= 0)
    }

    /// Mỗi ô một byte (vàng là 70, ô trống 255), như bàn trong gói tin.
    pub fn to_bytes(&self) -> [u8; SIZE * SIZE] {
        self.cells.map(|v| v as u8)
    }

    /// CRC32 (IEEE) của các ô, mỗi ô một byte, theo hàng; giống `BoardHash.Crc32` bên C#.
    /// Client tính lại sau mỗi lượt để biết hai bên còn giữ cùng một bàn.
    pub fn crc32(&self) -> u32 {
        let mut crc = 0xFFFF_FFFFu32;
        for v in self.cells {
            crc ^= v as u8 as u32;
            for _ in 0..8 {
                crc = if crc & 1 != 0 {
                    0xEDB8_8320 ^ (crc >> 1)
                } else {
                    crc >> 1
                };
            }
        }
        crc ^ 0xFFFF_FFFF
    }
}

/// Nguồn viên mới cho ô trống.
pub trait Refill {
    /// Viên tiếp theo, hoặc `piece::EMPTY` khi hết.
    fn next(&mut self) -> i16;
}

/// Viên mới lấy lần lượt từ danh sách (như client lấy từ gói tin). Hết thì trả ô trống.
pub struct ListRefill<'a> {
    pub list: &'a [i16],
    pub used: usize,
}

impl Refill for ListRefill<'_> {
    fn next(&mut self) -> i16 {
        let v = self.list.get(self.used).copied().unwrap_or(piece::EMPTY);
        self.used += 1;
        v
    }
}

/// Viên mới ngẫu nhiên đều 7 loại; 1/10 số kiếm thành kiếm lửa (tỉ lệ đo ở game gốc, như `RandomRefill` C#).
/// Ghi lại mọi viên đã sinh để gửi cho client.
pub struct RandomRefill<'a> {
    pub rng: &'a mut Rng,
    pub drawn: Vec<i16>,
}

pub const FIRE_SHARE_OF_SWORDS: f64 = 0.1;

impl Refill for RandomRefill<'_> {
    fn next(&mut self) -> i16 {
        let mut v = piece::KINDS[self.rng.below(piece::KINDS.len())];
        if v == piece::SWORD && self.rng.next_f64() < FIRE_SHARE_OF_SWORDS {
            v = piece::FIRE_SWORD;
        }
        self.drawn.push(v);
        v
    }
}

/// Kết quả một nước: số viên mỗi loại đã ăn (theo `piece::KINDS`, tính cả viên bị nổ), số đợt, thêm lượt.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Outcome {
    pub cleared: [u32; 7],
    pub waves: usize,
    pub extra_turn: bool,
}

impl Outcome {
    pub fn count(&self, kind: i16) -> u32 {
        piece::kind_index(kind).map_or(0, |i| self.cleared[i])
    }

    pub fn total(&self) -> u32 {
        self.cleared.iter().sum()
    }
}

/// Các ô thuộc một đoạn ≥ 3, và độ dài đoạn dài nhất. Ô trống không tạo đoạn.
pub fn find_runs(b: &Board) -> ([bool; SIZE * SIZE], usize) {
    let mut hit = [false; SIZE * SIZE];
    let mut longest = 0;
    // Quét theo hàng (dọc = false) rồi theo cột (dọc = true).
    for vertical in [false, true] {
        for line in 0..SIZE {
            let at = |i: usize| {
                if vertical {
                    b.get(i, line)
                } else {
                    b.get(line, i)
                }
            };
            let mut i = 0;
            while i < SIZE {
                let v = at(i);
                let mut end = i + 1;
                if v >= 0 {
                    while end < SIZE && at(end) >= 0 && piece::kind(at(end)) == piece::kind(v) {
                        end += 1;
                    }
                }
                let len = end - i;
                if v >= 0 && len >= MIN_RUN {
                    for k in i..end {
                        let idx = if vertical {
                            k * SIZE + line
                        } else {
                            line * SIZE + k
                        };
                        hit[idx] = true;
                    }
                    longest = longest.max(len);
                }
                i = end;
            }
        }
    }
    (hit, longest)
}

pub fn has_run(b: &Board) -> bool {
    find_runs(b).1 >= MIN_RUN
}

/// Thêm vào `hit` vùng 3×3 quanh mọi viên đặc biệt đang bị xoá, lan tới khi hết.
fn blast(b: &Board, hit: &mut [bool; SIZE * SIZE]) {
    let mut queue: VecDeque<usize> = (0..hit.len())
        .filter(|&i| hit[i] && piece::is_special(b.cells[i]))
        .collect();
    let mut done = [false; SIZE * SIZE];
    while let Some(i) = queue.pop_front() {
        if std::mem::replace(&mut done[i], true) {
            continue;
        }
        let (r0, c0) = ((i / SIZE) as i32, (i % SIZE) as i32);
        for r in r0 - 1..=r0 + 1 {
            for c in c0 - 1..=c0 + 1 {
                if r < 0 || c < 0 || r >= SIZE as i32 || c >= SIZE as i32 {
                    continue;
                }
                let j = r as usize * SIZE + c as usize;
                if hit[j] || b.cells[j] < 0 {
                    continue;
                }
                hit[j] = true;
                if piece::is_special(b.cells[j]) {
                    queue.push_back(j);
                }
            }
        }
    }
}

/// Trong mỗi cột, viên còn lại rơi xuống đáy.
pub fn gravity(b: &mut Board) {
    for c in 0..SIZE {
        let mut write = SIZE as i32 - 1;
        for r in (0..SIZE).rev() {
            let v = b.get(r, c);
            if v == piece::EMPTY {
                continue;
            }
            if write != r as i32 {
                b.set(write as usize, c, v);
                b.set(r, c, piece::EMPTY);
            }
            write -= 1;
        }
    }
}

/// Lấp ô trống: từng cột trái → phải, trong cột từ ô trống dưới cùng lên trên.
pub fn fill(b: &mut Board, refill: &mut dyn Refill) {
    for c in 0..SIZE {
        for r in (0..SIZE).rev() {
            if b.get(r, c) != piece::EMPTY {
                continue;
            }
            let v = refill.next();
            if v == piece::EMPTY {
                return;
            }
            b.set(r, c, v);
        }
    }
}

/// Chạy hết chuỗi trên bàn đã đổi chỗ: xoá, rơi, lấp, lặp lại. `refill` là `None` thì ô trống để trống.
pub fn settle(b: &mut Board, mut refill: Option<&mut dyn Refill>) -> Outcome {
    let mut o = Outcome::default();
    loop {
        let (mut hit, longest) = find_runs(b);
        if !hit.iter().any(|&h| h) {
            break;
        }
        if longest >= EXTRA_TURN_RUN {
            o.extra_turn = true;
        }
        blast(b, &mut hit);
        for (i, h) in hit.iter().enumerate() {
            if !h {
                continue;
            }
            if let Some(k) = piece::kind_index(b.cells[i]) {
                o.cleared[k] += 1;
            }
            b.cells[i] = piece::EMPTY;
        }
        gravity(b);
        if let Some(r) = refill.as_deref_mut() {
            fill(b, r);
        }
        o.waves += 1;
    }
    o
}

/// Kỹ năng phá các ô `cells` (chỉ số hàng × 8 + cột): viên đặc biệt bị phá cũng nổ 3×3 (game gốc, Q5), các ô đó
/// tính như viên ăn được, viên trên rơi xuống, lấp, rồi chạy chuỗi như sau một nước đi (`settle`). Đợt phá không
/// tính vào `waves` và không cho thêm lượt; đoạn ≥ 4 trong chuỗi sau đó thì có.
pub fn destroy(b: &mut Board, cells: &[usize], mut refill: Option<&mut dyn Refill>) -> Outcome {
    let mut hit = [false; SIZE * SIZE];
    for &i in cells {
        if i < hit.len() && b.cells[i] >= 0 {
            hit[i] = true;
        }
    }
    blast(b, &mut hit);
    let mut broken = [0u32; 7];
    for (i, h) in hit.iter().enumerate() {
        if *h {
            if let Some(k) = piece::kind_index(b.cells[i]) {
                broken[k] += 1;
            }
            b.cells[i] = piece::EMPTY;
        }
    }
    gravity(b);
    if let Some(r) = refill.as_deref_mut() {
        fill(b, r);
    }
    let mut o = settle(b, refill);
    for (sum, n) in o.cleared.iter_mut().zip(broken) {
        *sum += n;
    }
    o
}

/// Mọi nước hợp lệ. Thứ tự: hàng trên xuống, trong hàng trái sang, thử ô dưới trước ô bên phải.
pub fn legal_moves(b: &Board) -> Vec<Move> {
    let mut moves = Vec::new();
    let mut t = b.clone();
    for r in 0..SIZE {
        for c in 0..SIZE {
            for (r2, c2) in [(r + 1, c), (r, c + 1)] {
                if r2 >= SIZE || c2 >= SIZE {
                    continue;
                }
                let (a, d) = (b.get(r, c), b.get(r2, c2));
                if a < 0 || d < 0 || piece::kind(a) == piece::kind(d) {
                    continue;
                }
                let m = Move::new(r, c, r2, c2);
                t.swap(&m);
                if has_run(&t) {
                    moves.push(m);
                }
                t.swap(&m);
            }
        }
    }
    moves
}

pub fn is_legal(b: &Board, m: &Move) -> bool {
    m.r1 < SIZE
        && m.c1 < SIZE
        && m.r2 < SIZE
        && m.c2 < SIZE
        && m.is_adjacent()
        && legal_moves(b).iter().any(|x| x.same(m))
}

/// Bàn mới đầy, không có đoạn sẵn và còn ít nhất một nước. Bàn mới không có viên đặc biệt.
pub fn new_board(rng: &mut Rng) -> Board {
    loop {
        let mut refill = RandomRefill {
            rng,
            drawn: Vec::new(),
        };
        let mut b = Board::empty();
        for v in b.cells.iter_mut() {
            *v = piece::kind(refill.next());
        }
        if !has_run(&b) && !legal_moves(&b).is_empty() {
            return b;
        }
    }
}

/// Xếp lại các viên (khi hết nước) tới khi không có đoạn sẵn và còn nước. Bàn quá ít loại viên thì dựng bàn mới.
pub fn reshuffle(b: &mut Board, rng: &mut Rng) {
    for _ in 0..1000 {
        for i in (1..b.cells.len()).rev() {
            let j = rng.below(i + 1);
            b.cells.swap(i, j);
        }
        if !has_run(b) && !legal_moves(b).is_empty() {
            return;
        }
    }
    *b = new_board(rng);
}

/// Trọng số chọn nước của quái, như `MobAiWeights` bên C#. Mỗi nước hợp lệ có điểm
/// `x = Σ piece[k] × số viên loại k của đợt đầu + cascade × số viên các đợt sau + extra_turn (nếu thêm lượt)
///   + first_found (nếu là nước hợp lệ đầu tiên khi quét)`, rồi quái bốc thăm với xác suất tỉ lệ e^x.
#[derive(Debug, Clone, Default, PartialEq, serde::Deserialize)]
#[serde(deny_unknown_fields)]
pub struct AiWeights {
    /// Theo `piece::KINDS`: kiếm, tim, âm dương, đào, giọt, sao, vàng.
    #[serde(default)]
    pub piece: [f64; 7],
    #[serde(default)]
    pub cascade: f64,
    #[serde(default)]
    pub extra_turn: f64,
    #[serde(default)]
    pub first_found: f64,
}

/// Các nước hợp lệ cùng xác suất quái chọn.
pub fn mob_options(b: &Board, w: &AiWeights) -> Vec<(Move, f64)> {
    let moves = legal_moves(b);
    let scores: Vec<f64> = moves
        .iter()
        .enumerate()
        .map(|(i, m)| {
            let mut t = b.clone();
            t.swap(m);
            let (first, _) = find_runs(&t);
            let mut x = if i == 0 { w.first_found } else { 0.0 };
            let mut first_count = 0u32;
            for (idx, h) in first.iter().enumerate() {
                if *h {
                    if let Some(k) = piece::kind_index(t.cells[idx]) {
                        x += w.piece[k];
                    }
                    first_count += 1;
                }
            }
            let o = settle(&mut t, None);
            x += w.cascade * (o.total().saturating_sub(first_count)) as f64;
            if o.extra_turn {
                x += w.extra_turn;
            }
            x
        })
        .collect();
    let max = scores.iter().cloned().fold(f64::NEG_INFINITY, f64::max);
    let exps: Vec<f64> = scores.iter().map(|s| (s - max).exp()).collect();
    let sum: f64 = exps.iter().sum();
    moves
        .into_iter()
        .zip(exps)
        .map(|(m, e)| (m, e / sum))
        .collect()
}

/// Bốc thăm một nước theo xác suất; `None` khi không còn nước.
pub fn mob_choose(b: &Board, w: &AiWeights, rng: &mut Rng) -> Option<Move> {
    let options = mob_options(b, w);
    let x = rng.next_f64();
    let mut acc = 0.0;
    for (m, p) in &options {
        acc += p;
        if x < acc {
            return Some(*m);
        }
    }
    options.last().map(|o| o.0)
}

#[cfg(test)]
mod tests {
    use super::*;

    fn parse(rows: [&str; 8]) -> Board {
        let mut b = Board::empty();
        for (r, row) in rows.iter().enumerate() {
            for (c, ch) in row.chars().enumerate() {
                b.set(
                    r,
                    c,
                    match ch {
                        '.' => piece::EMPTY,
                        'G' => piece::GOLD,
                        'F' => piece::FIRE_SWORD,
                        d => d.to_digit(10).unwrap() as i16,
                    },
                );
            }
        }
        b
    }

    const NO_RUNS: [&str; 8] = [
        "01230123", "12301230", "23012301", "30123012", "01230123", "12301230", "23012301",
        "30123012",
    ];

    #[test]
    fn a_board_without_three_in_a_row_has_no_run() {
        assert!(!has_run(&parse(NO_RUNS)));
    }

    #[test]
    fn a_swap_that_makes_three_clears_them_and_the_column_falls() {
        let mut b = parse([
            "01230123", "12301230", "23012301", "30123012", "01230123", "12301230", "23012301",
            "00123012",
        ]);
        let m = Move::new(6, 2, 7, 2);
        assert!(is_legal(&b, &m));
        b.swap(&m);
        let mut refill = ListRefill {
            list: &[4, 5, 4],
            used: 0,
        };
        let o = settle(&mut b, Some(&mut refill));
        assert_eq!(o.count(piece::SWORD), 3);
        assert_eq!(o.waves, 1);
        assert!(b.is_full());
        assert!(!has_run(&b));
    }

    #[test]
    fn refill_goes_column_by_column_from_the_lowest_empty_cell_up() {
        let mut b = Board::empty();
        for i in 0..64 {
            b.cells[i] = ((i % 2) + 4 * ((i / 8) % 2)) as i16;
        }
        b.set(0, 0, piece::EMPTY);
        b.set(1, 0, piece::EMPTY);
        b.set(0, 1, piece::EMPTY);
        fill(
            &mut b,
            &mut ListRefill {
                list: &[2, 3, 5],
                used: 0,
            },
        );
        assert_eq!((b.get(1, 0), b.get(0, 0), b.get(0, 1)), (2, 3, 5));
    }

    #[test]
    fn four_in_a_row_gives_an_extra_turn() {
        let mut b = parse([
            "00012123", "12301230", "23012301", "30123012", "01230123", "12301230", "23012301",
            "30123012",
        ]);
        b.swap(&Move::new(0, 3, 1, 3));
        let o = settle(&mut b, None);
        assert!(o.extra_turn);
        assert_eq!(o.count(piece::SWORD), 4);
    }

    #[test]
    fn a_fire_sword_cleared_in_a_run_blasts_three_by_three() {
        let mut b = parse([
            "F0012345", "12345123", "23451234", "34512345", "45123451", "51234512", "12345123",
            "23451234",
        ]);
        // Đoạn F00 ở hàng 0, nổ 3×3 quanh (0,0) thêm (1,0), (1,1).
        assert_eq!(settle(&mut b, None).total(), 5);
    }

    #[test]
    fn legal_moves_scan_rows_top_down() {
        let moves = legal_moves(&parse(NO_RUNS));
        for w in moves.windows(2) {
            assert!(w[0].r1 * 8 + w[0].c1 <= w[1].r1 * 8 + w[1].c1);
        }
    }

    #[test]
    fn a_random_board_is_full_without_runs() {
        let b = new_board(&mut Rng::new(1));
        assert!(b.is_full());
        assert!(!has_run(&b));
        assert!(!legal_moves(&b).is_empty());
    }

    #[test]
    fn mob_odds_sum_to_one() {
        let b = new_board(&mut Rng::new(2));
        let w = AiWeights {
            piece: [0.38, 0.41, 0.26, 0.16, -0.07, -0.05, -0.03],
            extra_turn: 1.49,
            first_found: 1.02,
            ..Default::default()
        };
        let sum: f64 = mob_options(&b, &w).iter().map(|o| o.1).sum();
        assert!((sum - 1.0).abs() < 1e-9);
        assert!(mob_choose(&b, &w, &mut Rng::new(3)).is_some());
    }

    #[test]
    fn crc_matches_the_csharp_board_hash() {
        // CRC32 IEEE của 64 byte 0x00: giá trị chuẩn.
        let mut b = Board::empty();
        b.cells = [0; 64];
        assert_eq!(b.crc32(), 0x758D_6336);
        // Có cả vàng (70) và kiếm lửa (10); giá trị tính bằng zlib.crc32.
        for (i, v) in b.cells.iter_mut().enumerate() {
            *v = [0, 1, 2, 3, 4, 5, 70, 10][i % 8];
        }
        assert_eq!(b.crc32(), 0xDAE3_3F87);
    }

    #[test]
    fn replaying_with_the_drawn_pieces_gives_the_same_board() {
        // Server sinh viên mới ngẫu nhiên; client chạy lại bằng danh sách đó phải ra cùng bàn.
        let mut rng = Rng::new(5);
        let start = new_board(&mut rng);
        let m = legal_moves(&start)[0];
        let mut server = start.clone();
        server.swap(&m);
        let mut refill = RandomRefill {
            rng: &mut rng,
            drawn: Vec::new(),
        };
        let o1 = settle(&mut server, Some(&mut refill));
        let drawn = refill.drawn;
        let mut client = start;
        client.swap(&m);
        let o2 = settle(
            &mut client,
            Some(&mut ListRefill {
                list: &drawn,
                used: 0,
            }),
        );
        assert_eq!(o1, o2);
        assert_eq!(server.crc32(), client.crc32());
    }
}
