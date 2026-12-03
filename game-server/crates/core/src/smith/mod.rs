//! Pháp sư: mỗi việc là một yêu cầu không trạng thái ("hỏi giá" rồi "bắt đầu" cùng tham số). Luật: docs/rules/smith.md
//! Hàm ở đây chỉ đổi `Player`; server chạy chúng trong `Store::update_player`, từ chối thì bỏ mọi thay đổi.

mod config;

pub use config::*;

use crate::data::{Catalog, EquipSlot, ItemDef, STONE_MAX, TALK_RANGE};
use crate::items::{self, Grant};
use crate::model::{BagItem, Player};
use crate::quests::Outcome;
use crate::rng::Rng;
use crate::wallet::{self, amount_text, Currency};

pub const PLUS_MAX: u8 = 16;
pub const UPGRADE_STONES_MAX: u32 = 18;
pub const FUSE_MIN: u32 = 2;
pub const FUSE_MAX: u32 = 24;
/// Tỉ lệ phải **trên** bấy nhiêu %.
pub const FUSE_MIN_RATE: u32 = 40;
/// Nâng cấp [Cẩn thận] nhân tỉ lệ ×3/2 (tối đa 100%).
pub const CAREFUL_NUM: u32 = 3;
pub const CAREFUL_DEN: u32 = 2;

pub const NEED_ITEM_AND_STONES: &str = "Cần chọn trang bị và đá (có thể thêm bùa bảo vệ)";
pub const NOT_SUITABLE: &str = "Vật phẩm không phù hợp";
pub const NEED_FUSE_COUNT: &str = "Cần chọn đá số lượng 2 đến 24";
pub const FUSE_RATE_TOO_LOW: &str = "Tỉ lệ trên 40% mới có thể thực hiện";
pub const NEED_UPGRADED: &str = "Cần chọn trang bị đã nâng cấp";
pub const BAG_NO_ROOM: &str = "Rương đồ không đủ ô trống";
pub const NEED_TRANSMUTE: &str =
    "Cần trang bị nguồn (đã cường hoá), trang bị đích (+0) và vật phẩm Chuyển hoá";
pub const TRANSMUTE_SAME_KIND: &str = "Trang bị đích phải cùng loại với trang bị nguồn";

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Step {
    /// R: giá trị đá (tính bằng Đá cấp 1) cho 100% trước khi chặn trần, của nhẫn, dây chuyền (`need_for` theo loại món).
    pub need: u64,
    /// Từ +6→+7: R của nón, áo, giày = R × 16/25, vũ khí = R × 11/4 ([Đo MN1] ở +6→+7; cấp trên [Đoán] cùng tỉ lệ).
    /// Dưới +6 mọi loại cùng R (chưa đo theo loại).
    pub typed: bool,
    /// %.
    pub cap: u32,
    /// Phí Xu khóa theo loại món (open beta từ 21/11: món cấp 21, 51, 101 cùng phí): nhẫn, dây chuyền.
    pub fee_ring: u64,
    /// Áo, nón, giày.
    pub fee_armor: u64,
    /// Vũ khí.
    pub fee_weapon: u64,
    /// Lượng tốn thêm của [Cẩn thận].
    pub luong: u64,
}

const fn step(
    need: u64,
    cap: u32,
    fee_ring: u64,
    fee_armor: u64,
    fee_weapon: u64,
    luong: u64,
) -> Step {
    Step {
        need,
        typed: false,
        cap,
        fee_ring,
        fee_armor,
        fee_weapon,
        luong,
    }
}

const fn typed(s: Step) -> Step {
    Step { typed: true, ..s }
}

/// Số đo và phần đoán: docs/rules/smith.md#nâng-cấp. Phí +0→+1 … +5→+6 đo trên open beta (log app 21–27/11), +6→+7
/// đo 30/11 (MN1); từ +7→+8 lấy phí +6→+7 nhân theo bước của bảng phí bản alpha (22.400 / 9.440, …) [Đoán].
pub const STEPS: [Step; PLUS_MAX as usize] = [
    step(6, 80, 10, 8, 30, 5),
    step(9, 75, 23, 18, 70, 5),
    step(50, 70, 83, 50, 205, 5),
    step(128, 65, 395, 210, 975, 5),
    step(256, 60, 500, 290, 1_350, 5),
    step(512, 55, 800, 405, 2_100, 10),
    typed(step(1_024, 50, 1_625, 1_300, 4_300, 15)),
    typed(step(5_120, 45, 3_856, 3_085, 10_204, 20)),
    typed(step(10_240, 40, 8_608, 6_885, 22_776, 25)),
    typed(step(20_480, 35, 17_215, 13_770, 45_553, 30)),
    typed(step(40_960, 30, 30_988, 24_785, 81_996, 35)),
    typed(step(81_920, 25, 51_646, 41_308, 136_660, 40)),
    typed(step(163_840, 20, 82_633, 66_092, 218_656, 45)),
    typed(step(327_680, 15, 123_950, 99_138, 327_984, 50)),
    typed(step(655_360, 10, 172_152, 137_692, 455_533, 55)),
    typed(step(1_310_720, 10, 258_228, 206_539, 683_300, 60)),
];

pub fn plus_cap(level: u16) -> u8 {
    match level {
        0..=20 => 4,
        21..=50 => 8,
        51..=100 => 12,
        _ => PLUS_MAX,
    }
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
pub fn need_for(slot: EquipSlot, plus: u8) -> u64 {
    STEPS
        .get(plus as usize)
        .map_or(0, |s| match (s.typed, slot) {
            (false, _) | (_, EquipSlot::Ring | EquipSlot::Necklace) => s.need,
            (true, EquipSlot::Weapon) => s.need * 11 / 4,
            (true, _) => s.need * 16 / 25,
        })
}

/// %.
pub fn upgrade_rate(slot: EquipSlot, plus: u8, value: u64, careful: bool) -> u32 {
    let Some(s) = STEPS.get(plus as usize) else {
        return 0;
    };
    let need = need_for(slot, plus);
    let raw = (value as u128 * 100 / need as u128).min(s.cap as u128) as u32;
    if careful {
        (raw * CAREFUL_NUM / CAREFUL_DEN).min(100)
    } else {
        raw
    }
}

pub fn upgrade_fee(slot: EquipSlot, plus: u8) -> u64 {
    STEPS.get(plus as usize).map_or(0, |s| match slot {
        EquipSlot::Ring | EquipSlot::Necklace => s.fee_ring,
        EquipSlot::Weapon => s.fee_weapon,
        _ => s.fee_armor,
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

/// Giá trị Tách đá (tính bằng Đá cấp 1) của món +1 … +7, đọc ở câu "Nhận được: …" của cửa sổ Tách đá trên game gốc
/// (SP1 01/12, món bậc 51; docs/rules/smith.md#tách-đá). Không ngẫu nhiên, không tính lần thất bại: hai nhẫn, một dây
/// chuyền nâng với số lần thất bại khác nhau ra cùng số.
const SPLIT_RING: [u64; 7] = [3, 10, 35, 163, 323, 579, 1_091];
const SPLIT_ARMOR: [u64; 7] = [2, 6, 23, 89, 177, 305, 633];
const SPLIT_WEAPON: [u64; 7] = [9, 30, 96, 409, 841, 1_521, 2_929];
/// Số cấp đo được trong các bảng trên.
const SPLIT_MEASURED: u8 = 7;

/// Giá trị Tách đá của món loại `slot` ở +`plus`. Tới +7 theo bảng đo; từ +8 mỗi cấp cộng ⌈R/2⌉ của lần nâng đó
/// [Suy luận: bước +6→+7 của cả ba loại tăng đúng ⌈R/2⌉ (512, 328, 1.408)].
pub fn split_value(slot: EquipSlot, plus: u8) -> u64 {
    let table = match slot {
        EquipSlot::Ring | EquipSlot::Necklace => &SPLIT_RING,
        EquipSlot::Weapon => &SPLIT_WEAPON,
        EquipSlot::Armor | EquipSlot::Hat | EquipSlot::Shoes => &SPLIT_ARMOR,
        EquipSlot::Pet | EquipSlot::Wing => return 0,
    };
    let plus = plus.min(PLUS_MAX);
    let measured = match plus.min(SPLIT_MEASURED) {
        0 => 0,
        p => table[p as usize - 1],
    };
    measured
        + (SPLIT_MEASURED..plus)
            .map(|k| need_for(slot, k).div_ceil(2))
            .sum::<u64>()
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
    let cap = plus_cap(equip_level(def));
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
    if stones.count > UPGRADE_STONES_MAX {
        return Err(format!("Tối đa {UPGRADE_STONES_MAX} viên đá"));
    }
    let step = STEPS[item.plus as usize];
    Ok(UpgradePlan {
        item,
        rate: upgrade_rate(equip_slot(def), item.plus, stones.value, r.careful),
        fee: upgrade_fee(equip_slot(def), item.plus),
        luong: if r.careful { step.luong } else { 0 },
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
    if !(FUSE_MIN..=FUSE_MAX).contains(&stones.count) {
        return Err(NEED_FUSE_COUNT.into());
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
    let enough = if plan.rate > FUSE_MIN_RATE {
        Ok(())
    } else {
        Err(FUSE_RATE_TOO_LOW.to_string())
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
    if plan.rate <= FUSE_MIN_RATE {
        return Err(FUSE_RATE_TOO_LOW.into());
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
    stones_for(split_value(slot, plus))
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
        plus: src.plus.min(plus_cap(equip_level(dst_def))),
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
