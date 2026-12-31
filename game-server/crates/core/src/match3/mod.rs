//! Luật bàn cờ match-3, chép từ `games/Assets/Games/Core/Match3` (C#): đổi luật thì đổi cả hai bên. Luật: docs/rules/battle.md#bàn-cờ

use std::collections::VecDeque;

use crate::rng::Rng;

mod smart;
pub use smart::{smartness, with_smartness};

/// Viên thường 0..5, vàng 70, ô trống -1. Viên đặc biệt 10..69: loại = mã % 10 (10 là kiếm lửa), ăn chung với
/// viên thường cùng loại, bị ăn thì nổ thêm 3×3.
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

/// Toạ độ (hàng, cột), hàng 0 ở trên.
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

    pub fn same(&self, o: &Move) -> bool {
        (self.r1, self.c1, self.r2, self.c2) == (o.r1, o.c1, o.r2, o.c2)
            || (self.r1, self.c1, self.r2, self.c2) == (o.r2, o.c2, o.r1, o.c1)
    }
}

/// Chỉ số = hàng × 8 + cột.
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

    /// Vàng là 70, ô trống 255, như bàn trong gói tin.
    pub fn to_bytes(&self) -> [u8; SIZE * SIZE] {
        self.cells.map(|v| v as u8)
    }

    /// Giống `BoardHash.Crc32` bên C#.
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

pub trait Refill {
    fn next(&mut self) -> i16;
}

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

pub struct RandomRefill<'a> {
    pub rng: &'a mut Rng,
    /// Phần 0..1 kiếm mới là kiếm lửa ([`FIRE_SHARE_OF_SWORDS`] ở trận thường).
    pub fire: f64,
    pub drawn: Vec<i16>,
}

pub const FIRE_SHARE_OF_SWORDS: f64 = 0.1;

impl Refill for RandomRefill<'_> {
    fn next(&mut self) -> i16 {
        let mut v = piece::KINDS[self.rng.below(piece::KINDS.len())];
        if v == piece::SWORD && self.rng.next_f64() < self.fire {
            v = piece::FIRE_SWORD;
        }
        self.drawn.push(v);
        v
    }
}

/// `cleared` theo `piece::KINDS`, tính cả viên bị nổ. `extra_turns`: lượt thêm cộng qua mọi đợt ([`bonus_turns`]), như
/// `flags[1]` của game gốc.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Outcome {
    pub cleared: [u32; 7],
    pub waves: usize,
    pub extra_turns: u8,
    /// Viên phá theo hàng (từ trên xuống) rồi theo `piece::KINDS`, và theo cột: ô lúc viên bị phá.
    pub rows: [[u32; 7]; SIZE],
    pub cols: [u32; SIZE],
    /// Các ô có viên bị phá ở bất kỳ đợt nào, bit thấp là ô đầu.
    pub cells: u64,
    /// Số kiếm lửa nổ theo hàng.
    pub fires: [u32; SIZE],
}

impl Outcome {
    fn clear(&mut self, cell: usize, value: i16) {
        self.fires[cell / SIZE] += (value == piece::FIRE_SWORD) as u32;
        if let Some(k) = piece::kind_index(value) {
            self.cleared[k] += 1;
            self.rows[cell / SIZE][k] += 1;
            self.cols[cell % SIZE] += 1;
            self.cells |= 1 << cell;
        }
    }

    pub fn extra_turn(&self) -> bool {
        self.extra_turns > 0
    }

    pub fn count(&self, kind: i16) -> u32 {
        piece::kind_index(kind).map_or(0, |i| self.cleared[i])
    }

    pub fn total(&self) -> u32 {
        self.cleared.iter().sum()
    }
}

pub fn find_runs(b: &Board) -> ([bool; SIZE * SIZE], usize) {
    let mut hit = [false; SIZE * SIZE];
    let mut longest = 0;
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

/// Lượt thêm của một đợt: mỗi đoạn ≥ 4 một lượt, mỗi cặp đoạn đúng 3 chung một ô nằm ở đầu ít nhất một đoạn (chữ L, T)
/// một lượt; chữ thập chung ô giữa của cả hai đoạn thì không: docs/rules/battle.md#thêm-lượt
pub fn bonus_turns(b: &Board) -> u8 {
    let mut turns = 0usize;
    let mut owner = [[None::<(usize, bool)>; 2]; SIZE * SIZE];
    for (dir, vertical) in [false, true].into_iter().enumerate() {
        for line in 0..SIZE {
            let idx = |i: usize| {
                if vertical {
                    i * SIZE + line
                } else {
                    line * SIZE + i
                }
            };
            let mut i = 0;
            while i < SIZE {
                let v = b.cells[idx(i)];
                let mut end = i + 1;
                if v >= 0 {
                    while end < SIZE
                        && b.cells[idx(end)] >= 0
                        && piece::kind(b.cells[idx(end)]) == piece::kind(v)
                    {
                        end += 1;
                    }
                }
                let len = end - i;
                if v >= 0 && len >= MIN_RUN {
                    if len >= EXTRA_TURN_RUN {
                        turns += 1;
                    }
                    for k in i..end {
                        owner[idx(k)][dir] = Some((len, k == i || k == end - 1));
                    }
                }
                i = end;
            }
        }
    }
    for [h, v] in owner {
        if let (Some((MIN_RUN, h_end)), Some((MIN_RUN, v_end))) = (h, v) {
            if h_end || v_end {
                turns += 1;
            }
        }
    }
    turns.min(u8::MAX as usize) as u8
}

pub fn has_run(b: &Board) -> bool {
    find_runs(b).1 >= MIN_RUN
}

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

/// Từng cột trái → phải, trong cột từ ô trống dưới cùng lên trên.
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

pub fn settle(b: &mut Board, mut refill: Option<&mut dyn Refill>) -> Outcome {
    let mut o = Outcome::default();
    loop {
        let (mut hit, _) = find_runs(b);
        if !hit.iter().any(|&h| h) {
            break;
        }
        o.extra_turns = o.extra_turns.saturating_add(bonus_turns(b));
        blast(b, &mut hit);
        for (i, h) in hit.iter().enumerate() {
            if !h {
                continue;
            }
            o.clear(i, b.cells[i]);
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

/// Đợt phá không tính vào `waves` và không cho thêm lượt; các đợt sau đó thì có.
pub fn destroy(b: &mut Board, cells: &[usize], mut refill: Option<&mut dyn Refill>) -> Outcome {
    let mut hit = [false; SIZE * SIZE];
    for &i in cells {
        if i < hit.len() && b.cells[i] >= 0 {
            hit[i] = true;
        }
    }
    blast(b, &mut hit);
    let mut broken = Outcome::default();
    for (i, h) in hit.iter().enumerate() {
        if *h {
            broken.clear(i, b.cells[i]);
            b.cells[i] = piece::EMPTY;
        }
    }
    gravity(b);
    if let Some(r) = refill.as_deref_mut() {
        fill(b, r);
    }
    let o = settle(b, refill);
    for (sum, n) in broken.cleared.iter_mut().zip(o.cleared) {
        *sum += n;
    }
    for (sum, n) in broken
        .rows
        .iter_mut()
        .flatten()
        .zip(o.rows.iter().flatten())
    {
        *sum += n;
    }
    for (sum, n) in broken.cols.iter_mut().zip(o.cols) {
        *sum += n;
    }
    for (sum, n) in broken.fires.iter_mut().zip(o.fires) {
        *sum += n;
    }
    broken.cells |= o.cells;
    (broken.waves, broken.extra_turns) = (o.waves, o.extra_turns);
    broken
}

/// Hàng trên xuống, trong hàng trái sang, thử ô dưới trước ô bên phải.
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

pub fn new_board(rng: &mut Rng) -> Board {
    loop {
        let mut refill = RandomRefill {
            rng,
            fire: FIRE_SHARE_OF_SWORDS,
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

#[derive(Debug, Clone, Default, PartialEq, serde::Deserialize, serde::Serialize)]
#[serde(deny_unknown_fields)]
pub struct AiWeights {
    /// Theo `piece::KINDS`.
    #[serde(default)]
    pub piece: [f64; 7],
    #[serde(default)]
    pub cascade: f64,
    #[serde(default)]
    pub extra_turn: f64,
    #[serde(default)]
    pub first_found: f64,
}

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
            if o.extra_turn() {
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
mod tests;
