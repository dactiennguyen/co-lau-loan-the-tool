//! Bảng `[gear]` của `data/world.toml`: khoảng chỉ số theo loại và bậc, phẩm chất, cường hoá. Luật: docs/rules/items.md#chỉ-số-riêng-từng-món

use crate::common::Quality;
use std::collections::HashSet;

use serde::{Deserialize, Serialize};

use crate::action::Msg;
use crate::data::{Catalog, EquipSlot};
use crate::smith::GEAR_PLUS_MAX;

/// Các chỉ số một món cộng được, theo tên trường của `EquipDef`. Mười chỉ số đầu cộng số thẳng (chí mạng là %); các chỉ số
/// sau là % (dòng của thú cưng, docs/rules/items.md#thú-cưng), mã theo bảng `it0` của game gốc.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, PartialOrd, Ord, Deserialize, Serialize)]
#[serde(rename_all = "snake_case")]
pub enum Stat {
    Power,
    Agility,
    Inner,
    Vitality,
    Attack,
    Defense,
    Hp,
    Accuracy,
    Evasion,
    Crit,
    /// % hấp thu sát thương: giảm sát thương phải nhận.
    Absorb,
    /// % đánh xuyên giáp: bỏ qua bấy nhiêu % phòng thủ của đối thủ.
    Pierce,
    /// % cản đòn: cơ hội chặn hết một đòn đánh thường.
    Block,
    AttackPct,
    HpPct,
    ExpPct,
    DefensePct,
    /// % sát thương đánh thường lên quái.
    NormalVsMob,
    /// % sát thương kỹ năng lên quái.
    SkillVsMob,
    /// % hồi sinh: HP về 0 thì có bấy nhiêu % cơ hội sống lại, một lần mỗi trận (dòng của cánh).
    Revive,
}

impl Stat {
    pub const ALL: [Stat; 20] = [
        Stat::Power,
        Stat::Agility,
        Stat::Inner,
        Stat::Vitality,
        Stat::Attack,
        Stat::Defense,
        Stat::Hp,
        Stat::Accuracy,
        Stat::Evasion,
        Stat::Crit,
        Stat::Absorb,
        Stat::Pierce,
        Stat::Block,
        Stat::AttackPct,
        Stat::HpPct,
        Stat::ExpPct,
        Stat::DefensePct,
        Stat::NormalVsMob,
        Stat::SkillVsMob,
        Stat::Revive,
    ];

    /// Mã chỉ số trong mọi bản ghi món và gói ItemDetail: đúng mã của bảng `it0` của game gốc
    /// (docs/app/events/13-drops-items.md#mã-chỉ-số-it0), để client vẽ bằng mẫu chữ của `it0`.
    pub fn code(self) -> u8 {
        match self {
            Stat::Power => 1,
            Stat::Inner => 2,
            Stat::Agility => 3,
            Stat::Vitality => 4,
            Stat::Attack => 5,
            Stat::Defense => 6,
            Stat::Evasion => 7,
            Stat::Crit => 8,
            Stat::Hp => 9,
            Stat::Accuracy => 16,
            // Bảng it0 có hai mã cùng chữ cho % sức tấn công (14, 29) và % sinh lực (15, 30): dùng mã có từ bảng 18.
            Stat::Absorb => 10,
            Stat::Pierce => 11,
            Stat::Block => 12,
            Stat::AttackPct => 14,
            Stat::HpPct => 15,
            Stat::ExpPct => 17,
            Stat::DefensePct => 18,
            Stat::NormalVsMob => 21,
            Stat::SkillVsMob => 22,
            Stat::Revive => 13,
        }
    }

    /// Ngược của [`Stat::code`].
    pub fn from_code(code: u8) -> Option<Stat> {
        Stat::ALL.into_iter().find(|s| s.code() == code)
    }

    /// Tên viết thường chữ đầu ("sức tấn công"), như câu Khai Linh (`SmithDone::SpiritOpen`).
    pub fn lower(self) -> StatLower {
        StatLower(self)
    }

    /// Chỉ số tính bằng % (chí mạng và các chỉ số của thú cưng).
    pub fn percent(self) -> bool {
        !matches!(
            self,
            Stat::Power
                | Stat::Agility
                | Stat::Inner
                | Stat::Vitality
                | Stat::Attack
                | Stat::Defense
                | Stat::Hp
                | Stat::Accuracy
                | Stat::Evasion
        )
    }
}

/// Tên chỉ số (gói ItemDetail, admin): khoá `names.stat.*`.
impl Msg for Stat {
    fn key(&self) -> &'static str {
        match self {
            Stat::Power => "names.stat.power",
            Stat::Agility => "names.stat.agility",
            Stat::Inner => "names.stat.inner",
            Stat::Vitality => "names.stat.vitality",
            Stat::Attack => "names.stat.attack",
            Stat::Defense => "names.stat.defense",
            Stat::Hp => "names.stat.hp",
            Stat::Accuracy => "names.stat.accuracy",
            Stat::Evasion => "names.stat.evasion",
            Stat::Crit => "names.stat.crit",
            Stat::Absorb => "names.stat.absorb",
            Stat::Pierce => "names.stat.pierce",
            Stat::Block => "names.stat.block",
            Stat::AttackPct => "names.stat.attack_pct",
            Stat::HpPct => "names.stat.hp_pct",
            Stat::ExpPct => "names.stat.exp_pct",
            Stat::DefensePct => "names.stat.defense_pct",
            Stat::NormalVsMob => "names.stat.normal_vs_mob",
            Stat::SkillVsMob => "names.stat.skill_vs_mob",
            Stat::Revive => "names.stat.revive",
        }
    }
}

/// Tên chỉ số viết thường chữ đầu (`Stat::lower`): khoá `names.stat_lower.*`. Mặc định: chỉ để `EnumIter` của lời
/// chứa nó liệt kê được.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct StatLower(pub Stat);

impl Default for StatLower {
    fn default() -> Self {
        Self(Stat::Power)
    }
}

impl Msg for StatLower {
    fn key(&self) -> &'static str {
        match self.0 {
            Stat::Power => "names.stat_lower.power",
            Stat::Agility => "names.stat_lower.agility",
            Stat::Inner => "names.stat_lower.inner",
            Stat::Vitality => "names.stat_lower.vitality",
            Stat::Attack => "names.stat_lower.attack",
            Stat::Defense => "names.stat_lower.defense",
            Stat::Hp => "names.stat_lower.hp",
            Stat::Accuracy => "names.stat_lower.accuracy",
            Stat::Evasion => "names.stat_lower.evasion",
            Stat::Crit => "names.stat_lower.crit",
            Stat::Absorb => "names.stat_lower.absorb",
            Stat::Pierce => "names.stat_lower.pierce",
            Stat::Block => "names.stat_lower.block",
            Stat::AttackPct => "names.stat_lower.attack_pct",
            Stat::HpPct => "names.stat_lower.hp_pct",
            Stat::ExpPct => "names.stat_lower.exp_pct",
            Stat::DefensePct => "names.stat_lower.defense_pct",
            Stat::NormalVsMob => "names.stat_lower.normal_vs_mob",
            Stat::SkillVsMob => "names.stat_lower.skill_vs_mob",
            Stat::Revive => "names.stat_lower.revive",
        }
    }
}

fn one() -> u32 {
    1
}

/// Khoảng bốc đều `min..=max` của một chỉ số (phẩm chất Hiếm, +0). Trong bộ phụ: `always` luôn có (bốc trước),
/// các dòng khác bốc theo `weight`, không trùng chỉ số.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct StatRange {
    pub stat: Stat,
    pub min: u32,
    pub max: u32,
    #[serde(default = "one")]
    pub weight: u32,
    #[serde(default)]
    pub always: bool,
}

/// Một loại trang bị ở một bậc: chỉ số chính, số dòng phụ và bộ chỉ số phụ để bốc.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct GearKind {
    pub slot: EquipSlot,
    /// Món cấp `tier` trở lên (tới bậc kế tiếp) dùng dòng này.
    pub tier: u16,
    pub main: StatRange,
    #[serde(default)]
    pub subs: u8,
    #[serde(default)]
    pub pool: Vec<StatRange>,
}

/// Kim cường hoá cộng dồn của một chỉ số ở một bậc: `add[n − 1]` là tổng thêm ở +n.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct PlusRow {
    pub tier: u16,
    pub stat: Stat,
    pub add: Vec<u32>,
}

/// Tỉ lệ phẩm chất của đồ rơi theo cấp quái: món rơi ở quái cấp ≥ `level` (dòng lớn nhất) bốc theo `weights`
/// (Thường, Hiếm, Quý, Sử Thi).
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct QualityBand {
    pub level: u16,
    pub weights: [u32; 4],
}

/// Bộ cùng hệ: mặc đủ `need` món cùng hệ (còn độ bền, phẩm chất ≥ `min_quality`) thì tấn công và HP tối đa của nhân
/// vật thêm `attack_percent`, `hp_percent` %. Nhiều bậc thì cộng mọi bậc đã đạt (game gốc: "Đủ 6 món: thêm +4%…").
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct SetTier {
    pub need: u8,
    pub attack_percent: u32,
    pub hp_percent: u32,
    #[serde(default)]
    pub min_quality: u8,
}

/// Một dòng cánh, cải trang có thể bốc: gốc bốc đều `min..=max` (không nhân phẩm chất), mỗi lần cường hoá cộng vào không
/// quá `cap`. Bảng có [`WingRules::plus_percent`] không dùng `cap` (để 0).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct WingLine {
    pub stat: Stat,
    pub min: u32,
    pub max: u32,
    #[serde(default)]
    pub cap: u32,
    #[serde(default = "one")]
    pub weight: u32,
}

/// Chỉ số cánh (docs/rules/items.md#cánh): món sinh ra bốc `lines` dòng khác nhau trong `pool`; mỗi cấp cường hoá +1…+N
/// cộng `step[0]..=step[1]` vào một dòng bốc ngẫu nhiên chưa chạm `cap`. Bốc theo mã bốc của món nên rớt cấp khi nâng
/// thất bại thì các dòng về đúng số của cấp đó. Cánh không có hệ.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct WingRules {
    pub lines: u8,
    pub pool: Vec<WingLine>,
    pub step: (u32, u32),
    /// Có thì thay `step`: mỗi cấp cường hoá **mọi dòng** cùng tăng ngần này % chỉ số gốc của dòng, không có trần dòng, và
    /// `pool` nhận cả chỉ số thẳng (Cường lực, Sinh lực…). 0: cấp + không cộng gì nên món không nâng cấp được
    /// (`smith::upgradable`). Cải trang dùng cách này (docs/rules/items.md#cải-trang), cánh theo `step`.
    #[serde(skip_serializing_if = "Option::is_none")]
    pub plus_percent: Option<u32>,
    /// Trần cường hoá cánh theo **cấp nhân vật** (`max_level` là cấp nhân vật), thay `smith.plus_cap` (theo cấp món).
    /// Trống thì cánh dùng `smith.plus_cap` như mọi món. Chủ game đặt 07/12: cấp 51 +8, 101 +12, 151 +16. Cánh đã quá
    /// trần (đập trước khi đổi luật) giữ nguyên, chỉ không nâng tiếp.
    pub plus_cap: Vec<crate::smith::PlusCap>,
    /// Cánh có số dòng và bảng dòng riêng (14/12, admin › Trang bị › Cánh); cánh không có ở đây theo `lines`, `pool`
    /// chung. `step` và `plus_cap` luôn chung.
    #[serde(skip_serializing_if = "Vec::is_empty")]
    pub items: Vec<WingItem>,
    /// Số của bảng đang chạy, và các bảng cũ mà món đã có vẫn theo: server tự đặt khi admin lưu ([`carry`]), không sửa tay.
    #[serde(skip_serializing_if = "is_zero")]
    pub version: u32,
    #[serde(skip_serializing_if = "Vec::is_empty")]
    pub former: Vec<FormerWings>,
}

fn is_zero(n: &u32) -> bool {
    *n == 0
}

/// Một bảng dòng đã thay: món bốc theo nó giữ nguyên dòng (docs/rules/items.md#sửa-bảng-dòng).
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct FormerWings {
    pub version: u32,
    pub lines: u8,
    pub pool: Vec<WingLine>,
    pub step: (u32, u32),
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub plus_percent: Option<u32>,
    #[serde(default, skip_serializing_if = "Vec::is_empty")]
    pub items: Vec<WingItem>,
}

/// Phần quyết định dòng của một món trong bảng đang chạy hay một bảng cũ.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct WingTable<'a> {
    lines: u8,
    pool: &'a [WingLine],
    pub step: (u32, u32),
    pub plus_percent: Option<u32>,
    items: &'a [WingItem],
}

impl<'a> WingTable<'a> {
    /// Số dòng và bảng dòng của món `item_id`: riêng nếu có, không thì chung.
    pub fn lines_of(&self, item_id: u32) -> (u8, &'a [WingLine]) {
        match self.items.iter().find(|i| i.item == item_id) {
            Some(i) => (i.lines, &i.pool),
            None => (self.lines, self.pool),
        }
    }
}

impl FormerWings {
    fn table(&self) -> WingTable<'_> {
        WingTable {
            lines: self.lines,
            pool: &self.pool,
            step: self.step,
            plus_percent: self.plus_percent,
            items: &self.items,
        }
    }
}

/// Số dòng và bảng dòng riêng của một cánh, thay `lines`, `pool` chung của [`WingRules`].
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct WingItem {
    pub item: u32,
    pub lines: u8,
    pub pool: Vec<WingLine>,
}

impl WingRules {
    /// Bảng đang chạy: món mới bốc theo bảng này.
    pub fn table(&self) -> WingTable<'_> {
        WingTable {
            lines: self.lines,
            pool: &self.pool,
            step: self.step,
            plus_percent: self.plus_percent,
            items: &self.items,
        }
    }

    /// Bảng của món mã `roll` ([`super::table_version`]). Mã 0 (chưa bốc) hay không còn bảng đó thì theo bảng đang chạy.
    pub fn table_of(&self, roll: u64) -> WingTable<'_> {
        if roll == 0 {
            return self.table();
        }
        let v = super::table_version(roll);
        self.former
            .iter()
            .find(|f| v != self.version && f.version == v)
            .map_or_else(|| self.table(), FormerWings::table)
    }

    /// Số dòng và bảng dòng đang chạy của cánh `item_id`.
    pub fn lines_of(&self, item_id: u32) -> (u8, &[WingLine]) {
        self.table().lines_of(item_id)
    }

    /// Đặt `version`, `former` của bản mới theo bản đang chạy `cur`: bảng đổi thì bảng đang chạy thành bảng cũ; bảng mới
    /// trùng một bảng cũ (quay lại bản trước) thì lấy lại số của nó, món của bảng đó lại theo bảng đang chạy.
    fn carry(&mut self, cur: &WingRules) {
        let mut former = cur.former.clone();
        let mut version = cur.version;
        if self.table() != cur.table() {
            former.push(FormerWings {
                version: cur.version,
                lines: cur.lines,
                pool: cur.pool.clone(),
                step: cur.step,
                plus_percent: cur.plus_percent,
                items: cur.items.clone(),
            });
            version = match former.iter().position(|f| f.table() == self.table()) {
                Some(i) => former.remove(i).version,
                None => former.iter().map(|f| f.version).max().unwrap_or(0) + 1,
            };
        }
        self.version = version;
        self.former = former;
    }

    fn untouched(&self) -> bool {
        self.version == 0 && self.former.is_empty()
    }
}

/// Lưu `gear` từ trang quản trị: cánh, cải trang đã có giữ dòng của bảng lúc bốc.
pub fn carry(cur: &GearRules, next: &mut GearRules) {
    next.wing.carry(&cur.wing);
    next.costume.carry(&cur.costume);
}

/// Ô `path` của khoá `gear` do [`carry`] đặt, không phải ô admin sửa.
pub fn kept_by_server(path: &str) -> bool {
    ["wing.", "costume."]
        .iter()
        .filter_map(|p| path.strip_prefix(p))
        .any(|p| p == "version" || p.starts_with("former"))
}

/// Bỏ các bảng cũ (`wing.former`, `costume.former`) khỏi bản JSON của `gear` gửi cho admin: chỉ server cần, admin không
/// sửa, và chúng làm bản gửi lại khi sửa lớn dần sau mỗi lần đổi bảng. Bản lưu vẫn giữ đủ.
pub fn hide_former(v: &mut serde_json::Value) {
    for k in ["wing", "costume"] {
        if let Some(o) = v.get_mut(k).and_then(|w| w.as_object_mut()) {
            o.remove("former");
        }
    }
}

/// Đọc riêng số bảng và từng bảng cũ của một phần `wing`/`costume` đã lưu, khi cả phần đó không đọc được: bảng cũ nào
/// đọc được thì giữ, để món đã có vẫn theo bảng của nó và số của chúng không bị cấp lại cho bảng khác.
pub fn salvage_history(v: &serde_json::Value) -> (u32, Vec<FormerWings>) {
    let version = v
        .get("version")
        .and_then(serde_json::Value::as_u64)
        .and_then(|n| u32::try_from(n).ok())
        .unwrap_or(0);
    let former = v
        .get("former")
        .and_then(serde_json::Value::as_array)
        .map(|a| {
            a.iter()
                .filter_map(|f| serde_json::from_value::<FormerWings>(f.clone()).ok())
                .filter(|f| f.version != version)
                .collect()
        })
        .unwrap_or_default();
    (version, former)
}

/// Về mặc định mà không cần giữ bảng cũ nào: chưa đổi bảng lần nào và bảng đang chạy là bảng của `world.toml`.
pub fn resets_clean(cur: &GearRules, default: &GearRules) -> bool {
    [(&cur.wing, &default.wing), (&cur.costume, &default.costume)]
        .iter()
        .all(|(c, d)| c.untouched() && c.table() == d.table())
}

/// Câu lỗi của một bảng dòng cánh, cải trang (chung hay riêng): `at` là tên mục, `what` tên loại món, `flat` là bảng có
/// [`WingRules::plus_percent`] (nhận chỉ số thẳng, không dùng `cap`).
fn wing_table_problems(
    at: &str,
    what: &str,
    flat: bool,
    lines: u8,
    pool: &[WingLine],
    out: &mut Vec<String>,
) {
    if lines == 0 && !pool.is_empty() {
        out.push(format!("{at}: lines phải lớn hơn 0 khi có pool"));
    }
    if lines as usize > pool.len() {
        out.push(format!("{at}: lines {lines} nhiều hơn pool {}", pool.len()));
    }
    let mut stats = HashSet::new();
    for r in pool {
        if flat {
            let top = if r.stat.percent() {
                PERCENT_MAX
            } else {
                STAT_VALUE_MAX
            };
            if r.min > r.max || r.max > top || r.weight == 0 {
                out.push(format!(
                    "{at} {:?}: cần min ≤ max ≤ {top}, weight > 0",
                    r.stat
                ));
            }
        } else {
            if r.min > r.max || r.max > r.cap || r.cap > PERCENT_MAX || r.weight == 0 {
                out.push(format!(
                    "{at} {:?}: cần min ≤ max ≤ cap ≤ {PERCENT_MAX}, weight > 0",
                    r.stat
                ));
            }
            if !r.stat.percent() {
                out.push(format!("{at} {:?}: {what} chỉ nhận chỉ số %", r.stat));
            }
        }
        if !stats.insert(r.stat) {
            out.push(format!("{at} {:?}: khai hai lần", r.stat));
        }
    }
}

impl Default for WingRules {
    fn default() -> Self {
        WingRules {
            lines: 0,
            pool: Vec::new(),
            step: (1, 3),
            plus_percent: None,
            plus_cap: Vec::new(),
            items: Vec::new(),
            version: 0,
            former: Vec::new(),
        }
    }
}

#[derive(Debug, Clone, PartialEq, Eq, Deserialize)]
#[serde(default, deny_unknown_fields)]
pub struct GearRules {
    /// Phần trăm nhân khoảng theo phẩm chất: Thường, Hiếm, Quý, Sử Thi.
    pub quality_percent: [u32; 4],
    pub kinds: Vec<GearKind>,
    pub plus: Vec<PlusRow>,
    pub drop_quality: Vec<QualityBand>,
    /// Phẩm chất của đồ mua ở cửa hàng NPC.
    pub shop_quality: u8,
    /// "Đúng hệ nhân vật: +x% chỉ số trang bị" theo phẩm chất của món (Thường, Hiếm, Quý, Sử Thi).
    pub element_match_percent: [u32; 4],
    /// Các bậc của bộ cùng hệ, `need` tăng dần.
    pub sets: Vec<SetTier>,
    /// Phẩm chất thấp nhất để món **kích bộ cùng hệ**: được đếm vào bộ và có dòng bộ cùng hệ. Món dưới mức này không hiện
    /// dòng bộ nào. Chủ game chọn 05/12: chỉ Sử Thi (3). Thưởng đúng hệ không xét mức này, chỉ theo `element_match_percent`
    /// (07/12: Quý cũng +5% như game gốc). Không trong `GearTuning`: chỉ sửa ở `data/world.toml`.
    pub active_quality: u8,
    /// Chỉ số cánh. Sửa lúc chạy trong `GearTuning::wing` (khoá `gear`).
    pub wing: WingRules,
    /// Chỉ số cải trang, cùng cách bốc với cánh (docs/rules/items.md#cải-trang).
    pub costume: WingRules,
}

impl Default for GearRules {
    fn default() -> Self {
        GearRules {
            quality_percent: [100, 100, 115, 130],
            kinds: Vec::new(),
            plus: Vec::new(),
            drop_quality: Vec::new(),
            shop_quality: 1,
            element_match_percent: [0, 0, 5, 5],
            // Bậc 4 theo Cẩm nang; bậc 6 đo 05/12, cộng dồn (docs/rules/items.md#thưởng-đúng-hệ-và-bộ-cùng-hệ).
            sets: vec![
                SetTier {
                    need: 4,
                    attack_percent: 8,
                    hp_percent: 8,
                    min_quality: 2,
                },
                SetTier {
                    need: 6,
                    attack_percent: 4,
                    hp_percent: 4,
                    min_quality: 2,
                },
            ],
            active_quality: 3,
            wing: WingRules::default(),
            costume: WingRules::default(),
        }
    }
}

/// Phần `[gear]` admin sửa được lúc chạy (khoá `gear`, docs/rules/admin.md#cấu-hình): mọi trường trừ `drop_quality` (khoá
/// riêng `drop_quality`). Client không tự tính số nào ở đây: chỉ số món đi trong bản ghi món, chỉ số nhân vật trong
/// CharacterInfo, dòng đúng hệ và bộ cùng hệ trong GearBonus (docs/rules/items.md#chỉ-số-riêng-từng-món).
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct GearTuning {
    pub quality_percent: [u32; 4],
    pub shop_quality: u8,
    pub element_match_percent: [u32; 4],
    pub sets: Vec<SetTier>,
    pub plus: Vec<PlusRow>,
    pub kinds: Vec<GearKind>,
    /// `[gear.wing]` (thêm 08/12). Bản sửa lưu trước đó không có trường này: giữ cánh của `world.toml` (`tuning::Patch::apply`).
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub wing: Option<WingRules>,
    /// `[gear.costume]` (thêm 16/12), trống thì như `wing`.
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub costume: Option<WingRules>,
}

impl GearTuning {
    /// Bản không có số bảng, bảng cũ của cánh, cải trang (server tự giữ): để so và xuất ra `world.toml`.
    pub fn without_history(&self) -> Self {
        let clean = |w: &Option<WingRules>| {
            w.clone().map(|mut w| {
                w.version = 0;
                w.former.clear();
                w
            })
        };
        GearTuning {
            wing: clean(&self.wing),
            costume: clean(&self.costume),
            ..self.clone()
        }
    }

    pub fn of(g: &GearRules) -> Self {
        GearTuning {
            quality_percent: g.quality_percent,
            shop_quality: g.shop_quality,
            element_match_percent: g.element_match_percent,
            sets: g.sets.clone(),
            plus: g.plus.clone(),
            kinds: g.kinds.clone(),
            wing: Some(g.wing.clone()),
            costume: Some(g.costume.clone()),
        }
    }

    /// Thay các trường này của `g`, giữ `drop_quality`. `wing`, `costume` trống (bản sửa cũ) thì lấy của `default`.
    pub fn put(&self, g: &mut GearRules, default: &GearRules) {
        g.quality_percent = self.quality_percent;
        g.shop_quality = self.shop_quality;
        g.element_match_percent = self.element_match_percent;
        g.sets = self.sets.clone();
        g.plus = self.plus.clone();
        g.kinds = self.kinds.clone();
        g.wing = self.wing.clone().unwrap_or_else(|| default.wing.clone());
        g.costume = self
            .costume
            .clone()
            .unwrap_or_else(|| default.costume.clone());
    }
}

/// Cảnh báo (không chặn) cho bản sửa khoá `gear`: chỉ số món không lưu mà tính lại từ mã bốc mỗi lần, nên đổi khoảng,
/// phẩm chất hay bảng cường hoá làm đổi chỉ số của **mọi món đã có**, không chỉ món mới.
pub fn tuning_warnings(next: &GearRules, default: &GearRules) -> Vec<String> {
    let mut out = Vec::new();
    if next.kinds != default.kinds {
        out.push(
            "gear.kinds khác mặc định: chỉ số gốc của mọi món đã có (kể cả món người chơi đang mặc) tính lại theo khoảng mới"
                .to_string(),
        );
    }
    if next.quality_percent != default.quality_percent {
        out.push(
            "quality_percent khác mặc định: chỉ số mọi món đã có đổi theo % phẩm chất mới"
                .to_string(),
        );
    }
    if next.plus != default.plus {
        out.push("gear.plus khác mặc định: phần cường hoá của mọi món +1 trở lên đã có đổi theo bảng mới".to_string());
    }
    wing_warnings("gear.wing", "cánh", &next.wing, &default.wing, &mut out);
    wing_warnings(
        "gear.costume",
        "cải trang",
        &next.costume,
        &default.costume,
        &mut out,
    );
    out
}

/// Cảnh báo của một bảng dòng % (`at`: tên mục, `what`: tên loại món).
fn wing_warnings(at: &str, what: &str, w: &WingRules, d: &WingRules, out: &mut Vec<String>) {
    let rules = |w: &WingRules| (w.lines, w.pool.clone(), w.step, w.plus_percent);
    if rules(w) != rules(d) {
        out.push(format!(
            "{at} khác mặc định: {what} mới và {what} tẩy lại theo bảng mới, {what} đã có giữ nguyên dòng"
        ));
    }
    if w.plus_percent == Some(0) {
        out.push(format!(
            "{at}.plus_percent 0: cấp + không cộng gì, {what} không nâng cấp được"
        ));
    }
    let mut own: Vec<u32> = w.items.iter().chain(&d.items).map(|i| i.item).collect();
    own.sort_unstable();
    own.dedup();
    own.retain(|&id| w.lines_of(id) != d.lines_of(id));
    if !own.is_empty() {
        out.push(format!(
            "{at}.items: {what} {} mới hay tẩy lại theo bảng riêng, {what} đã có giữ nguyên dòng",
            own.iter()
                .map(u32::to_string)
                .collect::<Vec<_>>()
                .join(", ")
        ));
    }
    if w.plus_cap != d.plus_cap {
        out.push(format!(
            "{at}.plus_cap khác mặc định: {what} đã quá trần mới giữ nguyên cấp +, chỉ không nâng tiếp"
        ));
    }
}

/// Số cấp + của bảng `gear.plus` (trang bị cấp 151 tới +20, `smith::PLUS_MAX`); bảng ngắn hơn thì nối theo bước cuối.
pub const PLUS_MAX: usize = crate::smith::PLUS_MAX as usize;
const PERCENT_MAX: u32 = 1_000;
const STAT_VALUE_MAX: u32 = 1_000_000;

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let g = &cat.gear;
    if g.quality_percent.iter().any(|&p| p == 0 || p > PERCENT_MAX) {
        out.push(format!("gear: quality_percent cần 1–{PERCENT_MAX}"));
    }
    if !Quality::is_valid_id(g.shop_quality) {
        out.push("gear: shop_quality ngoài 0..=3".into());
    }
    if g.element_match_percent.iter().any(|&p| p > PERCENT_MAX) {
        out.push(format!("gear: element_match_percent cần 0–{PERCENT_MAX}"));
    }
    let mut last = 0;
    for t in &g.sets {
        // Cải trang không bao giờ thuộc bộ (không hệ): trần giữ 8 như trước khi có ô này.
        let slots = crate::data::EquipSlot::ALL
            .iter()
            .filter(|&&s| s != crate::data::EquipSlot::Costume)
            .count() as u8;
        if t.need <= last || !(2..=slots).contains(&t.need) {
            out.push(format!(
                "gear.sets need {}: cần 2–{slots}, tăng dần",
                t.need
            ));
        }
        if t.attack_percent > PERCENT_MAX
            || t.hp_percent > PERCENT_MAX
            || !Quality::is_valid_id(t.min_quality)
        {
            out.push(format!(
                "gear.sets need {}: % cần 0–{PERCENT_MAX}, min_quality 0..=3",
                t.need
            ));
        }
        last = t.need;
    }
    let mut seen = HashSet::new();
    for k in &g.kinds {
        let at = format!("gear {:?} bậc {}", k.slot, k.tier);
        if !seen.insert((k.slot.index(), k.tier)) {
            out.push(format!("{at}: khai hai lần"));
        }
        let mut stats = HashSet::new();
        for r in std::iter::once(&k.main).chain(&k.pool) {
            if r.min > r.max || r.max > STAT_VALUE_MAX {
                out.push(format!(
                    "{at}: {:?} cần min ≤ max ≤ {STAT_VALUE_MAX}",
                    r.stat
                ));
            }
            if !stats.insert(r.stat) {
                out.push(format!("{at}: {:?} khai hai lần", r.stat));
            }
        }
        if k.subs as usize > k.pool.len() {
            out.push(format!(
                "{at}: subs {} nhiều hơn bộ phụ {}",
                k.subs,
                k.pool.len()
            ));
        }
        if k.pool.iter().filter(|r| r.always).count() > k.subs as usize {
            out.push(format!("{at}: nhiều dòng always hơn subs"));
        }
        if k.pool.iter().any(|r| r.weight == 0 && !r.always) {
            out.push(format!("{at}: weight phải lớn hơn 0"));
        }
    }
    let mut seen = HashSet::new();
    for p in &g.plus {
        let at = format!("gear.plus bậc {} {:?}", p.tier, p.stat);
        if !seen.insert((p.tier, p.stat)) {
            out.push(format!("{at}: khai hai lần"));
        }
        if p.add.is_empty() || p.add.len() > PLUS_MAX || p.add.windows(2).any(|w| w[0] > w[1]) {
            out.push(format!("{at}: add cần 1–{PLUS_MAX} số không giảm"));
        }
        if p.add.iter().any(|v| *v > STAT_VALUE_MAX) {
            out.push(format!("{at}: add mỗi số ≤ {STAT_VALUE_MAX}"));
        }
    }
    wing_problems(cat, "gear.wing", EquipSlot::Wing, &g.wing, out);
    wing_problems(cat, "gear.costume", EquipSlot::Costume, &g.costume, out);
    let mut last = None;
    for b in &g.drop_quality {
        if last.is_some_and(|l| l >= b.level) || b.weights.iter().sum::<u32>() == 0 {
            out.push(format!(
                "gear.drop_quality cấp {}: cấp tăng dần, tổng weight > 0",
                b.level
            ));
        }
        last = Some(b.level);
    }
}

/// Câu lỗi của bảng dòng % của món ô `slot` (`at`: tên mục).
fn wing_problems(cat: &Catalog, at: &str, slot: EquipSlot, w: &WingRules, out: &mut Vec<String>) {
    let what = slot.label();
    let flat = w.plus_percent.is_some();
    wing_table_problems(at, what, flat, w.lines, &w.pool, out);
    let mut seen = HashSet::new();
    for i in &w.items {
        let at = format!("{at} {what} {}", i.item);
        if !seen.insert(i.item) {
            out.push(format!("{at}: khai hai lần"));
        }
        if cat
            .item(i.item)
            .and_then(|d| d.equip.as_ref())
            .is_none_or(|e| e.slot != slot)
        {
            out.push(format!("{at}: món này không phải {what}"));
        }
        if i.pool.is_empty() {
            out.push(format!("{at}: cần ít nhất một dòng trong pool"));
        }
        wing_table_problems(&at, what, flat, i.lines, &i.pool, out);
    }
    if w.step.0 > w.step.1 || w.step.1 > PERCENT_MAX {
        out.push(format!("{at}: step cần [nhỏ, lớn], lớn ≤ {PERCENT_MAX}"));
    }
    if w.plus_percent.is_some_and(|p| p > PERCENT_MAX) {
        out.push(format!("{at}: plus_percent cần 0–{PERCENT_MAX}"));
    }
    if w.plus_cap
        .windows(2)
        .any(|c| c[1].max_level <= c[0].max_level || c[1].plus < c[0].plus)
    {
        out.push(format!(
            "{at}: plus_cap cần max_level tăng dần, plus không giảm"
        ));
    }
    if w.plus_cap.iter().any(|c| c.plus > GEAR_PLUS_MAX) {
        out.push(format!("{at}: plus_cap tối đa +{GEAR_PLUS_MAX}"));
    }
}
