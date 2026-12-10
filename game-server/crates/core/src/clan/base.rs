//! `[clan_core]` của `data/world.toml` (khoá cấu hình `clan_core`, sửa lúc chạy ở trang quản trị › Luật › Sứ quân › Luật
//! chung): phí và cấp lập sứ quân, bảng theo cấp (Thanh thế, Quân lương lên cấp, duy trì, quân số), góp, số chức, mốc Tinh
//! binh, Thanh thế từ trận thắng, mục tiêu tuần, giới hạn đơn xin, giây lời mời (docs/rules/clan.md#số-và-luật).
//!
//! Mặc định là đúng các số trước khi có khoá này; nguồn từng số ghi ở `world.toml` và clan.md. Cấp tối đa giữ
//! [`MAX_LEVEL`] (Uy danh mở ở cấp 10), nên bảng lên cấp có đúng 9 ô, bảng theo cấp có đúng 10 ô. Hạ một giới hạn không
//! đuổi, không hạ chức ai: quân số dưới số người đang có chỉ chặn người mới vào, bớt chỗ Quân sư chỉ chặn phong thêm.
//!
//! Server giữ một bản trong [`super::Book`] (`Book::set_core`), đặt lại lúc nạp sổ, mỗi lần quét nền và ngay khi quản trị lưu
//! khoá này; Config (loại 100) gửi lại cho mọi người online vì có phí, cấp lập và số góp.

use serde::{Deserialize, Serialize};

use super::MAX_LEVEL;
use crate::data::{Catalog, XU_MAX};

/// Ken phí lập tối đa (kiểm dữ liệu).
pub const CREATE_FEE_MAX: u64 = 1_000_000;
/// Duy trì mỗi tuần tối đa (Mine gửi `u32`).
pub const UPKEEP_MAX: u64 = 1_000_000_000;
/// Quân số tối đa (List, Mine, Invite gửi `u8`).
pub const CAPACITY_MAX: u16 = u8::MAX as u16;
/// Xu góp tối thiểu, Xu mỗi quân công tối đa (lệnh Góp gửi `u32`).
pub const DONATE_XU_MAX: u64 = 1_000_000_000;
/// Số Quân sư, Thống lĩnh tối đa đặt được.
pub const ROLE_MAX: u8 = 50;
/// Quân công, Thanh thế mỗi tuần tối đa đặt được (mốc Tinh binh, trần Thanh thế từ trận thắng).
pub const WEEK_MAX: u32 = 1_000_000;
/// Mục tiêu tuần, Thanh thế thưởng tối đa.
pub const GOAL_MAX: u64 = 1_000_000_000;
/// Đơn đang chờ tối đa mỗi người, mỗi sứ quân.
pub const APPLICATIONS_PLAYER_MAX: u8 = 20;
pub const APPLICATIONS_CLAN_MAX: u8 = 200;
/// Giây lời mời tự huỷ.
pub const INVITE_SECONDS_MIN: u16 = 10;
pub const INVITE_SECONDS_MAX: u16 = 600;

/// Số ô của bảng lên cấp (cấp 1→2 … 9→10) và bảng theo cấp (cấp 1 … 10).
pub const STEPS: usize = MAX_LEVEL as usize - 1;
pub const LEVELS: usize = MAX_LEVEL as usize;

#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct ClanCore {
    /// Phí lập (Ken) và cấp nhân vật cần.
    pub create_fee: u64,
    pub create_level: u16,
    /// Thanh thế cần (không tiêu) để lên cấp kế: ô 0 là cấp 1→2, ô 8 là 9→10. Không giảm dần.
    pub prestige_need: Vec<u64>,
    /// Quân lương (Xu) tiêu khi lên cấp kế: ô 0 là lên cấp 2.
    pub upgrade_cost: Vec<u64>,
    /// Duy trì mỗi tuần (Xu quân lương) theo cấp: ô 0 là cấp 1.
    pub upkeep: Vec<u64>,
    /// Quân số tối đa theo cấp: ô 0 là cấp 1. Không giảm dần (lên cấp không bớt chỗ).
    pub capacity: Vec<u16>,
    /// Góp: Xu tối thiểu mỗi lần, Xu đổi một quân công, quân công từ góp tối đa mỗi tuần.
    pub donate_min: u64,
    pub xu_per_merit: u64,
    pub donate_merit_week: u8,
    /// Số Quân sư, Thống lĩnh tối đa.
    pub strategists_max: u8,
    pub commanders_max: u8,
    /// Quân công tuần để lên (giữ) Tinh binh lúc sang tuần.
    pub elite_merit: u32,
    /// Thanh thế từ trận thắng quái tối đa mỗi người mỗi tuần (mỗi trận +1).
    pub win_prestige_week: u32,
    /// Mục tiêu tuần: số trận thắng cả sứ quân (mục tiêu 1), điểm năng động (mục tiêu 2); Thanh thế thưởng mỗi mục tiêu
    /// (cả mục tiêu 3 Tiễu phỉ).
    pub goal_wins: u64,
    pub goal_activity: u64,
    pub goal_prestige: u64,
    /// Đơn đang chờ tối đa mỗi người, mỗi sứ quân.
    pub applications_per_player: u8,
    pub applications_per_clan: u8,
    /// Lời mời tự huỷ sau từng này giây (gửi trong Invite).
    pub invite_seconds: u16,
}

impl Default for ClanCore {
    fn default() -> Self {
        ClanCore {
            create_fee: 500,
            create_level: 30,
            prestige_need: vec![
                1_000, 4_000, 9_500, 18_000, 29_500, 45_000, 65_000, 90_000, 120_000,
            ],
            upgrade_cost: vec![
                50_000, 100_000, 150_000, 250_000, 350_000, 500_000, 700_000, 1_000_000, 1_500_000,
            ],
            upkeep: (1..=MAX_LEVEL as u64)
                .map(|l| if l <= 1 { 0 } else { 5_000 * l })
                .collect(),
            capacity: (1..=MAX_LEVEL as u16).map(|l| 20 + 5 * (l - 1)).collect(),
            donate_min: 1_000,
            xu_per_merit: 200,
            donate_merit_week: 50,
            strategists_max: 2,
            commanders_max: 4,
            elite_merit: 30,
            win_prestige_week: 100,
            goal_wins: 500,
            goal_activity: 1_000,
            goal_prestige: 300,
            applications_per_player: 5,
            applications_per_clan: 50,
            invite_seconds: 60,
        }
    }
}

/// Ô của cấp `level` (1…10) trong bảng theo cấp; ngoài khoảng thì lấy ô gần nhất.
fn at<T: Copy + Default>(table: &[T], level: u8) -> T {
    let i = (level.clamp(1, MAX_LEVEL) - 1) as usize;
    table.get(i).or(table.last()).copied().unwrap_or_default()
}

impl ClanCore {
    /// Quân số tối đa ở `level`.
    pub fn capacity(&self, level: u8) -> usize {
        at(&self.capacity, level) as usize
    }

    /// Duy trì mỗi tuần ở `level` (0 là miễn phí).
    pub fn upkeep(&self, level: u8) -> u64 {
        at(&self.upkeep, level)
    }

    /// Thanh thế cần và quân lương tiêu để lên cấp kế; `None` ở cấp tối đa.
    pub fn next_level(&self, level: u8) -> Option<(u64, u64)> {
        if !(1..MAX_LEVEL).contains(&level) {
            return None;
        }
        let i = level as usize - 1;
        Some((*self.prestige_need.get(i)?, *self.upgrade_cost.get(i)?))
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.clan_core;
    let p = "clan_core";
    if r.create_fee > CREATE_FEE_MAX {
        out.push(format!("{p}: create_fee tối đa {CREATE_FEE_MAX} Ken"));
    }
    let top = cat.max_level();
    if !(1..=top).contains(&r.create_level) {
        out.push(format!(
            "{p}: create_level phải từ 1 đến {top} (cấp tối đa)"
        ));
    }
    table(
        out,
        "prestige_need",
        &r.prestige_need,
        STEPS,
        1,
        XU_MAX,
        true,
    );
    table(
        out,
        "upgrade_cost",
        &r.upgrade_cost,
        STEPS,
        0,
        XU_MAX,
        false,
    );
    table(out, "upkeep", &r.upkeep, LEVELS, 0, UPKEEP_MAX, false);
    let capacity: Vec<u64> = r.capacity.iter().map(|&c| c as u64).collect();
    table(
        out,
        "capacity",
        &capacity,
        LEVELS,
        1,
        CAPACITY_MAX as u64,
        true,
    );
    for (what, n) in [
        ("donate_min", r.donate_min),
        ("xu_per_merit", r.xu_per_merit),
    ] {
        if !(1..=DONATE_XU_MAX).contains(&n) {
            out.push(format!("{p}: {what} phải từ 1 đến {DONATE_XU_MAX}"));
        }
    }
    for (what, n) in [
        ("strategists_max", r.strategists_max),
        ("commanders_max", r.commanders_max),
    ] {
        if n > ROLE_MAX {
            out.push(format!("{p}: {what} tối đa {ROLE_MAX}"));
        }
    }
    for (what, n) in [
        ("elite_merit", r.elite_merit),
        ("win_prestige_week", r.win_prestige_week),
    ] {
        if n > WEEK_MAX {
            out.push(format!("{p}: {what} tối đa {WEEK_MAX}"));
        }
    }
    for (what, n) in [
        ("goal_wins", r.goal_wins),
        ("goal_activity", r.goal_activity),
    ] {
        if !(1..=GOAL_MAX).contains(&n) {
            out.push(format!("{p}: {what} phải từ 1 đến {GOAL_MAX}"));
        }
    }
    if r.goal_prestige > GOAL_MAX {
        out.push(format!("{p}: goal_prestige tối đa {GOAL_MAX}"));
    }
    if !(1..=APPLICATIONS_PLAYER_MAX).contains(&r.applications_per_player) {
        out.push(format!(
            "{p}: applications_per_player phải từ 1 đến {APPLICATIONS_PLAYER_MAX}"
        ));
    }
    if !(1..=APPLICATIONS_CLAN_MAX).contains(&r.applications_per_clan) {
        out.push(format!(
            "{p}: applications_per_clan phải từ 1 đến {APPLICATIONS_CLAN_MAX}"
        ));
    }
    if !(INVITE_SECONDS_MIN..=INVITE_SECONDS_MAX).contains(&r.invite_seconds) {
        out.push(format!(
            "{p}: invite_seconds phải từ {INVITE_SECONDS_MIN} đến {INVITE_SECONDS_MAX}"
        ));
    }
}

/// Kiểm một bảng: đúng `len` ô, mỗi ô `min…max`, `rising` thì không giảm dần.
fn table(
    out: &mut Vec<String>,
    what: &str,
    v: &[u64],
    len: usize,
    min: u64,
    max: u64,
    rising: bool,
) {
    let p = "clan_core";
    if v.len() != len {
        out.push(format!(
            "{p}: {what} cần đúng {len} số (đang có {})",
            v.len()
        ));
        return;
    }
    if let Some(i) = v.iter().position(|n| !(min..=max).contains(n)) {
        out.push(format!(
            "{p}: {what} ô {} phải từ {min} đến {max} (đang là {})",
            i + 1,
            v[i]
        ));
    }
    if rising {
        if let Some(i) = v.windows(2).position(|w| w[1] < w[0]) {
            out.push(format!(
                "{p}: {what} không được giảm dần (ô {} là {}, ô {} là {})",
                i + 1,
                v[i],
                i + 2,
                v[i + 1]
            ));
        }
    }
}
