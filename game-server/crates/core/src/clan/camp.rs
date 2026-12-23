//! Doanh Trại M26 và Hậu cần của sứ quân (docs/rules/clan.md#doanh-trại): `[clan_camp]` của `data/world.toml`, vào và
//! ra trại, Binh pháp (nghiên cứu bằng Quân lương), Quân nhu (đổi quân công lấy đồ). Số đo của game gốc:
//! docs/app/events/21-doanh-trai.md (DT4), docs/app/events/22-su-quan.md (sqah, sqaa).

use serde::{Deserialize, Serialize};

use super::{Book, ClanError, ClanLog, ClanNotice, Plan};
use crate::action::{GameError, Outcome};
use crate::common::time::DAY_MS;
use crate::data::{Catalog, NAME_MAX};
use crate::events::{self, GameEvent};
use crate::items::Grant;
use crate::model::Player;

/// Lời mô tả, hiệu ứng dài nhất (lời đo ở DT4 dài nhất 88 ký tự).
const TEXT_MAX: usize = 200;
/// % thêm tối đa của một cấp Binh pháp (kiểm dữ liệu).
const BONUS_PERCENT_MAX: u32 = 1_000;
/// Lượt Tiễu phỉ thêm tối đa của một cấp Tiếp tế (kiểm dữ liệu).
const BONUS_TURNS_MAX: u32 = 10;
/// Mẫu số của %.
const PERCENT: u64 = 100;

/// Binh pháp làm gì ở bản này. Trận pháp, Tiếp tế, Hậu cần dùng ở Tiễu phỉ; Trận pháp, Hiệu triệu ở Phỉ tướng; Uy danh là
/// dấu trên thẻ sứ quân (game gốc chưa làm: "Chưa có tác dụng, phần hình sắp có").
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(rename_all = "snake_case")]
pub enum TacticEffect {
    #[default]
    None,
    /// +`bonus`% EXP trận thắng quái cho mọi thành viên (Luyện binh).
    MobExp,
    /// +`bonus`% Xu khóa nhặt trên bản đồ cho mọi thành viên (Lương thảo).
    MapXuKhoa,
    /// +`bonus`% sinh lực và sát thương của thành viên trong trận ở ải Tiễu phỉ (Trận pháp).
    RaidPower,
    /// +`bonus` lượt Tiễu phỉ mỗi tuần (Tiếp tế).
    RaidTurns,
    /// +`bonus`% quân công cuối lượt Tiễu phỉ (Hậu cần).
    RaidMerit,
    /// +`bonus`% quân công thưởng khi hạ Phỉ tướng (Hiệu triệu); lượt Phỉ tướng thêm ở `warlord_turns`.
    WarlordMerit,
    /// `bonus` > 0: thẻ sứ quân trên đầu thành viên có cờ viền vàng, Chủ soái có danh hiệu Danh tướng (Uy danh).
    Renown,
}

/// Một mục Binh pháp (`sqah` của game gốc).
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct TacticDef {
    pub id: u8,
    pub name: String,
    pub desc: String,
    /// Cấp sứ quân cần để nghiên cứu cấp đầu.
    pub clan_level: u8,
    /// Quân lương tiêu để lên cấp k + 1 (chỉ số k); số cấp tối đa = số phần tử.
    pub costs: Vec<u64>,
    /// Chữ hiệu ứng của từng cấp (cùng số phần tử với `costs`).
    pub effects: Vec<String>,
    #[serde(default)]
    pub effect: TacticEffect,
    /// % của `effect` ở từng cấp (rỗng khi `effect` là `none`).
    #[serde(default)]
    pub bonus: Vec<u32>,
    /// Lượt Phỉ tướng thêm mỗi tuần ở từng cấp (rỗng: không thêm; Hiệu triệu cấp 5: +1).
    #[serde(default, skip_serializing_if = "Vec::is_empty")]
    pub warlord_turns: Vec<u32>,
}

impl TacticDef {
    pub fn max(&self) -> u8 {
        self.costs.len().min(u8::MAX as usize) as u8
    }
}

/// Một mục Quân nhu (`sqab` của game gốc).
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct SupplyDef {
    /// Mã mục (gói gửi khi mua).
    pub row: u32,
    /// Mã vật phẩm nhận (mua về khoá giao dịch).
    pub item: u32,
    /// Quân công mỗi món.
    pub price: u32,
    /// Số món mỗi người mua được mỗi tuần.
    pub week: u8,
    /// Cấp sứ quân cần để mở mục.
    pub clan_level: u8,
}

/// `map` 0 là tắt: Vệ Binh, NPC trại báo "chưa mở" như mọi việc chưa có.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct CampRules {
    /// Bản đồ Doanh Trại (game gốc: M26) và chỗ tới khi vào (chân nhân vật).
    pub map: u16,
    pub enter_x: u16,
    pub enter_y: u16,
    /// NPC có dòng vào (game gốc: 111 Vệ Binh Lê Dũng, M1) và chữ của dòng đó.
    pub enter_npc: u32,
    pub enter_label: String,
    /// NPC có dòng ra (game gốc: 164 Lính Gác Doanh) và chỗ về.
    pub leave_npc: u32,
    pub leave_label: String,
    pub leave_map: u16,
    pub leave_x: u16,
    pub leave_y: u16,
    /// NPC mở bảng Hậu cần (game gốc: 167 Hậu Cần Trại) và chữ hai dòng (thẻ Binh pháp, thẻ Quân nhu).
    pub logistics_npc: u32,
    pub tactics_label: String,
    pub supplies_label: String,
    /// Bản đồ không đổi khu được (game gốc `sqm.p`, DT4); ô khu hiện tên sứ quân ở `map`, "Ải" ở bản đồ khác.
    pub fixed_maps: Vec<u16>,
    /// Ngày ở sứ quân tối thiểu để mua Quân nhu.
    pub stay_days: u64,
    #[serde(rename = "tactic")]
    pub tactics: Vec<TacticDef>,
    #[serde(rename = "supply")]
    pub supplies: Vec<SupplyDef>,
}

impl Default for CampRules {
    fn default() -> Self {
        CampRules {
            map: 0,
            enter_x: 0,
            enter_y: 0,
            enter_npc: 0,
            enter_label: "Vào doanh trại".into(),
            leave_npc: 0,
            leave_label: "Rời doanh trại".into(),
            leave_map: 1,
            leave_x: 0,
            leave_y: 0,
            logistics_npc: 0,
            tactics_label: "Binh pháp".into(),
            supplies_label: "Quân nhu".into(),
            fixed_maps: Vec::new(),
            stay_days: 3,
            tactics: Vec::new(),
            supplies: Vec::new(),
        }
    }
}

impl CampRules {
    pub fn enabled(&self) -> bool {
        self.map != 0
    }

    /// Bản đồ này là Doanh Trại (mỗi sứ quân một khu riêng).
    pub fn is_camp(&self, map: u16) -> bool {
        self.enabled() && map == self.map
    }

    /// Không đổi khu được ở bản đồ này.
    pub fn fixed(&self, map: u16) -> bool {
        self.is_camp(map) || self.fixed_maps.contains(&map)
    }

    pub fn tactic(&self, id: u8) -> Option<&TacticDef> {
        self.tactics.iter().find(|t| t.id == id)
    }

    pub fn supply(&self, row: u32) -> Option<&SupplyDef> {
        self.supplies.iter().find(|s| s.row == row)
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.clan_camp;
    if !r.enabled() {
        return;
    }
    let inside =
        |map: u16, x: u16, y: u16| cat.map(map).is_some_and(|m| x < m.width && y < m.height);
    if !inside(r.map, r.enter_x, r.enter_y) {
        out.push(format!(
            "clan_camp: bản đồ {} không có hay chỗ vào ({}, {}) ngoài bản đồ",
            r.map, r.enter_x, r.enter_y
        ));
    }
    if r.leave_map == r.map || !inside(r.leave_map, r.leave_x, r.leave_y) {
        out.push(format!(
            "clan_camp: leave_map {} phải là bản đồ khác có chỗ ({}, {})",
            r.leave_map, r.leave_x, r.leave_y
        ));
    }
    for (what, npc, map) in [
        ("enter_npc", r.enter_npc, None),
        ("leave_npc", r.leave_npc, Some(r.map)),
        ("logistics_npc", r.logistics_npc, Some(r.map)),
    ] {
        match cat.npc(npc) {
            None => out.push(format!("clan_camp: {what} {npc} không có")),
            Some(n) if map.is_some_and(|m| m != n.map) => out.push(format!(
                "clan_camp: {what} {npc} phải đứng ở bản đồ {}",
                r.map
            )),
            Some(_) => {}
        }
    }
    for (what, label) in [
        ("enter_label", &r.enter_label),
        ("leave_label", &r.leave_label),
        ("tactics_label", &r.tactics_label),
        ("supplies_label", &r.supplies_label),
    ] {
        if label.trim().is_empty() || label.chars().count() > NAME_MAX {
            out.push(format!(
                "clan_camp: {what} phải có, tối đa {NAME_MAX} ký tự"
            ));
        }
    }
    let mut ids = std::collections::BTreeSet::new();
    for t in &r.tactics {
        let at = format!("clan_camp.tactic {}", t.id);
        if t.id == 0 || !ids.insert(t.id) {
            out.push(format!("{at}: mã phải khác 0 và không trùng"));
        }
        if t.name.trim().is_empty() || t.name.chars().count() > NAME_MAX {
            out.push(format!("{at}: tên phải có, tối đa {NAME_MAX} ký tự"));
        }
        if t.costs.is_empty() || t.costs.len() > u8::MAX as usize || t.costs.contains(&0) {
            out.push(format!("{at}: costs cần 1–255 cấp, giá > 0"));
        }
        if t.effects.len() != t.costs.len() {
            out.push(format!("{at}: effects phải có đúng {} dòng", t.costs.len()));
        }
        let long = t.desc.chars().count() > TEXT_MAX
            || t.effects.iter().any(|e| e.chars().count() > TEXT_MAX);
        if long {
            out.push(format!("{at}: mô tả, hiệu ứng tối đa {TEXT_MAX} ký tự"));
        }
        let bonus_ok = match t.effect {
            TacticEffect::None => t.bonus.is_empty(),
            TacticEffect::RaidTurns => {
                t.bonus.len() == t.costs.len() && t.bonus.iter().all(|&b| b <= BONUS_TURNS_MAX)
            }
            _ => t.bonus.len() == t.costs.len() && t.bonus.iter().all(|&b| b <= BONUS_PERCENT_MAX),
        };
        if !bonus_ok {
            out.push(format!(
                "{at}: bonus phải rỗng khi effect = none, không thì đúng {} số 0–1000",
                t.costs.len()
            ));
        }
        let turns_ok = t.warlord_turns.is_empty()
            || (t.warlord_turns.len() == t.costs.len()
                && t.warlord_turns.iter().all(|&b| b <= BONUS_TURNS_MAX));
        if !turns_ok {
            out.push(format!(
                "{at}: warlord_turns phải rỗng hay đúng {} số 0–{BONUS_TURNS_MAX}",
                t.costs.len()
            ));
        }
        if !(1..=super::MAX_LEVEL).contains(&t.clan_level) {
            out.push(format!("{at}: clan_level cần 1–{}", super::MAX_LEVEL));
        }
    }
    // Gói Quân nhu gửi số ngày bằng một byte (`ClanSupplies.StayDays` của client).
    if r.stay_days > u8::MAX as u64 {
        out.push(format!("clan_camp: stay_days tối đa {}", u8::MAX));
    }
    let mut rows = std::collections::BTreeSet::new();
    for s in &r.supplies {
        let at = format!("clan_camp.supply {}", s.row);
        if s.row == 0 || !rows.insert(s.row) {
            out.push(format!("{at}: mã phải khác 0 và không trùng"));
        }
        if cat.item(s.item).is_none() {
            out.push(format!("{at}: vật phẩm {} không có", s.item));
        }
        if s.price == 0 || s.week == 0 {
            out.push(format!("{at}: price, week phải > 0"));
        }
        if !(1..=super::MAX_LEVEL).contains(&s.clan_level) {
            out.push(format!("{at}: clan_level cần 1–{}", super::MAX_LEVEL));
        }
    }
}

/// Vào Doanh Trại (dòng `enter_label` của `enter_npc`): không mất phí [Đo DT4], tới chỗ `enter_x`, `enter_y`. Người gọi đã
/// kiểm nhân vật ở sứ quân.
pub fn enter(cat: &Catalog, p: &mut Player, out: &mut Outcome) -> Result<(), GameError> {
    let r = &cat.clan_camp;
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

/// % (hay số lượt) của Binh pháp có `effect` của sứ quân `c`: tổng các Binh pháp cùng hiệu ứng ở cấp đã nghiên cứu (cấp
/// lớn hơn cấp tối đa của dữ liệu hiện tại thì lấy cấp tối đa); 0 khi thiếu lương.
pub fn tactic_bonus(r: &CampRules, c: &super::Clan, effect: TacticEffect) -> u32 {
    bonus_of(r, &c.tactics, c.unpaid_weeks, effect)
}

/// Như [`tactic_bonus`] từ cấp Binh pháp `tactics` và số tuần thiếu lương (bảng đọc không khoá, `sync::view_bonus`).
pub fn bonus_of(
    r: &CampRules,
    tactics: &std::collections::BTreeMap<u8, u8>,
    unpaid_weeks: u8,
    effect: TacticEffect,
) -> u32 {
    if unpaid_weeks > 0 || effect == TacticEffect::None {
        return 0;
    }
    r.tactics
        .iter()
        .filter(|t| t.effect == effect)
        .filter_map(|t| {
            let level = (*tactics.get(&t.id)?).min(t.max());
            t.bonus.get(level.checked_sub(1)? as usize).copied()
        })
        .sum()
}

/// Lượt Phỉ tướng thêm mỗi tuần của sứ quân `c` (`warlord_turns` của các Binh pháp ở cấp đã nghiên cứu); 0 khi thiếu lương.
pub fn warlord_turns(r: &CampRules, c: &super::Clan) -> u32 {
    if c.unpaid_weeks > 0 {
        return 0;
    }
    r.tactics
        .iter()
        .filter_map(|t| {
            let level = (*c.tactics.get(&t.id)?).min(t.max());
            t.warlord_turns.get(level.checked_sub(1)? as usize).copied()
        })
        .sum()
}

/// Uy danh đang có tác dụng (đã nghiên cứu, sứ quân không thiếu lương): thẻ sứ quân có `danh` = 1.
pub fn renown(r: &CampRules, c: &super::Clan) -> bool {
    tactic_bonus(r, c, TacticEffect::Renown) > 0
}

/// Luyện binh: % EXP trận thắng quái từ % của sự kiện `event_percent` và `drill` % của Binh pháp (nhân nhau).
pub fn drill_exp_percent(event_percent: u32, drill: u32) -> u32 {
    (event_percent as u64 * (PERCENT + drill as u64) / PERCENT).min(u32::MAX as u64) as u32
}

/// Lương thảo: Xu khóa thêm khi nhặt `qty` Xu khóa trên bản đồ với `bonus` % (làm tròn xuống).
pub fn ration_extra(qty: u32, bonus: u32) -> u32 {
    (qty as u64 * bonus as u64 / PERCENT).min(u32::MAX as u64) as u32
}

/// Rời Doanh Trại (dòng `leave_label` của `leave_npc`): về `leave_map` cạnh Vệ Binh [Đo DT4].
pub fn leave(cat: &Catalog, p: &mut Player, out: &mut Outcome) -> Result<(), GameError> {
    let r = &cat.clan_camp;
    if !r.enabled() {
        return Err(ClanError::NotYet.into());
    }
    let left = GameEvent::MapEntered {
        map: r.leave_map,
        x: r.leave_x,
        y: r.leave_y,
    };
    events::apply(cat, p, &left, out);
    Ok(())
}

/// Một dòng thẻ Binh pháp (`sqah`): cấp, cấp tối đa, cấp sứ quân cần, giá lên cấp kế (0 ở cấp tối đa), đang có tác dụng.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct TacticRow {
    pub id: u8,
    pub level: u8,
    pub max: u8,
    pub need: u8,
    pub cost: u64,
    pub active: bool,
}

/// Một dòng thẻ Quân nhu (`sqab`).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct SupplyRow {
    pub row: u32,
    pub item: u32,
    pub price: u32,
    pub bought: u8,
    pub week: u8,
    pub need: u8,
    pub open: bool,
}

/// Thẻ Quân nhu (`sqaa`): quân công còn dùng được và các mục.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Supplies {
    pub merit: u64,
    pub rows: Vec<SupplyRow>,
}

impl Book {
    /// Thẻ Binh pháp của sứ quân `character` đang ở.
    pub fn tactics(&self, r: &CampRules, character: i64) -> Result<Vec<TacticRow>, ClanError> {
        let c = self.clan_of(character).ok_or(ClanError::NotInClan)?;
        Ok(r.tactics
            .iter()
            .map(|t| {
                let level = c.tactics.get(&t.id).copied().unwrap_or(0).min(t.max());
                TacticRow {
                    id: t.id,
                    level,
                    max: t.max(),
                    need: t.clan_level,
                    cost: t.costs.get(level as usize).copied().unwrap_or(0),
                    active: level > 0 && c.unpaid_weeks == 0,
                }
            })
            .collect())
    }

    /// Thẻ Quân nhu của `character` (số đã mua là của tuần này: tuần đã đổi mà việc nền chưa chạy thì coi là 0).
    pub fn supplies(&self, r: &CampRules, character: i64, now: u64) -> Result<Supplies, ClanError> {
        let (c, _) = self.mine(character, now)?;
        let m = c.member(character).ok_or(ClanError::NotInClan)?;
        Ok(Supplies {
            merit: m.merit_total.saturating_sub(m.merit_spent),
            rows: r
                .supplies
                .iter()
                .map(|s| SupplyRow {
                    row: s.row,
                    item: s.item,
                    price: s.price,
                    bought: m.bought_week.get(&s.row).copied().unwrap_or(0),
                    week: s.week,
                    need: s.clan_level,
                    open: c.level >= s.clan_level,
                })
                .collect(),
        })
    }

    /// % thêm của Binh pháp có `effect` cho `character` (0 khi không ở sứ quân, chưa nghiên cứu hay sứ quân thiếu lương).
    pub fn bonus(&self, r: &CampRules, character: i64, effect: TacticEffect) -> u32 {
        self.clan_of(character)
            .map_or(0, |c| tactic_bonus(r, c, effect))
    }

    /// Nghiên cứu Binh pháp `id` lên một cấp: Quân sư, Chủ soái (nút Nghiên cứu chỉ hiện khi `sqac.e(A)`: A ≥ 3), sứ quân
    /// đủ cấp, tiêu Quân lương của quỹ chung.
    pub fn research(&self, r: &CampRules, actor: i64, id: u8, now: u64) -> Result<Plan, GameError> {
        let mut c = self.manager(actor, now)?;
        let t = r.tactic(id).ok_or(ClanError::NoSuchTactic)?;
        let level = c.tactics.get(&id).copied().unwrap_or(0);
        if level >= t.max() {
            return Err(ClanError::TacticMax.into());
        }
        if c.level < t.clan_level {
            return Err(ClanError::TacticLocked {
                level: t.clan_level,
            }
            .into());
        }
        let cost = t.costs[level as usize];
        if c.fund < cost {
            return Err(ClanError::NeedFund { need: cost }.into());
        }
        c.fund -= cost;
        let level = level + 1;
        c.tactics.insert(id, level);
        let by = c.member(actor).map(|m| m.name.clone()).unwrap_or_default();
        c.log(
            now,
            ClanLog::Research {
                name: by,
                tactic: t.name.clone(),
                level,
                cost,
            },
        );
        Ok(Plan::saving(c).notice(ClanNotice::Researched {
            tactic: t.name.clone(),
            level,
        }))
    }

    /// Mua `qty` món của mục `row` ở Quân nhu: sứ quân đủ cấp, chưa quá giới hạn tuần, ở sứ quân từ `stay_days` ngày, đủ
    /// quân công. Trả cả món phải cho vào túi (khoá giao dịch), server ghi cùng một bước.
    pub fn buy(
        &self,
        cat: &Catalog,
        actor: i64,
        row: u32,
        qty: u8,
        now: u64,
    ) -> Result<(Plan, Grant), GameError> {
        let r = &cat.clan_camp;
        let (mut c, _) = self.mine(actor, now)?;
        let s = r.supply(row).ok_or(ClanError::NoSuchSupply)?;
        if qty == 0 {
            return Err(ClanError::NoSuchSupply.into());
        }
        if c.level < s.clan_level {
            return Err(ClanError::SupplyLocked {
                level: s.clan_level,
            }
            .into());
        }
        let m = c.member_mut(actor).ok_or(ClanError::NotInClan)?;
        let bought = m.bought_week.get(&row).copied().unwrap_or(0);
        if bought as u16 + qty as u16 > s.week as u16 {
            return Err(ClanError::WeekLimit.into());
        }
        if m.joined_at
            .saturating_add(r.stay_days.saturating_mul(DAY_MS))
            > now
        {
            return Err(ClanError::StayTooShort { days: r.stay_days }.into());
        }
        let cost = s.price as u64 * qty as u64;
        let left = m.merit_total.saturating_sub(m.merit_spent);
        if left < cost {
            return Err(ClanError::NeedMerit { need: cost }.into());
        }
        m.merit_spent += cost;
        m.bought_week.insert(row, bought + qty);
        let grant = Grant::locked(s.item, qty as u16);
        let plan = Plan::saving(c).notice(ClanNotice::Bought {
            qty,
            item: cat.item_name(s.item),
            merit: cost,
        });
        Ok((plan, grant))
    }
}
