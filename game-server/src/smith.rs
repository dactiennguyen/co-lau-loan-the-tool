//! Pháp sư (NPC 161 ở Làng Thanh Khê; docs/app/events/16-upgrade.md): nâng cấp trang bị [Thường] / [Cẩn thận], luyện
//! đá, tách đá, chuyển hoá. Chế tạo chưa có.
//!
//! Game gốc giữ một cửa sổ có trạng thái (đặt từng món bằng `c2s/97`, bấm Bắt đầu bằng `c2s/91`). Ở đây mỗi việc là
//! **một yêu cầu không trạng thái** mang đủ món (ô túi, số viên): "hỏi giá" trả tỉ lệ, phí, Lượng, món sẽ ra và sẵn
//! sàng hay chưa (vì sao); "bắt đầu" với cùng tham số thì server tính lại từ đầu, không tin số client gửi. Món chỉ lấy
//! từ túi (game gốc cũng chỉ có tab Hành trang). Game gốc cho gửi từ chỗ nào trong M1 cũng được; ở đây phải đứng gần
//! Pháp sư như cửa hàng.
//!
//! Hàm ở đây chỉ đổi `Player` (server chạy trong `Store::update_player`; từ chối thì server bỏ mọi thay đổi). Bảng
//! số: [Đo] là số đo trên game gốc, còn lại là đoán (chưa đo), xem `STEPS`.

use serde::Deserialize;

use crate::items::{self, Grant};
use crate::quests::Outcome;
use crate::rng::Rng;
use crate::store::{BagItem, Player};
use crate::wallet::{self, amount_text, Currency};
use crate::world::{near, Catalog, EquipSlot, ItemDef, STONE_MAX, TALK_RANGE};

/// Bảng `[smith]` của `data/world.toml`. Không khai (npc = 0) thì không có Pháp sư.
#[derive(Debug, Clone, Default, Deserialize)]
#[serde(default, deny_unknown_fields)]
pub struct SmithRules {
    /// NPC Pháp sư (game gốc: 161).
    pub npc: u32,
}

/// Cấp cường hoá cao nhất.
pub const PLUS_MAX: u8 = 16;
/// Nâng cấp: tối đa bấy nhiêu viên đá một lần (cửa sổ của game gốc có 18 ô đá; mỗi ô một viên là đoán).
pub const UPGRADE_STONES_MAX: u32 = 18;
/// Luyện đá: 2 đến 24 viên ("Cần chọn đá số lượng 2 đến 24").
pub const FUSE_MIN: u32 = 2;
pub const FUSE_MAX: u32 = 24;
/// Luyện đá: tỉ lệ phải **trên** bấy nhiêu phần trăm ("Tỉ lệ trên 40% mới có thể thực hiện").
pub const FUSE_MIN_RATE: u32 = 40;
/// Lượng tốn thêm của Nâng cấp [Cẩn thận] nhân tỉ lệ ×1,5 (tối đa 100%).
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

/// Một lần nâng từ +p lên +p+1 (`STEPS[p]`).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Step {
    /// R: giá trị đá (tính bằng Đá cấp 1) cho 100% trước khi chặn trần: tỉ lệ = ⌊100 × V / R⌋.
    pub need: u64,
    /// Trần tỉ lệ của [Thường] (%); [Cẩn thận] chặn ở ⌊1,5 × trần⌋ và 100.
    pub cap: u32,
    /// Phí (Xu khóa, thiếu thì lấy cả Xu) với nhẫn, dây chuyền.
    pub fee_ring: u64,
    /// Phí với vũ khí, áo, nón, giày.
    pub fee_other: u64,
    /// Lượng tốn thêm của [Cẩn thận].
    pub luong: u64,
}

const fn step(need: u64, cap: u32, fee_ring: u64, fee_other: u64, luong: u64) -> Step {
    Step {
        need,
        cap,
        fee_ring,
        fee_other,
        luong,
    }
}

/// Bảng nâng cấp +0→+1 … +15→+16. Số đo (J1, J2, J3, O1 ở 16-upgrade.md; O1 là một chiếc nhẫn bậc 21):
///
/// | Lần nâng | R | Trần | Phí nhẫn | Phí món khác | Lượng |
/// |---|---|---|---|---|---|
/// | +0→+1 | 6 [Đo] | 80 [Đo] | 19 [Đo] | 12 [Đo giáp] | 5 [Đo] |
/// | +1→+2 | 9 [Đo] | 75 [Đo] | 49 [Đo] | 33 [Đo giáp] | 5 [Đo] |
/// | +2→+3 | 50 [Đo: Đá 3 32%] | 70 | 121 [Đo] | 81 | 5 [Đo] |
/// | +3→+4 | 128 | 65 [Đo] | 280 [Đo] | 187 | 5 [Đo] |
/// | +4→+5 | 256 | 60 [Đo] | 769 [Đo] | 513 | 5 [Đo] |
/// | +5→+6 | 512 [Đo: Đá 5 50%] | 55 [Đo] | 2.910 [Đo] | 1.940 | 10 [Đo] |
/// | +6→+7 | 1.024 [Đo: Đá 5 25%] | 50 [Đo] | 9.440 [Đo] | 6.293 | 15 [Đo] |
/// | +7→+8 | 5.120 [Đo: Đá 5 5%, Đá 6 20%] | 45 | 22.400 [Đo] | 14.933 | 20 |
///
/// Ô không có [Đo] là đoán: R của +3, +4 nằm giữa hai số đo (Đá 5 chạm trần nên R ≤ 393); trần giảm 5 mỗi cấp tới
/// 10%; phí món khác ≈ 2/3 phí nhẫn (giáp +0, +1: 12/19, 33/49); từ +8: R gấp đôi, phí tăng dần, Lượng +5 mỗi cấp.
pub const STEPS: [Step; PLUS_MAX as usize] = [
    step(6, 80, 19, 12, 5),
    step(9, 75, 49, 33, 5),
    step(50, 70, 121, 81, 5),
    step(128, 65, 280, 187, 5),
    step(256, 60, 769, 513, 5),
    step(512, 55, 2_910, 1_940, 10),
    step(1_024, 50, 9_440, 6_293, 15),
    step(5_120, 45, 22_400, 14_933, 20),
    step(10_240, 40, 50_000, 33_333, 25),
    step(20_480, 35, 100_000, 66_667, 30),
    step(40_960, 30, 180_000, 120_000, 35),
    step(81_920, 25, 300_000, 200_000, 40),
    step(163_840, 20, 480_000, 320_000, 45),
    step(327_680, 15, 720_000, 480_000, 50),
    step(655_360, 10, 1_000_000, 666_667, 55),
    step(1_310_720, 10, 1_500_000, 1_000_000, 60),
];

/// Cấp cường hoá tối đa của món có cấp mặc `level` [Cẩm nang]: bậc 1 tới +4, bậc 21 tới +8, bậc 51 tới +12, từ bậc
/// 101 (và cánh) tới +16.
pub fn plus_cap(level: u16) -> u8 {
    match level {
        0..=20 => 4,
        21..=50 => 8,
        51..=100 => 12,
        _ => PLUS_MAX,
    }
}

/// Bậc như chữ của game: số La Mã đếm từ 0 theo cấp mặc 1, 21, 51, 101, 151, 201 ("Nhẫn Trơn (bậc 0)",
/// "Giáp Đại Tướng +1 (bậc II)").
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

/// Cấp sau khi nâng thất bại không có bùa [Cẩm nang, Đo O1 +7 → +4]: về mốc gần nhất bên dưới trong +4, +8, +12,
/// +14; dưới +4 thì giữ nguyên.
pub fn fail_level(plus: u8) -> u8 {
    [14, 12, 8, 4]
        .into_iter()
        .find(|&m| plus >= m)
        .unwrap_or(plus)
}

/// Tỉ lệ (%) nâng từ +`plus` với tổng giá trị đá `value` [Đo]: Thường min(trần, ⌊100V/R⌋); Cẩn thận
/// min(100, ⌊1,5 × min(trần, ⌊100V/R⌋)⌋), làm tròn xuống như game (Đá 1 ở +0: 16% → 24%, hai viên 33% → 49%).
pub fn upgrade_rate(plus: u8, value: u64, careful: bool) -> u32 {
    let Some(s) = STEPS.get(plus as usize) else {
        return 0;
    };
    let raw = (value as u128 * 100 / s.need as u128).min(s.cap as u128) as u32;
    if careful {
        (raw * CAREFUL_NUM / CAREFUL_DEN).min(100)
    } else {
        raw
    }
}

/// Phí nâng từ +`plus` của món ở ô `slot`: nhẫn, dây chuyền theo bảng nhẫn; món khác theo bảng giáp (đoán).
pub fn upgrade_fee(slot: EquipSlot, plus: u8) -> u64 {
    STEPS.get(plus as usize).map_or(0, |s| match slot {
        EquipSlot::Ring | EquipSlot::Necklace => s.fee_ring,
        _ => s.fee_other,
    })
}

/// Giá trị một viên Đá cấp `k` (4^(k−1) Đá cấp 1).
pub fn stone_value(k: u8) -> u64 {
    4u64.pow(k.max(1) as u32 - 1)
}

/// Luyện đá [Đo + Suy luận J2, J3]: đá ra là cấp T nhỏ nhất có 4^(T−1) ≥ V; `None` khi vượt Đá cấp 12.
pub fn fuse_target(value: u64) -> Option<u8> {
    (1..=STONE_MAX).find(|&t| stone_value(t) >= value)
}

/// Tỉ lệ luyện ra Đá cấp `t` từ giá trị `value`: ⌊100 × V / 4^(T−1)⌋.
pub fn fuse_rate(value: u64, t: u8) -> u32 {
    (value as u128 * 100 / stone_value(t) as u128).min(100) as u32
}

/// Phí luyện ra Đá cấp `t` [Đo T = 2, 4, 5, 6, 7]: ⌈0,4 × 4^(T−1)⌉.
pub fn fuse_fee(t: u8) -> u64 {
    (stone_value(t) * 2).div_ceil(5)
}

/// Giá trị đá Tách đá trả cho món +`plus` (đoán): ⌊(R của mọi lần nâng đã qua) / 3⌋. Đo duy nhất: +1 → 2 Đá cấp 1
/// (R = 6) [Đo J3], không theo đá đã dùng (giáp đó nâng bằng 1 Đá cấp 5).
pub fn split_value(plus: u8) -> u64 {
    STEPS
        .iter()
        .take(plus as usize)
        .map(|s| s.need)
        .sum::<u64>()
        / 3
}

/// Đổi giá trị `value` ra ít viên nhất, cấp cao trước: `(cấp đá, số viên)`.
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
    out
}

/// Số 0..100 cho một lần bấm Bắt đầu: thành công khi số này nhỏ hơn tỉ lệ (100% luôn thành công).
pub fn roll(rng: &mut Rng) -> u32 {
    rng.below(100) as u32
}

/// Việc ở Pháp sư (số trong gói tin).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Job {
    Upgrade = 0,
    Fuse = 1,
    Split = 2,
    Transmute = 3,
}

/// Trả lời "hỏi giá": sẵn sàng chưa, chữ như cửa sổ của game (lời nhắc, hoặc phí và tỉ lệ), số liệu và món sẽ ra.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Quote {
    pub ready: bool,
    pub text: String,
    pub rate: u32,
    pub fee: u64,
    /// Xu, hay Xu khóa (thiếu thì lấy cả Xu).
    pub fee_currency: Currency,
    pub luong: u64,
    pub preview: Vec<Grant>,
}

impl Quote {
    /// Chưa đủ món hay món không hợp lệ: chỉ có lời nhắc.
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

/// Kết quả "bắt đầu": thành công hay không, chữ, các món sau việc (ô túi).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Done {
    pub success: bool,
    pub text: String,
    pub items: Vec<BagItem>,
}

/// Phải đứng gần Pháp sư.
fn at_smith(cat: &Catalog, p: &Player) -> Result<(), String> {
    let npc = cat
        .npc(cat.smith.npc)
        .filter(|_| cat.smith.npc != 0)
        .ok_or("Không có Pháp sư")?;
    let c = &p.character;
    if npc.map != c.map || !near(c.x, c.y, npc.x, npc.y, TALK_RANGE) {
        return Err(format!("Hãy lại gần {}", npc.name));
    }
    Ok(())
}

/// Tên kèm cấp cường hoá: "Nhẫn Quỷ +1", "Nhẫn Trơn".
pub fn plus_name(cat: &Catalog, item: u32, plus: u8) -> String {
    match plus {
        0 => cat.item_name(item),
        n => format!("{} +{n}", cat.item_name(item)),
    }
}

/// Trang bị ở ô `slot` của túi.
fn gear_at<'a>(cat: &'a Catalog, p: &Player, slot: u8) -> Result<(BagItem, &'a ItemDef), String> {
    let b = items::at(&p.bag, slot).ok_or("Ô này không có đồ")?;
    let def = cat.item(b.item_id).filter(|d| d.equip.is_some());
    def.map(|d| (b, d)).ok_or_else(|| NOT_SUITABLE.to_string())
}

fn equip_level(def: &ItemDef) -> u16 {
    def.equip.as_ref().map_or(0, |e| e.level)
}

fn equip_slot(def: &ItemDef) -> EquipSlot {
    def.equip.as_ref().map_or(EquipSlot::Weapon, |e| e.slot)
}

/// Đá đã chọn, gộp các lần chọn cùng ô: `(ô, số viên)`, tổng giá trị, số viên, mọi viên đều chưa khoá.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Stones {
    pub picks: Vec<(u8, u16)>,
    pub value: u64,
    pub count: u32,
    pub all_unlocked: bool,
}

/// Kiểm các ô đá: ô có đá, đủ số viên (cùng ô chọn nhiều lần thì cộng dồn, như game gốc ST1).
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
    };
    for (slot, qty) in merged {
        let b = items::at(&p.bag, slot).ok_or("Ô này không có đồ")?;
        let def = cat
            .item(b.item_id)
            .filter(|d| d.stone > 0)
            .ok_or(NOT_SUITABLE)?;
        if qty > b.qty {
            return Err("Vật phẩm không đủ số lượng".into());
        }
        out.value += def.stone_value() * qty as u64;
        out.count += qty as u32;
        out.all_unlocked &= !b.locked;
    }
    Ok(out)
}

fn take_stones(p: &mut Player, s: &Stones) {
    for &(slot, qty) in &s.picks {
        items::take_at(&mut p.bag, slot, qty);
    }
}

/// Dòng phí như cửa sổ của game: "Cần: 12 Xu khóa (không đủ sẽ sử dụng cả Xu)", "Cần: 2 Xu".
fn fee_line(fee: u64, cur: Currency) -> String {
    match cur {
        Currency::XuKhoa => format!(
            "Cần: {} Xu khóa (không đủ sẽ sử dụng cả Xu)",
            amount_text(fee)
        ),
        c => format!("Cần: {} {}", amount_text(fee), c.name()),
    }
}

/// Đủ tiền chưa: Lượng riêng; phí Xu khóa thì Xu khóa + Xu, phí Xu thì chỉ Xu.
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

/// Trả tiền đã kiểm bằng `afford`.
fn pay(p: &mut Player, fee: u64, cur: Currency, luong: u64) -> Result<(), String> {
    afford(p, fee, cur, luong)?;
    let c = &mut p.character;
    wallet::pay(c, Currency::Luong, luong)?;
    match cur {
        Currency::XuKhoa => wallet::pay_fee(c, fee).map(|_| ()),
        other => wallet::pay(c, other, fee),
    }
}

/// Sẵn sàng khi đủ tiền; thiếu thì thêm lý do vào cuối chữ.
fn finish(mut q: Quote, p: &Player, extra: Result<(), String>) -> Quote {
    match extra.and_then(|_| afford(p, q.fee, q.fee_currency, q.luong)) {
        Ok(()) => q.ready = true,
        Err(e) => q.text = format!("{}\n{e}", q.text),
    }
    q
}

/// Nâng cấp: món, đá, bùa (không bắt buộc), chế độ.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct UpgradeRequest {
    pub careful: bool,
    pub item: u8,
    pub charm: Option<u8>,
    pub stones: Vec<(u8, u16)>,
}

/// Lần nâng đã tính: món, cấp hiện tại, đá, bùa, tỉ lệ, phí, Lượng, cấp nếu thất bại.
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
        rate: upgrade_rate(item.plus, stones.value, r.careful),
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

/// Bấm Bắt đầu ở Nâng cấp với số `roll` (0..100): trả tiền (Lượng của Cẩn thận, phí Xu khóa rồi Xu), mất mọi viên đá
/// đã đặt (cả khi thừa) và bùa, rồi thành công (+1, món bị khoá) hay thất bại (về `fail_level`, có bùa thì giữ cấp).
pub fn upgrade(
    cat: &Catalog,
    p: &mut Player,
    r: &UpgradeRequest,
    roll: u32,
    out: &mut Outcome,
) -> Result<Done, String> {
    let plan = plan_upgrade(cat, p, r)?;
    pay(p, plan.fee, Currency::XuKhoa, plan.luong)?;
    take_stones(p, &plan.stones);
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

/// Luyện đá: các viên đá và cửa sổ [Xu khóa] (`unlocked_mode` = false) hay [Xu].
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
    /// Đá ra chưa khoá: chỉ khi cửa sổ [Xu] và mọi viên đặt vào chưa khoá [Đo J3].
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

/// Mã vật phẩm của Đá cấp `k`.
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

/// Bấm Bắt đầu ở Luyện đá: tỉ lệ phải trên 40%; trả phí, mất mọi viên đặt vào; thành công thì một viên Đá cấp T vào
/// túi. Thất bại (chưa đo, đoán): mất hết đá và phí, không nhận gì.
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
    take_stones(p, &plan.stones);
    let success = plan.rate >= 100 || roll < plan.rate;
    out.bag_changed = true;
    out.character_changed = true;
    if !success {
        return Ok(Done {
            success,
            text: format!("Luyện đá thất bại! Mất {} viên đá", plan.stones.count),
            items: Vec::new(),
        });
    }
    let g = Grant {
        locked: !plan.unlocked,
        ..Grant::new(id, 1)
    };
    let before = p.bag.clone();
    if !items::add_grants(cat, &mut p.bag, &[g]) {
        return Err(BAG_NO_ROOM.into());
    }
    let items = received(&before, &p.bag);
    Ok(Done {
        success,
        text: format!("Luyện đá thành công! Nhận được 1 {}", cat.item_name(id)),
        items,
    })
}

/// Các ô vừa thêm hay đổi giữa `before` và `after` (món nhận được).
fn received(before: &[BagItem], after: &[BagItem]) -> Vec<BagItem> {
    items::changed_slots(before, after)
        .into_iter()
        .filter_map(|(_, b)| b)
        .collect()
}

/// Đá Tách đá trả cho món +`plus`, đã khoá như game gốc [Đo J3]. Mỗi cấp nhiều nhất 3 viên (cách đổi ít viên nhất),
/// trừ Đá cấp 12.
fn split_grants(cat: &Catalog, plus: u8) -> Vec<Grant> {
    stones_for(split_value(plus))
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
    let (item, _) = gear_at(cat, p, slot)?;
    if item.plus == 0 {
        return Err(NEED_UPGRADED.into());
    }
    Ok((item, split_grants(cat, item.plus)))
}

pub fn quote_split(cat: &Catalog, p: &Player, slot: u8) -> Quote {
    let (_, grants) = match plan_split(cat, p, slot) {
        Ok(x) => x,
        Err(e) => return Quote::refused(e),
    };
    let mut bag = p.bag.clone();
    let room = if items::add_grants(cat, &mut bag, &grants) {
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

/// Bấm Bắt đầu ở Tách đá: món về +0 (giữ khoá), đá (đã khoá) vào túi; không tốn tiền; túi không đủ chỗ thì từ chối.
pub fn split(cat: &Catalog, p: &mut Player, slot: u8, out: &mut Outcome) -> Result<Done, String> {
    let (item, grants) = plan_split(cat, p, slot)?;
    let before = p.bag.clone();
    if let Some(b) = p.bag.iter_mut().find(|b| b.slot == item.slot) {
        b.plus = 0;
    }
    if !items::add_grants(cat, &mut p.bag, &grants) {
        return Err(BAG_NO_ROOM.into());
    }
    out.bag_changed = true;
    Ok(Done {
        success: true,
        text: format!("Tách đá thành công! {}", received_text(cat, &grants)),
        items: received(&before, &p.bag),
    })
}

/// Chuyển hoá: món nguồn (đã cường hoá), món đích (+0, cùng loại, bậc bằng hoặc cao hơn), vật phẩm Chuyển hoá.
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
    /// Cấp của món đích sau khi chuyển (cấp nguồn, chặn ở trần của món đích).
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

/// Bấm Bắt đầu ở Chuyển hoá: luôn thành công, không tốn tiền [Cẩm nang, Đo J3]; món nguồn về +0, món đích lên cấp của
/// nguồn và bị khoá; mất một vật phẩm Chuyển hoá.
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

/// Chỗ sai của `[smith]` và các vật phẩm bùa, Chuyển hoá.
pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let s = &cat.smith;
    if s.npc != 0 && cat.npc(s.npc).is_none() {
        out.push(format!("smith: NPC {} không có", s.npc));
    }
    for it in &cat.items {
        let at = format!("vật phẩm {}", it.id);
        for (what, v) in [("charm", it.charm), ("transmute", it.transmute)] {
            if v > PLUS_MAX {
                out.push(format!("{at}: {what} phải trong 0..={PLUS_MAX}"));
            }
            if v > 0 && (it.equip.is_some() || it.use_effect.is_some() || it.stone > 0) {
                out.push(format!("{at}: {what} không đi cùng equip, use, stone"));
            }
        }
        if it.charm > 0 && it.transmute > 0 {
            out.push(format!("{at}: không thể vừa là bùa vừa là Chuyển hoá"));
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::store::Character;

    /// Nhân vật đứng cạnh Pháp sư (712, 512) của thế giới thật, có tiền.
    fn player(cat: &Catalog) -> Player {
        let npc = cat.npc(161).unwrap();
        Player {
            character: Character {
                element: 1,
                level: 60,
                map: npc.map,
                x: npc.x,
                y: npc.y,
                xu: 1_000_000,
                xu_khoa: 1_000_000,
                luong: 1_000,
                ..Default::default()
            },
            ..Default::default()
        }
    }

    fn put(p: &mut Player, slot: u8, item_id: u32, qty: u16, plus: u8, locked: bool) {
        p.bag.retain(|b| b.slot != slot);
        p.bag.push(BagItem {
            slot,
            item_id,
            qty,
            plus,
            locked,
            durability: 60,
            ..Default::default()
        });
        p.bag.sort_by_key(|b| b.slot);
    }

    /// Đá cấp k có mã 410 + k.
    fn stone(k: u8) -> u32 {
        410 + k as u32
    }

    #[test]
    fn upgrade_rates_match_every_measured_window() {
        // (cấp hiện tại, các viên đá, Cẩn thận, tỉ lệ đo) ở 16-upgrade.md: bảng đo J1/J2 và O1.
        let cases: &[(u8, &[u8], bool, u32)] = &[
            (0, &[5], false, 80),
            (1, &[1], false, 11),
            (1, &[1, 1], false, 22),
            (1, &[3], false, 75),
            (1, &[4], false, 75),
            (1, &[5], false, 75),
            (1, &[6], false, 75),
            (1, &[9], false, 75),
            (1, &[5, 5, 5], false, 75),
            (1, &[4, 5], false, 75),
            (1, &[1, 3], false, 75),
            (1, &[1], true, 16),
            (1, &[1, 1], true, 33),
            (1, &[5], true, 100),
            (0, &[1], false, 16),
            (0, &[1, 1], false, 33),
            (0, &[3], false, 80),
            (0, &[1, 4], false, 80),
            (0, &[1], true, 24),
            (0, &[1, 1], true, 49),
            (1, &[2, 3], false, 75),
            (0, &[5], true, 100),
            (0, &[2], false, 66),
            (2, &[3], false, 32),
            (3, &[5], false, 65),
            (3, &[5, 5], true, 97),
            (4, &[5], false, 60),
            (4, &[5, 5], true, 90),
            (5, &[5], false, 50),
            (5, &[5, 5], true, 82),
            (6, &[5], false, 25),
            (6, &[5, 5, 5, 5], true, 75),
            (7, &[5], false, 5),
            (7, &[6], false, 20),
        ];
        for &(plus, st, careful, want) in cases {
            let v: u64 = st.iter().map(|&k| stone_value(k)).sum();
            assert_eq!(
                upgrade_rate(plus, v, careful),
                want,
                "+{plus} đá {st:?} cẩn thận {careful}"
            );
        }
        // Trần Cẩn thận = ⌊1,5 × trần Thường⌋ (O1: 65/97, 60/90, 55/82, 50/75).
        for p in 3..=6 {
            let s = STEPS[p as usize];
            assert_eq!(upgrade_rate(p, u64::MAX / 200, true), s.cap * 3 / 2);
        }
    }

    #[test]
    fn fees_and_luong_match_the_measured_numbers() {
        let ring: Vec<u64> = (0..8).map(|p| upgrade_fee(EquipSlot::Ring, p)).collect();
        assert_eq!(ring, [19, 49, 121, 280, 769, 2_910, 9_440, 22_400]);
        assert_eq!(upgrade_fee(EquipSlot::Armor, 0), 12);
        assert_eq!(upgrade_fee(EquipSlot::Armor, 1), 33);
        let luong: Vec<u64> = STEPS[..7].iter().map(|s| s.luong).collect();
        assert_eq!(luong, [5, 5, 5, 5, 5, 10, 15]);
        // Bảng đoán vẫn phải tăng dần (R, phí, Lượng) và trần giảm dần.
        for w in STEPS.windows(2) {
            assert!(w[0].need < w[1].need && w[0].cap >= w[1].cap);
            assert!(w[0].fee_ring < w[1].fee_ring && w[0].fee_other < w[1].fee_other);
            assert!(w[0].luong <= w[1].luong);
        }
        assert!(STEPS.iter().all(|s| s.fee_other < s.fee_ring));
    }

    #[test]
    fn caps_failures_and_tiers() {
        assert_eq!(
            [1, 20, 21, 50, 51, 100, 101, 200].map(plus_cap),
            [4, 4, 8, 8, 12, 12, 16, 16]
        );
        // +7 thất bại về +4 (O1); dưới +4 giữ nguyên; các mốc 8, 12, 14.
        let got: Vec<u8> = (0..16).map(fail_level).collect();
        assert_eq!(got, [0, 1, 2, 3, 4, 4, 4, 4, 8, 8, 8, 8, 12, 12, 14, 14]);
        assert_eq!(tier_name(1), "0");
        assert_eq!(tier_name(51), "II");
    }

    #[test]
    fn fuse_rules_match_every_measured_window() {
        // (đá đặt, đá ra, phí, tỉ lệ) ở bảng Luyện đá (J2, J3, LD1, LD2).
        let cases: &[(&[u8], u8, u64, u32)] = &[
            (&[1, 1], 2, 2, 50),
            (&[4, 4], 5, 103, 50),
            (&[4, 4, 4], 5, 103, 75),
            (&[5, 5], 6, 410, 50),
            (&[5, 5, 5], 6, 410, 75),
            (&[5, 5, 5, 5], 6, 410, 100),
            (&[5, 5, 5, 5, 5], 7, 1_639, 31),
            (&[5, 5, 5, 5, 5, 5], 7, 1_639, 37),
            (&[5, 5, 5, 5, 5, 5, 5], 7, 1_639, 43),
            (&[5, 5, 5, 5, 5, 5, 5, 5], 7, 1_639, 50),
            (&[4, 5], 6, 410, 31),
            (&[2, 3], 4, 26, 31),
            (&[2, 2, 2, 2], 3, 7, 100),
            (&[2, 2, 2, 2, 2, 2, 2, 2], 4, 26, 50),
            (&[5; 11], 7, 1_639, 68),
            (&[5; 10], 7, 1_639, 62),
            (&[5, 5, 5, 5, 5, 8], 9, 26_215, 26),
            (&[5, 5, 5, 5, 5, 6], 7, 1_639, 56),
            (&[6, 6], 7, 1_639, 50),
        ];
        for &(st, t, fee, rate) in cases {
            let v: u64 = st.iter().map(|&k| stone_value(k)).sum();
            let got = fuse_target(v).unwrap();
            assert_eq!(
                (got, fuse_fee(got), fuse_rate(v, got)),
                (t, fee, rate),
                "{st:?}"
            );
        }
        // Phí dự đoán ở 16-upgrade.md cho các cấp khác.
        assert_eq!(
            [3, 8, 9, 10, 11, 12].map(fuse_fee),
            [7, 6_554, 26_215, 104_858, 419_431, 1_677_722]
        );
        assert_eq!(fuse_target(stone_value(12) + 1), None);
    }

    #[test]
    fn split_returns_two_level_one_stones_at_plus_one() {
        assert_eq!(stones_for(split_value(1)), [(1, 2)]);
        assert_eq!(stones_for(split_value(2)), [(2, 1), (1, 1)]);
        let mut last = 0;
        for p in 1..=PLUS_MAX {
            assert!(split_value(p) > last);
            last = split_value(p);
        }
    }

    #[test]
    fn upgrade_success_locks_and_failure_drops_to_the_milestone() {
        let cat = Catalog::builtin();
        let mut p = player(&cat);
        put(&mut p, 0, 306, 1, 0, false); // Nhẫn Trơn (bậc 1, trần +4)
        put(&mut p, 1, stone(1), 3, 0, true);
        put(&mut p, 2, stone(5), 2, 0, true);
        let req = |careful, stones: &[(u8, u16)]| UpgradeRequest {
            careful,
            item: 0,
            charm: None,
            stones: stones.to_vec(),
        };
        let q = quote_upgrade(&cat, &p, &req(false, &[(1, 1)]));
        assert!(q.ready);
        assert_eq!(
            q.text,
            "Cần: 19 Xu khóa (không đủ sẽ sử dụng cả Xu)\nCần: 0 Lượng\nTỉ lệ thành công: 16%"
        );
        assert_eq!((q.rate, q.fee, q.luong), (16, 19, 0));
        assert_eq!(q.preview[0].plus, 1);
        // Thất bại ở 16% (số 16): mất đá, mất phí, nhẫn vẫn +0 và chưa khoá (J3 X1).
        let mut out = Outcome::default();
        let d = upgrade(&cat, &mut p, &req(false, &[(1, 1)]), 16, &mut out).unwrap();
        assert!(!d.success);
        assert_eq!((d.items[0].plus, d.items[0].locked), (0, false));
        assert_eq!(items::at(&p.bag, 1).unwrap().qty, 2);
        assert_eq!(p.character.xu_khoa, 1_000_000 - 19);
        // Thành công (số 15): +1, bị khoá (J3 X2).
        let d = upgrade(&cat, &mut p, &req(false, &[(1, 1)]), 15, &mut out).unwrap();
        assert!(d.success);
        assert_eq!((d.items[0].plus, d.items[0].locked), (1, true));
        // Cẩn thận với 2 Đá 5: 100%, tốn 5 Lượng và cả 2 viên (J3 X3).
        let d = upgrade(&cat, &mut p, &req(true, &[(2, 2)]), 99, &mut out).unwrap();
        assert!(d.success && d.items[0].plus == 2);
        assert_eq!(p.character.luong, 1_000 - 5);
        assert!(items::at(&p.bag, 2).is_none());
    }

    #[test]
    fn a_charm_keeps_the_level_and_is_used_up_either_way() {
        let cat = Catalog::builtin();
        let mut p = player(&cat);
        put(&mut p, 0, 333, 1, 7, true); // Nhẫn Thái Cực +7 (bậc 21, trần +8)
        put(&mut p, 1, stone(6), 5, 0, true);
        put(&mut p, 2, 35, 3, 0, false); // Bùa bảo vệ sơ cấp ×3
        let req = |charm| UpgradeRequest {
            careful: false,
            item: 0,
            charm,
            stones: vec![(1, 1)],
        };
        assert_eq!(quote_upgrade(&cat, &p, &req(Some(2))).rate, 20);
        assert!(quote_upgrade(&cat, &p, &req(None))
            .text
            .ends_with("Thất bại: về +4"));
        // +7 → +8 thất bại có bùa: giữ +7, mất bùa và đá (O1).
        let mut out = Outcome::default();
        let d = upgrade(&cat, &mut p, &req(Some(2)), 50, &mut out).unwrap();
        assert!(!d.success && d.items[0].plus == 7);
        assert_eq!(items::count(&p.bag, 35), 2);
        // Không bùa: +7 → +4 (O1).
        let d = upgrade(&cat, &mut p, &req(None), 50, &mut out).unwrap();
        assert_eq!(d.items[0].plus, 4);
        // Thành công có bùa: bùa vẫn mất.
        let d = upgrade(&cat, &mut p, &req(Some(2)), 0, &mut out).unwrap();
        assert!(d.success && d.items[0].plus == 5);
        assert_eq!(items::count(&p.bag, 35), 1);
        // Bùa sơ cấp chỉ tới +8; món bậc 21 hết trần ở +8.
        p.bag.iter_mut().find(|b| b.slot == 0).unwrap().plus = 8;
        assert_eq!(
            plan_upgrade(&cat, &p, &req(None)).unwrap_err(),
            "Nhẫn Thái Cực đã đạt cấp cường hoá tối đa (+8)"
        );
        put(&mut p, 0, 354, 1, 8, true); // Nhẫn Đại Tướng +8 (bậc 51)
        assert_eq!(
            plan_upgrade(&cat, &p, &req(Some(2))).unwrap_err(),
            "Bùa bảo vệ sơ cấp chỉ dùng cho lần nâng tới +8"
        );
    }

    #[test]
    fn upgrade_refusals() {
        let cat = Catalog::builtin();
        let mut p = player(&cat);
        put(&mut p, 0, 306, 1, 0, false);
        put(&mut p, 1, stone(1), 30, 0, true);
        put(&mut p, 2, 0, 5, 0, false); // Hoàn Linh Dược
        let req = |stones: &[(u8, u16)]| UpgradeRequest {
            careful: true,
            item: 0,
            charm: None,
            stones: stones.to_vec(),
        };
        let refuse = |p: &Player, s: &[(u8, u16)]| quote_upgrade(&cat, p, &req(s)).text;
        assert_eq!(refuse(&p, &[]), NEED_ITEM_AND_STONES);
        assert_eq!(refuse(&p, &[(2, 1)]), NOT_SUITABLE);
        assert_eq!(refuse(&p, &[(1, 19)]), "Tối đa 18 viên đá");
        assert_eq!(refuse(&p, &[(1, 10), (1, 9)]), "Tối đa 18 viên đá");
        assert_eq!(refuse(&p, &[(1, 31)]), "Vật phẩm không đủ số lượng");
        p.character.luong = 4;
        let q = quote_upgrade(&cat, &p, &req(&[(1, 1)]));
        assert!(!q.ready && q.text.ends_with("\nKhông đủ Lượng để thực hiện"));
        assert_eq!(
            upgrade(&cat, &mut p, &req(&[(1, 1)]), 0, &mut Outcome::default()).unwrap_err(),
            "Không đủ Lượng để thực hiện"
        );
        // Xa Pháp sư.
        p.character.x = 4000;
        assert_eq!(refuse(&p, &[(1, 1)]), "Hãy lại gần Pháp sư");
    }

    #[test]
    fn fuse_locks_unless_xu_mode_with_unlocked_stones() {
        let cat = Catalog::builtin();
        let mut p = player(&cat);
        put(&mut p, 0, stone(1), 2, 0, false);
        put(&mut p, 1, stone(5), 4, 0, true);
        put(&mut p, 2, stone(2), 1, 0, false);
        put(&mut p, 3, stone(3), 1, 0, false);
        let req = |xu_mode, stones: &[(u8, u16)]| FuseRequest {
            xu_mode,
            stones: stones.to_vec(),
        };
        let q = quote_fuse(&cat, &p, &req(true, &[(0, 2)]));
        assert_eq!(
            (q.ready, q.text.as_str()),
            (
                true,
                "Luyện thành Đá cấp 2\nCần: 2 Xu\nTỉ lệ thành công: 50%"
            )
        );
        assert!(!q.preview[0].locked);
        assert_eq!(
            quote_fuse(&cat, &p, &req(false, &[(0, 1)])).text,
            NEED_FUSE_COUNT
        );
        // Đá 2 + Đá 3: 31%, không được bấm (J3 Y1).
        let q = quote_fuse(&cat, &p, &req(true, &[(2, 1), (3, 1)]));
        assert!(!q.ready && q.text.ends_with(FUSE_RATE_TOO_LOW));
        assert_eq!(
            fuse(
                &cat,
                &mut p,
                &req(true, &[(2, 1), (3, 1)]),
                0,
                &mut Outcome::default()
            )
            .unwrap_err(),
            FUSE_RATE_TOO_LOW
        );
        // 4 Đá 5 khoá trong cửa sổ [Xu]: vẫn ra đá khoá, phí 410 Xu khóa (J2).
        let q = quote_fuse(&cat, &p, &req(true, &[(1, 4)]));
        assert_eq!(
            q.text,
            "Luyện thành Đá cấp 6 Khóa\nCần: 410 Xu khóa (không đủ sẽ sử dụng cả Xu)\nTỉ lệ thành công: 100%"
        );
        let mut out = Outcome::default();
        let d = fuse(&cat, &mut p, &req(true, &[(1, 4)]), 99, &mut out).unwrap();
        assert!(d.success);
        assert_eq!(
            (d.items[0].item_id, d.items[0].locked, d.items[0].slot),
            (stone(6), true, 1)
        );
        assert_eq!(p.character.xu_khoa, 1_000_000 - 410);
        // [Xu] với 2 Đá 1 chưa khoá: đá ra chưa khoá, phí 2 Xu (J3 X4); thất bại (số 50) mất cả hai viên.
        let d = fuse(&cat, &mut p, &req(true, &[(0, 2)]), 50, &mut out).unwrap();
        assert!(!d.success && d.items.is_empty());
        assert!(items::at(&p.bag, 0).is_none());
        assert_eq!(p.character.xu, 1_000_000 - 2);
    }

    #[test]
    fn split_and_transmute() {
        let cat = Catalog::builtin();
        let mut p = player(&cat);
        put(&mut p, 0, 179, 1, 1, true); // Giáp Đại Tướng +1
        put(&mut p, 1, 306, 1, 0, false); // Nhẫn Trơn +0
        let q = quote_split(&cat, &p, 0);
        assert_eq!(
            (q.ready, q.text.as_str()),
            (true, "Nhận được: 2 Đá cấp 1, ")
        );
        assert_eq!(quote_split(&cat, &p, 1).text, NEED_UPGRADED);
        let mut out = Outcome::default();
        let d = split(&cat, &mut p, 0, &mut out).unwrap();
        assert_eq!(items::at(&p.bag, 0).unwrap().plus, 0);
        assert_eq!(
            d.items
                .iter()
                .map(|b| (b.item_id, b.qty, b.locked))
                .collect::<Vec<_>>(),
            [(179, 1, true), (stone(1), 2, true)]
        );
        // Túi đầy: không tách.
        put(&mut p, 0, 179, 1, 3, true);
        for s in 0..crate::items::BAG_CAPACITY {
            if items::at(&p.bag, s).is_none() {
                put(&mut p, s, 0, 1, 0, false);
            }
        }
        p.bag.retain(|b| b.item_id != stone(1));
        put(&mut p, 2, 0, 1, 0, false);
        assert!(quote_split(&cat, &p, 0).text.ends_with(BAG_NO_ROOM));

        // Chuyển hoá: Nhẫn Quỷ +1 → Anh Hùng Nhẫn +0 (J3 X7).
        let mut p = player(&cat);
        put(&mut p, 0, 366, 1, 1, true); // Nhẫn Quỷ +1
        put(&mut p, 1, 357, 1, 0, false); // Anh Hùng Nhẫn
        put(&mut p, 2, 616, 1, 0, false); // Chuyển hoá sơ cấp
        put(&mut p, 3, 179, 1, 0, false); // Giáp Đại Tướng
        put(&mut p, 4, 35, 1, 0, false); // Bùa
        let req = |source, target, item| TransmuteRequest {
            source,
            target,
            item,
        };
        let q = quote_transmute(&cat, &p, &req(0, 1, 2));
        assert_eq!(
            q.text,
            "Nguồn: Nhẫn Quỷ +1 (bậc II)\nĐích: Anh Hùng Nhẫn (bậc II)\nVật phẩm: Chuyển hoá trang bị sơ cấp \
             (tối đa +10)\nSau khi chuyển: Anh Hùng Nhẫn +1 và bị khoá giao dịch, Nhẫn Quỷ về +0"
        );
        assert!(q.ready);
        assert_eq!(
            quote_transmute(&cat, &p, &req(0, 3, 2)).text,
            TRANSMUTE_SAME_KIND
        );
        assert_eq!(
            quote_transmute(&cat, &p, &req(0, 1, 4)).text,
            NEED_TRANSMUTE
        );
        let d = transmute(&cat, &mut p, &req(0, 1, 2), &mut Outcome::default()).unwrap();
        assert!(d.success);
        assert_eq!(
            d.items
                .iter()
                .map(|b| (b.item_id, b.plus, b.locked))
                .collect::<Vec<_>>(),
            [(366, 0, true), (357, 1, true)]
        );
        assert_eq!(items::count(&p.bag, 616), 0);
        // Sơ cấp chỉ tới +10.
        put(&mut p, 0, 366, 1, 11, true);
        put(&mut p, 1, 357, 1, 0, false);
        put(&mut p, 2, 616, 1, 0, false);
        assert_eq!(
            quote_transmute(&cat, &p, &req(0, 1, 2)).text,
            "Chuyển hoá trang bị sơ cấp chỉ chuyển được trang bị tới +10"
        );
    }
}
