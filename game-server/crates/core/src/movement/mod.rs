//! Kiểm tra di chuyển; toạ độ là chỗ chân, đơn vị server (= client / 1,5; ô 32). Luật: docs/rules/movement.md#kiểm-tra-di-chuyển
//! Bản đồ không có lưới (hoặc lưới khác cỡ với `world.toml`) thì chỉ kiểm biên và tốc độ.

use std::time::Duration;

use crate::layout::{MapLayout, TILE};

pub mod pace;

/// Đơn vị server mỗi giây.
pub const WALK_SPEED: u32 = 217;
/// Đơn vị server mỗi giây.
pub const VERTICAL_SPEED: u32 = 400;
/// Trên chỗ đứng gần nhất, đơn vị server.
pub const JUMP_HEIGHT: u32 = 136;
/// Client đang đi phải gửi vị trí ít nhất mỗi `MAX_STEP`.
pub const MAX_STEP: Duration = Duration::from_secs(1);
/// 0,64 s của game gốc cộng trễ mạng; quá thì là lơ lửng.
pub const JUMP_TIME: Duration = Duration::from_millis(1200);
/// Trễ mạng, làm tròn; đơn vị server.
pub const SLACK: u32 = 32;
/// Client làm tròn từ đơn vị client ×2/3.
const FEET: i32 = 6;
/// 25 đơn vị client, đổi ra đơn vị server.
const HALF: i32 = 8;
/// 48 đơn vị client, đổi ra đơn vị server.
const BODY: i32 = 32;
/// Client (như game gốc) xét đất rồi mới bước: tick đầu ra khỏi mép bục vẫn là chạy (thả phím ngay đó thì là đứng) ở
/// chỗ cách mép tối đa một bước chạy 13 đơn vị client cộng phần chân thụt vào 12,5 − 7 = 5,5; tick sau mới rơi.
/// (13 + 5,5) / 1,5 ≈ 12,3, làm tròn lên.
const EDGE: i32 = 13;

/// Như trường state của `c2s/1169`, `s2c/1262` và `sqlp.j` của game gốc.
pub mod state {
    pub const STAND: u8 = 0;
    pub const RUN: u8 = 1;
    pub const LADDER: u8 = 2;
    pub const LEAVE_LADDER: u8 = 3;
    pub const JUMP: u8 = 5;
    pub const FALL: u8 = 6;
    pub const LAND: u8 = 7;
    pub const GRAB_LADDER: u8 = 8;

    pub fn valid(s: u8) -> bool {
        matches!(s, 0..=3 | 5..=8)
    }

    pub fn grounded(s: u8) -> bool {
        matches!(s, STAND | RUN | LAND)
    }

    pub fn ladder(s: u8) -> bool {
        matches!(s, LADDER | LEAVE_LADDER | GRAB_LADDER)
    }
}

const GROUND: u8 = 0x10;
const LADDER: u8 = 0x20;
const SLOPE_UP: u8 = 0x41;
const SLOPE_DOWN: u8 = 0x42;
const PASSABLE: u8 = 0x08;

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Spot {
    pub x: u16,
    pub y: u16,
    pub state: u8,
}

/// Thùng token tối đa một giây đi cộng `SLACK`: gói dồn sau lúc mạng chậm vẫn được, đứng yên lâu rồi nhảy xa vẫn bị chặn.
#[derive(Debug, Clone, Copy, PartialEq)]
pub struct Budget {
    x: f64,
    y: f64,
}

impl Default for Budget {
    fn default() -> Self {
        Self {
            x: SLACK as f64,
            y: SLACK as f64,
        }
    }
}

impl Budget {
    pub fn fill(&mut self, elapsed: Duration, speed: u32) {
        let secs = elapsed.min(MAX_STEP).as_secs_f64();
        let fill = |have: f64, v: u32| {
            let cap = v as f64 * MAX_STEP.as_secs_f64() + SLACK as f64;
            (have + v as f64 * secs).min(cap)
        };
        self.x = fill(self.x, speed);
        self.y = fill(self.y, speed.max(VERTICAL_SPEED));
    }

    pub fn spend(&mut self, from: (u16, u16), to: (u16, u16)) -> bool {
        let dx = (from.0 as f64 - to.0 as f64).abs();
        let dy = (from.1 as f64 - to.1 as f64).abs();
        if dx > self.x || dy > self.y {
            return false;
        }
        self.x -= dx;
        self.y -= dy;
        true
    }

    pub fn step(
        &mut self,
        from: (u16, u16),
        to: (u16, u16),
        elapsed: Duration,
        speed: u32,
    ) -> bool {
        self.fill(elapsed, speed);
        self.spend(from, to)
    }
}

/// Vì sao server từ chối một bước đi (đếm cho luật cảnh báo `move_reject`, docs/rules/admin.md#cảnh-báo-bất-thường).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Reject {
    /// Ra ngoài bản đồ.
    Outside,
    /// Ở trạng thái nhảy lên quá `JUMP_TIME`.
    JumpTime,
    /// Sai luật đi của `check` (đứng trên không, xuyên nền, nhảy quá cao…).
    Physics,
    /// Đi xa hơn thùng quãng đi (`Budget`).
    Speed,
}

/// Số bước bị từ chối chưa ghi vào Nhật ký nhân vật (`JournalKind::MoveReject`).
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct Rejects {
    pub outside: u32,
    pub jump: u32,
    pub physics: u32,
    pub speed: u32,
    /// Trong số bị từ chối, chừng này bước là do mạng lag (`pace::LagRun`).
    pub lag: u32,
    /// Số đoạn Ping cho thấy đồng hồ của client chạy nhanh (`pace::ClockMeter`).
    pub clock: u32,
    /// Đoạn nhanh nhất, phần trăm giờ thật (200 là gấp đôi).
    pub clock_percent: u32,
    /// Bản đồ của lần bị chặn cuối.
    pub map: u16,
}

impl Rejects {
    /// Đủ chừng này lần thì ghi một dòng Nhật ký (còn lại ghi lúc rời game).
    pub const FLUSH: u32 = 20;

    pub fn total(&self) -> u32 {
        self.outside + self.jump + self.physics + self.speed
    }

    /// Đếm một lần; `true` khi đã đủ `FLUSH` (gọi `take` rồi ghi).
    pub fn add(&mut self, r: Reject, lag: bool, map: u16) -> bool {
        let n = match r {
            Reject::Outside => &mut self.outside,
            Reject::JumpTime => &mut self.jump,
            Reject::Physics => &mut self.physics,
            Reject::Speed => &mut self.speed,
        };
        *n = n.saturating_add(1);
        self.lag += lag as u32;
        self.map = map;
        self.total() >= Self::FLUSH
    }

    /// Đếm một đoạn đồng hồ chạy nhanh `rate` lần giờ thật.
    pub fn add_clock(&mut self, rate: f64, map: u16) {
        self.clock += 1;
        self.clock_percent = self.clock_percent.max((rate * 100.0).round() as u32);
        self.map = map;
    }

    /// Lấy số đã đếm và đặt lại; `None` khi chưa có lần nào.
    pub fn take(&mut self) -> Option<Self> {
        (self.total() > 0 || self.clock > 0).then(|| std::mem::take(self))
    }
}

/// `ground_y` là chân lúc đứng (hay ở thang) gần nhất. `Err` là lý do (để ghi log).
pub fn check(layout: &MapLayout, from: Spot, ground_y: u16, to: Spot) -> Result<(), &'static str> {
    let (x, y) = (to.x as i32, to.y as i32);
    if state::grounded(to.state) && !near_ground(layout, x, y, EDGE) {
        return Err("đứng trên không");
    }
    if matches!(to.state, state::LADDER | state::GRAB_LADDER) && !near_ladder(layout, x, y, 0) {
        return Err("leo thang ở chỗ không có thang");
    }
    if to.state == state::LEAVE_LADDER && !near_ladder(layout, x, y, TILE as i32) {
        return Err("rời thang ở chỗ không có thang");
    }
    let airborne = matches!(to.state, state::JUMP | state::FALL);
    // Chạm đất một tick rồi nhảy tiếp giữa hai gói thì server không thấy lúc đứng: xét cả mặt đứng, thang ngay dưới.
    if airborne
        && y + ((JUMP_HEIGHT + SLACK) as i32) < ground_y as i32
        && !support_below(layout, x, y)
    {
        return Err("nhảy cao quá lực nhảy");
    }
    if from.state == state::FALL && to.state == state::FALL && y + FEET < from.y as i32 {
        return Err("đang rơi mà đi lên");
    }
    let climbing = state::ladder(from.state) || state::ladder(to.state);
    if to.y > from.y && !climbing {
        // Chỉ chặn khi hàng ô đất phẳng có ở cả cột cũ lẫn cột mới: rơi chéo qua góc bục thì client không đứng lại.
        let (top, bottom) = (from.y as i32 + FEET, y - FEET);
        let flat = |r: i32, c: i32| {
            let k = kind(layout, r, c);
            k & GROUND != 0 && k & SLOPE_UP != SLOPE_UP && k & SLOPE_DOWN != SLOPE_DOWN
        };
        let (c0, c1) = (col(from.x as i32), col(x));
        let t = TILE as i32;
        if top < bottom
            && (row(top) + 1..=row(bottom))
                .any(|r| r * t > top && r * t < bottom && flat(r, c0) && flat(r, c1))
        {
            return Err("rơi xuyên nền");
        }
    }
    if to.y < from.y && (airborne || to.state == state::LAND) {
        let head = y - BODY + FEET;
        if head >= 0 && !has(layout, row(head), col(x), PASSABLE) {
            return Err("nhảy xuyên trần");
        }
    }
    Ok(())
}

/// Như `check` khi đang mặc cánh (món loại 4): client bay ở trạng thái đứng (0) và chạy (1), đứng yên giữa trời được, bay
/// xuống qua ô thang, không xét trần (docs/rules/movement.md#bay-bằng-cánh). Hai trạng thái đó chỉ còn biên và tốc độ;
/// nhảy, rơi, chạm đất, thang vẫn như `check` vì cánh không đổi Nhảy, Rơi.
pub fn check_winged(
    layout: &MapLayout,
    from: Spot,
    ground_y: u16,
    to: Spot,
) -> Result<(), &'static str> {
    if matches!(to.state, state::STAND | state::RUN) {
        return Ok(());
    }
    check(layout, from, ground_y, to)
}

fn support_below(layout: &MapLayout, x: i32, y: i32) -> bool {
    let reach = (JUMP_HEIGHT + SLACK) as i32;
    [x - HALF, x, x + HALF].into_iter().any(|cx| {
        (row(y)..=row(y + reach)).any(|r| {
            surface(layout, r, cx).is_some_and(|s| s >= y - FEET && s <= y + reach)
                || has(layout, r, col(cx), LADDER)
        })
    })
}

/// Để cập nhật chỗ đứng gần nhất cả khi gói ghi trạng thái khác (như vừa chạm đất).
pub fn standing(layout: &MapLayout, x: u16, y: u16) -> bool {
    on_ground(layout, x as i32, y as i32)
}

/// Game gốc (bắt gói từ 21/11) gửi y = 5 lúc đăng nhập, giữ x: góc trên-trái khung 25 × 48 ở mép trên bản đồ, client đứng
/// (trạng thái 0) ở đó rồi rơi xuống mặt đứng đầu tiên của cột. Đây là chỗ chân tương ứng, đơn vị server.
/// docs/rules/movement.md#đáy-bản-đồ-vào-bản-đồ
pub const ENTER_FEET_Y: u16 = 5 + BODY as u16;

/// Đáy bản đồ trả `cao − 1`: client đứng ở đúng `cao`, toạ độ hợp lệ là `0..cao`.
pub fn drop_to_ground(layout: &MapLayout, x: u16, y: u16) -> u16 {
    let (_, height) = layout.size();
    surfaces(layout, x as i32)
        .into_iter()
        .filter(|&s| s >= y as i32 - FEET)
        .min()
        .map_or(height, |s| s as u32)
        .min(height - 1) as u16
}

fn row(v: i32) -> i32 {
    v.div_euclid(TILE as i32)
}

fn col(v: i32) -> i32 {
    v.div_euclid(TILE as i32)
}

fn kind(layout: &MapLayout, r: i32, c: i32) -> u8 {
    if r < 0 || c < 0 || r >= layout.rows as i32 || c >= layout.cols as i32 {
        return PASSABLE;
    }
    layout.types[r as usize * layout.cols as usize + c as usize]
}

fn has(layout: &MapLayout, r: i32, c: i32, bits: u8) -> bool {
    kind(layout, r, c) & bits == bits
}

fn surface(layout: &MapLayout, r: i32, x: i32) -> Option<i32> {
    let t = TILE as i32;
    let (c, inside) = (col(x), x.rem_euclid(t));
    let k = kind(layout, r, c);
    if k & SLOPE_UP == SLOPE_UP {
        Some((r + 1) * t - inside)
    } else if k & SLOPE_DOWN == SLOPE_DOWN {
        Some(r * t + inside)
    } else if k & GROUND != 0 {
        Some(r * t)
    } else {
        None
    }
}

fn surfaces(layout: &MapLayout, x: i32) -> Vec<i32> {
    (0..layout.rows as i32)
        .filter_map(|r| surface(layout, r, x))
        .collect()
}

fn on_ground(layout: &MapLayout, x: i32, y: i32) -> bool {
    near_ground(layout, x, y, HALF)
}

/// Mặt đứng dưới `x − reach ..= x + reach`; `reach` nhỏ hơn bề ngang ô nên ba điểm là đủ.
fn near_ground(layout: &MapLayout, x: i32, y: i32, reach: i32) -> bool {
    let (_, height) = layout.size();
    if y >= height as i32 - FEET {
        return true;
    }
    [x - reach, x, x + reach].into_iter().any(|cx| {
        (row(y - FEET - 1)..=row(y + FEET))
            .filter_map(|r| surface(layout, r, cx))
            .any(|s| (s - y).abs() <= FEET)
    })
}

fn near_ladder(layout: &MapLayout, x: i32, y: i32, extra: i32) -> bool {
    (row(y - BODY - extra)..=row(y + FEET + extra)).any(|r| has(layout, r, col(x), LADDER))
}

#[cfg(test)]
mod tests;
