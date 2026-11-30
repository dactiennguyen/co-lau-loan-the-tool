//! Kiểm tra di chuyển. Server giữ vị trí nhân vật; client tự chạy vật lý (games/…/PlatformBody.cs, như game gốc) rồi
//! gửi vị trí mới kèm trạng thái (gói Move), server chỉ nhận khi hợp lệ. Không hợp lệ thì server giữ vị trí cũ và gửi
//! lại cho client (gói Position).
//!
//! Luật đọc trong code game gốc (docs/app/events/06-map-mobs.md#đi-lại), toạ độ là chỗ chân, đơn vị server (ô 32):
//! - Đi ngang không có tường: chỉ có biên bản đồ.
//! - Nền đất (bit 0x10 của loại ô, lớp 2 của lưới) chỉ chặn khi đang rơi: rơi không được xuyên qua mép trên ô đất.
//!   Nhảy từ dưới lên xuyên nền được.
//! - Đầu chỉ đi lên được ô có bit 0x08; ô không có bit đó là trần.
//! - Đứng, chạy, chạm đất thì chân ở mặt đứng (mép trên ô đất hay mặt dốc 0x41, 0x42) hoặc ở đáy bản đồ.
//! - Leo thang (bit 0x20) thì thân ở ô thang.
//! - Nhảy cao tối đa 16 + 15 + … + 1 = 136 đơn vị server trên chỗ đứng gần nhất (lực nhảy 16, trọng lực 1 mỗi tick).
//!
//! Tốc độ tính riêng hai trục, thời gian từ lần Move trước giới hạn ở `MAX_STEP`: đứng yên 10 giây rồi gửi một bước xa
//! vẫn bị từ chối, client phải gửi vị trí ít nhất mỗi `MAX_STEP` khi đang đi.
//! Bản đồ không có lưới (hoặc lưới khác cỡ với `world.toml`) thì chỉ kiểm biên và tốc độ.

use std::time::Duration;

use crate::layout::{MapLayout, TILE};

/// Tốc độ chạy tối đa, đơn vị server mỗi giây: game gốc chạy d(9) = 13 đơn vị client mỗi tick 40 ms (chỉ số di chuyển
/// từ 20), tức 13 / 1,5 / 0,04 ≈ 217. [Đo code: sqlp.c(sqcc), com.mh.sqes]
pub const WALK_SPEED: u32 = 217;
/// Tốc độ dọc tối đa: rơi nhanh nhất 16 đơn vị server mỗi tick (lực nhảy), tức 400 mỗi giây. Leo thang chậm hơn.
pub const VERTICAL_SPEED: u32 = 400;
/// Nhảy cao nhất trên chỗ đứng gần nhất, đơn vị server.
pub const JUMP_HEIGHT: u32 = 136;
/// Thời gian lớn nhất tính cho một lần Move.
pub const MAX_STEP: Duration = Duration::from_secs(1);
/// Ở trạng thái nhảy lên lâu nhất: lực nhảy 16 giảm 1 mỗi tick 40 ms là 16 tick (0,64 s), cộng trễ mạng. Hết giờ mà
/// vẫn ghi nhảy là lơ lửng.
pub const JUMP_TIME: Duration = Duration::from_millis(1200);
/// Cho phép lệch thêm (trễ mạng, làm tròn), đơn vị server.
pub const SLACK: u32 = 32;
/// Chân cách mặt đứng bao nhiêu vẫn tính là đứng trên đó (client làm tròn từ đơn vị client ×2/3).
const FEET: i32 = 6;
/// Nửa bề ngang hitbox 25 đơn vị client, đơn vị server (đứng ở mép ô vẫn tính).
const HALF: i32 = 8;
/// Cao hitbox 48 đơn vị client, đơn vị server.
const BODY: i32 = 32;

/// Trạng thái di chuyển, như trường state của `c2s/1169`, `s2c/1262` và `sqlp.j` của game gốc.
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

    /// Đứng trên mặt đất (đứng, chạy, chạm đất).
    pub fn grounded(s: u8) -> bool {
        matches!(s, STAND | RUN | LAND)
    }

    /// Đang ở thang (bám, leo, rời thang).
    pub fn ladder(s: u8) -> bool {
        matches!(s, LADDER | LEAVE_LADDER | GRAB_LADDER)
    }
}

/// Bit loại ô (com.mh.sqt của game gốc).
const GROUND: u8 = 0x10;
const LADDER: u8 = 0x20;
const SLOPE_UP: u8 = 0x41;
const SLOPE_DOWN: u8 = 0x42;
const PASSABLE: u8 = 0x08;

/// Một vị trí: chân `(x, y)` và trạng thái.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Spot {
    pub x: u16,
    pub y: u16,
    pub state: u8,
}

/// Quãng còn được đi theo mỗi trục (thùng token): đầy dần theo tốc độ × thời gian, tối đa một giây đi cộng `SLACK`;
/// mỗi bước nhận được thì trừ đi. Gói đến dồn sau lúc mạng chậm (cách nhau gần 0 ms) vẫn được, vì phần thời gian chờ
/// đã đổ vào thùng; đứng yên lâu rồi nhảy xa vẫn bị chặn vì thùng có đáy.
#[derive(Debug, Clone, Copy, PartialEq)]
pub struct Budget {
    x: f64,
    y: f64,
}

impl Default for Budget {
    /// Vừa tới (vào game, qua cổng): chỉ phần lệch `SLACK`.
    fn default() -> Self {
        Self {
            x: SLACK as f64,
            y: SLACK as f64,
        }
    }
}

impl Budget {
    /// Đổ thêm phần `elapsed` (tốc độ ngang `speed`; dọc tối đa với `VERTICAL_SPEED`), không quá đáy thùng.
    pub fn fill(&mut self, elapsed: Duration, speed: u32) {
        let secs = elapsed.min(MAX_STEP).as_secs_f64();
        let fill = |have: f64, v: u32| {
            let cap = v as f64 * MAX_STEP.as_secs_f64() + SLACK as f64;
            (have + v as f64 * secs).min(cap)
        };
        self.x = fill(self.x, speed);
        self.y = fill(self.y, speed.max(VERTICAL_SPEED));
    }

    /// Đi từ `from` tới `to` được không; được thì trừ quãng đã đi.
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

    /// `fill` rồi `spend`.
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

/// Kiểm tra theo lưới: `ground_y` là chân lúc đứng (hay ở thang) gần nhất. `Err` là lý do (để ghi log).
pub fn check(layout: &MapLayout, from: Spot, ground_y: u16, to: Spot) -> Result<(), &'static str> {
    let (x, y) = (to.x as i32, to.y as i32);
    if state::grounded(to.state) && !on_ground(layout, x, y) {
        return Err("đứng trên không");
    }
    if matches!(to.state, state::LADDER | state::GRAB_LADDER) && !near_ladder(layout, x, y, 0) {
        return Err("leo thang ở chỗ không có thang");
    }
    if to.state == state::LEAVE_LADDER && !near_ladder(layout, x, y, TILE as i32) {
        return Err("rời thang ở chỗ không có thang");
    }
    let airborne = matches!(to.state, state::JUMP | state::FALL);
    // Cao quá lực nhảy so với chỗ đứng gần nhất server thấy, và cũng không có mặt đứng hay thang nào ngay dưới trong
    // tầm nhảy (chạm đất một tick rồi nhảy tiếp giữa hai gói: server không thấy lúc đứng trên bục).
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
        // Rơi xuyên nền: mép trên một hàng ô đất phẳng nằm hẳn giữa chân cũ và chân mới, ở cả cột cũ lẫn cột mới (client
        // chỉ đứng lại khi mép hitbox ở trên ô đất lúc chân vừa qua mép ô; rơi chéo qua góc bục thì không). Dốc không xét.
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
        // Đầu vào ô không đi qua được (trần), dù gói ghi nhảy hay rơi.
        let head = y - BODY + FEET;
        if head >= 0 && !has(layout, row(head), col(x), PASSABLE) {
            return Err("nhảy xuyên trần");
        }
    }
    Ok(())
}

/// Có mặt đứng (hay ô thang) dưới chân trong tầm nhảy, ở giữa hay hai mép hitbox.
fn support_below(layout: &MapLayout, x: i32, y: i32) -> bool {
    let reach = (JUMP_HEIGHT + SLACK) as i32;
    [x - HALF, x, x + HALF].into_iter().any(|cx| {
        (row(y)..=row(y + reach)).any(|r| {
            surface(layout, r, cx).is_some_and(|s| s >= y - FEET && s <= y + reach)
                || has(layout, r, col(cx), LADDER)
        })
    })
}

/// Chân đang ở mặt đứng (để server cập nhật chỗ đứng gần nhất cả khi gói ghi trạng thái khác, như vừa chạm đất).
pub fn standing(layout: &MapLayout, x: u16, y: u16) -> bool {
    on_ground(layout, x as i32, y as i32)
}

/// Chân rơi từ `(x, y)` xuống mặt đứng đầu tiên (hay đáy bản đồ), như client đặt nhân vật lúc vào bản đồ. Đáy bản đồ
/// trả `cao − 1` (toạ độ hợp lệ là `0..cao`; client đứng ở đúng `cao`, server đổi thành `cao − 1`).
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

/// Loại ô; ngoài bản đồ là không khí (chỉ có bit đi qua được).
fn kind(layout: &MapLayout, r: i32, c: i32) -> u8 {
    if r < 0 || c < 0 || r >= layout.rows as i32 || c >= layout.cols as i32 {
        return PASSABLE;
    }
    layout.types[r as usize * layout.cols as usize + c as usize]
}

fn has(layout: &MapLayout, r: i32, c: i32, bits: u8) -> bool {
    kind(layout, r, c) & bits == bits
}

/// Mặt đứng trong ô (r, cột của x) ở cột x, nếu có: dốc lên bên phải, dốc xuống bên phải, mép trên ô đất.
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

/// Mọi mặt đứng ở cột x, từ trên xuống.
fn surfaces(layout: &MapLayout, x: i32) -> Vec<i32> {
    (0..layout.rows as i32)
        .filter_map(|r| surface(layout, r, x))
        .collect()
}

/// Chân ở mặt đứng dưới hitbox (giữa hay hai mép), hoặc ở đáy bản đồ.
fn on_ground(layout: &MapLayout, x: i32, y: i32) -> bool {
    let (_, height) = layout.size();
    if y >= height as i32 - FEET {
        return true;
    }
    [x - HALF, x, x + HALF].into_iter().any(|cx| {
        (row(y - FEET - 1)..=row(y + FEET))
            .filter_map(|r| surface(layout, r, cx))
            .any(|s| (s - y).abs() <= FEET)
    })
}

/// Có ô thang ở cột x, quanh thân (từ đỉnh đầu tới dưới chân `extra`).
fn near_ladder(layout: &MapLayout, x: i32, y: i32, extra: i32) -> bool {
    (row(y - BODY - extra)..=row(y + FEET + extra)).any(|r| has(layout, r, col(x), LADDER))
}

#[cfg(test)]
mod tests {
    use super::*;

    const MS: fn(u64) -> Duration = Duration::from_millis;

    fn step(b: &mut Budget, from: (u16, u16), to: (u16, u16), ms: u64) -> bool {
        b.step(from, to, MS(ms), WALK_SPEED)
    }

    #[test]
    fn running_at_speed_is_fine() {
        // 0,5 s: 108,5 đơn vị + 32 lệch theo chiều ngang.
        assert!(step(&mut Budget::default(), (200, 400), (340, 400), 500));
        assert!(!step(&mut Budget::default(), (200, 400), (341, 400), 500));
        // Đứng yên luôn được, kể cả gửi liên tục.
        assert!(step(&mut Budget::default(), (200, 400), (200, 400), 0));
        // Rơi nhanh hơn chạy: 0,5 s rơi 200 + 32.
        assert!(step(&mut Budget::default(), (200, 400), (200, 632), 500));
        assert!(!step(&mut Budget::default(), (200, 400), (200, 633), 500));
    }

    #[test]
    fn standing_still_does_not_bank_distance() {
        // 10 giây đứng yên chỉ tính như 1 giây.
        assert!(!step(
            &mut Budget::default(),
            (200, 400),
            (1400, 400),
            10_000
        ));
        assert!(step(&mut Budget::default(), (200, 400), (449, 400), 10_000));
    }

    /// Mạng chậm 400 ms rồi bốn gói (cách nhau 100 ms lúc gửi) tới cùng lúc: vẫn nhận cả bốn.
    #[test]
    fn bunched_packets_after_a_stall_are_fine() {
        let mut b = Budget::default();
        assert!(step(&mut b, (200, 400), (200, 400), 100));
        assert!(step(&mut b, (200, 400), (221, 440), 400));
        assert!(step(&mut b, (221, 440), (242, 480), 0));
        assert!(step(&mut b, (242, 480), (263, 520), 0));
        assert!(step(&mut b, (263, 520), (284, 560), 0));
        // Thùng đã cạn phần dồn: đi tiếp ngay thì không.
        assert!(!step(&mut b, (284, 560), (350, 560), 0));
    }

    /// Lưới 6 cột × 6 hàng: nền ở hàng 4 (y 128) cột 0–3, sàn mỏng ở hàng 2 (y 64) cột 4–5, thang ở cột 3 hàng 1–3,
    /// trần ở hàng 1 cột 0–1, dốc lên ở hàng 4 cột 4.
    fn grid() -> MapLayout {
        let (rows, cols) = (6u16, 6u16);
        let mut types = vec![15u8; rows as usize * cols as usize];
        let mut set = |r: usize, c: usize, v: u8| types[r * cols as usize + c] = v;
        for c in 0..4 {
            set(4, c, 27);
        }
        for c in 4..6 {
            set(2, c, 27);
        }
        for r in 1..4 {
            set(r, 3, 47);
        }
        set(1, 0, 0x10);
        set(1, 1, 0x10);
        set(4, 4, 89);
        MapLayout {
            tileset: 1,
            far: 0,
            near: 0,
            rows,
            cols,
            tiles: vec![0; types.len()],
            extra: vec![0; types.len()],
            types,
        }
    }

    fn at(x: u16, y: u16, state: u8) -> Spot {
        Spot { x, y, state }
    }

    #[test]
    fn standing_needs_ground_under_the_feet() {
        let g = grid();
        assert_eq!(check(&g, at(40, 128, 0), 128, at(60, 128, 1)), Ok(()));
        assert_eq!(
            check(&g, at(40, 128, 0), 128, at(60, 125, 0)),
            Ok(()),
            "lệch làm tròn"
        );
        assert!(
            check(&g, at(40, 128, 0), 128, at(60, 100, 0)).is_err(),
            "đứng trên không"
        );
        // Sàn mỏng ở hàng 2, cột 4–5; đáy bản đồ cũng đứng được.
        assert_eq!(check(&g, at(170, 64, 0), 64, at(180, 64, 0)), Ok(()));
        assert_eq!(check(&g, at(170, 192, 6), 64, at(170, 192, 7)), Ok(()));
        // Dốc lên bên phải ở hàng 4 cột 4 (x 128…160): mặt ở 160 − (x − 128).
        assert_eq!(check(&g, at(130, 158, 1), 158, at(140, 148, 1)), Ok(()));
    }

    #[test]
    fn falling_does_not_pass_through_ground() {
        let g = grid();
        // Rơi từ sàn mỏng (y 64) xuống: ở cột 1 chân rơi tới nền hàng 4 (y 128), đi tiếp xuống là xuyên nền.
        assert_eq!(check(&g, at(40, 70, 6), 64, at(40, 128, 7)), Ok(()));
        assert_eq!(
            check(&g, at(40, 120, 6), 64, at(40, 160, 6)),
            Err("rơi xuyên nền")
        );
        // Leo thang xuống thì được đi qua.
        assert_eq!(check(&g, at(104, 100, 2), 100, at(104, 120, 2)), Ok(()));
    }

    #[test]
    fn jumps_are_limited_by_strength_and_ceilings() {
        let g = grid();
        // Nhảy từ nền (y 128) ở cột 2 (x 80): lên 120 được, quá 136 + 32 thì không.
        assert_eq!(check(&g, at(80, 128, 0), 128, at(80, 60, 5)), Ok(()));
        assert_eq!(check(&g, at(80, 30, 5), 128, at(80, 20, 6)), Ok(()));
        // Cao quá lực nhảy và không có gì bên dưới trong tầm (cột 5 dưới sàn mỏng).
        let high = check(&g, at(170, 150, 5), 300, at(170, 100, 5));
        assert_eq!(high, Err("nhảy cao quá lực nhảy"));
        // Cột 0 có trần ở hàng 1 (y 32…64): đầu (chân − 32) vào hàng 1 thì không được.
        assert_eq!(check(&g, at(16, 128, 5), 128, at(16, 100, 5)), Ok(()));
        assert!(
            check(&g, at(16, 60, 6), 128, at(16, 70, 6)).is_ok(),
            "đi xuống không xét trần"
        );
        assert_eq!(
            check(&g, at(16, 100, 5), 128, at(16, 60, 5)),
            Err("nhảy xuyên trần")
        );
    }

    #[test]
    fn ladders_only_where_there_is_a_ladder() {
        let g = grid();
        assert_eq!(check(&g, at(104, 128, 0), 128, at(104, 110, 8)), Ok(()));
        assert_eq!(check(&g, at(104, 110, 8), 110, at(104, 80, 2)), Ok(()));
        assert!(check(&g, at(40, 128, 0), 128, at(40, 110, 8)).is_err());
    }

    #[test]
    fn entering_a_map_drops_to_the_first_ground() {
        let g = grid();
        assert_eq!(
            drop_to_ground(&g, 40, 10),
            32,
            "trần cột 0–1 ở hàng 1 có bit 0x10"
        );
        assert_eq!(drop_to_ground(&g, 80, 10), 128);
        assert_eq!(drop_to_ground(&g, 170, 10), 64);
        assert_eq!(
            drop_to_ground(&g, 170, 100),
            191,
            "dưới sàn mỏng không có gì: đáy bản đồ (cao − 1)"
        );
        assert_eq!(drop_to_ground(&g, 80, 128), 128, "đang đứng thì giữ nguyên");
    }

    /// Chạm sàn mỏng (y 64) một tick rồi nhảy tiếp giữa hai gói: server chỉ thấy chỗ đứng cũ (nền y 128), nhưng ngay dưới
    /// chân có mặt đứng trong tầm nhảy nên vẫn nhận.
    #[test]
    fn a_second_jump_from_a_platform_is_fine() {
        let g = grid();
        assert_eq!(check(&g, at(170, 50, 6), 200, at(170, 0, 5)), Ok(()));
        assert_eq!(
            check(&g, at(80, 128, 5), 400, at(80, 20, 5)),
            Ok(()),
            "nền y 128 cách 108: trong tầm"
        );
        // Dưới sàn mỏng (cột 5, y 100) không có gì trong tầm, chỗ đứng gần nhất ở y 300: nhảy cao quá.
        assert_eq!(
            check(&g, at(170, 100, 6), 300, at(170, 100, 5)),
            Err("nhảy cao quá lực nhảy")
        );
    }

    /// Rơi chéo vào góc sàn mỏng (cột 4–5, hàng 2) từ cột 3 không có sàn: client không đứng lại, server không chặn.
    /// Rơi thẳng qua giữa sàn thì chặn.
    #[test]
    fn falling_past_a_platform_corner_is_fine() {
        let g = grid();
        assert_eq!(check(&g, at(126, 50, 6), 128, at(132, 80, 6)), Ok(()));
        assert_eq!(
            check(&g, at(170, 50, 6), 128, at(172, 80, 6)),
            Err("rơi xuyên nền")
        );
    }

    /// Ghi trạng thái rơi mà đi lên, hay rơi lên xuyên trần: không được.
    #[test]
    fn falling_states_cannot_go_up() {
        let g = grid();
        assert_eq!(
            check(&g, at(80, 100, 6), 128, at(80, 80, 6)),
            Err("đang rơi mà đi lên")
        );
        assert_eq!(
            check(&g, at(16, 100, 5), 128, at(16, 60, 6)),
            Err("nhảy xuyên trần")
        );
    }

    /// Các trường hợp đo trên lưới thật của M1 (nền hàng 21 y 672; cột 38 nền hàng 22 y 704; bục cột 43–44 hàng 19 y 608).
    #[test]
    fn real_cases_on_m1() {
        let all = crate::layout::Layouts::builtin();
        let m1 = all.get(1).unwrap();
        // Cột 39 không có gì dưới hàng 21: rơi tới đáy, đứng ở cao − 1.
        assert_eq!(drop_to_ground(m1, 1260, 690), 735);
        assert_eq!(check(m1, at(1255, 700, 6), 704, at(1260, 735, 7)), Ok(()));
        // Nhảy lần hai từ bục y 608 mà server chỉ thấy nền y 672.
        assert_eq!(check(m1, at(1390, 560, 6), 672, at(1390, 488, 5)), Ok(()));
        // Rơi chéo qua góc bục (từ cột 42 không có bục vào cột 43).
        assert_eq!(check(m1, at(1354, 590, 6), 672, at(1380, 638, 6)), Ok(()));
        // Rơi thẳng qua giữa bục thì không.
        assert_eq!(
            check(m1, at(1390, 590, 6), 672, at(1392, 638, 6)),
            Err("rơi xuyên nền")
        );
    }
}
