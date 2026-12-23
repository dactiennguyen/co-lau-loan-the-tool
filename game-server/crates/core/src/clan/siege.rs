//! Tranh hùng 12 châu (Công thành) của sứ quân (docs/rules/clan.md#12-châu): `[clan_siege]` của `data/world.toml`.
//!
//! Chủ game chọn 08/12: Công thành là **đánh quái thủ thành** (PvE), không phải sứ quân đánh nhau. Thứ Hai đến thứ Bảy Chủ
//! soái khởi binh một châu; Chủ nhật 19:00–21:00 mỗi sứ quân đã khởi binh vào khu riêng của mình ở bản đồ châu đó (khu
//! `zones::ZONES` trở lên, server chia) đánh Lính / Tướng thủ thành lấy điểm; 21:00 sứ quân nhiều điểm nhất giữ châu một
//! tuần. Lịch, chữ, quyền lợi riêng từng châu, thuế châu, quà Chủ soái theo game gốc (docs/app/events/22-su-quan.md#12-châu);
//! điểm, quái, chia khu là project đặt.
//!
//! Trạng thái nằm trong tài liệu sứ quân ([`SiegeState`]): châu đang khởi binh của tuần, điểm, các châu đang giữ, thư quà
//! Chủ soái chờ gửi. Không có bảng riêng: sứ quân giải tán thì châu nó giữ thành không có chủ.

use std::collections::{BTreeMap, BTreeSet};

use serde::{Deserialize, Serialize};

use super::{Book, Clan, ClanError, ClanLog, ClanMail, ClanNotice, ClanSay, Plan, Role};
use crate::action::{GameError, Translate};
use crate::arena::ranked::week_of;
use crate::common::time::{vn_day, DAY_MS, MINUTE_MS, VN_OFFSET_MS};
use crate::data::{Catalog, MobDef, NAME_MAX, REWARD_ITEMS_MAX, XU_MAX};
use crate::items::RewardItem;
use crate::mail::{MailItem, MailText, NewMail};

/// Chức khởi binh được: "Chỉ Chủ soái mới khởi binh được" (`sqc.b`). [Đo code]
pub const DECLARE_ROLE: Role = Role::Leader;
/// Số châu tối đa (gói dùng `u8`, game gốc 12).
pub const CHAU_MAX: usize = 32;
/// Điểm mỗi trận tối đa (kiểm dữ liệu).
const POINTS_MAX: u32 = 10_000;
/// % thêm tối đa của một quyền lợi (kiểm dữ liệu).
const PERCENT_MAX: u32 = 100;
/// Lượt Tiễu phỉ / Phỉ tướng thêm tối đa của một châu (kiểm dữ liệu).
const TURNS_MAX: u8 = 10;
/// Cấp chỉ số khai tối đa (như `[clan_raid]`).
const BASE_LEVEL_MAX: u16 = 1000;
/// Ngày ở sứ quân tối đa để có quyền lợi (kiểm dữ liệu).
const STAY_DAYS_MAX: u64 = 60;

/// Một châu (`sqc.b/c/d(i)` của game gốc): tên, bản đồ, NPC châu, cấp map, quyền lợi riêng khi giữ.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct ChauDef {
    /// Mã châu 1–12 theo thứ tự của bảng [Đo code `sqc.b(i)`].
    pub id: u8,
    pub name: String,
    /// Bản đồ của châu (Công thành đánh ở khu riêng của bản đồ này).
    pub map: u16,
    /// NPC châu (dòng "Vào Công thành" / "Rời Công thành") đứng ở `map`.
    pub npc: u32,
    /// Cấp map: thuế châu và cấp quái thủ thành [Đo code `sqc.c(i)`].
    pub level: u16,
    /// +% Xu khóa nhặt được của thành viên.
    #[serde(default)]
    pub xu_khoa_percent: u32,
    /// Tỉ lệ ra dòng Đá của bảng rơi (%) cho thành viên; 0 là như thường (20%).
    #[serde(default)]
    pub stone_percent: u32,
    /// Lượt Tiễu phỉ, Phỉ tướng thêm mỗi tuần của sứ quân giữ châu.
    #[serde(default)]
    pub raid_turns: u8,
    #[serde(default)]
    pub warlord_turns: u8,
}

/// `[clan_siege]`. Không có châu (`chau` rỗng) là tắt: lệnh 30/31 báo "chưa mở"; quái thủ thành (`soldier`, `general`)
/// vẫn ẩn ở mọi khu và không thách đấu được. Có châu thì phải có cả hai quái thủ thành (`problems`): `soldier = 0` không
/// tắt được, vì spawn của Lính cũ sẽ thành quái thường ở khu thường.
#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct SiegeRules {
    /// Ngày khởi binh được, 0 = thứ Hai … 6 = Chủ nhật (game gốc: thứ Hai đến thứ Bảy), phải trước `siege_day`.
    pub declare_days: Vec<u8>,
    /// Ngày Công thành (0 = thứ Hai … 6 = Chủ nhật) và giờ (phút trong ngày, giờ Việt Nam): game gốc Chủ nhật 19:00–21:00.
    pub siege_day: u8,
    pub start_minute: u16,
    pub end_minute: u16,
    /// Chữ hai dòng của NPC châu (so với dòng người chơi chọn).
    pub enter_label: String,
    pub leave_label: String,
    /// Quái thủ thành: Lính, Tướng (`[[mob]]` khai ở cấp `base_level`; đứng ở `[[spawn]]` của bản đồ châu, chỉ hiện ở khu
    /// Công thành).
    pub soldier: u32,
    pub general: u32,
    /// Điểm mỗi trận thắng Lính, Tướng.
    pub soldier_points: u32,
    pub general_points: u32,
    /// Điểm tối thiểu để chiếm châu.
    pub min_points: u32,
    /// Quái mang cấp map của châu: chỉ số khai ở `base_level` nhân `(cấp / base_level)^…_pow` (như `[clan_raid]`).
    pub base_level: u16,
    pub hp_pow: f64,
    pub attack_pow: f64,
    pub defense_pow: f64,
    /// ‰ EXP trận thắng quái thủ thành so với quái thường cùng cấp.
    pub exp_permille: u32,
    /// Thuế châu mỗi tuần vào quỹ: `tax_xu + tax_xu_per_level × cấp map` Xu quân lương và `tax_prestige` Thanh thế.
    pub tax_xu: u64,
    pub tax_xu_per_level: u64,
    pub tax_prestige: u64,
    /// Quà Chủ soái mỗi tuần giữ châu (thư): `[mã vật phẩm, số lượng]` khoá giao dịch, thêm `false` thì không khoá (`items::RewardItem`).
    pub leader_reward: Vec<crate::items::RewardItem>,
    /// Ngày ở sứ quân tối thiểu để có quyền lợi (và phải vào trước giờ chốt).
    pub stay_days: u64,
    /// Quân công cho mỗi người có điểm của sứ quân chiếm (giữ) được châu.
    pub win_merit: u32,
    /// Server kiểm giờ (báo bắt đầu, chốt, thuế, đưa người về) mỗi bấy nhiêu giây.
    pub check_secs: u32,
    #[serde(rename = "chau")]
    pub chaus: Vec<ChauDef>,
}

impl Default for SiegeRules {
    fn default() -> Self {
        SiegeRules {
            declare_days: vec![0, 1, 2, 3, 4, 5],
            siege_day: 6,
            start_minute: 19 * 60,
            end_minute: 21 * 60,
            enter_label: "Vào Công thành".into(),
            leave_label: "Rời Công thành".into(),
            soldier: 0,
            general: 0,
            soldier_points: 1,
            general_points: 3,
            min_points: 1,
            base_level: 124,
            hp_pow: 1.0398,
            attack_pow: 1.3964,
            defense_pow: 0.5256,
            exp_permille: 500,
            tax_xu: 10_000,
            tax_xu_per_level: 1_000,
            tax_prestige: 1_000,
            leader_reward: vec![RewardItem::locked(6, 1)],
            stay_days: 3,
            win_merit: 10,
            check_secs: 5,
            chaus: Vec::new(),
        }
    }
}

/// Giai đoạn của tuần (gói Board).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum SiegePhase {
    /// Hôm nay khởi binh được.
    Declare = 0,
    /// Chưa tới giờ Công thành, hôm nay không khởi binh được.
    Waiting = 1,
    /// Đang Công thành.
    Running = 2,
    /// Công thành tuần này đã xong (đã chốt).
    Over = 3,
}

impl SiegePhase {
    pub fn id(self) -> u8 {
        self as u8
    }
}

/// Thứ trong tuần của `now` (giờ Việt Nam): 0 = thứ Hai … 6 = Chủ nhật.
pub fn weekday(now: u64) -> u8 {
    (vn_day(now) + 3).rem_euclid(7) as u8
}

/// 00:00 thứ Hai giờ Việt Nam của tuần `week` (ms).
pub fn week_start(week: i64) -> u64 {
    let monday = week * 7 - 3;
    (monday.max(0) as u64 * DAY_MS).saturating_sub(VN_OFFSET_MS)
}

impl SiegeRules {
    pub fn enabled(&self) -> bool {
        !self.chaus.is_empty()
    }

    pub fn chau(&self, id: u8) -> Option<&ChauDef> {
        self.chaus.iter().find(|c| c.id == id)
    }

    /// Châu có bản đồ `map`.
    pub fn chau_of_map(&self, map: u16) -> Option<&ChauDef> {
        self.chaus.iter().find(|c| c.map == map)
    }

    /// Quái thủ thành (chỉ hiện ở khu Công thành).
    pub fn is_guard(&self, mob: u32) -> bool {
        mob != 0 && (mob == self.soldier || mob == self.general)
    }

    /// Điểm của một trận thắng quái `mob`.
    pub fn points_of(&self, mob: u32) -> u32 {
        if mob == self.general && self.general != 0 {
            self.general_points
        } else if mob == self.soldier {
            self.soldier_points
        } else {
            0
        }
    }

    /// Lúc bắt đầu, kết thúc Công thành của tuần `week` (ms).
    pub fn start_at(&self, week: i64) -> u64 {
        week_start(week) + self.siege_day as u64 * DAY_MS + self.start_minute as u64 * MINUTE_MS
    }

    pub fn end_at(&self, week: i64) -> u64 {
        week_start(week) + self.siege_day as u64 * DAY_MS + self.end_minute as u64 * MINUTE_MS
    }

    pub fn phase(&self, now: u64) -> SiegePhase {
        let week = week_of(now);
        if now >= self.end_at(week) {
            SiegePhase::Over
        } else if now >= self.start_at(week) {
            SiegePhase::Running
        } else if self.declare_days.contains(&weekday(now)) {
            SiegePhase::Declare
        } else {
            SiegePhase::Waiting
        }
    }

    /// Tuần gần nhất đã hết Công thành lúc `now` (thuế châu tính theo tuần này).
    pub fn due_week(&self, now: u64) -> i64 {
        let week = week_of(now);
        if now >= self.end_at(week) {
            week
        } else {
            week - 1
        }
    }

    /// Thuế châu của `c` mỗi tuần: Xu quân lương, Thanh thế.
    pub fn tax_of(&self, c: &ChauDef) -> (u64, u64) {
        (
            self.tax_xu
                .saturating_add(self.tax_xu_per_level.saturating_mul(c.level as u64))
                .min(XU_MAX),
            self.tax_prestige,
        )
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.clan_siege;
    if !r.enabled() {
        return;
    }
    if r.chaus.len() > CHAU_MAX {
        out.push(format!("clan_siege: tối đa {CHAU_MAX} châu"));
    }
    let mut ids = BTreeSet::new();
    let mut maps = BTreeSet::new();
    for c in &r.chaus {
        let at = format!("clan_siege: châu {}", c.id);
        if c.id == 0 || !ids.insert(c.id) {
            out.push(format!("{at}: mã phải > 0, không trùng"));
        }
        if c.name.trim().is_empty() || c.name.chars().count() > NAME_MAX {
            out.push(format!("{at}: tên phải có, tối đa {NAME_MAX} ký tự"));
        }
        if cat.map(c.map).is_none() || !maps.insert(c.map) {
            out.push(format!(
                "{at}: bản đồ {} không có hay trùng châu khác",
                c.map
            ));
        }
        if cat.clan_camp.fixed(c.map) || cat.clan_raid.is_raid(c.map) {
            out.push(format!("{at}: bản đồ {} là Doanh Trại / ải", c.map));
        }
        match cat.npc(c.npc) {
            Some(n) if n.map == c.map => {}
            _ => out.push(format!("{at}: NPC {} phải đứng ở bản đồ {}", c.npc, c.map)),
        }
        if c.level == 0 || c.level > BASE_LEVEL_MAX {
            out.push(format!("{at}: cấp cần 1–{BASE_LEVEL_MAX}"));
        }
        if c.xu_khoa_percent > PERCENT_MAX || c.stone_percent > PERCENT_MAX {
            out.push(format!(
                "{at}: xu_khoa_percent, stone_percent tối đa {PERCENT_MAX}"
            ));
        }
        if c.raid_turns > TURNS_MAX || c.warlord_turns > TURNS_MAX {
            out.push(format!(
                "{at}: raid_turns, warlord_turns tối đa {TURNS_MAX}"
            ));
        }
        for mob in [r.soldier, r.general] {
            if mob != 0 && !cat.spawns.iter().any(|s| s.map == c.map && s.mob == mob) {
                out.push(format!(
                    "{at}: quái {mob} cần ít nhất một spawn ở bản đồ {}",
                    c.map
                ));
            }
        }
    }
    if r.declare_days.is_empty() || r.declare_days.iter().any(|&d| d >= r.siege_day) {
        out.push("clan_siege: declare_days cần ít nhất một ngày, mọi ngày trước siege_day".into());
    }
    if r.siege_day > 6 {
        out.push("clan_siege: siege_day cần 0–6 (0 = thứ Hai)".into());
    }
    if r.start_minute >= r.end_minute || r.end_minute > 24 * 60 {
        out.push("clan_siege: cần start_minute < end_minute ≤ 1440".into());
    }
    for (what, label) in [
        ("enter_label", &r.enter_label),
        ("leave_label", &r.leave_label),
    ] {
        if label.trim().is_empty() || label.chars().count() > NAME_MAX {
            out.push(format!(
                "clan_siege: {what} phải có, tối đa {NAME_MAX} ký tự"
            ));
        }
    }
    if r.enter_label == r.leave_label {
        out.push("clan_siege: enter_label phải khác leave_label".into());
    }
    for (what, mob) in [("soldier", r.soldier), ("general", r.general)] {
        if mob == 0 || cat.mob(mob).is_none() {
            out.push(format!(
                "clan_siege: {what} {mob} không có (tắt 12 châu: bỏ hết [[clan_siege.chau]])"
            ));
        }
    }
    if r.soldier == r.general {
        out.push("clan_siege: general phải khác soldier".into());
    }
    if [r.soldier, r.general].iter().any(|&m| {
        m != 0 && (m == cat.clan_raid.mob || m == cat.clan_raid.chief || m == cat.clan_raid.warlord)
    }) {
        out.push("clan_siege: quái thủ thành phải khác quái Tiễu phỉ".into());
    }
    if [r.soldier_points, r.general_points]
        .iter()
        .any(|&p| p == 0 || p > POINTS_MAX)
        || r.min_points > POINTS_MAX
    {
        out.push(format!(
            "clan_siege: soldier_points, general_points cần 1–{POINTS_MAX}, min_points tối đa {POINTS_MAX}"
        ));
    }
    if r.base_level == 0 || r.base_level > BASE_LEVEL_MAX {
        out.push(format!("clan_siege: base_level cần 1–{BASE_LEVEL_MAX}"));
    }
    for (what, p) in [
        ("hp_pow", r.hp_pow),
        ("attack_pow", r.attack_pow),
        ("defense_pow", r.defense_pow),
    ] {
        if !(0.0..=3.0).contains(&p) {
            out.push(format!("clan_siege: {what} cần 0–3"));
        }
    }
    if r.exp_permille > 10_000 {
        out.push("clan_siege: exp_permille tối đa 10000".into());
    }
    if [r.tax_xu, r.tax_xu_per_level, r.tax_prestige]
        .iter()
        .any(|&v| v > XU_MAX)
    {
        out.push(format!(
            "clan_siege: tax_xu, tax_xu_per_level, tax_prestige tối đa {XU_MAX}"
        ));
    }
    if r.leader_reward.len() > REWARD_ITEMS_MAX {
        out.push(format!(
            "clan_siege: leader_reward: quà tối đa {REWARD_ITEMS_MAX} món"
        ));
    }
    for &crate::items::RewardItem { item, qty, .. } in &r.leader_reward {
        if cat.item(item).is_none() || qty == 0 {
            out.push(format!(
                "clan_siege: leader_reward: quà {item} không có hay số lượng 0"
            ));
        }
    }
    if r.stay_days > STAY_DAYS_MAX {
        out.push(format!("clan_siege: stay_days tối đa {STAY_DAYS_MAX}"));
    }
    if r.win_merit > POINTS_MAX {
        out.push(format!("clan_siege: win_merit tối đa {POINTS_MAX}"));
    }
    if r.check_secs == 0 || r.check_secs > 60 {
        out.push("clan_siege: check_secs cần 1–60".into());
    }
}

/// Quái thủ thành `mob` mang cấp map `level` của châu: chỉ số khai ở `base_level` nhân `(level / base_level)^pow`; không
/// Xu gốc, không rơi đồ (như ải Tiễu phỉ) [project đặt].
pub fn mob_for(r: &SiegeRules, mob: &MobDef, level: u16) -> MobDef {
    let k = level.max(1) as f64 / r.base_level.max(1) as f64;
    let scale = |v: u32, p: f64| (v as f64 * k.powf(p)).round().min(u32::MAX as f64) as u32;
    MobDef {
        level: level.max(1),
        hp: scale(mob.hp, r.hp_pow).max(1),
        attack: scale(mob.attack, r.attack_pow).max(1),
        defense: scale(mob.defense, r.defense_pow),
        exp: None,
        xu: 0,
        drops: Vec::new(),
        drop_one: false,
        ..mob.clone()
    }
}

/// Một châu sứ quân đang giữ.
#[derive(Debug, Clone, Default, PartialEq, Eq, Serialize, Deserialize)]
pub struct Hold {
    pub chau: u8,
    /// Lúc chiếm (ms).
    pub since: u64,
    /// Lúc chốt gần nhất (thuế tuần gần nhất): thành viên vào sau giờ này chưa có quyền lợi.
    pub locked_at: u64,
    /// Tuần đã trả thuế châu (và quà Chủ soái) gần nhất.
    pub taxed_week: i64,
}

/// Quà Chủ soái của một tuần giữ châu còn chờ gửi (thuế đã cộng trong sổ): server chỉ gửi sau khi sổ đã ghi.
#[derive(Debug, Clone, Default, PartialEq, Eq, Serialize, Deserialize)]
pub struct SiegeMail {
    pub character: i64,
    pub chau: u8,
    pub week: i64,
    pub xu: u64,
    pub prestige: u64,
}

impl SiegeMail {
    /// Khoá thư: mỗi châu một thư mỗi tuần.
    pub fn key(&self, clan: u32) -> String {
        format!(
            "clan-siege:{clan}:{}:{}:{}",
            self.week, self.chau, self.character
        )
    }
}

/// Công thành trong tài liệu sứ quân.
#[derive(Debug, Clone, Default, PartialEq, Eq, Serialize, Deserialize)]
#[serde(default)]
pub struct SiegeState {
    /// Tuần của lần khởi binh (`week_of`) và châu (0 = chưa khởi binh / đã huỷ).
    pub week: i64,
    pub chau: u8,
    /// Điểm của sứ quân, lúc đạt số điểm đó (bằng điểm thì đạt trước giữ châu), điểm từng người.
    pub points: u32,
    pub reached_at: u64,
    pub fighters: BTreeMap<i64, u32>,
    /// Đã báo bắt đầu trên kênh sứ quân; đã chốt.
    pub announced: bool,
    pub settled: bool,
    pub holds: Vec<Hold>,
    pub unpaid: Vec<SiegeMail>,
}

impl SiegeState {
    /// Châu đang khởi binh tuần `week` (0 = không).
    pub fn declared(&self, week: i64) -> u8 {
        if self.week == week {
            self.chau
        } else {
            0
        }
    }

    pub fn holds(&self, chau: u8) -> bool {
        self.holds.iter().any(|h| h.chau == chau)
    }
}

/// Một dòng của bảng 12 châu (`sqb` của game gốc, thêm số của bản làm lại).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct BoardRow {
    pub id: u8,
    pub name: String,
    pub level: u16,
    pub map: u16,
    /// Sứ quân giữ (0 = chưa có chủ).
    pub holder: u32,
    pub holder_name: String,
    pub holder_flag: u8,
    /// Số sứ quân khởi binh tuần này, điểm cao nhất của các sứ quân đó.
    pub declared: u8,
    pub best: u32,
    pub xu_khoa_percent: u32,
    pub stone_percent: u32,
    pub raid_turns: u8,
    pub warlord_turns: u8,
}

/// Bảng 12 châu như người xem thấy.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Board {
    pub phase: SiegePhase,
    pub start_at: u64,
    pub end_at: u64,
    pub rows: Vec<BoardRow>,
    /// Châu sứ quân mình khởi binh tuần này (0 = chưa), điểm sứ quân, điểm của mình.
    pub mine: u8,
    pub clan_points: u32,
    pub my_points: u32,
    pub in_clan: bool,
    pub leader: bool,
}

/// Vé một trận với quái thủ thành: tuần, châu, quái lúc thách đấu.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct SiegeTicket {
    pub week: i64,
    pub chau: u8,
    pub mob: u32,
}

#[derive(Debug, Clone)]
pub struct SiegeChallenge {
    pub mob: MobDef,
    pub ticket: SiegeTicket,
}

/// Một trận thắng tính điểm: điểm vừa cộng, điểm sứ quân, điểm của người đánh.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct SiegeWin {
    pub clan: u32,
    pub chau: String,
    pub points: u32,
    pub total: u32,
    pub mine: u32,
}

/// Quyền lợi giữ châu của một thành viên (đã đủ ngày ở sứ quân, vào trước giờ chốt).
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct Perks {
    /// +% Xu khóa nhặt được (cộng các châu).
    pub xu_khoa_percent: u32,
    /// Tỉ lệ dòng Đá (%, lấy châu cao nhất; 0 = như thường).
    pub stone_percent: u32,
}

/// Việc của [`Book::siege_tick`].
#[derive(Debug, Clone, Default)]
pub struct SiegeTick {
    /// Sứ quân đổi (`save`) và dòng kênh (`says`): server ghi qua `write::commit` rồi `apply`.
    pub plan: Plan,
    /// Vừa chốt (21:00): server đưa người còn ở khu Công thành về khu thường.
    pub ended: bool,
}

/// Thư "Thưởng giữ châu" của Hệ Thống [project đặt theo mẫu "Thưởng Tiễu phỉ"]: thuế đã vào quỹ, quà khoá giao dịch trừ món đặt không khoá.
pub fn reward_mail(cat: &Catalog, clan: &str, m: &SiegeMail, text: Translate) -> NewMail {
    let chau = cat
        .clan_siege
        .chau(m.chau)
        .map(|c| c.name.clone())
        .unwrap_or_default();
    let body = ClanMail::SiegeBody {
        clan: clan.to_string(),
        chau,
        xu: m.xu,
        prestige: m.prestige,
    };
    let mut mail = NewMail::system(
        text(&MailText::Sender),
        text(&ClanMail::SiegeTitle),
        text(&body),
    );
    mail.items = cat
        .clan_siege
        .leader_reward
        .iter()
        .map(|r| MailItem::grant(cat, r.grant()))
        .collect();
    mail.clamped()
}

/// Lượt Tiễu phỉ, Phỉ tướng thêm mỗi tuần của sứ quân `c` nhờ các châu đang giữ.
pub(super) fn extra_turns(cat: &Catalog, c: &Clan) -> (u8, u8) {
    let r = &cat.clan_siege;
    c.siege
        .holds
        .iter()
        .filter_map(|h| r.chau(h.chau))
        .fold((0u8, 0u8), |(a, b), d| {
            (
                a.saturating_add(d.raid_turns),
                b.saturating_add(d.warlord_turns),
            )
        })
}

/// Thành viên vào sứ quân lúc `joined_at` có quyền lợi của châu chốt lúc `locked_at` vào `now`: vào sứ quân trước giờ chốt
/// và đã ở đủ `stay_days` ngày.
fn eligible(r: &SiegeRules, joined_at: u64, locked_at: u64, now: u64) -> bool {
    joined_at <= locked_at && now >= joined_at.saturating_add(r.stay_days * DAY_MS)
}

/// Cộng quyền lợi các châu `holds` (`(châu, lúc chốt)`) mà thành viên vào lúc `joined_at` được hưởng.
fn perks_of(
    r: &SiegeRules,
    joined_at: u64,
    holds: impl Iterator<Item = (u8, u64)>,
    now: u64,
) -> Perks {
    holds
        .filter(|&(_, locked_at)| eligible(r, joined_at, locked_at, now))
        .filter_map(|(chau, _)| r.chau(chau))
        .fold(Perks::default(), |p, d| Perks {
            xu_khoa_percent: p.xu_khoa_percent.saturating_add(d.xu_khoa_percent),
            stone_percent: p.stone_percent.max(d.stone_percent),
        })
}

/// Quyền lợi giữ châu của `character` theo bảng không khoá (`sync.rs`), như [`Book::siege_perks`]: server đọc ở mỗi lần
/// nhặt Xu khóa, mỗi trận thắng quái, không lấy khoá sổ.
pub fn view_perks(view: &super::TacticView, r: &SiegeRules, character: i64, now: u64) -> Perks {
    let (Some(s), Some(&joined_at)) = (view.by_member.get(&character), view.joined.get(&character))
    else {
        return Perks::default();
    };
    perks_of(r, joined_at, s.holds.iter().copied(), now)
}

impl Book {
    /// Sứ quân đang giữ châu `chau`.
    pub fn siege_holder(&self, chau: u8) -> Option<&Clan> {
        self.clans.values().find(|c| c.siege.holds(chau))
    }

    /// Bảng 12 châu (lệnh 31) như `viewer` thấy.
    pub fn siege_board(&self, cat: &Catalog, viewer: i64, now: u64) -> Board {
        let r = &cat.clan_siege;
        let week = week_of(now);
        let rows = r
            .chaus
            .iter()
            .map(|d| {
                let holder = self.siege_holder(d.id);
                let declarers: Vec<&Clan> = self
                    .clans
                    .values()
                    .filter(|c| !c.disbanding() && c.siege.declared(week) == d.id)
                    .collect();
                BoardRow {
                    id: d.id,
                    name: d.name.clone(),
                    level: d.level,
                    map: d.map,
                    holder: holder.map_or(0, |c| c.id),
                    holder_name: holder.map(|c| c.name.clone()).unwrap_or_default(),
                    holder_flag: holder.map_or(0, |c| c.flag),
                    declared: declarers.len().min(u8::MAX as usize) as u8,
                    best: declarers.iter().map(|c| c.siege.points).max().unwrap_or(0),
                    xu_khoa_percent: d.xu_khoa_percent,
                    stone_percent: d.stone_percent,
                    raid_turns: d.raid_turns,
                    warlord_turns: d.warlord_turns,
                }
            })
            .collect();
        let mine = self.clan_of(viewer);
        let declared = mine.map_or(0, |c| c.siege.declared(week));
        Board {
            phase: r.phase(now),
            start_at: r.start_at(week),
            end_at: r.end_at(week),
            rows,
            mine: declared,
            clan_points: mine.filter(|_| declared != 0).map_or(0, |c| c.siege.points),
            my_points: mine
                .filter(|_| declared != 0)
                .and_then(|c| c.siege.fighters.get(&viewer).copied())
                .unwrap_or(0),
            in_clan: mine.is_some(),
            leader: mine
                .and_then(|c| c.member(viewer))
                .is_some_and(|m| m.role >= DECLARE_ROLE),
        }
    }

    /// Khởi binh (lệnh 30, `chau` > 0: khởi binh hay đổi sang châu này) hay huỷ khởi binh (`chau` = 0) [Đo code `sqc.a(i,x)`].
    /// Chủ soái, trong ngày khởi binh, trước giờ Công thành.
    pub fn siege_declare(
        &self,
        cat: &Catalog,
        actor: i64,
        chau: u8,
        now: u64,
    ) -> Result<Plan, GameError> {
        let r = &cat.clan_siege;
        if !r.enabled() {
            return Err(ClanError::NotYet.into());
        }
        let (mut c, role) = self.mine(actor, now)?;
        if role < DECLARE_ROLE {
            return Err(ClanError::SiegeNeedLeader.into());
        }
        if c.disbanding() {
            return Err(ClanError::Disbanding.into());
        }
        if r.phase(now) != SiegePhase::Declare {
            return Err(ClanError::SiegeClosed.into());
        }
        let week = week_of(now);
        // Tuần trước chưa chốt (server tắt qua giờ kết thúc): khởi binh mới sẽ xoá điểm tuần trước, nên chờ việc nền chốt
        // (lần kiểm đầu sau khi server chạy lại, vài giây).
        if c.siege.chau != 0 && !c.siege.settled && c.siege.week < week {
            return Err(ClanError::SiegeSettling.into());
        }
        let current = c.siege.declared(week);
        let name = c.member(actor).map(|m| m.name.clone()).unwrap_or_default();
        let id = c.id;
        let (notice, say, log) = if chau == 0 {
            let def = r.chau(current).ok_or(ClanError::SiegeNotDeclared)?;
            let chau = def.name.clone();
            c.siege.chau = 0;
            (
                ClanNotice::SiegeCancelled { chau: chau.clone() },
                ClanSay::SiegeCancelled {
                    name: name.clone(),
                    chau: chau.clone(),
                },
                ClanLog::SiegeCancelled { name, chau },
            )
        } else {
            let def = r.chau(chau).ok_or(ClanError::NoSuchChau)?;
            if current == chau {
                return Err(ClanError::SiegeAlready {
                    chau: def.name.clone(),
                }
                .into());
            }
            let s = &mut c.siege;
            (s.week, s.chau, s.points, s.reached_at) = (week, chau, 0, 0);
            s.fighters.clear();
            (s.announced, s.settled) = (false, false);
            let chau = def.name.clone();
            (
                ClanNotice::SiegeDeclared { chau: chau.clone() },
                ClanSay::SiegeDeclared {
                    name: name.clone(),
                    chau: chau.clone(),
                },
                ClanLog::SiegeDeclared { name, chau },
            )
        };
        c.log(now, log);
        let mut plan = Plan::saving(c);
        plan.says.push((id, say));
        Ok(plan.notice(notice))
    }

    /// Vào khu Công thành của bản đồ `map` (dòng `enter_label` của NPC châu): sứ quân của `character` khởi binh châu này
    /// tuần này và đang trong giờ Công thành. Trả mã sứ quân (khu của sứ quân đó).
    pub fn siege_room(
        &self,
        cat: &Catalog,
        character: i64,
        map: u16,
        now: u64,
    ) -> Result<u32, GameError> {
        let r = &cat.clan_siege;
        if !r.enabled() {
            return Err(ClanError::NotYet.into());
        }
        let def = r.chau_of_map(map).ok_or(ClanError::NoSuchChau)?;
        let c = self.clan_of(character).ok_or(ClanError::NotInClan)?;
        // Như bảng (sứ quân đang giải tán không tính khởi binh) và lúc chốt (không chiếm được châu).
        if c.disbanding() {
            return Err(ClanError::Disbanding.into());
        }
        if c.siege.declared(week_of(now)) != def.id {
            return Err(ClanError::SiegeNotHere {
                chau: def.name.clone(),
            }
            .into());
        }
        if r.phase(now) != SiegePhase::Running || c.siege.settled {
            return Err(ClanError::SiegeNotRunning.into());
        }
        Ok(c.id)
    }

    /// Thách đấu quái thủ thành `mob` ở bản đồ `map` (người gọi đã kiểm đang ở khu Công thành): như [`Book::siege_room`],
    /// đúng quái thủ thành. Quái mang cấp map của châu; vé cho [`Book::siege_won`].
    pub fn siege_fight(
        &self,
        cat: &Catalog,
        character: i64,
        map: u16,
        mob: u32,
        now: u64,
    ) -> Result<SiegeChallenge, GameError> {
        let r = &cat.clan_siege;
        self.siege_room(cat, character, map, now)?;
        let def = r.chau_of_map(map).ok_or(ClanError::NoSuchChau)?;
        if !r.is_guard(mob) {
            return Err(ClanError::SiegeWrongMob.into());
        }
        let base = cat.mob(mob).ok_or(ClanError::SiegeWrongMob)?;
        Ok(SiegeChallenge {
            mob: mob_for(r, base, def.level),
            ticket: SiegeTicket {
                week: week_of(now),
                chau: def.id,
                mob,
            },
        })
    }

    /// Một trận thắng quái thủ thành của `character` thách đấu bằng `ticket`: cộng điểm cho sứ quân và người đánh (đổi
    /// trong bộ nhớ, việc nền ghi). `None` khi trận không tính: hết giờ Công thành (đã chốt), sứ quân huỷ hay đổi châu,
    /// người đánh đã rời sứ quân.
    pub fn siege_won(
        &mut self,
        cat: &Catalog,
        character: i64,
        ticket: SiegeTicket,
        now: u64,
    ) -> Option<SiegeWin> {
        let r = &cat.clan_siege;
        let id = *self.index.get(&character)?;
        let c = self.clans.get_mut(&id)?;
        let s = &mut c.siege;
        if s.declared(ticket.week) != ticket.chau || s.settled || now >= r.end_at(ticket.week) {
            return None;
        }
        let points = r.points_of(ticket.mob);
        if points == 0 {
            return None;
        }
        s.points = s.points.saturating_add(points);
        s.reached_at = now;
        let mine = s.fighters.entry(character).or_insert(0);
        *mine = mine.saturating_add(points);
        let mine = *mine;
        let total = s.points;
        self.dirty.insert(id);
        Some(SiegeWin {
            clan: id,
            chau: r
                .chau(ticket.chau)
                .map(|d| d.name.clone())
                .unwrap_or_default(),
            points,
            total,
            mine,
        })
    }

    /// Còn ở khu Công thành được không (vào game lại, đổi sứ quân, hết giờ): như [`Book::siege_room`].
    pub fn siege_may_stay(&self, cat: &Catalog, character: i64, map: u16, now: u64) -> bool {
        self.siege_room(cat, character, map, now).is_ok()
    }

    /// Quyền lợi giữ châu của `character` lúc `now`.
    pub fn siege_perks(&self, cat: &Catalog, character: i64, now: u64) -> Perks {
        let r = &cat.clan_siege;
        let Some(c) = self.clan_of(character) else {
            return Perks::default();
        };
        let Some(m) = c.member(character) else {
            return Perks::default();
        };
        perks_of(
            r,
            m.joined_at,
            c.siege.holds.iter().map(|h| (h.chau, h.locked_at)),
            now,
        )
    }

    /// Việc nền có gì phải làm lúc `now` không (không chép sổ khi không có): báo bắt đầu, chốt, thuế.
    fn siege_due(&self, r: &SiegeRules, now: u64) -> bool {
        let week = week_of(now);
        let running = r.phase(now) == SiegePhase::Running;
        let due = r.due_week(now);
        self.clans
            .values()
            .filter(|c| !self.suspect.contains(&c.id))
            .any(|c| {
                let s = &c.siege;
                (running && s.declared(week) != 0 && !s.announced && !s.settled)
                    || (s.chau != 0 && !s.settled && now >= r.end_at(s.week))
                    || (!c.disbanding()
                        && s.holds
                            .iter()
                            .any(|h| h.taxed_week < due && r.chau(h.chau).is_some()))
            })
    }

    /// Việc nền: báo Công thành bắt đầu; chốt các tuần đã hết giờ (sứ quân nhiều điểm nhất giữ châu); thuế châu và quà Chủ
    /// soái cho mọi châu có chủ, mỗi tuần một lần. Không đổi sổ: trả `Plan` (các sứ quân đổi, dòng kênh), server ghi qua
    /// `write::commit` rồi mới `apply`. Chốt và thuế nằm cùng tài liệu với dấu đã làm (`settled`, `taxed_week`), nên ghi lỗi
    /// rồi tính lại không trả hai lần. Sứ quân chưa rõ (`sync.rs`) không đụng tới: châu có sứ quân chưa rõ chờ lần sau.
    pub fn siege_tick(&self, cat: &Catalog, now: u64) -> SiegeTick {
        let r = &cat.clan_siege;
        let mut t = SiegeTick::default();
        if !r.enabled() || !self.siege_due(r, now) {
            return t;
        }
        let week = week_of(now);
        let mut clans = self.clans.clone();
        let mut changed = BTreeSet::new();
        let mut says = Vec::new();
        if r.phase(now) == SiegePhase::Running {
            for c in clans.values_mut() {
                if self.suspect.contains(&c.id) {
                    continue;
                }
                let s = &mut c.siege;
                let chau = s.declared(week);
                if chau == 0 || s.announced || s.settled {
                    continue;
                }
                s.announced = true;
                if let Some(d) = r.chau(chau) {
                    says.push((
                        c.id,
                        ClanSay::SiegeStarted {
                            chau: d.name.clone(),
                        },
                    ));
                }
                changed.insert(c.id);
            }
        }
        // Châu đã khởi binh mà không còn trong `[clan_siege]` (world.toml bỏ hay đổi mã): chốt không ai thắng, không thì sứ
        // quân đó bị "đang chốt tuần trước" mãi.
        for c in clans.values_mut() {
            let s = &mut c.siege;
            if s.chau != 0
                && !s.settled
                && now >= r.end_at(s.week)
                && r.chau(s.chau).is_none()
                && !self.suspect.contains(&c.id)
            {
                s.settled = true;
                changed.insert(c.id);
            }
        }
        let due: BTreeSet<i64> = clans
            .values()
            .filter(|c| c.siege.chau != 0 && !c.siege.settled && now >= r.end_at(c.siege.week))
            .map(|c| c.siege.week)
            .collect();
        for w in due {
            t.ended |= settle(
                &mut clans,
                &self.suspect,
                r,
                w,
                now,
                &mut says,
                &mut changed,
            );
        }
        let due = r.due_week(now);
        // Châu còn sứ quân khởi binh chưa chốt tới tuần `due` (chốt để lần sau vì có sứ quân chưa rõ): chưa thu thuế, chốt
        // xong người giữ mới (có thể khác) mới thu, không thu hai lần một tuần.
        let unsettled: BTreeSet<u8> = clans
            .values()
            .filter(|c| c.siege.chau != 0 && !c.siege.settled && c.siege.week <= due)
            .map(|c| c.siege.chau)
            .collect();
        for c in clans.values_mut() {
            if c.disbanding() || self.suspect.contains(&c.id) {
                continue;
            }
            let leader = c.leader().map(|m| m.id);
            let mut paid = Vec::new();
            for h in c
                .siege
                .holds
                .iter_mut()
                .filter(|h| h.taxed_week < due && !unsettled.contains(&h.chau))
            {
                let Some(d) = r.chau(h.chau) else {
                    continue;
                };
                let (xu, prestige) = r.tax_of(d);
                (h.taxed_week, h.locked_at) = (due, now);
                paid.push((d.name.clone(), d.id, xu, prestige));
            }
            for (chau, id, xu, prestige) in paid {
                c.fund = c.fund.saturating_add(xu);
                c.prestige = c.prestige.saturating_add(prestige);
                c.log(
                    now,
                    ClanLog::SiegeTax {
                        chau: chau.clone(),
                        xu,
                        prestige,
                    },
                );
                says.push((c.id, ClanSay::SiegeTax { chau, xu, prestige }));
                if let Some(character) = leader {
                    c.siege.unpaid.push(SiegeMail {
                        character,
                        chau: id,
                        week: due,
                        xu,
                        prestige,
                    });
                }
                changed.insert(c.id);
            }
        }
        t.plan = Plan {
            save: changed.iter().filter_map(|id| clans.remove(id)).collect(),
            says,
            ..Plan::default()
        };
        t
    }

    /// Quà Chủ soái còn chờ của mọi sứ quân: `(mã sứ quân, tên, thư)`.
    pub fn siege_unpaid(&self) -> Vec<(u32, String, Vec<SiegeMail>)> {
        self.clans
            .values()
            .filter(|c| !c.siege.unpaid.is_empty())
            .map(|c| (c.id, c.name.clone(), c.siege.unpaid.clone()))
            .collect()
    }

    /// Các thư `paid` của sứ quân `clan` đã gửi (hay đã có từ trước): bỏ khỏi danh sách chờ, việc nền ghi sau.
    pub fn siege_paid(&mut self, clan: u32, paid: &[SiegeMail]) {
        let Some(c) = self.clans.get_mut(&clan) else {
            return;
        };
        let before = c.siege.unpaid.len();
        c.siege.unpaid.retain(|m| !paid.contains(m));
        if c.siege.unpaid.len() != before {
            self.dirty.insert(clan);
        }
    }

    /// Tab "12 châu" của Bảng xếp hạng: mỗi châu một dòng `(châu, sứ quân giữ hay None)` theo thứ tự `[clan_siege]`.
    pub fn siege_ranking<'a>(&'a self, cat: &'a Catalog) -> Vec<(&'a ChauDef, Option<&'a Clan>)> {
        cat.clan_siege
            .chaus
            .iter()
            .map(|d| (d, self.siege_holder(d.id)))
            .collect()
    }
}

/// Chốt tuần `week` trên bản sao `clans` của sổ: từng châu, sứ quân khởi binh có điểm cao nhất (≥ `min_points`; bằng điểm
/// thì đạt trước, rồi mã nhỏ) giữ châu; không ai đủ điểm thì chủ cũ giữ. Mọi sứ quân khởi binh châu đó tuần đó thành đã chốt.
/// Châu có sứ quân chưa rõ (`suspect`: khởi binh hay đang giữ) để lần sau. `true` khi đã chốt ít nhất một châu.
fn settle(
    clans: &mut BTreeMap<u32, Clan>,
    suspect: &BTreeSet<u32>,
    r: &SiegeRules,
    week: i64,
    now: u64,
    says: &mut Vec<(u32, ClanSay)>,
    changed: &mut BTreeSet<u32>,
) -> bool {
    let mut any = false;
    for d in &r.chaus {
        let declarers: Vec<u32> = clans
            .values()
            .filter(|c| c.siege.week == week && c.siege.chau == d.id && !c.siege.settled)
            .map(|c| c.id)
            .collect();
        if declarers.is_empty() {
            continue;
        }
        let old = clans.values().find(|c| c.siege.holds(d.id)).map(|c| c.id);
        if declarers
            .iter()
            .chain(old.iter())
            .any(|id| suspect.contains(id))
        {
            continue;
        }
        any = true;
        let winner = clans
            .values()
            .filter(|c| declarers.contains(&c.id) && !c.disbanding())
            .filter(|c| c.siege.points >= r.min_points.max(1))
            .min_by(|a, b| {
                b.siege
                    .points
                    .cmp(&a.siege.points)
                    .then(a.siege.reached_at.cmp(&b.siege.reached_at))
                    .then(a.id.cmp(&b.id))
            })
            .map(|c| (c.id, c.name.clone()));
        if let Some((win, win_name)) = &winner {
            if old != Some(*win) {
                if let Some(o) = old.and_then(|o| clans.get_mut(&o)) {
                    o.siege.holds.retain(|h| h.chau != d.id);
                    o.log(
                        now,
                        ClanLog::SiegeLost {
                            chau: d.name.clone(),
                            by: win_name.clone(),
                        },
                    );
                    says.push((
                        o.id,
                        ClanSay::SiegeLost {
                            chau: d.name.clone(),
                            by: win_name.clone(),
                        },
                    ));
                    changed.insert(o.id);
                }
            }
        }
        for id in declarers {
            let Some(c) = clans.get_mut(&id) else {
                continue;
            };
            c.siege.settled = true;
            changed.insert(id);
            let points = c.siege.points;
            let chau = d.name.clone();
            if winner.as_ref().is_some_and(|(w, _)| *w == id) {
                let kept = old == Some(id);
                if !kept {
                    c.siege.holds.push(Hold {
                        chau: d.id,
                        since: now,
                        locked_at: 0,
                        taxed_week: i64::MIN,
                    });
                }
                let fighters: Vec<i64> = c
                    .siege
                    .fighters
                    .iter()
                    .filter(|(_, &p)| p > 0)
                    .map(|(&k, _)| k)
                    .collect();
                for k in fighters {
                    if let Some(m) = c.member_mut(k) {
                        m.merit_week = m.merit_week.saturating_add(r.win_merit);
                        m.merit_total = m.merit_total.saturating_add(r.win_merit as u64);
                    }
                }
                let (log, say) = if kept {
                    (
                        ClanLog::SiegeKept {
                            chau: chau.clone(),
                            points,
                        },
                        ClanSay::SiegeKept { chau, points },
                    )
                } else {
                    (
                        ClanLog::SiegeWon {
                            chau: chau.clone(),
                            points,
                        },
                        ClanSay::SiegeWon { chau, points },
                    )
                };
                c.log(now, log);
                says.push((id, say));
            } else {
                c.log(
                    now,
                    ClanLog::SiegeFailed {
                        chau: chau.clone(),
                        points,
                    },
                );
                says.push((id, ClanSay::SiegeFailed { chau, points }));
            }
        }
    }
    any
}
