//! Tiễu phỉ và Phỉ tướng: lượt đánh phỉ của cả sứ quân ở Sơn Trại M27 (docs/rules/clan.md#tiễu-phỉ,
//! docs/rules/clan.md#phỉ-tướng). `[clan_raid]` của `data/world.toml`. Số đo của game gốc: docs/app/events/23-danh-phi.md
//! (DP1, DP2); Phỉ tướng chỉ có câu nhật ký, kênh (22-su-quan.md), số là project đặt.
//!
//! Lượt đang chạy nằm trong tài liệu sứ quân ([`RaidWeek::current`]). Khởi binh và thách đấu đi qua [`Plan`] (ghi rồi
//! mới đổi sổ: khởi động lại server không cho đánh quá `battles` trận); trận thắng, hết giờ đổi sổ trong bộ nhớ như trận
//! thắng thường ([`Book::battle_won`]): server ghi ngay khi phá ải và khi lượt kết thúc, còn lại theo việc nền. Thư
//! thưởng chờ trong [`RaidWeek::unpaid`] tới khi sổ đã ghi, gửi kèm khoá nên không gửi hai lần.

use std::collections::BTreeMap;

use serde::{Deserialize, Serialize};
use strum::EnumIter;

use super::camp::TacticEffect;
use super::{Book, Clan, ClanError, ClanLog, ClanMail, ClanNotice, ClanSay, Plan, Role};
use crate::action::{GameError, Outcome, Translate};
use crate::common::time::{MINUTE_MS, SECOND_MS};
use crate::data::{Catalog, MobDef, NAME_MAX, REWARD_ITEMS_MAX, XU_MAX};
use crate::events::{self, GameEvent};
use crate::items::RewardItem;
use crate::mail::{MailItem, MailText, NewMail};
use crate::model::Player;

/// Mã mục tiêu tuần "Phá hết một lượt Tiễu phỉ" (`sqac.b(3)`). [Đo code]
pub const GOAL_RAID: u8 = 3;
/// Mục tiêu của mục 3: phá hết 1 lượt. [Đo gói DP1 `(3, 0, 1, 0)`, guild.jsonl:313 `(3, 2, 1, 2)`]
pub const GOAL_RAID_TARGET: u64 = 1;
/// Chức thấp nhất được khởi binh. [Đo gói DP1: lời Quân Sư Trại "Thống lĩnh trở lên mới được khởi binh"]
pub const STARTER_ROLE: Role = Role::Commander;
/// Trận mỗi người một lượt tối đa (gói chỉ có `u8`).
const BATTLES_MAX: u8 = 100;
/// Phút một lượt tối đa (một ngày).
const MINUTES_MAX: u32 = 24 * 60;
/// Cấp chỉ số khai của quái ải tối đa (bằng cấp tối đa lớn nhất của bảng EXP).
const BASE_LEVEL_MAX: u16 = 1000;
/// Khí lực Phỉ tướng tối đa (kiểm dữ liệu).
const WARLORD_HITS_MAX: u32 = 100_000;

/// Loại lượt (`sqz.f`; `sqac.c(1)` = "Phỉ tướng", số khác = "Tiễu phỉ"). [Đo code]
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq, Serialize, Deserialize, EnumIter)]
pub enum RaidKind {
    #[default]
    Bandits = 0,
    /// Phỉ tướng: một "ải" là khí lực chung của Phỉ tướng (docs/rules/clan.md#phỉ-tướng).
    Warlord = 1,
}

impl RaidKind {
    pub fn id(self) -> u8 {
        self as u8
    }
}

/// `[clan_raid]`. `map` 0 là tắt: dòng của Quân Sư, Tiên Phong báo "chưa mở".
#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct RaidRules {
    /// Bản đồ ải (game gốc M27 "Sơn Trại") và chỗ tới khi vào (chân nhân vật).
    pub map: u16,
    pub enter_x: u16,
    pub enter_y: u16,
    /// NPC và dòng khởi binh (game gốc: 165 Quân Sư Trại, "Tiễu phỉ").
    pub start_npc: u32,
    pub start_label: String,
    /// NPC và dòng vào ải (game gốc: 166 Tiên Phong Trại, "Vào ải").
    pub gate_npc: u32,
    pub gate_label: String,
    /// Quái của các ải (game gốc `mob49003` "Sơn Tặc") và Thủ lĩnh phỉ ở sào huyệt (0: không có sào huyệt).
    pub mob: u32,
    pub chief: u32,
    /// Số quái mỗi ải, cả sứ quân đánh chung.
    pub stages: Vec<u32>,
    /// Cấp của chỉ số khai ở `[[mob]]` của `mob`, `chief`; quái trong trận mang cấp người đánh, chỉ số nhân
    /// `(cấp / base_level)^…_pow`.
    pub base_level: u16,
    pub hp_pow: f64,
    pub attack_pow: f64,
    pub defense_pow: f64,
    /// Phút một lượt kể từ lúc khởi binh.
    pub minutes: u32,
    /// Trận mỗi người một lượt, tính chung mọi ải (thách đấu là tính).
    pub battles: u8,
    /// Lượt Tiễu phỉ mỗi tuần (thêm Binh pháp `raid_turns`).
    pub weekly: u8,
    /// Lượt Phỉ tướng mỗi tuần (thêm Binh pháp `warlord_turns`) và cấp sứ quân cần.
    pub warlord_weekly: u8,
    pub warlord_clan_level: u8,
    /// Phỉ tướng: quái (0: tắt, dòng `warlord_label` của `start_npc` báo "chưa mở") và chữ dòng khởi binh.
    pub warlord: u32,
    pub warlord_label: String,
    /// Khí lực chung của Phỉ tướng: mỗi trận thắng của cả sứ quân trừ 1, về 0 là hạ.
    pub warlord_hits: u32,
    /// Phút một lượt Phỉ tướng, trận mỗi người một lượt (thách đấu là tính).
    pub warlord_minutes: u32,
    pub warlord_battles: u8,
    /// Hạ Phỉ tướng: Thanh thế, quân lương của sứ quân; quân công mỗi người đã đánh (thêm % Binh pháp `warlord_merit`).
    pub warlord_prestige: u64,
    pub warlord_fund: u64,
    pub warlord_merit: u32,
    /// Quà trong thư "Thưởng Phỉ tướng": `[mã vật phẩm, số lượng]` khoá giao dịch, thêm `false` thì không khoá (`items::RewardItem`).
    pub warlord_reward: Vec<crate::items::RewardItem>,
    /// Hết lượt: sau bấy nhiêu giây người còn ở ải về doanh trại.
    pub return_secs: u32,
    /// Server kiểm hết giờ mỗi bấy nhiêu giây.
    pub check_secs: u32,
    /// ‰ EXP trận thắng trong ải so với quái thường cùng cấp.
    pub exp_permille: u32,
    /// Thanh thế mỗi ải phá được; hạ Thủ lĩnh thêm Thanh thế và quân lương.
    pub stage_prestige: u64,
    pub chief_prestige: u64,
    pub chief_fund: u64,
    /// Quân công cuối lượt cho mỗi người đã đánh (khi phá được ít nhất một ải), thêm % của Binh pháp `raid_merit`.
    pub end_merit: u32,
    /// Mỗi bấy nhiêu trận thắng trong ải +1 quân công (0: không có).
    pub merit_every: u8,
    /// Quà trong thư "Thưởng Tiễu phỉ": `[mã vật phẩm, số lượng]` khoá giao dịch, thêm `false` thì không khoá (`items::RewardItem`).
    pub reward: Vec<crate::items::RewardItem>,
}

impl Default for RaidRules {
    fn default() -> Self {
        RaidRules {
            map: 0,
            enter_x: 0,
            enter_y: 0,
            start_npc: 0,
            start_label: "Tiễu phỉ".into(),
            gate_npc: 0,
            gate_label: "Vào ải".into(),
            mob: 0,
            chief: 0,
            stages: vec![20, 30, 40],
            base_level: 124,
            hp_pow: 1.0398,
            attack_pow: 1.3964,
            defense_pow: 0.5256,
            minutes: 60,
            battles: 12,
            weekly: 2,
            warlord_weekly: 1,
            warlord_clan_level: 3,
            warlord: 0,
            warlord_label: "Phỉ tướng".into(),
            warlord_hits: 40,
            warlord_minutes: 30,
            warlord_battles: 6,
            warlord_prestige: 800,
            warlord_fund: 8_000,
            warlord_merit: 10,
            warlord_reward: vec![RewardItem::locked(10003, 2)],
            return_secs: 10,
            check_secs: 5,
            exp_permille: 278,
            stage_prestige: 200,
            chief_prestige: 500,
            chief_fund: 10_000,
            end_merit: 5,
            merit_every: 6,
            reward: vec![RewardItem::locked(10003, 1)],
        }
    }
}

impl RaidRules {
    pub fn enabled(&self) -> bool {
        self.map != 0
    }

    pub fn is_raid(&self, map: u16) -> bool {
        self.enabled() && map == self.map
    }

    /// Số ải (không kể sào huyệt).
    pub fn stage_count(&self) -> u8 {
        self.stages.len().min(u8::MAX as usize - 1) as u8
    }

    /// Có Phỉ tướng (dòng `warlord_label` của Quân Sư Trại khởi binh được).
    pub fn warlord_enabled(&self) -> bool {
        self.enabled() && self.warlord != 0
    }

    /// Trận mỗi người một lượt loại `kind`.
    pub fn battles_of(&self, kind: RaidKind) -> u8 {
        match kind {
            RaidKind::Bandits => self.battles,
            RaidKind::Warlord => self.warlord_battles,
        }
    }

    /// Quái thách đấu được của lượt `x`: Phỉ tướng; Sơn Tặc ở các ải, Thủ lĩnh ở sào huyệt.
    fn target(&self, x: &Raid) -> u32 {
        match x.kind {
            RaidKind::Warlord => self.warlord,
            RaidKind::Bandits if x.at_lair(self.stage_count()) => self.chief,
            RaidKind::Bandits => self.mob,
        }
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.clan_raid;
    if !r.enabled() {
        return;
    }
    let camp = &cat.clan_camp;
    if !camp.enabled() {
        out.push("clan_raid: cần [clan_camp] (vào ải từ Doanh Trại)".into());
    }
    if cat
        .map(r.map)
        .is_none_or(|m| r.enter_x >= m.width || r.enter_y >= m.height)
    {
        out.push(format!(
            "clan_raid: bản đồ {} không có hay chỗ vào ({}, {}) ngoài bản đồ",
            r.map, r.enter_x, r.enter_y
        ));
    }
    if r.map == camp.map {
        out.push("clan_raid: map phải khác bản đồ Doanh Trại".into());
    }
    for (what, npc) in [("start_npc", r.start_npc), ("gate_npc", r.gate_npc)] {
        match cat.npc(npc) {
            Some(n) if n.map == camp.map => {}
            _ => out.push(format!(
                "clan_raid: {what} {npc} phải là NPC ở bản đồ {}",
                camp.map
            )),
        }
    }
    for (what, label) in [
        ("start_label", &r.start_label),
        ("gate_label", &r.gate_label),
        ("warlord_label", &r.warlord_label),
    ] {
        if label.trim().is_empty() || label.chars().count() > NAME_MAX {
            out.push(format!(
                "clan_raid: {what} phải có, tối đa {NAME_MAX} ký tự"
            ));
        }
    }
    if cat.mob(r.mob).is_none() {
        out.push(format!("clan_raid: quái {} không có", r.mob));
    }
    if r.chief != 0 && cat.mob(r.chief).is_none() {
        out.push(format!("clan_raid: Thủ lĩnh {} không có", r.chief));
    }
    if r.warlord != 0 && cat.mob(r.warlord).is_none() {
        out.push(format!("clan_raid: Phỉ tướng {} không có", r.warlord));
    }
    if r.warlord != 0 && [r.mob, r.chief].contains(&r.warlord) {
        out.push("clan_raid: warlord phải khác mob, chief".into());
    }
    if r.warlord_label == r.start_label {
        out.push("clan_raid: warlord_label phải khác start_label".into());
    }
    for (what, mob) in [("mob", r.mob), ("chief", r.chief), ("warlord", r.warlord)] {
        if mob != 0 && !cat.spawns.iter().any(|s| s.map == r.map && s.mob == mob) {
            out.push(format!(
                "clan_raid: {what} {mob} cần ít nhất một spawn ở bản đồ {}",
                r.map
            ));
        }
    }
    if r.stages.is_empty() || r.stages.len() > 10 || r.stages.contains(&0) {
        out.push("clan_raid: stages cần 1–10 ải, mỗi ải > 0 con".into());
    }
    if r.base_level == 0 {
        out.push("clan_raid: base_level phải > 0".into());
    }
    for (what, p) in [
        ("hp_pow", r.hp_pow),
        ("attack_pow", r.attack_pow),
        ("defense_pow", r.defense_pow),
    ] {
        if !(0.0..=3.0).contains(&p) {
            out.push(format!("clan_raid: {what} cần 0–3"));
        }
    }
    if !(1..=MINUTES_MAX).contains(&r.minutes) {
        out.push(format!("clan_raid: minutes cần 1–{MINUTES_MAX}"));
    }
    if !(1..=BATTLES_MAX).contains(&r.battles) {
        out.push(format!("clan_raid: battles cần 1–{BATTLES_MAX}"));
    }
    if !(1..=MINUTES_MAX).contains(&r.warlord_minutes) {
        out.push(format!("clan_raid: warlord_minutes cần 1–{MINUTES_MAX}"));
    }
    if !(1..=BATTLES_MAX).contains(&r.warlord_battles) {
        out.push(format!("clan_raid: warlord_battles cần 1–{BATTLES_MAX}"));
    }
    if !(1..=WARLORD_HITS_MAX).contains(&r.warlord_hits) {
        out.push(format!("clan_raid: warlord_hits cần 1–{WARLORD_HITS_MAX}"));
    }
    if r.check_secs == 0 || r.check_secs > 60 || r.return_secs > 600 {
        out.push("clan_raid: check_secs cần 1–60, return_secs tối đa 600".into());
    }
    if r.exp_permille > 10_000 {
        out.push("clan_raid: exp_permille tối đa 10000".into());
    }
    if r.base_level > BASE_LEVEL_MAX {
        out.push(format!("clan_raid: base_level tối đa {BASE_LEVEL_MAX}"));
    }
    if [
        r.stage_prestige,
        r.chief_prestige,
        r.chief_fund,
        r.warlord_prestige,
        r.warlord_fund,
    ]
    .iter()
    .any(|&v| v > XU_MAX)
    {
        out.push(format!(
            "clan_raid: stage_prestige, chief_prestige, chief_fund, warlord_prestige, warlord_fund tối đa {XU_MAX}"
        ));
    }
    if !(1..=super::MAX_LEVEL).contains(&r.warlord_clan_level) {
        out.push(format!(
            "clan_raid: warlord_clan_level cần 1–{}",
            super::MAX_LEVEL
        ));
    }
    for (what, reward) in [("reward", &r.reward), ("warlord_reward", &r.warlord_reward)] {
        if reward.len() > REWARD_ITEMS_MAX {
            out.push(format!(
                "clan_raid: {what}: quà tối đa {REWARD_ITEMS_MAX} món"
            ));
        }
        for &crate::items::RewardItem { item, qty, .. } in reward {
            if cat.item(item).is_none() || qty == 0 {
                out.push(format!(
                    "clan_raid: {what}: quà {item} không có hay số lượng 0"
                ));
            }
        }
    }
}

/// Quái `mob` mang cấp `level` của người đánh: chỉ số khai ở `base_level` nhân `(level / base_level)^pow`; không Xu
/// gốc, không rơi đồ (DP1: 12 trận không có `s2c/1182`, không rơi tiền).
pub fn mob_for(r: &RaidRules, mob: &MobDef, level: u16) -> MobDef {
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

/// Tuần của Tiễu phỉ trong tài liệu sứ quân: số lượt đã khởi binh, số lượt phá hết (mục tiêu 3), lượt đang chạy.
#[derive(Debug, Clone, Default, PartialEq, Eq, Serialize, Deserialize)]
#[serde(default)]
pub struct RaidWeek {
    /// Lượt Tiễu phỉ, Phỉ tướng đã khởi binh tuần này.
    pub started: u8,
    pub warlord_started: u8,
    /// Lượt phá hết (mọi ải và Thủ lĩnh) tuần này; đã thưởng mục tiêu 3 chưa.
    pub cleared: u64,
    pub cleared_done: bool,
    pub current: Option<Raid>,
    /// Thư "Thưởng Tiễu phỉ" / "Thưởng Phỉ tướng" chưa gửi được (quân công đã cộng trong sổ): server chỉ gửi sau khi sổ
    /// đã ghi, gửi được thì bỏ.
    pub unpaid: Vec<RaidMail>,
    /// Phiên boss thế giới đã thưởng sứ quân (docs/rules/clan.md#thưởng-bạch-hổ): lúc mở phiên mới nhất theo spawn. Không
    /// đặt lại khi sang tuần; nằm ở đây cùng các hoạt động khác của sứ quân.
    #[serde(skip_serializing_if = "BTreeMap::is_empty")]
    pub boss_paid: BTreeMap<u32, u64>,
}

/// Một thư thưởng cuối lượt còn chờ gửi.
#[derive(Debug, Clone, Default, PartialEq, Eq, Serialize, Deserialize)]
pub struct RaidMail {
    pub character: i64,
    pub merit: u32,
    pub stages: u8,
    /// Lúc khởi binh của lượt (cùng mã sứ quân và mã nhân vật làm khoá thư).
    pub started_at: u64,
    /// Thư Tiễu phỉ hay Phỉ tướng (tài liệu cũ không có: Tiễu phỉ).
    #[serde(default)]
    pub kind: RaidKind,
}

impl RaidMail {
    /// Khoá thư: mỗi người một thư mỗi lượt; Phỉ tướng khoá riêng.
    pub fn key(&self, clan: u32) -> String {
        let what = match self.kind {
            RaidKind::Bandits => "clan-raid",
            RaidKind::Warlord => "clan-warlord",
        };
        format!("{what}:{clan}:{}:{}", self.started_at, self.character)
    }
}

/// Lượt, ải và quái của một trận trong ải lúc thách đấu: trận thắng chỉ trừ quái khi cả ba còn khớp (trận thách đấu trước
/// khi phá ải, hay của lượt trước, chỉ có EXP như trận dở).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct RaidTicket {
    pub started_at: u64,
    pub stage: u8,
    pub mob: u32,
}

/// Kết quả thách đấu trong ải: quái mang cấp người đánh, vé của trận, sổ phải ghi (số trận) trước khi mở trận.
#[derive(Debug, Clone)]
pub struct RaidChallenge {
    pub mob: MobDef,
    pub ticket: RaidTicket,
    pub plan: Plan,
}

/// Một lượt (`sqz` của game gốc) kèm số trận từng người.
#[derive(Debug, Clone, Default, PartialEq, Eq, Serialize, Deserialize)]
pub struct Raid {
    pub kind: RaidKind,
    /// Ải đang đánh, từ 1; `số ải + 1` là sào huyệt (Thủ lĩnh phỉ). Phỉ tướng: luôn 1.
    pub stage: u8,
    /// Quái còn lại và quái của ải đang đánh (Phỉ tướng: khí lực còn / tổng).
    pub left: u32,
    pub total: u32,
    pub started_at: u64,
    /// Giờ hết lượt (ms Unix).
    pub ends_at: u64,
    /// Tên người khởi binh.
    pub starter: String,
    /// Số ải đã phá; đã hạ Thủ lĩnh (Phỉ tướng: đã hạ Phỉ tướng) chưa.
    pub broken: u8,
    pub chief_down: bool,
    /// Trận đã đánh (thách đấu là tính) và trận thắng của từng người trong lượt.
    pub fights: BTreeMap<i64, u8>,
    pub wins: BTreeMap<i64, u8>,
    /// Lúc lượt kết thúc (0 khi đang đánh). Sau `return_secs` người còn ở ải về doanh trại và lượt bị xoá.
    pub over_at: u64,
}

impl Raid {
    pub fn running(&self) -> bool {
        self.over_at == 0
    }

    /// Đang ở sào huyệt (đã phá hết `stages` ải).
    pub fn at_lair(&self, stages: u8) -> bool {
        self.stage > stages
    }
}

/// Số lượt của tab Hoạt động (`sqg.a–d`): Tiễu phỉ còn / mỗi tuần, Phỉ tướng còn / mỗi tuần.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct RaidTurns {
    pub left: u8,
    pub total: u8,
    pub warlord_left: u8,
    pub warlord_total: u8,
}

/// Lượt đang chạy như một thành viên thấy (`sqz`): `fought` là số trận của người đó.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct RaidStatus {
    pub kind: RaidKind,
    pub stage: u8,
    pub left: u32,
    pub total: u32,
    pub ends_at: u64,
    pub fought: u8,
    pub max: u8,
    pub stages: u8,
    pub starter: String,
}

/// Lượt vừa kết thúc: thưởng đã ghi vào sổ; server gửi thư cho `rewarded` và báo người trong ải.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct RaidEnd {
    pub clan: u32,
    pub clan_name: String,
    pub kind: RaidKind,
    pub stages: u8,
    /// Hạ Thủ lĩnh (Phỉ tướng: hạ Phỉ tướng).
    pub chief: bool,
    /// Người đã đánh trong lượt và quân công cuối lượt của mỗi người (rỗng khi không phá được ải nào, hay không hạ
    /// được Phỉ tướng).
    pub rewarded: Vec<(i64, u32)>,
}

/// Một trận thắng trong ải: dòng kênh sứ quân, quân công vừa cộng, lượt kết thúc (hạ Thủ lĩnh).
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct RaidWin {
    pub clan: u32,
    pub says: Vec<ClanSay>,
    pub merit: u32,
    /// Vừa phá một ải (hay tới sào huyệt): server ghi sổ ngay để khởi động lại không lùi tiến độ.
    pub broke: bool,
    pub end: Option<RaidEnd>,
}

/// Việc của [`Book::raid_tick`].
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum RaidEvent {
    /// Hết giờ: lượt kết thúc.
    Ended(RaidEnd),
    /// Hết `return_secs` sau khi kết thúc: người còn ở ải của sứ quân này về doanh trại.
    Return { clan: u32 },
}

/// % (hay số lượt) của Binh pháp có `effect` của sứ quân `c` (0 khi thiếu lương).
pub(super) fn clan_bonus(cat: &Catalog, c: &Clan, effect: TacticEffect) -> u32 {
    super::camp::tactic_bonus(&cat.clan_camp, c, effect)
}

/// Số lượt mỗi tuần của sứ quân `c` (đã tính tuần).
fn turns(cat: &Catalog, c: &Clan) -> RaidTurns {
    let r = &cat.clan_raid;
    let extra = clan_bonus(cat, c, TacticEffect::RaidTurns).min(u8::MAX as u32) as u8;
    // Châu đang giữ (Cửu Phong, Tam Khê, Lam Lĩnh): +lượt mỗi tuần (docs/rules/clan.md#12-châu).
    let (chau_raid, chau_warlord) = super::siege::extra_turns(cat, c);
    let total = r.weekly.saturating_add(extra).saturating_add(chau_raid);
    let warlord = if c.level >= r.warlord_clan_level {
        let extra = super::camp::warlord_turns(&cat.clan_camp, c).min(u8::MAX as u32) as u8;
        r.warlord_weekly
            .saturating_add(extra)
            .saturating_add(chau_warlord)
    } else {
        0
    };
    RaidTurns {
        left: total.saturating_sub(c.raid.started),
        total,
        warlord_left: warlord.saturating_sub(c.raid.warlord_started),
        warlord_total: warlord,
    }
}

/// Vào ải (dòng `gate_label` của `gate_npc`): tới chỗ `enter_x`, `enter_y` của bản đồ ải [Đo gói DP1: `s2c/13 ("M27",
/// 26, 0, 0)`]. Người gọi đã kiểm sứ quân có lượt đang đánh.
pub fn enter(cat: &Catalog, p: &mut Player, out: &mut Outcome) -> Result<(), GameError> {
    let r = &cat.clan_raid;
    if !r.enabled() {
        return Err(ClanError::NotYet.into());
    }
    let entered = GameEvent::MapEntered {
        map: r.map,
        x: r.enter_x,
        y: r.enter_y,
    };
    events::apply(cat, p, &entered, out);
    Ok(())
}

/// Về Doanh Trại khi lượt kết thúc (hay vào game ở ải khi không còn lượt): chỗ vào của `[clan_camp]` [Đo gói DP1:
/// `s2c/13 ("M26", 25, 0, 0)`; chỗ đứng project đặt = chỗ vào Doanh Trại].
pub fn back(cat: &Catalog, p: &mut Player, out: &mut Outcome) -> Result<(), GameError> {
    super::camp::enter(cat, p, out)
}

/// Thư "Thưởng Tiễu phỉ" của Hệ Thống [Đo gói DP2]: nội dung ghi số ải và quân công đã cộng, quà khoá giao dịch trừ món đặt không khoá.
pub fn reward_mail(cat: &Catalog, clan: &str, stages: u8, merit: u32, text: Translate) -> NewMail {
    let body = ClanMail::RaidBody {
        clan: clan.to_string(),
        stages,
        merit,
    };
    let mut m = NewMail::system(
        text(&MailText::Sender),
        text(&ClanMail::RaidTitle),
        text(&body),
    );
    m.items = cat
        .clan_raid
        .reward
        .iter()
        .map(|r| MailItem::grant(cat, r.grant()))
        .collect();
    m.clamped()
}

/// Thư "Thưởng Phỉ tướng" của Hệ Thống [project đặt theo mẫu "Thưởng Tiễu phỉ"]: quân công đã cộng, quà khoá giao dịch trừ món đặt không khoá.
pub fn warlord_mail(cat: &Catalog, clan: &str, merit: u32, text: Translate) -> NewMail {
    let body = ClanMail::WarlordBody {
        clan: clan.to_string(),
        merit,
    };
    let mut m = NewMail::system(
        text(&MailText::Sender),
        text(&ClanMail::WarlordTitle),
        text(&body),
    );
    m.items = cat
        .clan_raid
        .warlord_reward
        .iter()
        .map(|r| MailItem::grant(cat, r.grant()))
        .collect();
    m.clamped()
}

/// Thư thưởng của `m` (Tiễu phỉ hay Phỉ tướng).
pub fn mail_of(cat: &Catalog, clan: &str, m: &RaidMail, text: Translate) -> NewMail {
    match m.kind {
        RaidKind::Bandits => reward_mail(cat, clan, m.stages, m.merit, text),
        RaidKind::Warlord => warlord_mail(cat, clan, m.merit, text),
    }
}

impl Clan {
    /// Lượt đang đánh (chưa kết thúc).
    pub fn raid_running(&self) -> Option<&Raid> {
        self.raid.current.as_ref().filter(|r| r.running())
    }

    /// Lượt Tiễu phỉ tuần này của sứ quân (trang quản trị); gọi sau [`Clan::settle`] để đúng tuần.
    pub fn raid_turns(&self, cat: &Catalog) -> RaidTurns {
        turns(cat, self)
    }

    /// Kết thúc lượt đang đánh: Thanh thế, quân lương, nhật ký, quân công cuối lượt, mục tiêu tuần 3 (Phỉ tướng:
    /// [`Clan::end_warlord`]). Trả `None` khi không có lượt đang đánh.
    fn end_raid(
        &mut self,
        cat: &Catalog,
        goal_prestige: u64,
        now: u64,
    ) -> Option<(RaidEnd, Vec<ClanSay>)> {
        let r = &cat.clan_raid;
        let logistics = clan_bonus(cat, self, TacticEffect::RaidMerit);
        let rally = clan_bonus(cat, self, TacticEffect::WarlordMerit);
        let raid = self.raid.current.as_mut().filter(|x| x.running())?;
        raid.over_at = now.max(1);
        let (stages, chief, started_at) = (raid.broken, raid.chief_down, raid.started_at);
        if raid.kind == RaidKind::Warlord {
            let fighters = fighters(raid);
            return Some(self.end_warlord(r, rally, chief, started_at, &fighters, now));
        }
        let fighters = fighters(raid);
        let prestige = r.stage_prestige * stages as u64 + if chief { r.chief_prestige } else { 0 };
        let fund = if chief { r.chief_fund } else { 0 };
        self.prestige = self.prestige.saturating_add(prestige);
        self.fund = self.fund.saturating_add(fund);
        let mut says = Vec::new();
        if chief {
            self.log(
                now,
                ClanLog::RaidCleared {
                    stages,
                    prestige,
                    fund,
                },
            );
            says.push(ClanSay::RaidCleared { stages });
        } else {
            self.log(now, ClanLog::Raid { stages, prestige });
            says.push(ClanSay::RaidEnded { stages });
        }
        // Làm tròn: Hậu cần 10% của 5 quân công là 6 [project đặt].
        let merit = with_percent(r.end_merit, logistics);
        let mut rewarded = Vec::new();
        if stages > 0 {
            for &id in &fighters {
                if let Some(m) = self.member_mut(id) {
                    m.merit_week = m.merit_week.saturating_add(merit);
                    m.merit_total = m.merit_total.saturating_add(merit as u64);
                    rewarded.push((id, merit));
                }
            }
        }
        self.raid
            .unpaid
            .extend(rewarded.iter().map(|&(character, merit)| RaidMail {
                character,
                merit,
                stages,
                started_at,
                kind: RaidKind::Bandits,
            }));
        if chief {
            self.raid.cleared += 1;
            for &id in &fighters {
                if let Some(m) = self.member_mut(id) {
                    m.raid_week += 1;
                }
            }
            if self.raid.cleared >= GOAL_RAID_TARGET && !self.raid.cleared_done {
                self.raid.cleared_done = true;
                self.prestige = self.prestige.saturating_add(goal_prestige);
                self.log(
                    now,
                    ClanLog::Goal {
                        prestige: goal_prestige,
                    },
                );
                says.push(ClanSay::GoalRaid);
            }
        }
        let end = RaidEnd {
            clan: self.id,
            clan_name: self.name.clone(),
            kind: RaidKind::Bandits,
            stages,
            chief,
            rewarded,
        };
        Some((end, says))
    }

    /// Kết thúc lượt Phỉ tướng: hạ được thì Thanh thế, quân lương, quân công (Hiệu triệu thêm `rally` %) và thư cho mọi
    /// người đã đánh; không hạ được thì chỉ nhật ký. Không tính mục tiêu tuần 3.
    fn end_warlord(
        &mut self,
        r: &RaidRules,
        rally: u32,
        down: bool,
        started_at: u64,
        fighters: &[i64],
        now: u64,
    ) -> (RaidEnd, Vec<ClanSay>) {
        let mut says = Vec::new();
        let mut rewarded = Vec::new();
        if down {
            let (prestige, fund) = (r.warlord_prestige, r.warlord_fund);
            self.prestige = self.prestige.saturating_add(prestige);
            self.fund = self.fund.saturating_add(fund);
            self.log(now, ClanLog::WarlordDown { prestige, fund });
            says.push(ClanSay::WarlordEnded);
            let merit = with_percent(r.warlord_merit, rally);
            for &id in fighters {
                if let Some(m) = self.member_mut(id) {
                    m.merit_week = m.merit_week.saturating_add(merit);
                    m.merit_total = m.merit_total.saturating_add(merit as u64);
                    rewarded.push((id, merit));
                }
            }
            self.raid
                .unpaid
                .extend(rewarded.iter().map(|&(character, merit)| RaidMail {
                    character,
                    merit,
                    stages: 0,
                    started_at,
                    kind: RaidKind::Warlord,
                }));
        } else {
            self.log(now, ClanLog::WarlordFailed);
            says.push(ClanSay::WarlordFailed);
        }
        let end = RaidEnd {
            clan: self.id,
            clan_name: self.name.clone(),
            kind: RaidKind::Warlord,
            stages: 0,
            chief: down,
            rewarded,
        };
        (end, says)
    }
}

/// Người đã thách đấu trong lượt (kể cả thua).
fn fighters(raid: &Raid) -> Vec<i64> {
    raid.fights
        .iter()
        .filter(|(_, &n)| n > 0)
        .map(|(&id, _)| id)
        .collect()
}

/// `base` thêm `percent` %, làm tròn nửa lên (Hậu cần 10% của 5 quân công là 6) [project đặt].
fn with_percent(base: u32, percent: u32) -> u32 {
    ((base as u64 * (100 + percent as u64) + 50) / 100).min(u32::MAX as u64) as u32
}

impl Book {
    /// Số lượt của sứ quân `character` đang ở (0 hết khi không ở sứ quân nào).
    pub fn raid_turns(&self, cat: &Catalog, character: i64, now: u64) -> RaidTurns {
        match self.mine(character, now) {
            Ok((c, _)) => turns(cat, &c),
            Err(_) => RaidTurns::default(),
        }
    }

    /// Lượt đang đánh của sứ quân `character`, như người đó thấy.
    pub fn raid_status(&self, cat: &Catalog, character: i64) -> Option<RaidStatus> {
        let c = self.clan_of(character)?;
        let x = c.raid_running()?;
        Some(RaidStatus {
            kind: x.kind,
            stage: x.stage,
            left: x.left,
            total: x.total,
            ends_at: x.ends_at,
            fought: x.fights.get(&character).copied().unwrap_or(0),
            max: cat.clan_raid.battles_of(x.kind),
            stages: match x.kind {
                RaidKind::Bandits => cat.clan_raid.stage_count(),
                RaidKind::Warlord => 0,
            },
            starter: x.starter.clone(),
        })
    }

    /// Sứ quân của `character` đang có lượt đánh phỉ.
    pub fn raid_running(&self, character: i64) -> bool {
        self.clan_of(character)
            .is_some_and(|c| c.raid_running().is_some())
    }

    /// % sát thương, sinh lực thêm trong ải (Binh pháp Trận pháp) của `character`.
    pub fn raid_power(&self, cat: &Catalog, character: i64) -> u32 {
        self.clan_of(character)
            .map_or(0, |c| clan_bonus(cat, c, TacticEffect::RaidPower))
    }

    /// Khởi binh Tiễu phỉ (dòng `start_label` của `start_npc`): Thống lĩnh trở lên, không có lượt đang đánh, còn lượt
    /// tuần. Không hỏi lại [Đo gói DP1: chọn dòng là khởi binh].
    pub fn start_raid(&self, cat: &Catalog, actor: i64, now: u64) -> Result<Plan, GameError> {
        self.start(cat, actor, RaidKind::Bandits, now)
    }

    /// Khởi binh Phỉ tướng (dòng `warlord_label` của `start_npc`): như Tiễu phỉ, thêm sứ quân cấp ≥ `warlord_clan_level`;
    /// lượt Phỉ tướng đếm riêng, nhưng không chạy cùng lúc với một lượt Tiễu phỉ (chung một chỗ [`RaidWeek::current`]).
    pub fn start_warlord(&self, cat: &Catalog, actor: i64, now: u64) -> Result<Plan, GameError> {
        self.start(cat, actor, RaidKind::Warlord, now)
    }

    fn start(
        &self,
        cat: &Catalog,
        actor: i64,
        kind: RaidKind,
        now: u64,
    ) -> Result<Plan, GameError> {
        let r = &cat.clan_raid;
        let warlord = kind == RaidKind::Warlord;
        if !r.enabled() || (warlord && !r.warlord_enabled()) {
            return Err(ClanError::NotYet.into());
        }
        let (mut c, role) = self.mine(actor, now)?;
        if role < STARTER_ROLE {
            return Err(ClanError::RaidNeedRole.into());
        }
        if c.disbanding() {
            return Err(ClanError::Disbanding.into());
        }
        if warlord && c.level < r.warlord_clan_level {
            return Err(ClanError::WarlordClanLevel {
                level: r.warlord_clan_level,
            }
            .into());
        }
        // Cả trong `return_secs` chờ về sau khi kết thúc: lượt mới chờ lượt cũ đưa người về và xoá.
        if c.raid.current.is_some() {
            return Err(ClanError::RaidRunning.into());
        }
        let t = turns(cat, &c);
        if warlord && t.warlord_left == 0 {
            return Err(ClanError::WarlordNoTurns.into());
        }
        if !warlord && t.left == 0 {
            return Err(ClanError::RaidNoTurns.into());
        }
        let name = c.member(actor).map(|m| m.name.clone()).unwrap_or_default();
        let (first, minutes) = if warlord {
            c.raid.warlord_started = c.raid.warlord_started.saturating_add(1);
            (r.warlord_hits.max(1), r.warlord_minutes)
        } else {
            c.raid.started = c.raid.started.saturating_add(1);
            (r.stages.first().copied().unwrap_or(1), r.minutes)
        };
        c.raid.current = Some(Raid {
            kind,
            stage: 1,
            left: first,
            total: first,
            started_at: now,
            ends_at: now.saturating_add(minutes as u64 * MINUTE_MS),
            starter: name.clone(),
            ..Raid::default()
        });
        let id = c.id;
        let mut plan = Plan::saving(c);
        let (say, notice) = if warlord {
            (ClanSay::WarlordStarted { name }, ClanNotice::WarlordStarted)
        } else {
            let stages = r.stage_count();
            (
                ClanSay::RaidStarted { name, stages },
                ClanNotice::RaidStarted,
            )
        };
        plan.says.push((id, say));
        Ok(plan.notice(notice))
    }

    /// Thách đấu quái `mob` trong ải: còn lượt đang đánh, đúng quái của ải (Sơn Tặc ở các ải, Thủ lĩnh ở sào huyệt; lượt
    /// Phỉ tướng chỉ Phỉ tướng), chưa đủ `battles` (Phỉ tướng: `warlord_battles`) trận. Tính trận ngay lúc thách đấu [Đo gói DP1: `sqz.k` tăng khi thách đấu]: trả sổ phải ghi
    /// trước khi mở trận, quái mang cấp `level` của người đánh và vé của trận cho [`Book::raid_won`].
    pub fn raid_fight(
        &self,
        cat: &Catalog,
        character: i64,
        mob: u32,
        level: u16,
        now: u64,
    ) -> Result<RaidChallenge, GameError> {
        let r = &cat.clan_raid;
        let base = cat.mob(mob).ok_or(ClanError::RaidNone)?;
        let mut c = self.clan_of(character).ok_or(ClanError::NotInClan)?.clone();
        c.settle(&self.core, now);
        let raid = c
            .raid
            .current
            .as_mut()
            .filter(|x| x.running() && now < x.ends_at)
            .ok_or(ClanError::RaidNone)?;
        if mob != r.target(raid) {
            return Err(ClanError::RaidWrongMob.into());
        }
        let max = r.battles_of(raid.kind);
        let n = raid.fights.entry(character).or_insert(0);
        if *n >= max {
            return Err(ClanError::RaidBattlesFull { max }.into());
        }
        *n += 1;
        let ticket = RaidTicket {
            started_at: raid.started_at,
            stage: raid.stage,
            mob,
        };
        Ok(RaidChallenge {
            mob: mob_for(r, base, level),
            ticket,
            plan: Plan::saving(c),
        })
    }

    /// Một trận thắng trong ải của `character` thách đấu bằng `ticket`: trừ một con của ải (Phỉ tướng: một khí lực), phá
    /// ải, quân công theo `merit_every`; hạ Thủ lĩnh (Phỉ tướng hết khí lực) thì lượt kết thúc. `None` (trận không tính, chỉ có EXP như trận dở) khi lượt đã kết thúc
    /// trong lúc đánh, khi là trận của lượt khác, hay khi ải đã đổi từ lúc thách đấu (người khác phá ải trước).
    pub fn raid_won(
        &mut self,
        cat: &Catalog,
        character: i64,
        ticket: RaidTicket,
        now: u64,
    ) -> Option<RaidWin> {
        let r = &cat.clan_raid;
        let id = *self.index.get(&character)?;
        self.settle_in_place(id, now);
        let c = self.clans.get_mut(&id)?;
        let raid = c.raid.current.as_mut().filter(|x| {
            x.running()
                && x.started_at == ticket.started_at
                && x.stage == ticket.stage
                && ticket.mob == r.target(x)
        })?;
        self.dirty.insert(id);
        let mut win = RaidWin {
            clan: id,
            ..RaidWin::default()
        };
        raid.left = raid.left.saturating_sub(1);
        let wins = raid.wins.entry(character).or_insert(0);
        *wins = wins.saturating_add(1);
        let merit = r.merit_every > 0 && *wins % r.merit_every == 0;
        let mut done = false;
        if raid.left == 0 {
            win.broke = true;
            if raid.kind == RaidKind::Warlord {
                raid.chief_down = true;
                win.says.push(ClanSay::WarlordDown);
                done = true;
            } else if raid.at_lair(r.stage_count()) {
                raid.chief_down = true;
                win.says.push(ClanSay::ChiefDown);
                done = true;
            } else {
                raid.broken += 1;
                let broken = raid.stage;
                raid.stage += 1;
                match r.stages.get(raid.stage as usize - 1) {
                    Some(&n) => {
                        (raid.left, raid.total) = (n, n);
                        win.says.push(ClanSay::StageBroken { stage: broken });
                    }
                    None if r.chief != 0 => {
                        (raid.left, raid.total) = (1, 1);
                        win.says.push(ClanSay::LairReached { stage: broken });
                    }
                    None => {
                        win.says.push(ClanSay::StageBroken { stage: broken });
                        done = true;
                    }
                }
            }
        }
        if merit {
            if let Some(m) = c.member_mut(character) {
                m.merit_week = m.merit_week.saturating_add(1);
                m.merit_total = m.merit_total.saturating_add(1);
                win.merit = 1;
            }
        }
        if done {
            if let Some((end, says)) = c.end_raid(cat, self.core.goal_prestige, now) {
                win.says.extend(says);
                win.end = Some(end);
            }
        }
        if win.end.is_some() {
            // Lượt vừa kết thúc: bảng đọc không khoá (`sync::view_raiding`) phải thấy ngay.
            self.publish();
        }
        Some(win)
    }

    /// Việc nền của Tiễu phỉ: lượt hết giờ thì kết thúc; kết thúc được `return_secs` thì xoá lượt, người còn ở ải về.
    pub fn raid_tick(&mut self, cat: &Catalog, now: u64) -> (Vec<RaidEvent>, Vec<(u32, ClanSay)>) {
        let back_ms = cat.clan_raid.return_secs as u64 * SECOND_MS;
        let mut events = Vec::new();
        let mut says = Vec::new();
        let mut settled = false;
        for c in self.clans.values_mut() {
            let Some(x) = c.raid.current.as_ref() else {
                continue;
            };
            if x.running() && now >= x.ends_at {
                settled |= c.settle(&self.core, now);
                if let Some((end, s)) = c.end_raid(cat, self.core.goal_prestige, now) {
                    says.extend(s.into_iter().map(|s| (c.id, s)));
                    events.push(RaidEvent::Ended(end));
                    self.dirty.insert(c.id);
                }
            } else if !x.running() && now >= x.over_at.saturating_add(back_ms) {
                c.raid.current = None;
                events.push(RaidEvent::Return { clan: c.id });
                self.dirty.insert(c.id);
            }
        }
        // Sang tuần, lượt hết giờ hay bị xoá: chép lại bảng đọc không khoá (Binh pháp, `sync::view_raiding`).
        if settled || !events.is_empty() {
            self.publish();
        }
        (events, says)
    }

    /// Thư thưởng còn chờ của mọi sứ quân: `(mã sứ quân, tên, thư)`.
    pub fn raid_unpaid(&self) -> Vec<(u32, String, Vec<RaidMail>)> {
        self.clans
            .values()
            .filter(|c| !c.raid.unpaid.is_empty())
            .map(|c| (c.id, c.name.clone(), c.raid.unpaid.clone()))
            .collect()
    }

    /// Các thư `paid` của sứ quân `clan` đã gửi (hay đã có từ trước): bỏ khỏi danh sách chờ, việc nền ghi sau.
    pub fn raid_paid(&mut self, clan: u32, paid: &[RaidMail]) {
        let Some(c) = self.clans.get_mut(&clan) else {
            return;
        };
        let before = c.raid.unpaid.len();
        c.raid.unpaid.retain(|m| !paid.contains(m));
        if c.raid.unpaid.len() != before {
            self.dirty.insert(clan);
        }
    }
}
