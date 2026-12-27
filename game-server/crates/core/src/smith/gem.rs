//! Bảo thạch ở Pháp sư: Đục lỗ, Nâng sao, Khảm, Tháo, Chế Tạo Bảo Thạch, Dung hợp (docs/rules/smith.md#bảo-thạch). Số nằm
//! ở `[smith.gem]` (`GemRules`, admin sửa ở khoá `smith`). Lỗ, đá, sao lưu trên món (`model::Gems`); bảo thạch rời là vật
//! phẩm `gem_first + loại − 1`, cấp ở `plus`.

use std::sync::LazyLock;

use serde::{Deserialize, Serialize};
use strum::EnumIter;

use super::{
    finish, near_smith, pay, plus_name, received, room_after, Done, Job, Quote, QuoteLine,
    SmithDone, SmithError, SmithLine, SmithRules,
};
use crate::action::{CommonError, GameError, Outcome};
use crate::data::{Catalog, EquipSlot, ItemDef};
use crate::gear::Stat;
use crate::history::{Action, ActionItem, ActionKind, ActionResult};
use crate::items::{self, Grant};
use crate::model::{BagItem, Gems, Player, HOLES_MAX, STARS_MAX};
use crate::wallet::Currency;

/// Ô búa / Đá Tăng Sao của cửa sổ Đục lỗ, Nâng sao trong app (`SmithSpec.GearStepSlots`, mỗi ô một cái). Phải đặt vào ô mới
/// làm được, nên một bước cần nhiều hơn số ô thì không bao giờ làm được.
pub const GEAR_STEP_SLOTS: u16 = 12;

/// Mười loại bảo thạch; số là mã loại trên món và trong gói tin (`GemKind` của app), theo thứ tự của poster.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, EnumIter)]
pub enum GemKind {
    Power = 1,
    Agility = 2,
    Inner = 3,
    Vitality = 4,
    Attack = 5,
    Defense = 6,
    Hp = 7,
    Crit = 8,
    Evasion = 9,
    Accuracy = 10,
}

/// Số loại bảo thạch.
pub const GEM_KINDS: usize = 10;
/// Cấp bảo thạch lưu được trong ô của món (4 bit).
pub const GEM_LEVEL_LIMIT: u8 = 15;

impl GemKind {
    pub const ALL: [GemKind; GEM_KINDS] = [
        GemKind::Power,
        GemKind::Agility,
        GemKind::Inner,
        GemKind::Vitality,
        GemKind::Attack,
        GemKind::Defense,
        GemKind::Hp,
        GemKind::Crit,
        GemKind::Evasion,
        GemKind::Accuracy,
    ];

    pub fn from_id(id: u8) -> Option<Self> {
        Self::ALL.get((id as usize).wrapping_sub(1)).copied()
    }

    pub fn id(self) -> u8 {
        self as u8
    }

    /// Chỉ số loại đá cộng vào món.
    pub fn stat(self) -> Stat {
        match self {
            Self::Power => Stat::Power,
            Self::Agility => Stat::Agility,
            Self::Inner => Stat::Inner,
            Self::Vitality => Stat::Vitality,
            Self::Attack => Stat::Attack,
            Self::Defense => Stat::Defense,
            Self::Hp => Stat::Hp,
            Self::Crit => Stat::Crit,
            Self::Evasion => Stat::Evasion,
            Self::Accuracy => Stat::Accuracy,
        }
    }
}

/// Một cấp của Chế Tạo Bảo Thạch: số Huyết Thạch, Kim Thạch và Xu.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct GemCraftCost {
    pub blood: u16,
    pub gold: u16,
    pub fee: u64,
}

/// Một lỗ của Đục lỗ: vật phẩm (búa), số búa và Xu.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct HoleCost {
    pub item: u32,
    pub count: u16,
    pub fee: u64,
}

/// Một sao của Nâng sao: số Đá Tăng Sao, Xu và % chỉ số món sao này cộng thêm.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct StarCost {
    pub count: u16,
    pub fee: u64,
    pub pct: u32,
}

/// Vật phẩm của Bảo thạch.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct GemItems {
    /// Bảo thạch loại 1 (Cường Lực); loại `k` là `gem_first + k − 1`.
    pub gem_first: u32,
    pub hammer: u32,
    pub hammer_top: u32,
    pub star_stone: u32,
    /// Huyết Thạch, Kim Thạch: nguyên liệu Chế Tạo Bảo Thạch.
    pub blood: u32,
    pub gold: u32,
}

/// `[smith.gem]` (project đặt 25/12, docs/remake/bao-thach-impl.md mục 1–2). Bảng theo cấp đá có đúng `max_level` dòng.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct GemRules {
    pub max_level: u8,
    /// Cho khảm hai viên cùng loại trên một món.
    pub allow_same_kind: bool,
    /// Chỉ số đá: 10 dòng theo loại 1..10 ([`GemKind`]), mỗi dòng `max_level` số (cấp 1..).
    pub stats: Vec<Vec<u32>>,
    pub craft: Vec<GemCraftCost>,
    /// Trọng số ra từng loại khi Chế Tạo Bảo Thạch, 10 số theo loại.
    pub craft_weights: Vec<u32>,
    /// Lỗ 1..: số dòng là số lỗ tối đa (≤ 6).
    pub holes: Vec<HoleCost>,
    /// Xu khảm một viên theo cấp đá.
    pub inlay_fee: Vec<u64>,
    /// Kim tháo một viên theo cấp đá.
    pub unsocket_kim: Vec<u64>,
    /// Sao 1..: số dòng là số sao tối đa (≤ 10).
    pub stars: Vec<StarCost>,
    /// % thành công Dung hợp 2, 3, 4 viên.
    pub fuse_rates: [u32; 3],
    pub items: GemItems,
}

impl Default for GemRules {
    fn default() -> Self {
        let hole = |count, fee| HoleCost {
            item: 910,
            count,
            fee,
        };
        let star = |count, fee| StarCost { count, fee, pct: 1 };
        let craft = |n, fee| GemCraftCost {
            blood: n,
            gold: n,
            fee,
        };
        let potential = vec![1, 2, 4, 6, 9, 12];
        let flat = vec![2, 4, 6, 9, 13, 18];
        let rare = vec![1, 1, 2, 3, 4, 6];
        GemRules {
            max_level: 6,
            allow_same_kind: true,
            stats: vec![
                potential.clone(),
                potential.clone(),
                potential.clone(),
                potential,
                flat.clone(),
                flat,
                vec![20, 40, 70, 110, 160, 220],
                rare.clone(),
                rare.clone(),
                rare,
            ],
            craft: vec![
                craft(1, 5_000),
                craft(4, 20_000),
                craft(16, 60_000),
                craft(64, 200_000),
                craft(256, 600_000),
                craft(1024, 1_500_000),
            ],
            craft_weights: vec![1; GEM_KINDS],
            holes: vec![
                hole(1, 10_000),
                hole(2, 30_000),
                hole(3, 60_000),
                hole(4, 120_000),
                hole(5, 250_000),
                HoleCost {
                    item: 911,
                    count: 1,
                    fee: 500_000,
                },
            ],
            inlay_fee: vec![2_000, 5_000, 15_000, 40_000, 100_000, 250_000],
            unsocket_kim: vec![1, 2, 3, 4, 5, 6],
            stars: vec![
                star(1, 10_000),
                star(1, 20_000),
                star(2, 40_000),
                star(2, 60_000),
                star(3, 90_000),
                star(3, 130_000),
                star(4, 180_000),
                star(5, 250_000),
                star(6, 350_000),
                star(8, 500_000),
            ],
            fuse_rates: [50, 75, 100],
            items: GemItems {
                gem_first: 900,
                hammer: 910,
                hammer_top: 911,
                star_stone: 912,
                blood: 10,
                gold: 9,
            },
        }
    }
}

static DEFAULT_GEM: LazyLock<GemRules> = LazyLock::new(GemRules::default);

impl SmithRules {
    /// `[smith.gem]`, mặc định trong code khi world.toml không khai (thế giới thử nhỏ).
    pub fn gem(&self) -> &GemRules {
        self.gem.as_ref().unwrap_or(&DEFAULT_GEM)
    }
}

impl GemRules {
    /// Loại của vật phẩm `item` khi nó là bảo thạch.
    pub fn kind_of(&self, item: u32) -> Option<GemKind> {
        let k = item.checked_sub(self.items.gem_first)?;
        GemKind::from_id(u8::try_from(k + 1).ok()?)
    }

    pub fn item_of(&self, kind: GemKind) -> u32 {
        self.items.gem_first + kind.id() as u32 - 1
    }

    /// Chỉ số viên `kind` cấp `level` cộng vào món.
    pub fn stat_of(&self, kind: GemKind, level: u8) -> u32 {
        self.stats
            .get(kind.id() as usize - 1)
            // Đá khảm trước khi admin hạ cấp tối đa: tính như cấp cao nhất còn trong bảng.
            .and_then(|row| row.get((level as usize).min(row.len()).wrapping_sub(1)))
            .copied()
            .unwrap_or(0)
    }

    /// Tổng % sao của món `stars` sao.
    pub fn star_percent(&self, stars: u8) -> u32 {
        self.stars.iter().take(stars as usize).map(|s| s.pct).sum()
    }

    pub fn max_holes(&self) -> u8 {
        self.holes.len().min(HOLES_MAX as usize) as u8
    }

    pub fn max_stars(&self) -> u8 {
        self.stars.len().min(STARS_MAX as usize) as u8
    }

    /// Số viên Dung hợp ít nhất, nhiều nhất.
    pub fn fuse_counts(&self) -> (u32, u32) {
        (2, 1 + self.fuse_rates.len() as u32)
    }
}

/// Bảo thạch rời được trao với cấp 0 (cửa hàng, mốc nạp, quái rơi, quà không có trường cấp) thì thành cấp 1.
pub fn gem_level_set(cat: &Catalog, mut g: Grant) -> Grant {
    if g.plus == 0 && cat.smith.gem().kind_of(g.item_id).is_some() {
        g.plus = 1;
    }
    g
}

/// Dòng chỉ số của các viên đã khảm, gộp theo chỉ số.
pub fn gem_lines(cat: &Catalog, gems: &Gems) -> Vec<(Stat, u32)> {
    let rules = cat.smith.gem();
    let mut out: Vec<(Stat, u32)> = Vec::new();
    for (_, kind, level) in gems.filled() {
        let Some(kind) = GemKind::from_id(kind) else {
            continue;
        };
        let v = rules.stat_of(kind, level);
        match out.iter_mut().find(|(s, _)| *s == kind.stat()) {
            Some((_, sum)) => *sum = sum.saturating_add(v),
            None => out.push((kind.stat(), v)),
        }
    }
    out
}

pub(super) fn gem_rule_problems(g: &GemRules, out: &mut Vec<String>) {
    let lv = g.max_level as usize;
    if !(1..=GEM_LEVEL_LIMIT).contains(&g.max_level) {
        out.push(format!("smith: gem.max_level cần 1–{GEM_LEVEL_LIMIT}"));
    }
    if g.stats.len() != GEM_KINDS || g.stats.iter().any(|r| r.len() != lv) {
        out.push(format!(
            "smith: gem.stats cần {GEM_KINDS} dòng (loại 1..{GEM_KINDS}), mỗi dòng {lv} số (cấp 1..{lv})"
        ));
    }
    if g.stats.iter().flatten().any(|&v| v > 100_000) {
        out.push("smith: gem.stats mỗi số tối đa 100000".into());
    }
    for (what, n) in [
        ("craft", g.craft.len()),
        ("inlay_fee", g.inlay_fee.len()),
        ("unsocket_kim", g.unsocket_kim.len()),
    ] {
        if n != lv {
            out.push(format!(
                "smith: gem.{what} cần đúng {lv} dòng (cấp 1..{lv})"
            ));
        }
    }
    if g.craft.iter().any(|c| c.blood == 0 || c.gold == 0) {
        out.push("smith: gem.craft cần blood, gold từ 1".into());
    }
    if g.craft_weights.len() != GEM_KINDS || g.craft_weights.iter().all(|&w| w == 0) {
        out.push(format!(
            "smith: gem.craft_weights cần {GEM_KINDS} số, không được toàn 0"
        ));
    }
    if g.holes.is_empty() || g.holes.len() > HOLES_MAX as usize {
        out.push(format!("smith: gem.holes cần 1–{HOLES_MAX} dòng"));
    }
    // App nhận bảo thạch, búa, Đá Tăng Sao, Huyết / Kim Thạch bằng mã cố định (GemSpec.cs); đổi mã làm lệch loại đá với
    // món người chơi đang có, nên không cho đổi.
    if g.items != GemRules::default().items {
        out.push(
            "smith: gem.items là mã cố định của app (bảo thạch 900–909, búa 910 / 911, Đá Tăng Sao 912, Kim Thạch 9, Huyết Thạch 10), không đổi được".into(),
        );
    }
    if g.holes
        .iter()
        .any(|h| h.item != g.items.hammer && h.item != g.items.hammer_top)
    {
        out.push("smith: gem.holes.item chỉ được là Búa Đục Lỗ hay Búa Đục Lỗ Đặc Biệt".into());
    }
    if g.holes
        .iter()
        .any(|h| !(1..=GEAR_STEP_SLOTS).contains(&h.count))
    {
        out.push(format!(
            "smith: gem.holes cần count 1–{GEAR_STEP_SLOTS} (ô búa của client)"
        ));
    }
    if g.stars.is_empty() || g.stars.len() > STARS_MAX as usize {
        out.push(format!("smith: gem.stars cần 1–{STARS_MAX} dòng"));
    }
    if g.stars
        .iter()
        .any(|s| !(1..=GEAR_STEP_SLOTS).contains(&s.count) || s.pct > 100)
    {
        out.push(format!(
            "smith: gem.stars cần count 1–{GEAR_STEP_SLOTS} (ô đá của client), pct 0–100"
        ));
    }
    if g.fuse_rates.iter().any(|&r| !(1..=100).contains(&r)) {
        out.push("smith: gem.fuse_rates cần 1–100".into());
    }
    let fees = g
        .craft
        .iter()
        .map(|c| c.fee)
        .chain(g.holes.iter().map(|h| h.fee))
        .chain(g.stars.iter().map(|s| s.fee))
        .chain(g.inlay_fee.iter().copied())
        .chain(g.unsocket_kim.iter().copied());
    if fees.into_iter().any(|f| f > super::FEE_MAX) {
        out.push(format!("smith: gem phí, Kim tối đa {}", super::FEE_MAX));
    }
}

/// Vật phẩm của `[smith.gem]` có trong world.toml, không phải trang bị (chỉ khi có Pháp sư).
pub(super) fn gem_problems(cat: &Catalog, out: &mut Vec<String>) {
    let g = cat.smith.gem();
    let i = &g.items;
    let gems = (0..GEM_KINDS as u32).map(|k| ("gem_first + loại", i.gem_first + k));
    let named = [
        ("hammer", i.hammer),
        ("hammer_top", i.hammer_top),
        ("star_stone", i.star_stone),
        ("blood", i.blood),
        ("gold", i.gold),
    ];
    let holes = g.holes.iter().map(|h| ("holes.item", h.item));
    for (what, id) in gems.chain(named).chain(holes) {
        if cat.item(id).is_none_or(|d| d.equip.is_some()) {
            out.push(format!("smith: gem.{what} {id} không có hay là trang bị"));
        }
    }
}

/// Một việc Bảo thạch (gói SmithGem). Ô không dùng là `None`.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct GemRequest {
    pub job: Job,
    /// Món (Đục lỗ, Nâng sao, Khảm, Tháo).
    pub item: Option<u8>,
    /// Ô viên đá khi Khảm.
    pub target: Option<u8>,
    /// Lỗ khi Tháo (từ 0).
    pub hole: Option<u8>,
    /// Cấp khi Chế.
    pub level: u8,
    /// Chế: được dùng Huyết Thạch, Kim Thạch khoá.
    pub use_locked: bool,
    /// Búa / Đá Tăng Sao (Đục lỗ, Nâng sao), bảo thạch (Dung hợp): `(ô, số lượng)`.
    pub picks: Vec<(u8, u16)>,
}

/// Giá người chơi đã thấy khi bấm làm (gói SmithGem, `bắt đầu` = 1): phí Xu, Kim, tỉ lệ, các nguyên liệu bị lấy (búa, Đá Tăng
/// Sao, Huyết Thạch + Kim Thạch, viên đá). Server tính lại theo luật hiện tại; khác là admin vừa đổi số mà app chưa kịp nhận
/// `GemRules` mới, nên từ chối thay vì trừ theo giá người chơi chưa thấy.
#[derive(Debug, Clone, PartialEq, Eq, Default)]
pub struct GemPrice {
    pub fee: u64,
    pub kim: u64,
    pub rate: u32,
    /// Nguyên liệu bị lấy: `(mã vật phẩm, cấp, tổng số)` gộp theo mã + cấp, xếp tăng dần; app chỉ gửi lại nguyên văn. Tháo: rỗng.
    /// So đúng từng dòng (không băm) nên đổi loại búa, đổi cơ cấu Huyết / Kim Thạch dù giữ tổng đều ra khác.
    pub materials: Vec<GemTake>,
}

/// Một dòng nguyên liệu của [`GemPrice`]: `(mã vật phẩm, cấp, tổng số)`.
pub type GemTake = (u32, u8, u32);

impl GemPrice {
    fn of(plan: &Plan, p: &Player) -> Self {
        let takes: &[(u8, u16)] = match &plan.work {
            Work::Gear { takes, .. } | Work::Craft { takes, .. } | Work::Fuse { takes, .. } => {
                takes
            }
            Work::Unsocket { .. } => &[],
        };
        GemPrice {
            fee: plan.fee,
            kim: plan.kim,
            // Tỉ lệ theo số gói tin mang được (u8, tới 100) để so được với số app gửi lại.
            rate: plan.rate.min(100),
            materials: gem_takes(p, takes),
        }
    }
}

/// Các `(ô, số lượng)` bị lấy thành `(mã vật phẩm, cấp, tổng số)`: gộp theo mã + cấp, xếp tăng dần.
fn gem_takes(p: &Player, takes: &[(u8, u16)]) -> Vec<GemTake> {
    let mut parts: Vec<GemTake> = Vec::new();
    for &(slot, n) in takes {
        let Some(b) = items::at(&p.bag, slot) else {
            continue;
        };
        match parts.iter_mut().find(|x| (x.0, x.1) == (b.item_id, b.plus)) {
            Some(x) => x.2 += n as u32,
            None => parts.push((b.item_id, b.plus, n as u32)),
        }
    }
    parts.sort_unstable();
    parts
}

/// Giá của việc theo luật hiện tại (gói SmithQuote gửi số nguyên liệu này cho app gửi lại khi làm); `None` khi chưa làm được.
pub fn gem_price(cat: &Catalog, p: &Player, r: &GemRequest) -> Option<GemPrice> {
    plan(cat, p, r).ok().map(|plan| GemPrice::of(&plan, p))
}

/// Việc của gói SmithGem.
pub fn is_gem_job(job: Job) -> bool {
    matches!(
        job,
        Job::Drill | Job::StarUp | Job::Inlay | Job::Unsocket | Job::GemCraft | Job::GemFuse
    )
}

/// Món đục lỗ, khảm, nâng sao được: 6 ô trang bị và cánh (không thú cưng, cải trang).
fn gem_gear<'a>(
    cat: &'a Catalog,
    p: &Player,
    slot: Option<u8>,
) -> Result<(BagItem, &'a ItemDef), GameError> {
    let b =
        items::at(&p.bag, slot.ok_or(SmithError::NeedGemGear)?).ok_or(CommonError::SlotEmpty)?;
    let def = cat.item(b.item_id).filter(|d| {
        d.equip
            .as_ref()
            .is_some_and(|e| !matches!(e.slot, EquipSlot::Pet | EquipSlot::Costume))
    });
    def.map(|d| (b, d))
        .ok_or_else(|| SmithError::NotSuitable.into())
}

/// Bảo thạch ở ô `slot`: `(món, loại, cấp)`.
fn gem_at(cat: &Catalog, p: &Player, slot: u8) -> Result<(BagItem, GemKind, u8), GameError> {
    let b = items::at(&p.bag, slot).ok_or(CommonError::SlotEmpty)?;
    let rules = cat.smith.gem();
    let kind = rules.kind_of(b.item_id).ok_or(SmithError::NotSuitable)?;
    if !(1..=rules.max_level).contains(&b.plus) {
        return Err(SmithError::NotSuitable.into());
    }
    Ok((b, kind, b.plus))
}

/// Tên bảo thạch `kind` (tên vật phẩm trong world.toml).
fn gem_name(cat: &Catalog, kind: GemKind) -> String {
    cat.item_name(cat.smith.gem().item_of(kind))
}

/// Các món sẽ lấy: `(ô, số lượng)`.
type Takes = Vec<(u8, u16)>;

/// `need` vật phẩm `item` từ các ô người chơi đặt (`picks`). Như game gốc, phải đặt vào ô mới làm được: không đặt ô nào
/// thì "Đặt … vào ô" (không tự lấy trong túi); đặt thiếu thì "Cần … (đang có …)".
fn take_plan(
    cat: &Catalog,
    p: &Player,
    picks: &[(u8, u16)],
    item: u32,
    need: u16,
) -> Result<Takes, GameError> {
    let short = |have: u32| SmithError::NeedItems {
        need,
        item: cat.item_name(item),
        have: have.min(u16::MAX as u32) as u16,
    };
    if picks.is_empty() {
        return Err(SmithError::PlaceItems {
            need,
            item: cat.item_name(item),
        }
        .into());
    }
    let mut takes: Takes = Vec::new();
    let mut left = need;
    let mut seen: Vec<(u8, u16)> = Vec::new();
    for &(slot, qty) in picks {
        if qty == 0 {
            return Err(SmithError::BadQty.into());
        }
        match seen.iter_mut().find(|s| s.0 == slot) {
            Some(s) => s.1 = s.1.saturating_add(qty),
            None => seen.push((slot, qty)),
        }
    }
    let mut have = 0u32;
    for (slot, qty) in seen {
        let b = items::at(&p.bag, slot).ok_or(CommonError::SlotEmpty)?;
        if b.item_id != item {
            return Err(SmithError::NotSuitable.into());
        }
        if qty > b.qty {
            return Err(SmithError::NotEnoughQty.into());
        }
        have += qty as u32;
        let n = qty.min(left);
        if n > 0 {
            takes.push((slot, n));
            left -= n;
        }
    }
    if left > 0 {
        return Err(short(have).into());
    }
    Ok(takes)
}

/// Lấy các món đã định; trả các món đã lấy cho nhật ký.
fn take(p: &mut Player, takes: &[(u8, u16)]) -> Vec<ActionItem> {
    let mut out = Vec::new();
    for &(slot, n) in takes {
        if let Some(b) = items::at(&p.bag, slot) {
            out.push(ActionItem::of_bag(&b, n));
        }
        items::take_at(&mut p.bag, slot, n);
    }
    out
}

fn base_quote(text: Vec<QuoteLine>, fee: u64, kim: u64, rate: u32, preview: Vec<Grant>) -> Quote {
    Quote {
        ready: false,
        text,
        rate,
        fee,
        fee_currency: Currency::Xu,
        kim,
        preview,
        choices: Vec::new(),
    }
}

/// Món sau khi làm, khoá.
fn locked_after(b: &BagItem, gems: Gems) -> Grant {
    Grant {
        locked: true,
        gems,
        ..Grant::of_bag(b, 1)
    }
}

/// Đã tính xong một việc: báo giá dựng từ đây, làm thì theo đúng các số này.
struct Plan {
    text: Vec<QuoteLine>,
    fee: u64,
    kim: u64,
    rate: u32,
    preview: Vec<Grant>,
    work: Work,
}

enum Work {
    /// Đục lỗ, Nâng sao, Khảm: món ở ô `slot` thành `gems`, khoá; lấy `takes`.
    Gear {
        item: BagItem,
        gems: Gems,
        takes: Takes,
        kind: ActionKind,
    },
    /// Tháo viên ở lỗ `hole`: nhận `gem` (khoá).
    Unsocket {
        item: BagItem,
        hole: usize,
        gem: Grant,
    },
    /// Chế cấp `level`: lấy `takes`, đá ra khoá khi `locked`.
    Craft {
        level: u8,
        locked: bool,
        takes: Takes,
    },
    /// Dung hợp: lấy `takes`, thành công nhận `win`, thất bại nhận `lose`.
    Fuse {
        takes: Takes,
        win: Grant,
        lose: Grant,
        n: u32,
    },
}

fn plan(cat: &Catalog, p: &Player, r: &GemRequest) -> Result<Plan, GameError> {
    near_smith(cat, p)?;
    match r.job {
        Job::Drill => plan_drill(cat, p, r),
        Job::StarUp => plan_star(cat, p, r),
        Job::Inlay => plan_inlay(cat, p, r),
        Job::Unsocket => plan_unsocket(cat, p, r),
        Job::GemCraft => plan_craft(cat, p, r),
        Job::GemFuse => plan_fuse(cat, p, r),
        _ => Err(SmithError::NotSuitable.into()),
    }
}

/// Dòng "món sẽ khoá giao dịch" khi món đang chưa khoá.
fn lock_note(cat: &Catalog, b: &BagItem, text: &mut Vec<QuoteLine>) {
    if !b.locked {
        text.push(
            SmithLine::GemGearLocks {
                item: cat.item_name(b.item_id),
            }
            .into(),
        );
    }
}

fn plan_drill(cat: &Catalog, p: &Player, r: &GemRequest) -> Result<Plan, GameError> {
    let rules = cat.smith.gem();
    let (item, def) = gem_gear(cat, p, r.item)?;
    let max = rules.max_holes();
    if item.gems.holes >= max {
        return Err(SmithError::HolesFull {
            item: def.name.clone(),
            max,
        }
        .into());
    }
    let row = rules.holes[item.gems.holes as usize];
    let takes = take_plan(cat, p, &r.picks, row.item, row.count)?;
    let mut gems = item.gems;
    gems.holes += 1;
    let mut text = vec![
        SmithLine::DrillHole {
            hole: gems.holes,
            need: row.count,
            item: cat.item_name(row.item),
        }
        .into(),
        super::fee_line(row.fee, Currency::Xu),
        SmithLine::Rate { rate: 100 }.into(),
    ];
    lock_note(cat, &item, &mut text);
    Ok(Plan {
        text,
        fee: row.fee,
        kim: 0,
        rate: 100,
        preview: vec![locked_after(&item, gems)],
        work: Work::Gear {
            item,
            gems,
            takes,
            kind: ActionKind::Drill,
        },
    })
}

fn plan_star(cat: &Catalog, p: &Player, r: &GemRequest) -> Result<Plan, GameError> {
    let rules = cat.smith.gem();
    let (item, def) = gem_gear(cat, p, r.item)?;
    let max = rules.max_stars();
    if item.gems.stars >= max {
        return Err(SmithError::StarsFull {
            item: def.name.clone(),
            max,
        }
        .into());
    }
    let row = rules.stars[item.gems.stars as usize];
    let stone = rules.items.star_stone;
    let takes = take_plan(cat, p, &r.picks, stone, row.count)?;
    let mut gems = item.gems;
    gems.stars += 1;
    let mut text = vec![
        SmithLine::StarStep {
            star: gems.stars,
            need: row.count,
            item: cat.item_name(stone),
            pct: rules.star_percent(gems.stars),
        }
        .into(),
        super::fee_line(row.fee, Currency::Xu),
        SmithLine::Rate { rate: 100 }.into(),
    ];
    lock_note(cat, &item, &mut text);
    Ok(Plan {
        text,
        fee: row.fee,
        kim: 0,
        rate: 100,
        preview: vec![locked_after(&item, gems)],
        work: Work::Gear {
            item,
            gems,
            takes,
            kind: ActionKind::StarUp,
        },
    })
}

fn plan_inlay(cat: &Catalog, p: &Player, r: &GemRequest) -> Result<Plan, GameError> {
    let rules = cat.smith.gem();
    let (item, def) = gem_gear(cat, p, r.item)?;
    if item.gems.holes == 0 {
        return Err(SmithError::NoHoles {
            item: def.name.clone(),
        }
        .into());
    }
    let hole = item.gems.first_free().ok_or(SmithError::HolesFilled)?;
    let slot = r.target.ok_or(SmithError::NeedGem)?;
    let (_, kind, level) = gem_at(cat, p, slot)?;
    if !rules.allow_same_kind && item.gems.has_kind(kind.id()) {
        return Err(SmithError::GemSameKind.into());
    }
    let fee = rules.inlay_fee[level as usize - 1];
    let mut gems = item.gems;
    gems.sockets[hole] = Gems::socket(kind.id(), level);
    let mut text = vec![
        SmithLine::InlayGem {
            gem: gem_name(cat, kind),
            level,
            hole: hole as u8 + 1,
            stat: crate::gear::StatLower(kind.stat()),
            value: rules.stat_of(kind, level),
        }
        .into(),
        super::fee_line(fee, Currency::Xu),
        SmithLine::Rate { rate: 100 }.into(),
    ];
    lock_note(cat, &item, &mut text);
    Ok(Plan {
        text,
        fee,
        kim: 0,
        rate: 100,
        preview: vec![locked_after(&item, gems)],
        work: Work::Gear {
            item,
            gems,
            takes: vec![(slot, 1)],
            kind: ActionKind::Inlay,
        },
    })
}

fn plan_unsocket(cat: &Catalog, p: &Player, r: &GemRequest) -> Result<Plan, GameError> {
    let rules = cat.smith.gem();
    let (item, _) = gem_gear(cat, p, r.item)?;
    let hole = r.hole.ok_or(SmithError::HoleEmpty)? as usize;
    let (kind, level) = item
        .gems
        .at(hole)
        .and_then(|(k, l)| Some((GemKind::from_id(k)?, l)))
        .ok_or(SmithError::HoleEmpty)?;
    // Đá trên món khảm từ trước khi admin hạ cấp tối đa: tháo theo giá cấp cao nhất còn trong bảng.
    let kim = rules
        .unsocket_kim
        .get((level as usize).saturating_sub(1))
        .or(rules.unsocket_kim.last())
        .copied()
        .unwrap_or(0);
    let gem = Grant {
        plus: level,
        ..Grant::locked(rules.item_of(kind), 1)
    };
    let text = vec![
        SmithLine::UnsocketGem {
            gem: gem_name(cat, kind),
            level,
            hole: hole as u8 + 1,
        }
        .into(),
        SmithLine::Kim { kim }.into(),
        SmithLine::Rate { rate: 100 }.into(),
    ];
    let mut after = item.gems;
    after.sockets[hole] = 0;
    Ok(Plan {
        text,
        fee: 0,
        kim,
        rate: 100,
        // Gỡ không khoá trang bị (Work::Unsocket): xem trước giữ khoá của món như lúc này.
        preview: vec![
            Grant {
                gems: after,
                ..Grant::of_bag(&item, 1)
            },
            gem,
        ],
        work: Work::Unsocket { item, hole, gem },
    })
}

/// `need` vật phẩm `item` lấy từ cả túi: khoá trước khi được dùng món khoá, không thì chỉ món không khoá.
fn take_material(
    cat: &Catalog,
    p: &Player,
    item: u32,
    need: u16,
    use_locked: bool,
) -> Result<(Takes, bool), GameError> {
    let mut order: Vec<&BagItem> = p
        .bag
        .iter()
        .filter(|b| b.item_id == item && (use_locked || !b.locked))
        .collect();
    order.sort_by_key(|b| (!b.locked, b.slot));
    let have: u32 = order.iter().map(|b| b.qty as u32).sum();
    let mut takes = Vec::new();
    let mut left = need;
    let mut locked = false;
    for b in order {
        if left == 0 {
            break;
        }
        let n = b.qty.min(left);
        takes.push((b.slot, n));
        locked |= b.locked;
        left -= n;
    }
    if left > 0 {
        return Err(SmithError::NeedItems {
            need,
            item: cat.item_name(item),
            have: have.min(u16::MAX as u32) as u16,
        }
        .into());
    }
    Ok((takes, locked))
}

fn plan_craft(cat: &Catalog, p: &Player, r: &GemRequest) -> Result<Plan, GameError> {
    let rules = cat.smith.gem();
    if !(1..=rules.max_level).contains(&r.level) {
        return Err(SmithError::GemCraftLevel {
            max: rules.max_level,
        }
        .into());
    }
    let row = rules.craft[r.level as usize - 1];
    let (blood, gold) = (rules.items.blood, rules.items.gold);
    let (mut takes, b_locked) = take_material(cat, p, blood, row.blood, r.use_locked)?;
    let (more, g_locked) = take_material(cat, p, gold, row.gold, r.use_locked)?;
    takes.extend(more);
    let locked = b_locked || g_locked;
    let mut text = vec![
        SmithLine::GemCraft {
            level: r.level,
            blood: row.blood,
            blood_item: cat.item_name(blood),
            gold: row.gold,
            gold_item: cat.item_name(gold),
        }
        .into(),
        super::fee_line(row.fee, Currency::Xu),
        SmithLine::Rate { rate: 100 }.into(),
    ];
    if locked {
        text.push(SmithLine::GemLockedResult.into());
    }
    Ok(Plan {
        text,
        fee: row.fee,
        kim: 0,
        rate: 100,
        preview: Vec::new(),
        work: Work::Craft {
            level: r.level,
            locked,
            takes,
        },
    })
}

fn plan_fuse(cat: &Catalog, p: &Player, r: &GemRequest) -> Result<Plan, GameError> {
    let rules = cat.smith.gem();
    let (min, max) = rules.fuse_counts();
    let mut seen: Takes = Vec::new();
    for &(slot, qty) in &r.picks {
        if qty == 0 {
            return Err(SmithError::BadQty.into());
        }
        match seen.iter_mut().find(|s| s.0 == slot) {
            Some(s) => s.1 = s.1.saturating_add(qty),
            None => seen.push((slot, qty)),
        }
    }
    let mut first: Option<(GemKind, u8)> = None;
    let mut n = 0u32;
    let mut all_unlocked = true;
    for &(slot, qty) in &seen {
        let (b, kind, level) = gem_at(cat, p, slot)?;
        if qty > b.qty {
            return Err(SmithError::NotEnoughQty.into());
        }
        match first {
            None => first = Some((kind, level)),
            Some(f) if f != (kind, level) => return Err(SmithError::GemFuseMixed.into()),
            Some(_) => {}
        }
        n += qty as u32;
        all_unlocked &= !b.locked;
    }
    let need = SmithError::GemFuseCount { min, max };
    let Some((kind, level)) = first else {
        return Err(need.into());
    };
    if !(min..=max).contains(&n) {
        return Err(need.into());
    }
    if level >= rules.max_level {
        return Err(SmithError::GemMaxLevel {
            max: rules.max_level,
        }
        .into());
    }
    let rate = rules.fuse_rates[(n - min) as usize];
    let id = rules.item_of(kind);
    let grant = |plus| Grant {
        plus,
        locked: !all_unlocked,
        ..Grant::new(id, 1)
    };
    let (win, lose) = (grant(level + 1), grant(level));
    let mut text = vec![
        SmithLine::GemFuse {
            n,
            gem: gem_name(cat, kind),
            level,
            next: level + 1,
        }
        .into(),
        SmithLine::Rate { rate }.into(),
    ];
    if !all_unlocked {
        text.push(SmithLine::GemLockedResult.into());
    }
    Ok(Plan {
        text,
        fee: 0,
        kim: 0,
        rate,
        preview: vec![win],
        work: Work::Fuse {
            takes: seen,
            win,
            lose,
            n,
        },
    })
}

/// Kiểm chỗ trong túi cho việc này (trước khi trừ tiền, trước khi bốc).
fn room(cat: &Catalog, p: &Player, w: &Work) -> Result<(), SmithError> {
    match w {
        Work::Gear { .. } => Ok(()),
        Work::Unsocket { gem, .. } => room_after(cat, p, &[], &[*gem]),
        Work::Craft {
            level,
            locked,
            takes,
        } => {
            // Chưa biết loại: mọi loại đều phải vào được.
            let rules = cat.smith.gem();
            GemKind::ALL.iter().try_for_each(|&k| {
                let g = Grant {
                    plus: *level,
                    locked: *locked,
                    ..Grant::new(rules.item_of(k), 1)
                };
                room_after(cat, p, takes, &[g])
            })
        }
        Work::Fuse {
            takes, win, lose, ..
        } => {
            room_after(cat, p, takes, &[*win])?;
            room_after(cat, p, takes, &[*lose])
        }
    }
}

pub fn quote_gem(cat: &Catalog, p: &Player, r: &GemRequest) -> Quote {
    let plan = match plan(cat, p, r) {
        Ok(plan) => plan,
        Err(e) => return Quote::refused(e),
    };
    let enough = room(cat, p, &plan.work);
    let q = base_quote(plan.text, plan.fee, plan.kim, plan.rate, plan.preview);
    finish(q, p, enough)
}

/// Ô túi nhận viên đá của việc này, `qty` là số vừa nhận chứ không phải cả chồng: viên mới gộp vào chồng cùng loại, cùng cấp,
/// cùng khoá có sẵn, mà app hiện `qty` ở ô kết quả (tester 27/12: chế tạo 1 viên hiện thành 1 + số đang có). Túi của app theo
/// gói túi riêng, không theo số này.
fn gained(before: &[BagItem], after: &[BagItem]) -> Vec<BagItem> {
    received(before, after)
        .into_iter()
        .map(|mut b| {
            if let Some(old) = items::at(before, b.slot).filter(|o| o.item_id == b.item_id) {
                b.qty = b.qty.saturating_sub(old.qty).max(1);
            }
            b
        })
        .collect()
}

/// Bốc loại bảo thạch theo `craft_weights` với số ngẫu nhiên `dice`.
fn pick_kind(rules: &GemRules, dice: u64) -> GemKind {
    let total: u64 = rules.craft_weights.iter().map(|&w| w as u64).sum();
    let mut left = dice % total.max(1);
    for (i, &w) in rules.craft_weights.iter().enumerate() {
        if left < w as u64 {
            return GemKind::ALL[i.min(GEM_KINDS - 1)];
        }
        left -= w as u64;
    }
    GemKind::Power
}

/// Làm việc Bảo thạch. `dice`: số ngẫu nhiên của kết nối (Dung hợp bốc `dice % 100`, Chế bốc loại theo trọng số).
pub fn gem(
    cat: &Catalog,
    p: &mut Player,
    r: &GemRequest,
    dice: u64,
    out: &mut Outcome,
) -> Result<Done, GameError> {
    do_gem(cat, p, r, None, dice, out)
}

/// Như [`gem`] nhưng chỉ làm khi giá theo luật hiện tại đúng bằng `seen` (giá app đã cho người chơi xem); khác thì
/// `SmithError::GemPriceChanged`, không trừ gì.
pub fn gem_at_price(
    cat: &Catalog,
    p: &mut Player,
    r: &GemRequest,
    seen: GemPrice,
    dice: u64,
    out: &mut Outcome,
) -> Result<Done, GameError> {
    do_gem(cat, p, r, Some(seen), dice, out)
}

fn do_gem(
    cat: &Catalog,
    p: &mut Player,
    r: &GemRequest,
    seen: Option<GemPrice>,
    dice: u64,
    out: &mut Outcome,
) -> Result<Done, GameError> {
    let plan = plan(cat, p, r)?;
    if seen.is_some_and(|s| s != GemPrice::of(&plan, p)) {
        return Err(SmithError::GemPriceChanged.into());
    }
    room(cat, p, &plan.work)?;
    let spent = pay(p, plan.fee, Currency::Xu, plan.kim)?;
    out.bag_changed = true;
    out.character_changed = true;
    let rules = cat.smith.gem();
    match plan.work {
        Work::Gear {
            item,
            gems,
            takes,
            kind,
        } => {
            let materials = take(p, &takes);
            let it = p
                .bag
                .iter_mut()
                .find(|b| b.slot == item.slot)
                .ok_or(CommonError::SlotEmpty)?;
            it.gems = gems;
            it.locked = true;
            let after = *it;
            let name = plus_name(cat, item.item_id, item.plus);
            let text = match kind {
                ActionKind::Drill => SmithDone::Drilled {
                    item: name,
                    hole: gems.holes,
                },
                ActionKind::StarUp => SmithDone::StarUp {
                    item: name,
                    stars: gems.stars,
                },
                _ => {
                    let (kind, level) = gems
                        .at(item.gems.first_free().unwrap_or(0))
                        .and_then(|(k, l)| Some((GemKind::from_id(k)?, l)))
                        .ok_or(SmithError::NeedGem)?;
                    SmithDone::Inlaid {
                        item: name,
                        gem: gem_name(cat, kind),
                        level,
                    }
                }
            };
            Ok(Done {
                success: true,
                text,
                items: vec![after],
                log: Action {
                    rate: Some(100),
                    spent,
                    materials,
                    ..Action::on(kind, &item)
                },
            })
        }
        Work::Unsocket { item, hole, gem } => {
            let it = p
                .bag
                .iter_mut()
                .find(|b| b.slot == item.slot)
                .ok_or(CommonError::SlotEmpty)?;
            it.gems.sockets[hole] = 0;
            let after = *it;
            let before = p.bag.clone();
            if !items::give(cat, p, &[gem]) {
                return Err(SmithError::BagNoRoom.into());
            }
            let mut got = vec![after];
            got.extend(gained(&before, &p.bag));
            let kind = rules.kind_of(gem.item_id).ok_or(SmithError::NeedGem)?;
            Ok(Done {
                success: true,
                text: SmithDone::Unsocketed {
                    item: plus_name(cat, item.item_id, item.plus),
                    gem: gem_name(cat, kind),
                    level: gem.plus,
                },
                items: got,
                log: Action {
                    rate: Some(100),
                    spent,
                    received: vec![ActionItem::of_grant(&gem)],
                    ..Action::on(ActionKind::Unsocket, &item)
                },
            })
        }
        Work::Craft {
            level,
            locked,
            takes,
        } => {
            let materials = take(p, &takes);
            let kind = pick_kind(rules, dice);
            let g = Grant {
                plus: level,
                locked,
                ..Grant::new(rules.item_of(kind), 1)
            };
            let before = p.bag.clone();
            if !items::give(cat, p, &[g]) {
                return Err(SmithError::BagNoRoom.into());
            }
            Ok(Done {
                success: true,
                text: SmithDone::GemCrafted {
                    gem: gem_name(cat, kind),
                    level,
                },
                items: gained(&before, &p.bag),
                log: Action {
                    plus_after: level,
                    rate: Some(100),
                    spent,
                    materials,
                    received: vec![ActionItem::of_grant(&g)],
                    ..Action::new(ActionKind::GemCraft, g.item_id)
                },
            })
        }
        Work::Fuse {
            takes,
            win,
            lose,
            n,
        } => {
            let roll = (dice % 100) as u32;
            let success = plan.rate >= 100 || roll < plan.rate;
            let materials = take(p, &takes);
            let g = if success { win } else { lose };
            let before = p.bag.clone();
            if !items::give(cat, p, &[g]) {
                return Err(SmithError::BagNoRoom.into());
            }
            let kind = rules.kind_of(g.item_id).ok_or(SmithError::NeedGem)?;
            let gem = gem_name(cat, kind);
            let text = if success {
                SmithDone::GemFuseOk {
                    gem,
                    level: win.plus,
                }
            } else {
                SmithDone::GemFuseFail {
                    lost: n - 1,
                    gem,
                    level: lose.plus,
                }
            };
            Ok(Done {
                success,
                text,
                items: gained(&before, &p.bag),
                log: Action {
                    result: if success {
                        ActionResult::Success
                    } else {
                        ActionResult::Failed
                    },
                    plus_before: lose.plus,
                    plus_after: g.plus,
                    rate: Some(plan.rate),
                    roll: Some(roll),
                    spent,
                    materials,
                    received: vec![ActionItem::of_grant(&g)],
                    ..Action::new(ActionKind::GemFuse, g.item_id)
                },
            })
        }
    }
}

#[cfg(test)]
mod tests;
