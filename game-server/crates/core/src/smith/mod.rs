//! Pháp sư: mỗi việc là một yêu cầu không trạng thái ("hỏi giá" rồi "bắt đầu" cùng tham số). Luật: docs/rules/smith.md
//! Hàm ở đây chỉ đổi `Player`; server chạy chúng trong `Store::update_player`, từ chối thì bỏ mọi thay đổi.

mod config;
mod pair;
mod spirit;

pub use config::*;
pub use pair::*;
pub use spirit::*;

use crate::data::{Catalog, EquipSlot, ItemDef, STONE_MAX, TALK_RANGE};
use crate::items::{self, Grant};
use crate::model::{BagItem, Player};
use crate::quests::Outcome;
use crate::rng::Rng;
use crate::wallet::{self, amount_text, Currency};

pub const PLUS_MAX: u8 = 16;

pub const NEED_ITEM_AND_STONES: &str = "Cần chọn trang bị và đá (có thể thêm bùa bảo vệ)";
pub const NOT_SUITABLE: &str = "Vật phẩm không phù hợp";
pub const NEED_UPGRADED: &str = "Cần chọn trang bị đã nâng cấp";
pub const BAG_NO_ROOM: &str = "Rương đồ không đủ ô trống";
pub const NEED_TRANSMUTE: &str =
    "Cần trang bị nguồn (đã cường hoá), trang bị đích (+0) và vật phẩm Chuyển hoá";
pub const TRANSMUTE_SAME_KIND: &str = "Trang bị đích phải cùng loại với trang bị nguồn";

/// "Cần chọn đá số lượng 2 đến 24" theo `fuse_min`, `fuse_max`.
pub fn need_fuse_count(s: &SmithRules) -> String {
    format!("Cần chọn đá số lượng {} đến {}", s.fuse_min, s.fuse_max)
}

/// "Tỉ lệ trên 40% mới có thể thực hiện" theo `fuse_min_rate`.
pub fn fuse_rate_too_low(s: &SmithRules) -> String {
    format!("Tỉ lệ trên {}% mới có thể thực hiện", s.fuse_min_rate)
}

pub fn plus_cap(s: &SmithRules, level: u16) -> u8 {
    s.plus_cap
        .iter()
        .find(|c| level <= c.max_level)
        .or(s.plus_cap.last())
        .map_or(PLUS_MAX, |c| c.plus)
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

pub fn fail_level(plus: u8) -> u8 {
    [14, 12, 8, 4]
        .into_iter()
        .find(|&m| plus >= m)
        .unwrap_or(plus)
}

/// R của lần nâng +`plus`→+`plus`+1 cho loại món `slot` (0: quá +16).
pub fn need_for(s: &SmithRules, slot: EquipSlot, plus: u8) -> u64 {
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
        EquipSlot::Armor | EquipSlot::Hat | EquipSlot::Shoes => &s.split.armor,
        EquipSlot::Pet | EquipSlot::Wing => return 0,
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
/// (tỉ lệ = giá trị đá × 100 / R × `careful`) trung bình tốn ít nhất R × mẫu / tử; chưa tính phí, Lượng và lần thất bại
/// lùi cấp.
pub fn upgrade_value_floor(s: &SmithRules, slot: EquipSlot, plus: u8) -> u64 {
    let (num, den) = s.careful;
    (0..plus.min(PLUS_MAX))
        .map(|k| need_for(s, slot, k) * den as u64 / num.max(1) as u64)
        .sum()
}

/// Xu khóa và Lượng (Cẩn thận) của các lần nâng từ +0 lên +`plus`.
fn upgrade_costs(s: &SmithRules, slot: EquipSlot, plus: u8) -> (u64, u64) {
    (0..plus.min(PLUS_MAX)).fold((0, 0), |(xu, luong), k| {
        let luong_k = s.steps.get(k as usize).map_or(0, |st| st.luong);
        (xu + upgrade_fee(s, slot, k), luong + luong_k)
    })
}

/// Cảnh báo (không chặn) khi bản sửa làm "đập rồi tách" sinh đá dễ hơn mặc định: Tách đá ở +p trả nhiều hơn
/// `upgrade_value_floor`, và so với `default` thì phần lãi đá lớn hơn hay phí Xu khóa, Lượng tới +p thấp hơn. Số đo game
/// gốc vốn đã lãi đá ở vài cấp (vũ khí +1…+6, nhẫn +4…+6 khi dùng Cẩn thận), bù bằng phí, Lượng và món bị mất, nên chỉ
/// so với mặc định. Chỉ xét cấp + đạt được theo `plus_cap`; mỗi loại món một dòng, ở cấp đầu tiên.
pub fn split_warnings(next: &SmithRules, default: &SmithRules) -> Vec<String> {
    let margin = |s: &SmithRules, slot, p| {
        split_value(s, slot, p) as i128 - upgrade_value_floor(s, slot, p) as i128
    };
    let top = next
        .plus_cap
        .iter()
        .map(|c| c.plus)
        .max()
        .unwrap_or(PLUS_MAX)
        .min(PLUS_MAX);
    let kinds = [
        (EquipSlot::Ring, "nhẫn, dây chuyền"),
        (EquipSlot::Armor, "áo, nón, giày"),
        (EquipSlot::Weapon, "vũ khí"),
    ];
    let mut out = Vec::new();
    for (slot, label) in kinds {
        let why = |p: u8| {
            let m = margin(next, slot, p);
            if m <= 0 {
                return None;
            }
            let (xu, luong) = upgrade_costs(next, slot, p);
            let (dxu, dluong) = upgrade_costs(default, slot, p);
            let mut r = Vec::new();
            if m > margin(default, slot, p) {
                r.push(format!(
                    "lãi {m} (mặc định {})",
                    margin(default, slot, p).max(0)
                ));
            }
            if xu < dxu {
                r.push(format!("phí {xu} Xu khóa (mặc định {dxu})"));
            }
            if luong < dluong {
                r.push(format!("Lượng Cẩn thận {luong} (mặc định {dluong})"));
            }
            (!r.is_empty()).then(|| r.join(", "))
        };
        let bad: Vec<(u8, String)> = (1..=top).filter_map(|p| why(p).map(|w| (p, w))).collect();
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
    /// Chế tạo → Đổi hệ trang bị.
    Reelement = 4,
    /// Chế tạo → Ghép Nhẫn Luyện Ngục.
    RingMerge = 5,
    /// Chế tạo → Linh thú → Khai Linh, Tẩy Linh, Phóng sinh.
    SpiritOpen = 6,
    SpiritWash = 7,
    SpiritRelease = 8,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Quote {
    pub ready: bool,
    pub text: String,
    pub rate: u32,
    pub fee: u64,
    /// Xu khóa thiếu thì lấy cả Xu.
    pub fee_currency: Currency,
    pub luong: u64,
    pub preview: Vec<Grant>,
}

impl Quote {
    pub fn refused(text: String) -> Self {
        Quote {
            ready: false,
            text,
            rate: 0,
            fee: 0,
            fee_currency: Currency::XuKhoa,
            luong: 0,
            preview: Vec::new(),
        }
    }
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Done {
    pub success: bool,
    pub text: String,
    pub items: Vec<BagItem>,
}

pub fn at_smith(cat: &Catalog, p: &Player) -> Result<(), String> {
    let npc = cat
        .npc(cat.smith.npc)
        .filter(|_| cat.smith.npc != 0)
        .ok_or("Không có Pháp sư")?;
    let c = &p.character;
    if npc.map != c.map || !npc.reaches(c.x, c.y, TALK_RANGE) {
        return Err(format!("Hãy lại gần {}", npc.name));
    }
    Ok(())
}

pub fn plus_name(cat: &Catalog, item: u32, plus: u8) -> String {
    match plus {
        0 => cat.item_name(item),
        n => format!("{} +{n}", cat.item_name(item)),
    }
}

/// Thú cưng và cánh: Thợ Rèn trả "Vật phẩm không phù hợp". Cánh của game gốc nâng được tới +16 (Cẩm nang) nhưng phí,
/// đá cần và giá trị Tách đá của cánh chưa đo (docs/rules/smith.md).
pub const SMITH_REFUSES: [EquipSlot; 2] = [EquipSlot::Pet, EquipSlot::Wing];

fn gear_at<'a>(cat: &'a Catalog, p: &Player, slot: u8) -> Result<(BagItem, &'a ItemDef), String> {
    let b = items::at(&p.bag, slot).ok_or("Ô này không có đồ")?;
    let def = cat.item(b.item_id).filter(|d| {
        d.equip
            .as_ref()
            .is_some_and(|e| !SMITH_REFUSES.contains(&e.slot))
    });
    def.map(|d| (b, d)).ok_or_else(|| NOT_SUITABLE.to_string())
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

fn stones(cat: &Catalog, p: &Player, picks: &[(u8, u16)]) -> Result<Stones, String> {
    let mut merged: Vec<(u8, u16)> = Vec::new();
    for &(slot, qty) in picks {
        if qty == 0 {
            return Err("Số lượng không chính xác!".into());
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
        let b = items::at(&p.bag, slot).ok_or("Ô này không có đồ")?;
        let def = cat
            .item(b.item_id)
            .filter(|d| d.stone > 0)
            .ok_or(NOT_SUITABLE)?;
        if qty > b.qty {
            return Err("Vật phẩm không đủ số lượng".into());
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

/// `keep`: ô giữ lại một viên (Luyện đá thất bại).
fn take_stones(p: &mut Player, s: &Stones, keep: Option<u8>) {
    for &(slot, qty) in &s.picks {
        let qty = qty - u16::from(keep == Some(slot));
        if qty > 0 {
            items::take_at(&mut p.bag, slot, qty);
        }
    }
}

fn fee_line(fee: u64, cur: Currency) -> String {
    match cur {
        Currency::XuKhoa => format!(
            "Cần: {} Xu khóa (không đủ sẽ sử dụng cả Xu)",
            amount_text(fee)
        ),
        c => format!("Cần: {} {}", amount_text(fee), c.name()),
    }
}

fn afford(p: &Player, fee: u64, cur: Currency, luong: u64) -> Result<(), String> {
    let c = &p.character;
    if c.luong < luong {
        return Err("Không đủ Lượng để thực hiện".into());
    }
    let have = match cur {
        Currency::XuKhoa => c.xu_khoa.saturating_add(c.xu),
        other => wallet::balance(c, other),
    };
    if have < fee {
        return Err(match cur {
            Currency::XuKhoa => "Không đủ Xu khóa và Xu để thực hiện".into(),
            other => format!("Không đủ {} để thực hiện", other.name()),
        });
    }
    Ok(())
}

/// Phí Xu khóa thiếu thì lấy cả Xu.
fn pay(p: &mut Player, fee: u64, cur: Currency, luong: u64) -> Result<(), String> {
    afford(p, fee, cur, luong)?;
    let c = &mut p.character;
    wallet::pay(c, Currency::Luong, luong)?;
    match cur {
        Currency::XuKhoa => wallet::pay_fee(c, fee).map(|_| ()),
        other => wallet::pay(c, other, fee),
    }
}

fn finish(mut q: Quote, p: &Player, extra: Result<(), String>) -> Quote {
    match extra.and_then(|_| afford(p, q.fee, q.fee_currency, q.luong)) {
        Ok(()) => q.ready = true,
        Err(e) => q.text = format!("{}\n{e}", q.text),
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
    pub luong: u64,
    pub fail_to: u8,
}

pub fn plan_upgrade(cat: &Catalog, p: &Player, r: &UpgradeRequest) -> Result<UpgradePlan, String> {
    at_smith(cat, p)?;
    let (item, def) = gear_at(cat, p, r.item)?;
    let cap = plus_cap(&cat.smith, equip_level(def));
    if item.plus >= cap {
        return Err(format!("{} đã đạt cấp cường hoá tối đa (+{cap})", def.name));
    }
    let target = item.plus + 1;
    let charm = match r.charm {
        None => None,
        Some(slot) => {
            let b = items::at(&p.bag, slot).ok_or("Ô này không có đồ")?;
            let c = cat
                .item(b.item_id)
                .filter(|d| d.charm > 0)
                .ok_or(NOT_SUITABLE)?;
            if c.charm < target {
                return Err(format!("{} chỉ dùng cho lần nâng tới +{}", c.name, c.charm));
            }
            Some(slot)
        }
    };
    if r.stones.is_empty() {
        return Err(NEED_ITEM_AND_STONES.into());
    }
    let stones = stones(cat, p, &r.stones)?;
    let sm = &cat.smith;
    if stones.count > sm.upgrade_stones {
        return Err(format!("Tối đa {} viên đá", sm.upgrade_stones));
    }
    let luong = sm.steps.get(item.plus as usize).map_or(0, |st| st.luong);
    Ok(UpgradePlan {
        item,
        rate: upgrade_rate(sm, equip_slot(def), item.plus, stones.value, r.careful),
        fee: upgrade_fee(sm, equip_slot(def), item.plus),
        luong: if r.careful { luong } else { 0 },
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
    let mut text = format!(
        "{}\nCần: {} Lượng\nTỉ lệ thành công: {}%",
        fee_line(plan.fee, Currency::XuKhoa),
        plan.luong,
        plan.rate
    );
    if plan.fail_to < plan.item.plus {
        text += &format!("\nThất bại: về +{}", plan.fail_to);
    }
    let after = Grant {
        plus: plan.item.plus + 1,
        locked: true,
        element: plan.item.element,
        quality: plan.item.quality,
        roll: plan.item.roll,
        ..Grant::new(plan.item.item_id, 1)
    };
    let q = Quote {
        ready: false,
        text,
        rate: plan.rate,
        fee: plan.fee,
        fee_currency: Currency::XuKhoa,
        luong: plan.luong,
        preview: vec![after],
    };
    finish(q, p, Ok(()))
}

pub fn upgrade(
    cat: &Catalog,
    p: &mut Player,
    r: &UpgradeRequest,
    roll: u32,
    out: &mut Outcome,
) -> Result<Done, String> {
    let plan = plan_upgrade(cat, p, r)?;
    pay(p, plan.fee, Currency::XuKhoa, plan.luong)?;
    take_stones(p, &plan.stones, None);
    if let Some(slot) = plan.charm {
        items::take_at(&mut p.bag, slot, 1);
    }
    let success = plan.rate >= 100 || roll < plan.rate;
    let it = p
        .bag
        .iter_mut()
        .find(|b| b.slot == plan.item.slot)
        .ok_or("Ô này không có đồ")?;
    let name = cat.item_name(it.item_id);
    let text = if success {
        it.plus += 1;
        it.locked = true;
        format!("Nâng cấp thành công! {name} +{}", it.plus)
    } else {
        it.plus = plan.fail_to;
        match plan.charm {
            Some(_) => format!(
                "Nâng cấp thất bại! Bùa bảo vệ giữ {}",
                plus_name(cat, it.item_id, it.plus)
            ),
            None => format!("Nâng cấp thất bại! {}", plus_name(cat, it.item_id, it.plus)),
        }
    };
    let item = *it;
    if success {
        crate::daily::upgraded(cat, p, out);
    }
    out.bag_changed = true;
    out.character_changed = true;
    Ok(Done {
        success,
        text,
        items: vec![item],
    })
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct FuseRequest {
    pub xu_mode: bool,
    pub stones: Vec<(u8, u16)>,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct FusePlan {
    pub stones: Stones,
    pub target: u8,
    pub rate: u32,
    pub fee: u64,
    pub fee_currency: Currency,
    /// Cửa sổ [Xu] và mọi viên đặt vào chưa khoá.
    pub unlocked: bool,
}

pub fn plan_fuse(cat: &Catalog, p: &Player, r: &FuseRequest) -> Result<FusePlan, String> {
    at_smith(cat, p)?;
    let stones = stones(cat, p, &r.stones)?;
    if !(cat.smith.fuse_min..=cat.smith.fuse_max).contains(&stones.count) {
        return Err(need_fuse_count(&cat.smith));
    }
    let target = fuse_target(stones.value).ok_or("Không luyện được đá cao hơn Đá cấp 12")?;
    let unlocked = r.xu_mode && stones.all_unlocked;
    Ok(FusePlan {
        target,
        rate: fuse_rate(stones.value, target),
        fee: fuse_fee(target),
        fee_currency: if unlocked {
            Currency::Xu
        } else {
            Currency::XuKhoa
        },
        unlocked,
        stones,
    })
}

fn stone_item(cat: &Catalog, k: u8) -> Option<u32> {
    cat.items.iter().find(|i| i.stone == k).map(|i| i.id)
}

pub fn quote_fuse(cat: &Catalog, p: &Player, r: &FuseRequest) -> Quote {
    let plan = match plan_fuse(cat, p, r) {
        Ok(plan) => plan,
        Err(e) => return Quote::refused(e),
    };
    let lock = if plan.unlocked { "" } else { " Khóa" };
    let text = format!(
        "Luyện thành Đá cấp {}{lock}\n{}\nTỉ lệ thành công: {}%",
        plan.target,
        fee_line(plan.fee, plan.fee_currency),
        plan.rate
    );
    let preview = stone_item(cat, plan.target)
        .map(|id| Grant {
            locked: !plan.unlocked,
            ..Grant::new(id, 1)
        })
        .into_iter()
        .collect();
    let q = Quote {
        ready: false,
        text,
        rate: plan.rate,
        fee: plan.fee,
        fee_currency: plan.fee_currency,
        luong: 0,
        preview,
    };
    let enough = if plan.rate > cat.smith.fuse_min_rate {
        Ok(())
    } else {
        Err(fuse_rate_too_low(&cat.smith))
    };
    finish(q, p, enough)
}

pub fn fuse(
    cat: &Catalog,
    p: &mut Player,
    r: &FuseRequest,
    roll: u32,
    out: &mut Outcome,
) -> Result<Done, String> {
    let plan = plan_fuse(cat, p, r)?;
    if plan.rate <= cat.smith.fuse_min_rate {
        return Err(fuse_rate_too_low(&cat.smith));
    }
    let id = stone_item(cat, plan.target).ok_or("Không có Đá cấp này trong dữ liệu")?;
    pay(p, plan.fee, plan.fee_currency, 0)?;
    let success = plan.rate >= 100 || roll < plan.rate;
    out.bag_changed = true;
    out.character_changed = true;
    if !success {
        // Đo MN1: thất bại mất phí và mọi viên trừ một viên cấp cao nhất, viên đó ở lại ô cũ (s2c/93 kèm bản ghi của nó).
        take_stones(p, &plan.stones, Some(plan.stones.top));
        let kept = items::at(&p.bag, plan.stones.top);
        return Ok(Done {
            success,
            text: format!(
                "Luyện đá thất bại! Mất {} viên đá, còn lại 1 {}",
                plan.stones.count - 1,
                kept.map_or_else(String::new, |b| cat.item_name(b.item_id))
            ),
            items: kept.into_iter().collect(),
        });
    }
    take_stones(p, &plan.stones, None);
    let g = Grant {
        locked: !plan.unlocked,
        ..Grant::new(id, 1)
    };
    let before = p.bag.clone();
    if !items::give(cat, p, &[g]) {
        return Err(BAG_NO_ROOM.into());
    }
    let items = received(&before, &p.bag);
    Ok(Done {
        success,
        text: format!("Luyện đá thành công! Nhận được 1 {}", cat.item_name(id)),
        items,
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

fn received_text(cat: &Catalog, grants: &[Grant]) -> String {
    let mut s = String::from("Nhận được: ");
    for g in grants {
        s += &format!("{} {}, ", g.qty, cat.item_name(g.item_id));
    }
    s
}

pub fn plan_split(cat: &Catalog, p: &Player, slot: u8) -> Result<(BagItem, Vec<Grant>), String> {
    at_smith(cat, p)?;
    let (item, def) = gear_at(cat, p, slot)?;
    if item.plus == 0 {
        return Err(NEED_UPGRADED.into());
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
        Err(BAG_NO_ROOM.to_string())
    };
    let q = Quote {
        ready: false,
        text: received_text(cat, &grants),
        rate: 100,
        fee: 0,
        fee_currency: Currency::XuKhoa,
        luong: 0,
        preview: grants,
    };
    finish(q, p, room)
}

pub fn split(cat: &Catalog, p: &mut Player, slot: u8, out: &mut Outcome) -> Result<Done, String> {
    let (item, grants) = plan_split(cat, p, slot)?;
    let before = p.bag.clone();
    if let Some(b) = p.bag.iter_mut().find(|b| b.slot == item.slot) {
        b.plus = 0;
    }
    if !items::give(cat, p, &grants) {
        return Err(BAG_NO_ROOM.into());
    }
    out.bag_changed = true;
    Ok(Done {
        success: true,
        text: format!("Tách đá thành công! {}", received_text(cat, &grants)),
        items: received(&before, &p.bag),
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
) -> Result<TransmutePlan, String> {
    at_smith(cat, p)?;
    if r.source == r.target {
        return Err(NEED_TRANSMUTE.into());
    }
    let (src, src_def) = gear_at(cat, p, r.source).map_err(|_| NEED_TRANSMUTE.to_string())?;
    let (dst, dst_def) = gear_at(cat, p, r.target).map_err(|_| NEED_TRANSMUTE.to_string())?;
    if src.plus == 0 || dst.plus != 0 {
        return Err(NEED_TRANSMUTE.into());
    }
    if equip_slot(src_def) != equip_slot(dst_def) {
        return Err(TRANSMUTE_SAME_KIND.into());
    }
    if equip_level(dst_def) < equip_level(src_def) {
        return Err("Trang bị đích phải cùng bậc hoặc cao hơn trang bị nguồn".into());
    }
    let it = items::at(&p.bag, r.item).ok_or(NEED_TRANSMUTE)?;
    let def = cat
        .item(it.item_id)
        .filter(|d| d.transmute > 0)
        .ok_or(NEED_TRANSMUTE)?;
    if src.plus > def.transmute {
        return Err(format!(
            "{} chỉ chuyển được trang bị tới +{}",
            def.name, def.transmute
        ));
    }
    Ok(TransmutePlan {
        source: src,
        target: dst,
        item: r.item,
        item_name: def.name.clone(),
        max: def.transmute,
        plus: src.plus.min(plus_cap(&cat.smith, equip_level(dst_def))),
    })
}

pub fn quote_transmute(cat: &Catalog, p: &Player, r: &TransmuteRequest) -> Quote {
    let plan = match plan_transmute(cat, p, r) {
        Ok(plan) => plan,
        Err(e) => return Quote::refused(e),
    };
    let level = |b: &BagItem| cat.item(b.item_id).map_or(0, equip_level);
    let dst_name = cat.item_name(plan.target.item_id);
    let text = format!(
        "Nguồn: {} (bậc {})\nĐích: {dst_name} (bậc {})\nVật phẩm: {} (tối đa +{})\nSau khi chuyển: {dst_name} +{} \
         và bị khoá giao dịch, {} về +0",
        plus_name(cat, plan.source.item_id, plan.source.plus),
        tier_name(level(&plan.source)),
        tier_name(level(&plan.target)),
        plan.item_name,
        plan.max,
        plan.plus,
        cat.item_name(plan.source.item_id),
    );
    let after = Grant {
        plus: plan.plus,
        locked: true,
        element: plan.target.element,
        quality: plan.target.quality,
        roll: plan.target.roll,
        ..Grant::new(plan.target.item_id, 1)
    };
    let q = Quote {
        ready: false,
        text,
        rate: 100,
        fee: 0,
        fee_currency: Currency::XuKhoa,
        luong: 0,
        preview: vec![after],
    };
    finish(q, p, Ok(()))
}

pub fn transmute(
    cat: &Catalog,
    p: &mut Player,
    r: &TransmuteRequest,
    out: &mut Outcome,
) -> Result<Done, String> {
    let plan = plan_transmute(cat, p, r)?;
    items::take_at(&mut p.bag, plan.item, 1);
    let mut items = Vec::new();
    for b in p.bag.iter_mut() {
        if b.slot == plan.source.slot {
            b.plus = 0;
            items.push(*b);
        } else if b.slot == plan.target.slot {
            b.plus = plan.plus;
            b.locked = true;
            items.push(*b);
        }
    }
    out.bag_changed = true;
    Ok(Done {
        success: true,
        text: format!(
            "Chuyển hoá thành công! {}, {} về +0",
            plus_name(cat, plan.target.item_id, plan.plus),
            cat.item_name(plan.source.item_id)
        ),
        items,
    })
}

#[cfg(test)]
mod tests;
