//! Giờ tự động đánh quái (cửa sổ Tự động, thanh trên HUD): server giữ số giờ của mỗi nhân vật, giờ chỉ trôi khi đang
//! chạy. Luật: docs/rules/auto.md
//!
//! Giờ đã dùng chỉ ghi vào `Player` khi chốt (`charge`): lúc dừng, tạm dừng, rời game, qua 0:00, hết giờ. Trong lúc chạy,
//! số còn lại tính từ lúc bắt đầu (`status`), nên không cần ghi database mỗi giây.

mod config;

pub use config::*;

use crate::data::Catalog;
use crate::model::{AutoTime, Player};
use crate::welfare::{day_of, next_reset};

/// Cấp mở tự động mặc định (`sqg.g`, gói bắt được ở `captures/bh2-2026-11-21`).
pub const LEVEL: u16 = 10;

/// Loại của gói Auto, như byte đầu của `c2s/1276`: mở cửa sổ, bắt đầu, dừng.
pub const OPEN: u8 = 0;
pub const START: u8 = 1;
pub const STOP: u8 = 2;
/// AutoStatus server tự gửi (hết giờ, qua 0:00, rời bản đồ, dùng Bùa), như `a = 100` của `s2c/1276`.
pub const PUSH: u8 = 100;

/// Lý do dừng, byte hai của gói dừng: người chơi bấm Dừng hay tạm dừng; dừng có lời báo (rời bản đồ…); bấm "Tự chơi"
/// trong trận (`com.mh.a.sqb.g()`, `sqb.a(String)`, `com.mh.a.sqa.h()`).
pub const STOP_PLAIN: u8 = 0;
pub const STOP_NOTICE: u8 = 1;
pub const STOP_BATTLE: u8 = 2;

/// Mã kết quả của AutoStatus (`sqe.b`, 0 là được). Các mã khác là [project đặt].
pub const OK: u8 = 0;
pub const NO_MOBS: u8 = 1;
pub const LOW_LEVEL: u8 = 2;
pub const NO_TIME: u8 = 3;
pub const IN_FIGHT: u8 = 4;
pub const BAD_MOB: u8 = 5;
/// Tầng Luyện Ngục mà thiếu nhẫn (`docs/rules/luyen-nguc.md`): mọi lần thách đấu đều bị chặn, không chạy giờ.
pub const NO_RING: u8 = 6;

/// Chữ của client game gốc (`com.g.b.sqa.j()`, `com.mh.a.sqf`), server dùng lại khi từ chối.
pub const PICK_MOBS: &str = "Hãy chọn ít nhất một loại quái.";
pub const OUT_OF_TIME: &str = "Đã hết giờ tự động, dùng Bùa Tự Động để cộng thêm giờ.";
/// [project đặt]
pub const NOT_HERE: &str = "Quái đã chọn không có ở bản đồ này.";
pub const FIGHTING: &str = "Đang trong trận";

/// Còn lại gửi cho client khi `[auto].unlimited`: client hiểu là không giới hạn giờ (không hiện giờ, không hết giờ).
/// `i64::MAX`, không phải `u64::MAX`: client đọc `(long)r.U64()`, bản chưa biết số này vẫn thấy một số dương rất lớn (còn
/// giờ) thay vì −1 bị kẹp về 0 (hết giờ).
pub const UNLIMITED_LEFT_MS: u64 = i64::MAX as u64;

/// Tối đa số loại quái trong gói bắt đầu.
pub const MOBS_MAX: usize = 64;

pub fn low_level(level: u16) -> String {
    format!("Đạt cấp {level} để dùng tự động.")
}

/// Số giờ gửi cho client (`com.mh.a.sqg`): đang chạy, còn lại, đã dùng miễn phí hôm nay, hạn miễn phí, cấp mở.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Status {
    pub running: bool,
    pub left_ms: u64,
    pub free_used_ms: u64,
    pub free_max_ms: u64,
    pub level: u16,
}

/// Đã dùng miễn phí hôm nay (giờ Việt Nam).
pub fn free_used(a: &AutoTime, now: u64) -> u64 {
    if a.day == Some(day_of(now)) {
        a.free_used_ms
    } else {
        0
    }
}

/// Còn lại = miễn phí còn hôm nay + giờ của Bùa Tự Động; không tính giờ thì `UNLIMITED_LEFT_MS`.
pub fn left(r: &AutoRules, a: &AutoTime, now: u64) -> u64 {
    if r.unlimited {
        return UNLIMITED_LEFT_MS;
    }
    r.free_ms()
        .saturating_sub(free_used(a, now))
        .saturating_add(a.bought_ms)
}

/// Trừ giờ đã chạy từ `since` tới `now`: mỗi ngày (giờ Việt Nam) trừ miễn phí của ngày đó trước, rồi tới giờ của Bùa.
/// Đoạn vắt qua 0:00 (router thức dậy lúc 0:00 nên `now` đã là ngày mới) cắt ở 0:00: phần trước tính vào ngày cũ, phần
/// sau vào ngày mới. Không tính giờ thì không trừ gì.
pub fn charge(r: &AutoRules, a: &mut AutoTime, since: u64, now: u64) {
    if r.unlimited {
        return;
    }
    let mut from = since;
    while from < now {
        let to = now.min(next_reset(from));
        charge_day(r, a, from, to);
        from = to;
    }
}

/// Một đoạn `[from, to)` nằm trong ngày của `from`.
fn charge_day(r: &AutoRules, a: &mut AutoTime, from: u64, to: u64) {
    let mut ran = to - from;
    let used = free_used(a, from);
    let free = r.free_ms().saturating_sub(used).min(ran);
    a.day = Some(day_of(from));
    a.free_used_ms = used + free;
    ran -= free;
    a.bought_ms = a.bought_ms.saturating_sub(ran);
}

/// Số giờ lúc `now`; `since` là lúc bắt đầu đoạn đang chạy chưa chốt (None: không chạy).
pub fn status(r: &AutoRules, a: &AutoTime, since: Option<u64>, now: u64) -> Status {
    let mut a = *a;
    if let Some(s) = since {
        charge(r, &mut a, s, now);
    }
    Status {
        running: since.is_some(),
        left_ms: left(r, &a, now),
        free_used_ms: free_used(&a, now),
        free_max_ms: r.free_ms(),
        level: r.level,
    }
}

/// Lúc server cần chốt đoạn đang chạy: hết giờ hay 0:00 sau lúc bắt đầu đoạn, cái nào tới trước (thức dậy đúng 0:00
/// thì `now` đã tới hạn, không lùi sang 0:00 hôm sau). Không tính giờ thì không bao giờ (`None`).
pub fn next_check(r: &AutoRules, a: &AutoTime, since: u64, now: u64) -> Option<u64> {
    if r.unlimited {
        return None;
    }
    let st = status(r, a, Some(since), now);
    Some(now.saturating_add(st.left_ms).min(next_reset(since)))
}

/// Kiểm gói bắt đầu: có quái, đủ cấp, quái có trong dữ liệu và trên bản đồ `map`, đủ nhẫn Luyện Ngục, còn giờ. Trả mã và lời từ chối.
pub fn check_start(
    cat: &Catalog,
    p: &Player,
    map: u16,
    mobs: &[u32],
    now: u64,
) -> Result<(), (u8, String)> {
    let r = &cat.auto;
    if mobs.is_empty() {
        return Err((NO_MOBS, PICK_MOBS.into()));
    }
    if p.character.level < r.level {
        return Err((LOW_LEVEL, low_level(r.level)));
    }
    let here = |id: u32| cat.spawns.iter().any(|s| s.map == map && s.mob == id);
    if mobs.iter().any(|&m| cat.mob(m).is_none() || !here(m)) {
        return Err((BAD_MOB, NOT_HERE.into()));
    }
    crate::luyen_nguc::check(cat, p, map).map_err(|e| (NO_RING, e))?;
    if left(r, &p.welfare.auto, now) == 0 {
        return Err((NO_TIME, OUT_OF_TIME.into()));
    }
    Ok(())
}

/// Dùng Bùa Tự Động: cộng `minutes` phút vào giờ của Bùa.
pub fn add_minutes(a: &mut AutoTime, minutes: u32) {
    a.bought_ms = a.bought_ms.saturating_add(minutes as u64 * 60_000);
}

/// `H:MM:SS` như `com.mh.a.sqf.d(J)` của client: giờ không đệm, giây làm tròn xuống.
pub fn clock_text(ms: u64) -> String {
    let s = ms / 1000;
    format!("{}:{:02}:{:02}", s / 3600, s % 3600 / 60, s % 60)
}

#[cfg(test)]
mod tests;
