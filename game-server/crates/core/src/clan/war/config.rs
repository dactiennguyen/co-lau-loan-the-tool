//! `[clan_war]` của `data/world.toml` (trang quản trị: khoá `clan_war`): lịch, chiến trường, chia khu, boss, điểm PK, quà.

use serde::{Deserialize, Serialize};

use crate::arena::FirstBy;
use crate::boss::tier_stats;
use crate::common::time::{DAY_MS, MINUTE_MS};
use crate::data::{Catalog, NAME_MAX, REWARD_ITEMS_MAX, XU_MAX};
use crate::items::RewardItem;

use super::super::siege::week_start;

/// Số khu tối đa của chiến trường (khu 0…`ZONES_MAX − 1`, dưới khu Công thành `zones::SIEGE_ZONE_FIRST`).
pub const ZONES_MAX: u8 = 20;
/// Hạng tối đa có quà (bảng quà từng hạng).
pub const RANK_MAX: u16 = 100;
/// Điểm một trận tối đa (kiểm dữ liệu).
const POINTS_MAX: u32 = 10_000;
/// Giây miễn PK, giữ chỗ tối đa (kiểm dữ liệu).
const PROTECT_MAX_SECS: u32 = 600;
const HOLD_MAX_SECS: u32 = 3_600;
const RESPAWN_MAX_SECS: u32 = 3_600;
/// Ngày ở sứ quân tối đa để nhận quà (kiểm dữ liệu).
const STAY_DAYS_MAX: u64 = 60;
/// `join_merit` tối đa.
const JOIN_MERIT_MAX: u32 = 1_000;
/// Số ngày tối đa đọc lịch sử máy cho luật cùng máy.
const SAME_DEVICE_DAYS_MAX: u32 = 365;
/// Số lượt tối thiểu để tính điểm, tối đa (kiểm dữ liệu).
const MIN_TURNS_MAX: u16 = 100;
/// Chỗ xuất phát tối đa.
const SPOTS_MAX: usize = 20;

/// Một bậc Liên Trảm: từ trận thắng liên tiếp thứ `from` trở đi cộng thêm `points` (bậc cao nhất `from` ≤ chuỗi được dùng).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct StreakStep {
    pub from: u16,
    pub points: u32,
}

/// Tấn công, P.Thủ của Đại Thú Vương trong trận của người từ cấp `min_level` (như bậc của boss thế giới).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct WarTier {
    pub min_level: u16,
    pub attack: u32,
    pub defense: u32,
}

/// Quà của các hạng `from`…`to` (tính cả hai đầu) một bảng xếp hạng: mỗi thành viên đủ điều kiện một thư.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct RankPrize {
    pub from: u16,
    pub to: u16,
    #[serde(default)]
    pub xu: u64,
    #[serde(default)]
    pub xu_khoa: u64,
    /// `[mã, số lượng]` khoá giao dịch, thêm `false` thì không khoá (`items::RewardItem`).
    #[serde(default)]
    pub items: Vec<RewardItem>,
}

impl RankPrize {
    pub fn is_empty(&self) -> bool {
        self.xu == 0 && self.xu_khoa == 0 && self.items.is_empty()
    }

    pub fn covers(&self, rank: u16) -> bool {
        (self.from..=self.to).contains(&rank)
    }
}

/// `[clan_war]`: Tranh Bá Sứ Quân (docs/rules/clan.md#tranh-bá-sứ-quân). `enabled = false` là tắt: NPC báo "chưa mở",
/// boss không ra; buổi đã có điểm trước khi tắt thì tới giờ kết thúc vẫn chốt và gửi thư.
#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct WarRules {
    pub enabled: bool,
    /// Ngày diễn ra, 0 = thứ Hai … 6 = Chủ nhật; giờ là phút trong ngày, giờ Việt Nam.
    pub day: u8,
    /// Mở cửa (vào trước, đứng chờ).
    pub open_minute: u16,
    /// Bắt đầu giai đoạn 1 (Săn Boss).
    pub start_minute: u16,
    /// Bắt đầu giai đoạn 2 (Tàn Sát): boss biến mất.
    pub switch_minute: u16,
    /// Sau giờ này không vào mới.
    pub entry_end_minute: u16,
    /// Hết giờ: chốt hai bảng, gửi quà, mọi người về `leave_map`.
    pub end_minute: u16,
    /// Bản đồ chiến trường (không có quái nhỏ, không đổi khu).
    pub map: u16,
    /// NPC có dòng vào (Vệ Binh Lê Dũng, Làng Thanh Khê) và chữ của dòng đó.
    pub enter_npc: u32,
    pub enter_label: String,
    /// NPC có dòng rời ở chiến trường và chữ của dòng đó.
    pub leave_npc: u32,
    pub leave_label: String,
    /// Chỗ về khi rời, hết giờ, đăng nhập lại.
    pub leave_map: u16,
    pub leave_x: u16,
    pub leave_y: u16,
    /// Chỗ xuất phát (chân nhân vật) trên `map`: vào hay thua thì bốc một chỗ.
    pub spots: Vec<[u16; 2]>,
    pub min_level: u16,
    /// Số khu, người tối đa mỗi khu, người tối đa của một sứ quân mỗi khu.
    pub zones: u8,
    pub zone_max: u8,
    pub clan_zone_max: u8,
    /// Rời chiến trường thì chỗ ở khu cũ giữ bấy nhiêu giây (vào lại về khu cũ).
    pub hold_secs: u32,
    /// `[[spawn]]` của Đại Thú Vương trên `map` (quái `boss = true`): máu chung mỗi khu, chỉ ra trong giai đoạn 1.
    pub boss_spawn: u32,
    pub boss_hp: u32,
    /// Boss chết thì con mới ra sau bấy nhiêu giây ở cùng khu.
    pub boss_respawn_secs: u32,
    /// Chỗ boss đứng, bốc mỗi lần ra; trống là chỗ của spawn.
    pub boss_spots: Vec<[u16; 2]>,
    /// Tấn công, P.Thủ của boss theo cấp người đánh (bậc `min_level` cao nhất ≤ cấp).
    pub boss_tiers: Vec<WarTier>,
    /// Điểm mỗi trận thắng.
    pub win_points: u32,
    /// Bảng Liên Trảm.
    pub streak_bonus: Vec<StreakStep>,
    /// Hạ người đang có chuỗi từ `end_streak_min` trở lên: thêm `end_streak_points` (Chấm Dứt Liên Trảm).
    pub end_streak_min: u16,
    pub end_streak_points: u32,
    /// Thua thì được miễn PK bấy nhiêu giây.
    pub protect_secs: u32,
    /// Thắng cùng một đối thủ chỉ tính điểm bấy nhiêu trận đầu trong buổi.
    pub same_foe_max: u32,
    /// Người thua bỏ chạy, rớt mạng hay treo máy (lỡ đủ lượt) trước khi hai bên cùng đi đủ bấy nhiêu lượt: người thắng
    /// không có điểm, không lên chuỗi (người thua vẫn thua, mất chuỗi). 0 = trận nào cũng tính.
    pub min_turns_for_points: u16,
    /// Hai người cùng máy (mã máy) thắng nhau có tính điểm không.
    pub same_device_points: bool,
    /// "Cùng máy": hai tài khoản đã vào game từ cùng một máy trong bấy nhiêu ngày gần nhất (đọc một lần lúc vào chiến
    /// trường).
    pub same_device_days: u32,
    /// Chuỗi chia hết cho số này thì báo kênh chiến trường "X đang Liên Trảm K trận!"; 0 là không báo.
    pub announce_every: u16,
    /// Ai đi trước trong trận Tàn Sát (mặc định người bấm khiêu chiến).
    pub first: FirstBy,
    /// Điều kiện nhận quà: vào sứ quân trước giờ hết ít nhất `stay_days` ngày, quân công tuần đó ≥ `min_merit`.
    pub stay_days: u64,
    pub min_merit: u32,
    /// Quân công cho thành viên tham gia buổi (có sát thương boss hay đã đánh một trận Tàn Sát), mỗi tuần một lần; 0 là
    /// không cộng. Nhờ đó người chỉ đánh Tranh Bá cũng đủ `min_merit`.
    pub join_merit: u32,
    /// Quà theo hạng của sứ quân ở bảng Sát Thương Boss, bảng Chiến PK; hạng không có dòng (hay dòng trống) thì không thư.
    pub boss_prizes: Vec<RankPrize>,
    pub pk_prizes: Vec<RankPrize>,
    /// Server kiểm giờ (thông báo, đổi giai đoạn, chốt) mỗi bấy nhiêu giây.
    pub check_secs: u32,
    /// Sát thương boss ghi database mỗi bấy nhiêu giây (điểm PK ghi sau mỗi trận).
    pub flush_secs: u32,
    /// Hết giờ mà còn trận Tàn Sát đang đánh: chờ tối đa bấy nhiêu giây rồi chốt.
    pub settle_grace_secs: u32,
}

impl Default for WarRules {
    fn default() -> Self {
        WarRules {
            enabled: false,
            day: 6,
            open_minute: 19 * 60 + 55,
            start_minute: 20 * 60,
            switch_minute: 20 * 60 + 30,
            entry_end_minute: 20 * 60 + 55,
            end_minute: 21 * 60,
            map: 32,
            enter_npc: 111,
            enter_label: "Vào Tranh Bá".into(),
            leave_npc: 189,
            leave_label: "Rời Tranh Bá".into(),
            leave_map: 1,
            leave_x: 1183,
            leave_y: 704,
            spots: vec![[200, 544], [600, 544], [1450, 544], [1850, 544]],
            min_level: 30,
            zones: 10,
            zone_max: 30,
            clan_zone_max: 10,
            hold_secs: 120,
            boss_spawn: 49020,
            boss_hp: 10_000_000,
            boss_respawn_secs: 60,
            boss_spots: Vec::new(),
            boss_tiers: [30, 51, 101, 151]
                .into_iter()
                .map(|min_level| {
                    let (attack, defense) = tier_stats(min_level);
                    WarTier {
                        min_level,
                        attack,
                        defense,
                    }
                })
                .collect(),
            win_points: 10,
            streak_bonus: vec![
                StreakStep { from: 5, points: 2 },
                StreakStep { from: 7, points: 4 },
                StreakStep { from: 8, points: 6 },
                StreakStep { from: 9, points: 8 },
                StreakStep {
                    from: 10,
                    points: 10,
                },
            ],
            end_streak_min: 5,
            end_streak_points: 5,
            protect_secs: 15,
            same_foe_max: 3,
            min_turns_for_points: 3,
            same_device_points: false,
            same_device_days: 30,
            announce_every: 5,
            first: FirstBy::Challenger,
            stay_days: 3,
            min_merit: 1,
            join_merit: 1,
            boss_prizes: Vec::new(),
            pk_prizes: Vec::new(),
            check_secs: 5,
            flush_secs: 10,
            settle_grace_secs: 300,
        }
    }
}

impl WarRules {
    /// Bản đồ này là chiến trường (kể cả khi tắt: không ai ở lại được).
    pub fn is_map(&self, map: u16) -> bool {
        self.map != 0 && map == self.map
    }

    /// Spawn này là Đại Thú Vương (kể cả khi tắt: không bao giờ là quái thường).
    pub fn is_boss(&self, spawn: u32) -> bool {
        self.boss_spawn != 0 && spawn == self.boss_spawn
    }

    fn at(&self, week: i64, minute: u16) -> u64 {
        week_start(week) + self.day as u64 * DAY_MS + minute as u64 * MINUTE_MS
    }

    pub fn open_at(&self, week: i64) -> u64 {
        self.at(week, self.open_minute)
    }

    pub fn start_at(&self, week: i64) -> u64 {
        self.at(week, self.start_minute)
    }

    pub fn switch_at(&self, week: i64) -> u64 {
        self.at(week, self.switch_minute)
    }

    pub fn entry_end_at(&self, week: i64) -> u64 {
        self.at(week, self.entry_end_minute)
    }

    pub fn end_at(&self, week: i64) -> u64 {
        self.at(week, self.end_minute)
    }

    /// Tấn công, P.Thủ của boss cho người cấp `level` (dưới bậc đầu thì lấy bậc đầu).
    pub fn tier(&self, level: u16) -> (u32, u32) {
        self.boss_tiers
            .iter()
            .rev()
            .find(|t| t.min_level <= level)
            .or_else(|| self.boss_tiers.first())
            .map_or_else(|| tier_stats(level), |t| (t.attack, t.defense))
    }

    /// Phút trong ngày của khung giờ Tranh Bá (mở cửa tới hết) chồng lên khung Công thành của `[clan_siege]` (cùng ngày):
    /// admin cảnh báo, không chặn lưu.
    pub fn overlaps_siege(&self, siege: &crate::clan::SiegeRules) -> bool {
        siege.enabled()
            && siege.siege_day == self.day
            && self.open_minute < siege.end_minute
            && siege.start_minute < self.end_minute
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.clan_war;
    let p = |s: String| format!("clan_war: {s}");
    if r.day > 6 {
        out.push(p("day cần 0–6 (0 = thứ Hai)".into()));
    }
    if !(r.open_minute <= r.start_minute
        && r.start_minute < r.switch_minute
        && r.switch_minute < r.end_minute
        && r.end_minute <= 24 * 60)
    {
        out.push(p(
            "cần open_minute ≤ start_minute < switch_minute < end_minute ≤ 1440".into(),
        ));
    }
    if r.entry_end_minute < r.open_minute || r.entry_end_minute > r.end_minute {
        out.push(p(
            "entry_end_minute cần từ open_minute tới end_minute".into()
        ));
    }
    for (what, label) in [
        ("enter_label", &r.enter_label),
        ("leave_label", &r.leave_label),
    ] {
        if label.trim().is_empty() || label.chars().count() > NAME_MAX {
            out.push(p(format!("{what} phải có, tối đa {NAME_MAX} ký tự")));
        }
    }
    if r.zones == 0 || r.zones > ZONES_MAX {
        out.push(p(format!("zones cần 1–{ZONES_MAX}")));
    }
    if r.zone_max == 0 || r.clan_zone_max == 0 || r.clan_zone_max > r.zone_max {
        out.push(p("cần 1 ≤ clan_zone_max ≤ zone_max".into()));
    }
    if r.hold_secs > HOLD_MAX_SECS {
        out.push(p(format!("hold_secs tối đa {HOLD_MAX_SECS}")));
    }
    if r.protect_secs > PROTECT_MAX_SECS {
        out.push(p(format!("protect_secs tối đa {PROTECT_MAX_SECS}")));
    }
    if r.boss_hp == 0 {
        out.push(p("boss_hp phải lớn hơn 0".into()));
    }
    if r.boss_respawn_secs == 0 || r.boss_respawn_secs > RESPAWN_MAX_SECS {
        out.push(p(format!("boss_respawn_secs cần 1–{RESPAWN_MAX_SECS}")));
    }
    if r.boss_tiers.is_empty()
        || r.boss_tiers
            .windows(2)
            .any(|w| w[0].min_level >= w[1].min_level)
    {
        out.push(p(
            "boss_tiers cần ít nhất một bậc, min_level tăng dần không trùng".into(),
        ));
    }
    if r.win_points == 0 || r.win_points > POINTS_MAX || r.end_streak_points > POINTS_MAX {
        out.push(p(format!(
            "win_points cần 1–{POINTS_MAX}, end_streak_points tối đa {POINTS_MAX}"
        )));
    }
    if r.streak_bonus
        .iter()
        .any(|s| s.from < 2 || s.points > POINTS_MAX)
        || r.streak_bonus.windows(2).any(|w| w[0].from >= w[1].from)
    {
        out.push(p(format!(
            "streak_bonus: from từ 2, tăng dần không trùng; points tối đa {POINTS_MAX}"
        )));
    }
    if r.end_streak_min == 0 {
        out.push(p("end_streak_min phải lớn hơn 0".into()));
    }
    if r.same_device_days == 0 || r.same_device_days > SAME_DEVICE_DAYS_MAX {
        out.push(p(format!("same_device_days cần 1–{SAME_DEVICE_DAYS_MAX}")));
    }
    if r.same_foe_max == 0 {
        out.push(p("same_foe_max phải lớn hơn 0".into()));
    }
    if r.min_turns_for_points > MIN_TURNS_MAX {
        out.push(p(format!("min_turns_for_points tối đa {MIN_TURNS_MAX}")));
    }
    if r.join_merit > JOIN_MERIT_MAX {
        out.push(p(format!("join_merit tối đa {JOIN_MERIT_MAX}")));
    }
    if r.stay_days > STAY_DAYS_MAX {
        out.push(p(format!("stay_days tối đa {STAY_DAYS_MAX}")));
    }
    if r.check_secs == 0 || r.check_secs > 60 {
        out.push(p("check_secs cần 1–60".into()));
    }
    if r.flush_secs == 0 || r.flush_secs > 300 {
        out.push(p("flush_secs cần 1–300".into()));
    }
    if r.settle_grace_secs > 3_600 {
        out.push(p("settle_grace_secs tối đa 3600".into()));
    }
    for (what, list) in [("boss_prizes", &r.boss_prizes), ("pk_prizes", &r.pk_prizes)] {
        prize_problems(cat, what, list, out);
    }
    if !r.enabled {
        return;
    }
    // Các mã dưới đây chỉ cần đúng khi bật (tắt thì cấu hình cũ trỏ vào dữ liệu đã bỏ vẫn lưu được).
    if cat.map(r.map).is_none() {
        out.push(p(format!("bản đồ {} không có", r.map)));
    }
    if cat.clan_camp.fixed(r.map)
        || cat.clan_raid.is_raid(r.map)
        || cat.clan_siege.chau_of_map(r.map).is_some()
        || cat.arena.map == r.map
        || r.map == r.leave_map
    {
        out.push(p(format!(
            "bản đồ {} đang là Doanh Trại / ải / châu / Đấu Trường / chỗ về",
            r.map
        )));
    }
    if cat.npc(r.enter_npc).is_none() {
        out.push(p(format!("enter_npc {} không có", r.enter_npc)));
    }
    match cat.npc(r.leave_npc) {
        Some(n) if n.map == r.map => {}
        _ => out.push(p(format!(
            "leave_npc {} phải đứng ở bản đồ {}",
            r.leave_npc, r.map
        ))),
    }
    if !cat.inside(r.leave_map, r.leave_x, r.leave_y) {
        out.push(p(format!(
            "chỗ về ({}, {}) nằm ngoài bản đồ {}",
            r.leave_x, r.leave_y, r.leave_map
        )));
    }
    if r.spots.is_empty() || r.spots.len() > SPOTS_MAX {
        out.push(p(format!("spots cần 1–{SPOTS_MAX} chỗ")));
    }
    if r.boss_spots.len() > SPOTS_MAX {
        out.push(p(format!("boss_spots tối đa {SPOTS_MAX} chỗ")));
    }
    for &[x, y] in r.spots.iter().chain(&r.boss_spots) {
        if !cat.inside(r.map, x, y) {
            out.push(p(format!("chỗ ({x}, {y}) nằm ngoài bản đồ {}", r.map)));
        }
    }
    match cat.spawn(r.boss_spawn) {
        Some(s) if s.map == r.map => match cat.mob(s.mob) {
            Some(m) if m.boss => {}
            _ => out.push(p(format!("quái của spawn {} phải là boss", r.boss_spawn))),
        },
        _ => out.push(p(format!(
            "boss_spawn {} phải là spawn ở bản đồ {}",
            r.boss_spawn, r.map
        ))),
    }
    if cat.map_boss(r.boss_spawn).is_some() || cat.world_boss(r.boss_spawn).is_some() {
        out.push(p(format!(
            "boss_spawn {} đã là map_boss / world_boss",
            r.boss_spawn
        )));
    }
    let others: Vec<u32> = cat
        .spawns
        .iter()
        .filter(|s| s.map == r.map && s.id != r.boss_spawn)
        .map(|s| s.id)
        .collect();
    if !others.is_empty() {
        out.push(p(format!(
            "bản đồ {} chỉ có Đại Thú Vương, bỏ spawn {others:?}",
            r.map
        )));
    }
}

fn prize_problems(cat: &Catalog, what: &str, list: &[RankPrize], out: &mut Vec<String>) {
    for (i, a) in list.iter().enumerate() {
        let at = format!("clan_war: {what} {}–{}", a.from, a.to);
        if a.from == 0 || a.from > a.to || a.to > RANK_MAX {
            out.push(format!("{at}: cần 1 ≤ from ≤ to ≤ {RANK_MAX}"));
        }
        if list[..i].iter().any(|b| a.from <= b.to && b.from <= a.to) {
            out.push(format!("{at}: chồng lên dòng khác"));
        }
        if a.xu > XU_MAX || a.xu_khoa > XU_MAX {
            out.push(format!("{at}: xu, xu_khoa tối đa {XU_MAX}"));
        }
        if a.items.len() > REWARD_ITEMS_MAX {
            out.push(format!("{at}: quà tối đa {REWARD_ITEMS_MAX} món"));
        }
        for i in &a.items {
            if cat.item(i.item).is_none() || i.qty == 0 {
                out.push(format!("{at}: quà {} không có hay số lượng 0", i.item));
            }
        }
    }
}
