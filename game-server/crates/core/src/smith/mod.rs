//! Pháp sư: mỗi việc là một yêu cầu không trạng thái ("hỏi giá" rồi "bắt đầu" cùng tham số). Luật: docs/rules/smith.md
//! Hàm ở đây chỉ đổi `Player`; server chạy chúng trong `Store::update_player`, từ chối thì bỏ mọi thay đổi.

mod auto;
mod charm;
mod config;
mod gem;
mod messages;
mod pair;
mod spirit;
mod wash;
mod worn;

pub use auto::*;
pub use charm::*;
pub use config::*;
pub use gem::*;
pub use messages::*;
pub use pair::*;
pub use spirit::*;
pub use wash::*;
pub use worn::*;

use crate::action::{CommonError, GameError, Outcome};
use crate::data::{Catalog, EquipSlot, ItemDef, STONE_MAX, TALK_RANGE};
use crate::history::{Action, ActionItem, ActionKind, ActionResult, Spent};
use crate::items::{self, Grant};
use crate::model::{BagItem, Gems, Player};
use crate::rng::Rng;
use crate::wallet::{self, Currency};

/// Cấp + cao nhất (chủ game đặt 17/12 cho vũ khí, 20/12 cho mọi trang bị cấp 151; game gốc +16), theo `smith.plus_cap`,
/// `smith.weapon_plus_cap`.
pub const PLUS_MAX: u8 = 20;
/// Cấp + cao nhất của game gốc: trần của cánh, cải trang và của món dưới cấp 151 theo bảng mặc định.
pub const GEAR_PLUS_MAX: u8 = 16;

/// Cấp + cao nhất ô `slot` có thể có, bất kể cấp món và cấu hình: chặn số admin nhập.
pub fn slot_plus_max(slot: EquipSlot) -> u8 {
    match slot {
        EquipSlot::Wing | EquipSlot::Costume | EquipSlot::Pet => GEAR_PLUS_MAX,
        _ => PLUS_MAX,
    }
}

/// "Cần chọn đá số lượng 2 đến 24" theo `fuse_min`, `fuse_max`.
pub fn need_fuse_count(s: &SmithRules) -> SmithError {
    SmithError::NeedFuseCount {
        min: s.fuse_min,
        max: s.fuse_max,
    }
}

/// "Tỉ lệ trên 40% mới có thể thực hiện" theo `fuse_min_rate`.
pub fn fuse_rate_too_low(s: &SmithRules) -> SmithError {
    SmithError::FuseRateTooLow {
        rate: s.fuse_min_rate,
    }
}

pub fn plus_cap(s: &SmithRules, level: u16) -> u8 {
    cap_in(&s.plus_cap, level)
}

/// Trần của món loại `slot` cấp mặc `level`: vũ khí theo bảng riêng khi có; không quá [`slot_plus_max`].
pub fn gear_plus_cap(s: &SmithRules, slot: EquipSlot, level: u16) -> u8 {
    let cap = if slot == EquipSlot::Weapon && !s.weapon_plus_cap.is_empty() {
        cap_in(&s.weapon_plus_cap, level)
    } else {
        plus_cap(s, level)
    };
    cap.min(slot_plus_max(slot))
}

fn cap_in(table: &[PlusCap], level: u16) -> u8 {
    table
        .iter()
        .find(|c| level <= c.max_level)
        .or(table.last())
        .map_or(GEAR_PLUS_MAX, |c| c.plus)
}

/// Bảng trần riêng theo cấp nhân vật của cánh (`gear.wing.plus_cap`), cải trang (`gear.costume.plus_cap`), khi có.
fn own_cap<'a>(cat: &'a Catalog, def: &ItemDef) -> Option<&'a [PlusCap]> {
    let eq = def.equip.as_ref()?;
    crate::gear::wing_rules(cat, eq.slot)
        .map(|w| w.plus_cap.as_slice())
        .filter(|t| !t.is_empty())
}

/// Trần cường hoá của món `def` khi nhân vật cấp `char_level` nâng: cánh, cải trang theo cấp nhân vật ([`own_cap`]), món
/// khác theo cấp món (`smith.plus_cap`, vũ khí `smith.weapon_plus_cap`).
pub fn item_plus_cap(cat: &Catalog, def: &ItemDef, char_level: u16) -> u8 {
    match own_cap(cat, def) {
        Some(table) => cap_in(table, char_level),
        None => gear_plus_cap(&cat.smith, equip_slot(def), equip_level(def)),
    }
}

/// Cánh, cải trang đang tới trần theo cấp nhân vật `char_level`: cấp nhân vật nhỏ nhất có trần cao hơn (`max_level` của dòng trước dòng
/// có `plus` lớn hơn, cộng 1). `None`: món không có bảng riêng, hay đã ở dòng cao nhất.
pub fn wing_next_level(cat: &Catalog, def: &ItemDef, char_level: u16) -> Option<u16> {
    let wing = own_cap(cat, def)?;
    let cap = cap_in(wing, char_level);
    let at = wing.iter().position(|c| char_level <= c.max_level)?;
    (at + 1..wing.len())
        .find(|&j| wing[j].plus > cap)
        .map(|j| wing[j - 1].max_level.saturating_add(1))
}

pub fn tier_name(level: u16) -> &'static str {
    match level {
        0..=20 => "0",
        21..=50 => "I",
        51..=100 => "II",
        101..=150 => "III",
        151..=200 => "IV",
        _ => "V",
    }
}

/// Cấp + sau một lần nâng thất bại không có bùa: mốc gần nhất bên dưới, dưới +4 giữ nguyên. +16, +18 của bản làm lại.
pub fn fail_level(plus: u8) -> u8 {
    [18, 16, 14, 12, 8, 4]
        .into_iter()
        .find(|&m| plus >= m)
        .unwrap_or(plus)
}

/// R của lần nâng +`plus`→+`plus`+1 cho loại món `slot` (0: quá +20). Cánh không đặt `need_wing` thì như áo, cải
/// trang không đặt `need_costume` thì như cánh.
pub fn need_for(s: &SmithRules, slot: EquipSlot, plus: u8) -> u64 {
    if slot == EquipSlot::Costume {
        return match s.steps.get(plus as usize) {
            Some(st) if st.need_costume > 0 => st.need_costume,
            _ => need_for(s, EquipSlot::Wing, plus),
        };
    }
    if slot == EquipSlot::Wing {
        return match s.steps.get(plus as usize) {
            Some(st) if st.need_wing > 0 => st.need_wing,
            _ => need_for(s, EquipSlot::Armor, plus),
        };
    }
    let scale = |need: u64, (num, den): (u32, u32)| (need * num as u64 / den.max(1) as u64).max(1);
    s.steps
        .get(plus as usize)
        .map_or(0, |st| match (st.typed, slot) {
            (_, EquipSlot::Weapon) if st.need_weapon > 0 => st.need_weapon,
            (_, EquipSlot::Armor | EquipSlot::Hat | EquipSlot::Shoes) if st.need_armor > 0 => {
                st.need_armor
            }
            (false, _) | (_, EquipSlot::Ring | EquipSlot::Necklace) => st.need,
            (true, EquipSlot::Weapon) => scale(st.need, s.typed_weapon),
            (true, _) => scale(st.need, s.typed_armor),
        })
}

/// %.
pub fn upgrade_rate(s: &SmithRules, slot: EquipSlot, plus: u8, value: u64, careful: bool) -> u32 {
    let Some(st) = s.steps.get(plus as usize) else {
        return 0;
    };
    let need = need_for(s, slot, plus).max(1);
    let raw = (value as u128 * 100 / need as u128).min(st.cap as u128) as u32;
    if careful {
        let (num, den) = s.careful;
        (raw as u64 * num as u64 / den.max(1) as u64).min(100) as u32
    } else {
        raw
    }
}

pub fn upgrade_fee(s: &SmithRules, slot: EquipSlot, plus: u8) -> u64 {
    s.steps.get(plus as usize).map_or(0, |st| match slot {
        EquipSlot::Ring | EquipSlot::Necklace => st.fee_ring,
        EquipSlot::Weapon => st.fee_weapon,
        EquipSlot::Costume if st.fee_costume > 0 => st.fee_costume,
        EquipSlot::Wing | EquipSlot::Costume if st.fee_wing > 0 => st.fee_wing,
        _ => st.fee_armor,
    })
}

/// Tính bằng Đá cấp 1.
pub fn stone_value(k: u8) -> u64 {
    4u64.pow(k.max(1) as u32 - 1)
}

/// `None` khi vượt Đá cấp 12.
pub fn fuse_target(value: u64) -> Option<u8> {
    (1..=STONE_MAX).find(|&t| stone_value(t) >= value)
}

pub fn fuse_rate(value: u64, t: u8) -> u32 {
    (value as u128 * 100 / stone_value(t) as u128).min(100) as u32
}

pub fn fuse_fee(t: u8) -> u64 {
    (stone_value(t) * 2).div_ceil(5)
}

/// Giá trị Tách đá của món loại `slot` ở +`plus`: theo bảng `split` (đo tới +7); quá bảng mỗi cấp cộng ⌈R/2⌉ của lần
/// nâng đó (docs/rules/smith.md#tách-đá).
pub fn split_value(s: &SmithRules, slot: EquipSlot, plus: u8) -> u64 {
    let table = match slot {
        EquipSlot::Ring | EquipSlot::Necklace => &s.split.ring,
        EquipSlot::Weapon => &s.split.weapon,
        EquipSlot::Costume if !s.split.costume.is_empty() => &s.split.costume,
        EquipSlot::Wing | EquipSlot::Costume if !s.split.wing.is_empty() => &s.split.wing,
        EquipSlot::Armor
        | EquipSlot::Hat
        | EquipSlot::Shoes
        | EquipSlot::Wing
        | EquipSlot::Costume => &s.split.armor,
        EquipSlot::Pet => return 0,
    };
    let plus = plus.min(PLUS_MAX);
    let measured_to = (table.len() as u8).min(PLUS_MAX);
    let measured = match plus.min(measured_to) {
        0 => 0,
        p => table[p as usize - 1],
    };
    measured
        + (measured_to..plus)
            .map(|k| need_for(s, slot, k).div_ceil(2))
            .sum::<u64>()
}

/// Đá (tính bằng Đá cấp 1) ít nhất trung bình để đập món loại `slot` từ +0 lên +`plus`. Mỗi lần nâng có Cẩn thận
/// (tỉ lệ = giá trị đá × 100 / R × `careful`) trung bình tốn ít nhất R × mẫu / tử; chưa tính phí, Kim và lần thất bại
/// lùi cấp.
pub fn upgrade_value_floor(s: &SmithRules, slot: EquipSlot, plus: u8) -> u64 {
    let (num, den) = s.careful;
    (0..plus.min(PLUS_MAX))
        .map(|k| need_for(s, slot, k) * den as u64 / num.max(1) as u64)
        .sum()
}

/// Xu và Kim (Cẩn thận) của các lần nâng từ +0 lên +`plus`.
fn upgrade_costs(s: &SmithRules, slot: EquipSlot, plus: u8) -> (u64, u64) {
    (0..plus.min(PLUS_MAX)).fold((0, 0), |(xu, kim), k| {
        let kim_k = s.steps.get(k as usize).map_or(0, |st| st.kim);
        (xu + upgrade_fee(s, slot, k), kim + kim_k)
    })
}

/// Cảnh báo (không chặn) khi bản sửa làm "đập rồi tách" sinh đá dễ hơn mặc định: Tách đá ở +p trả nhiều hơn
/// `upgrade_value_floor`, và so với `default` thì phần lãi đá lớn hơn hay phí Xu, Kim tới +p thấp hơn. Số đo game
/// gốc vốn đã lãi đá ở vài cấp (vũ khí +1…+6, nhẫn +4…+6 khi dùng Cẩn thận), bù bằng phí, Kim và món bị mất, nên chỉ
/// so với mặc định. Chỉ xét cấp + đạt được theo `plus_cap`; mỗi loại món một dòng, ở cấp đầu tiên.
pub fn split_warnings(next: &SmithRules, default: &SmithRules) -> Vec<String> {
    let margin = |s: &SmithRules, slot, p| {
        split_value(s, slot, p) as i128 - upgrade_value_floor(s, slot, p) as i128
    };
    let top = |slot| gear_plus_cap(next, slot, u16::MAX).min(PLUS_MAX);
    // Cánh chưa có số riêng thì y như áo, cải trang thì y như cánh: không xét lại để khỏi báo trùng.
    let costume_own = !next.split.costume.is_empty()
        || next
            .steps
            .iter()
            .any(|st| st.need_costume > 0 || st.fee_costume > 0);
    let wing_own = !next.split.wing.is_empty()
        || next
            .steps
            .iter()
            .any(|st| st.need_wing > 0 || st.fee_wing > 0);
    let kinds = [
        (EquipSlot::Ring, "nhẫn, dây chuyền"),
        (EquipSlot::Armor, "áo, nón, giày"),
        (EquipSlot::Weapon, "vũ khí"),
        (EquipSlot::Wing, "cánh"),
        (EquipSlot::Costume, "cải trang"),
    ];
    let mut out = Vec::new();
    for (slot, label) in kinds {
        if (slot == EquipSlot::Wing && !wing_own) || (slot == EquipSlot::Costume && !costume_own) {
            continue;
        }
        let why = |p: u8| {
            let m = margin(next, slot, p);
            if m <= 0 {
                return None;
            }
            let (xu, kim) = upgrade_costs(next, slot, p);
            let (dxu, dkim) = upgrade_costs(default, slot, p);
            let mut r = Vec::new();
            if m > margin(default, slot, p) {
                r.push(format!(
                    "lãi {m} (mặc định {})",
                    margin(default, slot, p).max(0)
                ));
            }
            if xu < dxu {
                r.push(format!("phí {xu} Xu (mặc định {dxu})"));
            }
            if kim < dkim {
                r.push(format!("Kim Cẩn thận {kim} (mặc định {dkim})"));
            }
            (!r.is_empty()).then(|| r.join(", "))
        };
        let bad: Vec<(u8, String)> = (1..=top(slot))
            .filter_map(|p| why(p).map(|w| (p, w)))
            .collect();
        let Some((p, w)) = bad.first() else {
            continue;
        };
        let more = match bad.len() - 1 {
            0 => String::new(),
            n => format!(" (và {n} cấp + khác)"),
        };
        out.push(format!(
            "Pháp sư: tách {label} +{p} ra {} Đá cấp 1, đập từ +0 lên +{p} tốn trung bình ít nhất {} (có Cẩn thận); \
             {w}{more}: người chơi đập rồi tách có thể sinh đá",
            split_value(next, slot, *p),
            upgrade_value_floor(next, slot, *p),
        ));
    }
    out
}

/// Ít viên nhất (đổi từ cấp cao xuống), trả theo cấp tăng dần như câu "Nhận được: 3 Đá cấp 1, 1 Đá cấp 4, …" của
/// game gốc: `(cấp đá, số viên)`.
pub fn stones_for(value: u64) -> Vec<(u8, u64)> {
    let mut left = value;
    let mut out = Vec::new();
    for k in (1..=STONE_MAX).rev() {
        let n = left / stone_value(k);
        if n > 0 {
            out.push((k, n));
            left -= n * stone_value(k);
        }
    }
    out.reverse();
    out
}

/// Thành công khi số này nhỏ hơn tỉ lệ (100% luôn thành công).
pub fn roll(rng: &mut Rng) -> u32 {
    rng.below(100) as u32
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Job {
    Upgrade = 0,
    Fuse = 1,
    Split = 2,
    Transmute = 3,
    /// Trang bị → Đổi hệ trang bị.
    Reelement = 4,
    /// Chế tạo → Ghép Nhẫn Luyện Ngục.
    RingMerge = 5,
    /// Linh thú & cánh → Khai Linh, Tẩy Linh, Phóng sinh.
    SpiritOpen = 6,
    SpiritWash = 7,
    SpiritRelease = 8,
    /// Ghép bùa (Bùa bảo vệ, Chuyển hoá trang bị).
    CharmMerge = 9,
    /// Linh thú & cánh → Tẩy cánh, cải trang.
    GearWash = 10,
    /// Bảo thạch (gói SmithGem, `gem.rs`): Đục lỗ (`Socket` của app).
    Drill = 11,
    StarUp = 12,
    /// Khảm bảo thạch.
    Inlay = 13,
    /// Tháo bảo thạch.
    Unsocket = 14,
    GemCraft = 15,
    GemFuse = 16,
}

impl Job {
    /// Việc Bảo thạch theo mã trong gói SmithGem.
    pub fn gem_from_u8(v: u8) -> Option<Self> {
        Some(match v {
            11 => Self::Drill,
            12 => Self::StarUp,
            13 => Self::Inlay,
            14 => Self::Unsocket,
            15 => Self::GemCraft,
            16 => Self::GemFuse,
            _ => return None,
        })
    }

    /// Chữ của nút mở việc này trong menu Pháp sư (`[[npc.menu]]` của world.toml); test `every_job_has_its_button` giữ
    /// cho khớp.
    pub fn menu_label(self, careful: bool) -> &'static str {
        match self {
            Self::Upgrade if careful => "Nâng cấp [Cẩn thận]",
            Self::Upgrade => "Nâng cấp [Thường]",
            Self::Fuse => "Luyện đá",
            Self::Split => "Tách đá",
            Self::Transmute => "Chuyển hoá trang bị",
            Self::Reelement => "Đổi hệ trang bị",
            Self::RingMerge => "Ghép Nhẫn Luyện Ngục",
            Self::SpiritOpen => "Khai Linh",
            Self::SpiritWash => "Tẩy Linh",
            Self::SpiritRelease => "Phóng sinh",
            Self::CharmMerge => "Ghép bùa",
            Self::GearWash => "Tẩy cánh, cải trang",
            Self::Drill => "Đục lỗ",
            Self::StarUp => "Nâng sao",
            Self::Inlay => "Khảm bảo thạch",
            Self::Unsocket => "Gỡ bảo thạch",
            Self::GemCraft => "Chế Tạo Bảo Thạch",
            Self::GemFuse => "Dung hợp bảo thạch",
        }
    }
}

/// Nút của việc `job` có đang mở ở menu Pháp sư không (docs/rules/npc-menu.md#tắt-một-nút). `careful`: Nâng cấp [Cẩn thận].
pub fn check_open(cat: &Catalog, job: Job, careful: bool) -> Result<(), CommonError> {
    crate::npc_menu::check(cat, cat.smith.npc, job.menu_label(careful))
}

/// Báo giá (gói SmithQuote). `text`: các dòng, server dịch rồi nối bằng `\n` (`Quote<String>` là bản đã dịch).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Quote<T = Vec<QuoteLine>> {
    pub ready: bool,
    pub text: T,
    pub rate: u32,
    pub fee: u64,
    pub fee_currency: Currency,
    pub kim: u64,
    pub preview: Vec<Grant>,
    /// Lựa chọn người chơi phải chọn trước (Tẩy Linh có Định Linh Phù: các dòng giữ được); client hỏi giá lại kèm vị trí đã
    /// chọn. Rỗng ở mọi việc khác.
    pub choices: Vec<T>,
}

impl Quote {
    pub fn refused(e: GameError) -> Self {
        Quote {
            ready: false,
            text: vec![e.into()],
            rate: 0,
            fee: 0,
            fee_currency: Currency::Xu,
            kim: 0,
            preview: Vec::new(),
            choices: Vec::new(),
        }
    }
}

impl<T> Quote<T> {
    /// Cùng báo giá với chữ (và chữ các lựa chọn) đổi bằng `f` (server: dịch các dòng).
    pub fn map_text<U>(self, mut f: impl FnMut(T) -> U) -> Quote<U> {
        Quote {
            ready: self.ready,
            text: f(self.text),
            choices: self.choices.into_iter().map(&mut f).collect(),
            rate: self.rate,
            fee: self.fee,
            fee_currency: self.fee_currency,
            kim: self.kim,
            preview: self.preview,
        }
    }
}

/// Kết quả (gói SmithResult); `Done<String>` là bản đã dịch. `log`: dòng Lịch sử đập, mở của việc này.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Done<T = SmithDone> {
    pub success: bool,
    pub text: T,
    pub items: Vec<BagItem>,
    pub log: Action,
}

impl<T> Done<T> {
    pub fn map_text<U>(self, f: impl FnOnce(T) -> U) -> Done<U> {
        Done {
            success: self.success,
            text: f(self.text),
            items: self.items,
            log: self.log,
        }
    }
}

/// Đứng gần Pháp sư.
pub fn near_smith(cat: &Catalog, p: &Player) -> Result<(), SmithError> {
    let npc = cat
        .npc(cat.smith.npc)
        .filter(|_| cat.smith.npc != 0)
        .ok_or(SmithError::NoSmith)?;
    let c = &p.character;
    if npc.map != c.map || !npc.reaches(c.x, c.y, TALK_RANGE) {
        return Err(SmithError::ComeCloser {
            npc: npc.name.clone(),
        });
    }
    Ok(())
}

pub fn plus_name(cat: &Catalog, item: u32, plus: u8) -> String {
    match plus {
        0 => cat.item_name(item),
        n => format!("{} +{n}", cat.item_name(item)),
    }
}

/// Thú cưng: Thợ Rèn và Pháp sư (Nâng cấp, Chuyển hoá, Tách đá, Đổi hệ) trả "Vật phẩm không phù hợp". Cánh
/// nâng được tới +16 (Cẩm nang) như Áo: phí, đá cần, tỉ lệ, Tách đá theo cột áo; phí, đá riêng của cánh chưa đo (project
/// đặt, docs/rules/smith.md). Cải trang như cánh, trần riêng `gear.costume.plus_cap` (docs/rules/items.md#cải-trang).
pub const SMITH_REFUSES: [EquipSlot; 1] = [EquipSlot::Pet];

fn gear_at<'a>(
    cat: &'a Catalog,
    p: &Player,
    slot: u8,
) -> Result<(BagItem, &'a ItemDef), GameError> {
    let b = items::at(&p.bag, slot).ok_or(CommonError::SlotEmpty)?;
    let def = cat.item(b.item_id).filter(|d| {
        d.equip
            .as_ref()
            .is_some_and(|e| !SMITH_REFUSES.contains(&e.slot))
    });
    def.map(|d| (b, d))
        .ok_or_else(|| SmithError::NotSuitable.into())
}

/// Món cường hoá lên được (Nâng cấp, đích của Chuyển hoá): không phải nhẫn Luyện Ngục, chỉ để vào tầng và ghép lên tầng
/// (chủ game đặt 16/12), cũng không phải cải trang khi admin để mỗi cấp + cộng 0% (`gear::plus_adds`). Món lỡ có +N từ trước
/// vẫn Tách đá, làm nguồn Chuyển hoá được để lấy lại phần đã nâng.
pub fn upgradable(cat: &Catalog, item_id: u32, roll: u64) -> bool {
    crate::luyen_nguc::ring_tier(cat, item_id).is_none()
        && crate::gear::plus_adds(cat, item_id, roll)
}

fn equip_level(def: &ItemDef) -> u16 {
    def.equip.as_ref().map_or(0, |e| e.level)
}

fn equip_slot(def: &ItemDef) -> EquipSlot {
    def.equip.as_ref().map_or(EquipSlot::Weapon, |e| e.slot)
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Stones {
    pub picks: Vec<(u8, u16)>,
    pub value: u64,
    pub count: u32,
    pub all_unlocked: bool,
    /// Ô của viên cấp cao nhất (ô đặt trước nếu bằng cấp): viên trả lại khi Luyện đá thất bại.
    pub top: u8,
}

fn stones(cat: &Catalog, p: &Player, picks: &[(u8, u16)]) -> Result<Stones, GameError> {
    let mut merged: Vec<(u8, u16)> = Vec::new();
    for &(slot, qty) in picks {
        if qty == 0 {
            return Err(SmithError::BadQty.into());
        }
        match merged.iter_mut().find(|m| m.0 == slot) {
            Some(m) => m.1 = m.1.saturating_add(qty),
            None => merged.push((slot, qty)),
        }
    }
    let mut out = Stones {
        picks: merged.clone(),
        value: 0,
        count: 0,
        all_unlocked: true,
        top: 0,
    };
    let mut top_level = 0;
    for (slot, qty) in merged {
        let b = items::at(&p.bag, slot).ok_or(CommonError::SlotEmpty)?;
        let def = cat
            .item(b.item_id)
            .filter(|d| d.stone > 0)
            .ok_or(SmithError::NotSuitable)?;
        if qty > b.qty {
            return Err(SmithError::NotEnoughQty.into());
        }
        if def.stone > top_level {
            top_level = def.stone;
            out.top = slot;
        }
        out.value += def.stone_value() * qty as u64;
        out.count += qty as u32;
        out.all_unlocked &= !b.locked;
    }
    Ok(out)
}

/// `keep`: ô giữ lại một viên (Luyện đá thất bại). Trả các viên đã lấy (lịch sử đập, mở).
fn take_stones(p: &mut Player, s: &Stones, keep: Option<u8>) -> Vec<ActionItem> {
    let mut taken = Vec::new();
    for &(slot, qty) in &s.picks {
        let qty = qty - u16::from(keep == Some(slot));
        if qty > 0 {
            if let Some(b) = items::at(&p.bag, slot) {
                taken.push(ActionItem::of_bag(&b, qty));
            }
            items::take_at(&mut p.bag, slot, qty);
        }
    }
    taken
}

fn fee_line(fee: u64, currency: Currency) -> QuoteLine {
    SmithLine::Fee { fee, currency }.into()
}

fn afford(p: &Player, fee: u64, cur: Currency, kim: u64) -> Result<(), SmithError> {
    let c = &p.character;
    if c.kim < kim {
        return Err(SmithError::NoKim);
    }
    if wallet::balance(c, cur) < fee {
        return Err(SmithError::NoCurrency { currency: cur });
    }
    Ok(())
}

/// Trả tiền đã trừ (lịch sử đập, mở).
fn pay(p: &mut Player, fee: u64, cur: Currency, kim: u64) -> Result<Spent, GameError> {
    afford(p, fee, cur, kim)?;
    let c = &mut p.character;
    wallet::pay(c, Currency::Kim, kim)?;
    wallet::pay(c, cur, fee)?;
    let mut spent = Spent::of(cur, fee);
    spent.kim += kim;
    Ok(spent)
}

/// Báo giá sẵn sàng, hay thêm ở cuối một dòng lời từ chối (`extra`, rồi thiếu tiền).
fn finish(mut q: Quote, p: &Player, extra: Result<(), SmithError>) -> Quote {
    match extra.and_then(|_| afford(p, q.fee, q.fee_currency, q.kim)) {
        Ok(()) => q.ready = true,
        Err(e) => q.text.push(e.into()),
    }
    q
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct UpgradeRequest {
    pub careful: bool,
    pub item: u8,
    pub charm: Option<u8>,
    pub stones: Vec<(u8, u16)>,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct UpgradePlan {
    pub item: BagItem,
    pub stones: Stones,
    pub charm: Option<u8>,
    pub rate: u32,
    pub fee: u64,
    pub kim: u64,
    pub fail_to: u8,
}

/// Món ở ô `slot` (ô túi, hay mã của món đang mặc: [`worn_code`]) nâng thêm được một cấp: trang bị Pháp sư
/// nhận, chưa hết hạn, chưa tới trần theo cấp nhân vật.
fn upgrade_item<'a>(
    cat: &'a Catalog,
    p: &Player,
    slot: u8,
) -> Result<(BagItem, &'a ItemDef), GameError> {
    let (item, def) = worn::gear_or_worn_at(cat, p, slot)?;
    // Cải trang hết hạn không mặc lại được: nâng chỉ phí đá. Tách đá để lấy lại đá thì được.
    if item.term.ended() || !upgradable(cat, item.item_id, item.roll) {
        return Err(SmithError::NotSuitable.into());
    }
    let cap = item_plus_cap(cat, def, p.character.level);
    if item.plus >= cap {
        let item = def.name.clone();
        return Err(match wing_next_level(cat, def, p.character.level) {
            Some(level) => SmithError::PlusLevelCap { item, cap, level },
            None => SmithError::PlusMaxed { item, cap },
        }
        .into());
    }
    Ok((item, def))
}

pub fn plan_upgrade(
    cat: &Catalog,
    p: &Player,
    r: &UpgradeRequest,
) -> Result<UpgradePlan, GameError> {
    near_smith(cat, p)?;
    let (item, def) = upgrade_item(cat, p, r.item)?;
    let target = item.plus + 1;
    let charm = match r.charm {
        None => None,
        Some(slot) => {
            let b = items::at(&p.bag, slot).ok_or(CommonError::SlotEmpty)?;
            let c = cat
                .item(b.item_id)
                .filter(|d| d.charm > 0)
                .ok_or(SmithError::NotSuitable)?;
            if c.charm < target {
                return Err(SmithError::CharmTooLow {
                    item: c.name.clone(),
                    max: c.charm,
                }
                .into());
            }
            Some(slot)
        }
    };
    if r.stones.is_empty() {
        return Err(SmithError::NeedItemAndStones.into());
    }
    let stones = stones(cat, p, &r.stones)?;
    let sm = &cat.smith;
    if stones.count > sm.upgrade_stones {
        return Err(SmithError::TooManyStones {
            max: sm.upgrade_stones,
        }
        .into());
    }
    let kim = sm.steps.get(item.plus as usize).map_or(0, |st| st.kim);
    Ok(UpgradePlan {
        item,
        rate: upgrade_rate(sm, equip_slot(def), item.plus, stones.value, r.careful),
        fee: upgrade_fee(sm, equip_slot(def), item.plus),
        kim: if r.careful { kim } else { 0 },
        fail_to: if charm.is_some() {
            item.plus
        } else {
            fail_level(item.plus)
        },
        stones,
        charm,
    })
}

pub fn quote_upgrade(cat: &Catalog, p: &Player, r: &UpgradeRequest) -> Quote {
    let plan = match plan_upgrade(cat, p, r) {
        Ok(plan) => plan,
        Err(e) => return Quote::refused(e),
    };
    // Dòng Kim chỉ khi có tốn Kim (Cẩn thận): Thường không hiện "Cần: 0 Kim".
    let mut text = vec![fee_line(plan.fee, Currency::Xu)];
    if plan.kim > 0 {
        text.push(SmithLine::Kim { kim: plan.kim }.into());
    }
    text.push(SmithLine::Rate { rate: plan.rate }.into());
    // Thất bại thì sao, ghi trước khi bấm: tụt mốc, giữ cấp nhờ bùa, hay chỉ mất đá (dưới +4 và đúng mốc không tụt).
    // Bùa bị dùng cả khi cấp này không cần bùa, nên dòng đó báo mất bùa. Chắc thành công (100%) thì không có dòng này.
    let plus = plan.item.plus;
    if plan.rate < 100 {
        let saves = fail_level(plus) < plus;
        text.push(
            match (plan.charm.is_some(), saves) {
                _ if plan.fail_to < plus => SmithLine::FailTo { plus: plan.fail_to },
                (true, true) => SmithLine::CharmKeep { plus },
                (true, false) => SmithLine::CharmUnused { plus },
                (false, _) => SmithLine::FailKeep { plus },
            }
            .into(),
        );
    }
    let after = Grant {
        plus: plan.item.plus + 1,
        locked: true,
        ..Grant::of_bag(&plan.item, 1)
    };
    let q = Quote {
        ready: false,
        text,
        rate: plan.rate,
        fee: plan.fee,
        fee_currency: Currency::Xu,
        kim: plan.kim,
        preview: vec![after],
        choices: Vec::new(),
    };
    finish(q, p, Ok(()))
}

pub fn upgrade(
    cat: &Catalog,
    p: &mut Player,
    r: &UpgradeRequest,
    roll: u32,
    out: &mut Outcome,
) -> Result<Done, GameError> {
    let plan = plan_upgrade(cat, p, r)?;
    let spent = pay(p, plan.fee, Currency::Xu, plan.kim)?;
    let mut materials = take_stones(p, &plan.stones, None);
    if let Some(slot) = plan.charm {
        if let Some(b) = items::at(&p.bag, slot) {
            materials.push(ActionItem::of_bag(&b, 1));
        }
        items::take_at(&mut p.bag, slot, 1);
    }
    let success = plan.rate >= 100 || roll < plan.rate;
    let mut item = plan.item;
    let it = &mut item;
    let name = cat.item_name(it.item_id);
    let text = if success {
        it.plus += 1;
        it.locked = true;
        SmithDone::UpgradeOk {
            item: name,
            plus: it.plus,
        }
    } else {
        it.plus = plan.fail_to;
        let item = plus_name(cat, it.item_id, it.plus);
        match plan.charm {
            Some(_) => SmithDone::UpgradeFailCharm { item },
            None => SmithDone::UpgradeFail { item },
        }
    };
    worn::put_back(cat, p, &item, out)?;
    if success {
        crate::events::apply(cat, p, &crate::events::GameEvent::Upgraded, out);
    }
    out.bag_changed = true;
    out.character_changed = true;
    let log = Action {
        result: ActionResult::of(success, plan.item.plus, item.plus),
        plus_after: item.plus,
        rate: Some(plan.rate),
        roll: Some(roll),
        spent,
        materials,
        ..Action::on(ActionKind::Upgrade, &plan.item)
    };
    Ok(Done {
        success,
        text,
        items: vec![item],
        log,
    })
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct FuseRequest {
    pub stones: Vec<(u8, u16)>,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct FusePlan {
    pub stones: Stones,
    pub target: u8,
    pub rate: u32,
    pub fee: u64,
    pub fee_currency: Currency,
    /// Mọi viên đặt vào chưa khoá: đá ra không khoá.
    pub unlocked: bool,
}

impl FusePlan {
    /// Đá ra khi trúng.
    fn grant(&self, cat: &Catalog) -> Option<Grant> {
        stone_item(cat, self.target).map(|id| Grant {
            locked: !self.unlocked,
            ..Grant::new(id, 1)
        })
    }
}

pub fn plan_fuse(cat: &Catalog, p: &Player, r: &FuseRequest) -> Result<FusePlan, GameError> {
    near_smith(cat, p)?;
    let stones = stones(cat, p, &r.stones)?;
    if !(cat.smith.fuse_min..=cat.smith.fuse_max).contains(&stones.count) {
        return Err(need_fuse_count(&cat.smith).into());
    }
    let target = fuse_target(stones.value).ok_or(SmithError::FuseTooHigh)?;
    let unlocked = stones.all_unlocked;
    Ok(FusePlan {
        target,
        rate: fuse_rate(stones.value, target),
        fee: fuse_fee(target),
        fee_currency: Currency::Xu,
        unlocked,
        stones,
    })
}

/// Đủ chỗ cho `grants` sau khi trừ `takes` (`(ô, số lượng)`). Xét **trước khi bốc**: túi đầy mà chỉ báo lúc thành công thì lần
/// thắng bị huỷ còn lần thua vẫn mất đồ.
fn room_after(
    cat: &Catalog,
    p: &Player,
    takes: &[(u8, u16)],
    grants: &[Grant],
) -> Result<(), SmithError> {
    let mut bag = p.bag.clone();
    for &(slot, n) in takes {
        items::take_at(&mut bag, slot, n).ok_or(SmithError::NotEnoughQty)?;
    }
    if items::add_grants(cat, &mut bag, items::capacity(&p.character), grants) {
        Ok(())
    } else {
        Err(SmithError::BagNoRoom)
    }
}

fn stone_item(cat: &Catalog, k: u8) -> Option<u32> {
    cat.items.iter().find(|i| i.stone == k).map(|i| i.id)
}

pub fn quote_fuse(cat: &Catalog, p: &Player, r: &FuseRequest) -> Quote {
    let plan = match plan_fuse(cat, p, r) {
        Ok(plan) => plan,
        Err(e) => return Quote::refused(e),
    };
    let level = plan.target;
    let target = if plan.unlocked {
        SmithLine::FuseTarget { level }
    } else {
        SmithLine::FuseTargetLocked { level }
    };
    let text = vec![
        target.into(),
        fee_line(plan.fee, plan.fee_currency),
        SmithLine::Rate { rate: plan.rate }.into(),
    ];
    let preview: Vec<Grant> = plan.grant(cat).into_iter().collect();
    let enough = if plan.rate > cat.smith.fuse_min_rate {
        room_after(cat, p, &plan.stones.picks, &preview)
    } else {
        Err(fuse_rate_too_low(&cat.smith))
    };
    let q = Quote {
        ready: false,
        text,
        rate: plan.rate,
        fee: plan.fee,
        fee_currency: plan.fee_currency,
        kim: 0,
        preview,
        choices: Vec::new(),
    };
    finish(q, p, enough)
}

pub fn fuse(
    cat: &Catalog,
    p: &mut Player,
    r: &FuseRequest,
    roll: u32,
    out: &mut Outcome,
) -> Result<Done, GameError> {
    let plan = plan_fuse(cat, p, r)?;
    if plan.rate <= cat.smith.fuse_min_rate {
        return Err(fuse_rate_too_low(&cat.smith).into());
    }
    let g = plan.grant(cat).ok_or(SmithError::NoStoneItem)?;
    let id = g.item_id;
    room_after(cat, p, &plan.stones.picks, &[g])?;
    let spent = pay(p, plan.fee, plan.fee_currency, 0)?;
    let success = plan.rate >= 100 || roll < plan.rate;
    out.bag_changed = true;
    out.character_changed = true;
    let log = Action {
        rate: Some(plan.rate),
        roll: Some(roll),
        spent,
        ..Action::new(ActionKind::Fuse, id)
    };
    if !success {
        // Đo MN1: thất bại mất phí và mọi viên trừ một viên cấp cao nhất, viên đó ở lại ô cũ (s2c/93 kèm bản ghi của nó).
        let materials = take_stones(p, &plan.stones, Some(plan.stones.top));
        let kept = items::at(&p.bag, plan.stones.top);
        return Ok(Done {
            success,
            text: SmithDone::FuseFail {
                lost: plan.stones.count - 1,
                kept: kept.map_or_else(String::new, |b| cat.item_name(b.item_id)),
            },
            items: kept.into_iter().collect(),
            log: Action {
                result: ActionResult::Failed,
                materials,
                ..log
            },
        });
    }
    let materials = take_stones(p, &plan.stones, None);
    let before = p.bag.clone();
    if !items::give(cat, p, &[g]) {
        return Err(SmithError::BagNoRoom.into());
    }
    let items = received(&before, &p.bag);
    Ok(Done {
        success,
        text: SmithDone::FuseOk {
            item: cat.item_name(id),
        },
        items,
        log: Action {
            materials,
            received: vec![ActionItem::of_grant(&g)],
            ..log
        },
    })
}

fn received(before: &[BagItem], after: &[BagItem]) -> Vec<BagItem> {
    items::changed_slots(before, after)
        .into_iter()
        .filter_map(|(_, b)| b)
        .collect()
}

fn split_grants(cat: &Catalog, slot: EquipSlot, plus: u8) -> Vec<Grant> {
    stones_for(split_value(&cat.smith, slot, plus))
        .into_iter()
        .filter_map(|(k, n)| {
            Some(Grant::locked(
                stone_item(cat, k)?,
                n.min(u16::MAX as u64) as u16,
            ))
        })
        .collect()
}

/// `(số lượng, tên)` của các món nhận được, cho câu "Nhận được: …".
fn received_list(cat: &Catalog, grants: &[Grant]) -> Vec<(u16, String)> {
    grants
        .iter()
        .map(|g| (g.qty, cat.item_name(g.item_id)))
        .collect()
}

pub fn plan_split(cat: &Catalog, p: &Player, slot: u8) -> Result<(BagItem, Vec<Grant>), GameError> {
    near_smith(cat, p)?;
    let (item, def) = gear_at(cat, p, slot)?;
    if item.plus == 0 {
        return Err(SmithError::NeedUpgraded.into());
    }
    Ok((item, split_grants(cat, equip_slot(def), item.plus)))
}

pub fn quote_split(cat: &Catalog, p: &Player, slot: u8) -> Quote {
    let (_, grants) = match plan_split(cat, p, slot) {
        Ok(x) => x,
        Err(e) => return Quote::refused(e),
    };
    let mut bag = p.bag.clone();
    let room = if items::add_grants(cat, &mut bag, items::capacity(&p.character), &grants) {
        Ok(())
    } else {
        Err(SmithError::BagNoRoom)
    };
    let q = Quote {
        ready: false,
        text: vec![SmithLine::Received {
            items: received_list(cat, &grants),
        }
        .into()],
        rate: 100,
        fee: 0,
        fee_currency: Currency::Xu,
        kim: 0,
        preview: grants,
        choices: Vec::new(),
    };
    finish(q, p, room)
}

pub fn split(
    cat: &Catalog,
    p: &mut Player,
    slot: u8,
    out: &mut Outcome,
) -> Result<Done, GameError> {
    let (item, grants) = plan_split(cat, p, slot)?;
    let before = p.bag.clone();
    if let Some(b) = p.bag.iter_mut().find(|b| b.slot == item.slot) {
        b.plus = 0;
    }
    if !items::give(cat, p, &grants) {
        return Err(SmithError::BagNoRoom.into());
    }
    out.bag_changed = true;
    Ok(Done {
        success: true,
        text: SmithDone::Split {
            items: received_list(cat, &grants),
        },
        items: received(&before, &p.bag),
        log: Action {
            plus_after: 0,
            rate: Some(100),
            received: grants.iter().map(ActionItem::of_grant).collect(),
            ..Action::on(ActionKind::Split, &item)
        },
    })
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct TransmuteRequest {
    pub source: u8,
    pub target: u8,
    pub item: u8,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct TransmutePlan {
    pub source: BagItem,
    pub target: BagItem,
    pub item: u8,
    pub item_name: String,
    pub max: u8,
    /// Cấp nguồn, chặn ở trần của món đích.
    pub plus: u8,
}

pub fn plan_transmute(
    cat: &Catalog,
    p: &Player,
    r: &TransmuteRequest,
) -> Result<TransmutePlan, GameError> {
    near_smith(cat, p)?;
    if r.source == r.target {
        return Err(SmithError::NeedTransmute.into());
    }
    let (src, src_def) = gear_at(cat, p, r.source).map_err(|_| SmithError::NeedTransmute)?;
    let (dst, dst_def) = gear_at(cat, p, r.target).map_err(|_| SmithError::NeedTransmute)?;
    if src.plus == 0 || dst.plus != 0 || dst.term.ended() {
        return Err(SmithError::NeedTransmute.into());
    }
    // Lỗ, đá, sao đi theo +N sang món đích, nên đích phải chưa đục lỗ, chưa nâng sao (docs/rules/smith.md#bảo-thạch).
    if dst.gems.holes > 0 || dst.gems.stars > 0 {
        return Err(SmithError::TransmuteTargetGems.into());
    }
    if !upgradable(cat, dst.item_id, dst.roll) {
        return Err(SmithError::NotSuitable.into());
    }
    if equip_slot(src_def) != equip_slot(dst_def) {
        return Err(SmithError::TransmuteSameKind.into());
    }
    if equip_level(dst_def) < equip_level(src_def) {
        return Err(SmithError::TransmuteTier.into());
    }
    let it = items::at(&p.bag, r.item).ok_or(SmithError::NeedTransmute)?;
    let def = cat
        .item(it.item_id)
        .filter(|d| d.transmute > 0)
        .ok_or(SmithError::NeedTransmute)?;
    if src.plus > def.transmute {
        return Err(SmithError::TransmuteMax {
            item: def.name.clone(),
            max: def.transmute,
        }
        .into());
    }
    Ok(TransmutePlan {
        source: src,
        target: dst,
        item: r.item,
        item_name: def.name.clone(),
        max: def.transmute,
        plus: src.plus.min(item_plus_cap(cat, dst_def, p.character.level)),
    })
}

pub fn quote_transmute(cat: &Catalog, p: &Player, r: &TransmuteRequest) -> Quote {
    let plan = match plan_transmute(cat, p, r) {
        Ok(plan) => plan,
        Err(e) => return Quote::refused(e),
    };
    let level = |b: &BagItem| cat.item(b.item_id).map_or(0, equip_level);
    let text = vec![SmithLine::Transmute {
        source: plus_name(cat, plan.source.item_id, plan.source.plus),
        source_tier: tier_name(level(&plan.source)).to_string(),
        target: cat.item_name(plan.target.item_id),
        target_tier: tier_name(level(&plan.target)).to_string(),
        item: plan.item_name.clone(),
        max: plan.max,
        plus: plan.plus,
        source_item: cat.item_name(plan.source.item_id),
    }
    .into()];
    let after = Grant {
        plus: plan.plus,
        locked: true,
        element: plan.target.element,
        quality: plan.target.quality,
        roll: plan.target.roll,
        term: plan.target.term,
        gems: plan.source.gems,
        ..Grant::new(plan.target.item_id, 1)
    };
    let q = Quote {
        ready: false,
        text,
        rate: 100,
        fee: 0,
        fee_currency: Currency::Xu,
        kim: 0,
        preview: vec![after],
        choices: Vec::new(),
    };
    finish(q, p, Ok(()))
}

pub fn transmute(
    cat: &Catalog,
    p: &mut Player,
    r: &TransmuteRequest,
    out: &mut Outcome,
) -> Result<Done, GameError> {
    let plan = plan_transmute(cat, p, r)?;
    let scroll = items::at(&p.bag, plan.item).map(|b| ActionItem::of_bag(&b, 1));
    items::take_at(&mut p.bag, plan.item, 1);
    let mut items = Vec::new();
    for b in p.bag.iter_mut() {
        if b.slot == plan.source.slot {
            b.plus = 0;
            b.gems = Gems::NONE;
            items.push(*b);
        } else if b.slot == plan.target.slot {
            b.plus = plan.plus;
            b.gems = plan.source.gems;
            b.locked = true;
            items.push(*b);
        }
    }
    out.bag_changed = true;
    // Món nguồn còn lại nhưng về +0: ghi là đưa vào món +N, nhận lại món +0.
    let src = plan.source;
    let log = Action {
        plus_after: plan.plus,
        rate: Some(100),
        materials: scroll
            .into_iter()
            .chain([ActionItem::of_bag(&src, 1)])
            .collect(),
        received: vec![ActionItem {
            plus: 0,
            gems: Gems::NONE,
            ..ActionItem::of_bag(&src, 1)
        }],
        ..Action::on(ActionKind::Transmute, &plan.target)
    };
    Ok(Done {
        success: true,
        text: SmithDone::Transmute {
            target: plus_name(cat, plan.target.item_id, plan.plus),
            source: cat.item_name(plan.source.item_id),
        },
        items,
        log,
    })
}

#[cfg(test)]
mod tests;
