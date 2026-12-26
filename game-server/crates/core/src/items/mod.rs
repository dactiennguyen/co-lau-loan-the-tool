//! Túi đồ (42 ô, Túi vải mở tới 90) và độ bền của trang bị.
//! Luật: docs/rules/items.md#túi-đồ, docs/rules/items.md#túi-vải, docs/rules/items.md#độ-bền

use crate::data::Catalog;
use crate::inventory::{InventoryError, InventoryNotice};
use crate::model::{BagItem, Character, Equipped, Player};

/// Sức chứa của túi lúc tạo nhân vật.
pub const BAG_CAPACITY: u8 = 42;
/// Túi vải mở tới đây là hết.
pub const BAG_MAX: u8 = 90;
/// Ô mỗi lần dùng Túi vải.
pub const BAG_STEP: u8 = 6;
/// Cấp Túi vải cao nhất; cấp này dùng được nhiều lần tới `BAG_MAX`.
pub const BAG_LEVELS: u8 = 5;

/// Một ô chứa tối đa bấy nhiêu món xếp chồng (`stack` của mọi món xếp chồng ở data/world.toml); game gốc 999, vài món 99
/// (bình) và Lệnh bài Lôi Đài 9999. Chủ game chọn 06/12: mọi món 999. docs/rules/items.md#gộp-chồng
pub const STACK_MAX: u16 = 999;

/// % độ bền tối đa.
pub const WARN_PERCENT: u32 = 10;

pub fn starter_bag(cat: &Catalog) -> Vec<BagItem> {
    cat.start_items
        .iter()
        .enumerate()
        .map(|(slot, &(item_id, qty))| BagItem {
            slot: slot as u8,
            item_id,
            qty,
            durability: cat.max_durability(item_id),
            // Bảo thạch trong túi khởi tạo: cấp 1 (cấp nằm ở `plus`).
            plus: u8::from(cat.smith.gem().kind_of(item_id).is_some()),
            ..Default::default()
        })
        .collect()
}

pub fn count(bag: &[BagItem], item_id: u32) -> u32 {
    bag.iter()
        .filter(|b| b.item_id == item_id)
        .map(|b| b.qty as u32)
        .sum()
}

/// Sức chứa túi của nhân vật: 42 ô cộng phần Túi vải đã mở.
pub fn capacity(c: &Character) -> u8 {
    BAG_CAPACITY.saturating_add(c.bag_extra).min(BAG_MAX)
}

pub fn free_slots(bag: &[BagItem], cap: u8) -> usize {
    (cap as usize).saturating_sub(bag.len())
}

/// Ô trống nhỏ nhất trong `cap` ô đầu.
pub fn free_slot(bag: &[BagItem], cap: u8) -> Option<u8> {
    (0..cap).find(|s| bag.iter().all(|b| b.slot != *s))
}

/// Dùng Túi vải cấp `level`: cấp 1…4 mỗi cấp một lần, theo thứ tự; cấp cuối dùng lại tới `BAG_MAX`.
/// Trả sức chứa mới.
pub fn expand(c: &mut Character, level: u8) -> Result<u8, InventoryError> {
    let cap = capacity(c);
    if cap >= BAG_MAX {
        return Err(InventoryError::BagMax { max: BAG_MAX });
    }
    let level = level.clamp(1, BAG_LEVELS);
    // Sức chứa ngay trước khi dùng cấp này: 42, 48, 54, 60, 66.
    let need = BAG_CAPACITY + BAG_STEP * (level - 1);
    if cap < need {
        // Cấp còn thiếu ngay bây giờ (không phải cấp liền trước): 42 ô dùng cấp 3 thì báo cấp 1.
        return Err(InventoryError::BagNeedLevel {
            level: (cap - BAG_CAPACITY) / BAG_STEP + 1,
        });
    }
    if cap > need && level < BAG_LEVELS {
        return Err(InventoryError::BagLevelUsed { level });
    }
    let next = (cap + BAG_STEP).min(BAG_MAX);
    c.bag_extra = next - BAG_CAPACITY;
    Ok(next)
}

#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct Grant {
    pub item_id: u32,
    pub qty: u16,
    pub locked: bool,
    pub plus: u8,
    pub element: u8,
    pub quality: u8,
    /// Mã bốc chỉ số của món (docs/rules/items.md#chỉ-số-riêng-từng-món); 0 là chỉ số cố định của bảng.
    pub roll: u64,
    /// Hạn dùng (cải trang); món khác luôn `Forever`.
    pub term: crate::model::Term,
    /// Lỗ, bảo thạch, sao (docs/rules/smith.md#bảo-thạch).
    pub gems: crate::model::Gems,
}

impl Grant {
    pub fn new(item_id: u32, qty: u16) -> Self {
        Grant {
            item_id,
            qty,
            ..Default::default()
        }
    }

    pub fn locked(item_id: u32, qty: u16) -> Self {
        Grant {
            locked: true,
            ..Grant::new(item_id, qty)
        }
    }

    fn stacks_on(&self, b: &BagItem) -> bool {
        b.item_id == self.item_id
            && b.locked == self.locked
            && b.plus == self.plus
            && b.element == self.element
            && b.quality == self.quality
            && b.term == self.term
            && b.gems == self.gems
    }

    /// Đúng món `b` (mọi thuộc tính), số lượng `qty`.
    pub fn of_bag(b: &BagItem, qty: u16) -> Self {
        Grant {
            item_id: b.item_id,
            qty,
            locked: b.locked,
            plus: b.plus,
            element: b.element,
            quality: b.quality,
            roll: b.roll,
            term: b.term,
            gems: b.gems,
        }
    }
}

/// Một món quà cấu hình (Phúc lợi, thư mốc cấp, Boss thế giới, Đấu Trường, Sứ quân): `[mã, số lượng]` là món khoá giao dịch
/// như trước, `[mã, số lượng, false]` là món không khoá (bán được ở Chợ trời, gửi thư được) [project đặt 10/12 theo yêu cầu
/// người dùng]. Viết lại luôn ra dạng ngắn nhất, nên bảng cũ giữ nguyên dạng.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct RewardItem {
    pub item: u32,
    pub qty: u16,
    pub locked: bool,
}

impl RewardItem {
    /// Món khoá giao dịch (mặc định của quà cấu hình).
    pub const fn locked(item: u32, qty: u16) -> Self {
        RewardItem {
            item,
            qty,
            locked: true,
        }
    }

    pub fn grant(&self) -> Grant {
        Grant {
            locked: self.locked,
            ..Grant::new(self.item, self.qty)
        }
    }
}

impl From<(u32, u16)> for RewardItem {
    fn from((item, qty): (u32, u16)) -> Self {
        RewardItem::locked(item, qty)
    }
}

impl serde::Serialize for RewardItem {
    fn serialize<S: serde::Serializer>(&self, s: S) -> Result<S::Ok, S::Error> {
        if self.locked {
            (self.item, self.qty).serialize(s)
        } else {
            (self.item, self.qty, false).serialize(s)
        }
    }
}

impl<'de> serde::Deserialize<'de> for RewardItem {
    fn deserialize<D: serde::Deserializer<'de>>(d: D) -> Result<Self, D::Error> {
        #[derive(serde::Deserialize)]
        #[serde(untagged)]
        enum Raw {
            Two(u32, u16),
            Three(u32, u16, bool),
        }
        Ok(
            match Raw::deserialize(d).map_err(|_| {
                serde::de::Error::custom(
                    "món quà cần [mã, số lượng] hoặc [mã, số lượng, khoá true/false]",
                )
            })? {
                Raw::Two(item, qty) => RewardItem::locked(item, qty),
                Raw::Three(item, qty, locked) => RewardItem { item, qty, locked },
            },
        )
    }
}

/// Quà cấu hình thành món vào túi hay vào thư, mỗi món giữ khoá của dòng.
pub fn reward_grants(items: &[RewardItem]) -> Vec<Grant> {
    items.iter().map(RewardItem::grant).collect()
}

pub fn add(cat: &Catalog, bag: &mut Vec<BagItem>, cap: u8, items: &[(u32, u16)]) -> bool {
    let grants: Vec<Grant> = items.iter().map(|&(id, qty)| Grant::new(id, qty)).collect();
    add_grants(cat, bag, cap, &grants)
}

/// Thang của tỉ lệ khoá món nhận được (`lock_rate` của dòng Cửa hàng, quà Mở hộp): phần vạn, như `craft::LOCK_SCALE`.
pub const LOCK_SCALE: u16 = 10_000;

/// Bao nhiêu trong `qty` món nhận được bị khoá với tỉ lệ `lock` (phần vạn): 0 không món nào, từ [`LOCK_SCALE`] mọi món,
/// ở giữa thì mỗi món bốc riêng một số dưới 10 000 từ dãy hạt `seed`, nhỏ hơn `lock` thì khoá.
pub fn locked_count(lock: u16, qty: u16, seed: u64) -> u16 {
    match lock {
        0 => 0,
        l if l >= LOCK_SCALE => qty,
        l => {
            let mut rng = crate::rng::Rng::new(seed);
            (0..qty)
                .filter(|_| (rng.below(LOCK_SCALE as usize) as u16) < l)
                .count() as u16
        }
    }
}

/// `add_grants` vào túi của `p`, theo sức chứa của nhân vật.
pub fn give(cat: &Catalog, p: &mut Player, items: &[Grant]) -> bool {
    let cap = capacity(&p.character);
    add_grants(cat, &mut p.bag, cap, items)
}

/// Cả hoặc không gì: dồn vào chồng cùng loại trước, rồi ô trống nhỏ nhất trong `cap` ô đầu.
pub fn add_grants(cat: &Catalog, bag: &mut Vec<BagItem>, cap: u8, items: &[Grant]) -> bool {
    let mut next = bag.clone();
    for g in items {
        let g = &crate::smith::gem_level_set(cat, *g);
        let stack = cat.stack(g.item_id);
        let mut left = g.qty;
        for b in next.iter_mut().filter(|b| g.stacks_on(b)) {
            let room = stack.saturating_sub(b.qty).min(left);
            b.qty += room;
            left -= room;
        }
        while left > 0 {
            let Some(slot) = free_slot(&next, cap) else {
                return false;
            };
            let put = left.min(stack);
            next.push(BagItem {
                slot,
                item_id: g.item_id,
                qty: put,
                durability: cat.max_durability(g.item_id),
                locked: g.locked,
                plus: g.plus,
                element: g.element,
                quality: g.quality,
                roll: crate::gear::ensure_roll(cat, g.item_id, g.roll),
                term: g.term,
                gems: g.gems,
            });
            left -= put;
        }
    }
    next.sort_by_key(|b| b.slot);
    *bag = next;
    true
}

/// Gộp các chồng dở cùng loại (cùng mã, khoá, +, hệ, phẩm chất) về ô nhỏ nhất, mỗi ô tới `Catalog::stack`; ô
/// thành rỗng thì bỏ. Món không xếp chồng giữ nguyên. Gọi ở cuối mỗi thao tác đổi túi, không gọi giữa chừng
/// (Thợ rèn lấy đồ theo ô nhiều lần trong một thao tác). Luật: docs/rules/items.md#gộp-chồng.
pub fn compact(cat: &Catalog, bag: &mut Vec<BagItem>) {
    bag.sort_by_key(|b| b.slot);
    for i in 0..bag.len() {
        let stack = cat.stack(bag[i].item_id);
        if stack <= 1 {
            continue;
        }
        let key = bag[i];
        for j in i + 1..bag.len() {
            if bag[i].qty >= stack {
                break;
            }
            if bag[j].qty == 0 || !same_stack(&key, &bag[j]) {
                continue;
            }
            let room = (stack - bag[i].qty).min(bag[j].qty);
            bag[i].qty += room;
            bag[j].qty -= room;
        }
    }
    bag.retain(|b| b.qty > 0);
}

/// Hai món chung một chồng được: cùng mã, khoá, +, hệ, phẩm chất, hạn, lỗ / đá / sao.
pub(crate) fn same_stack(a: &BagItem, b: &BagItem) -> bool {
    a.item_id == b.item_id
        && a.locked == b.locked
        && a.plus == b.plus
        && a.element == b.element
        && a.quality == b.quality
        && a.term == b.term
        && a.gems == b.gems
}

pub fn changed_slots(before: &[BagItem], after: &[BagItem]) -> Vec<(u8, Option<BagItem>)> {
    (0..BAG_MAX)
        .filter_map(|slot| {
            let a = at(before, slot);
            let b = at(after, slot);
            (a != b).then_some((slot, b))
        })
        .collect()
}

/// Món "rẻ" trước: món trơn, rồi món chỉ có lỗ trống, món có đá hay sao sau cùng (docs/rules/smith.md#bảo-thạch); không
/// đủ thì không trừ.
pub fn remove(bag: &mut Vec<BagItem>, item_id: u32, qty: u32) -> bool {
    remove_taken(bag, item_id, qty).is_some()
}

/// Như [`remove`], trả các phần đã lấy (mỗi phần là bản sao của ô với `qty` là số lấy ở ô đó) để ghi nhật ký đủ đá, sao.
pub fn remove_taken(bag: &mut Vec<BagItem>, item_id: u32, qty: u32) -> Option<Vec<BagItem>> {
    if count(bag, item_id) < qty {
        return None;
    }
    let mut order: Vec<usize> = (0..bag.len())
        .filter(|&i| bag[i].item_id == item_id)
        .collect();
    order.sort_by_key(|&i| {
        let b = &bag[i];
        (
            b.gems.stars > 0 || b.gems.filled().next().is_some(),
            b.gems.holes > 0,
            b.plus,
            b.quality,
            !b.locked,
            std::cmp::Reverse(b.slot),
        )
    });
    let mut left = qty;
    let mut taken = Vec::new();
    for i in order {
        if left == 0 {
            break;
        }
        let b = &mut bag[i];
        let take = (b.qty as u32).min(left);
        if take > 0 {
            taken.push(BagItem {
                qty: take as u16,
                ..*b
            });
        }
        b.qty -= take as u16;
        left -= take;
    }
    bag.retain(|b| b.qty > 0);
    Some(taken)
}

/// Trả mã vật phẩm.
pub fn take_at(bag: &mut Vec<BagItem>, slot: u8, qty: u16) -> Option<u32> {
    let i = bag.iter().position(|b| b.slot == slot)?;
    if qty == 0 || bag[i].qty < qty {
        return None;
    }
    let item = bag[i].item_id;
    bag[i].qty -= qty;
    if bag[i].qty == 0 {
        bag.remove(i);
    }
    Some(item)
}

pub fn at(bag: &[BagItem], slot: u8) -> Option<BagItem> {
    bag.iter().find(|b| b.slot == slot).copied()
}

pub fn sort(bag: &mut [BagItem]) {
    bag.sort_by_key(|b| b.slot);
    for (i, b) in bag.iter_mut().enumerate() {
        b.slot = i as u8;
    }
}

/// Món dữ liệu hiện không có thì giữ nguyên, để khi được khai lại không bị coi là hỏng. Cánh chưa có mã bốc (có từ
/// trước khi cánh có dòng) được bốc 3 dòng, giữ cấp cường hoá.
pub fn normalize(cat: &Catalog, p: &mut Player) {
    let fix = |item_id: u32, durability: &mut u32, roll: &mut u64| {
        if cat.item(item_id).is_some() {
            *durability = (*durability).min(cat.max_durability(item_id));
            *roll = crate::gear::ensure_roll(cat, item_id, *roll);
        }
    };
    for b in &mut p.bag {
        fix(b.item_id, &mut b.durability, &mut b.roll);
    }
    for b in &mut p.stash {
        fix(b.item_id, &mut b.durability, &mut b.roll);
    }
    for e in &mut p.equipment {
        fix(e.item_id, &mut e.durability, &mut e.roll);
    }
    // Chồng dở từ trước khi có luật gộp (hay khi chồng còn 999) gộp lại lúc vào game.
    compact(cat, &mut p.bag);
}

/// Mã hình thú cưng đang mặc (`equip.pet`), 0 khi không mặc: người khác thấy thú này đi theo
/// (docs/rules/items.md#thú-cưng).
pub fn worn_pet(cat: &Catalog, equipment: &[Equipped]) -> u16 {
    equipment
        .iter()
        .filter_map(|e| cat.item(e.item_id)?.equip.as_ref())
        .find(|eq| eq.slot == crate::data::EquipSlot::Pet)
        .map_or(0, |eq| eq.pet)
}

/// Đồ người khác thấy trên người mình (docs/rules/multiplayer.md#đồ-người-khác-thấy). Như bản ghi `s2c/1167` của game
/// gốc: mã tấm hình nón, áo, vũ khí, cánh, loại hào quang, cấp cường hoá và hệ của vũ khí, Ẩn Nón. Mặc cải trang còn hạn mà
/// không Ẩn Cải Trang thì ô áo mang mã tấm cải trang (docs/rules/items.md#cải-trang).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Look {
    pub pet: u16,
    /// ≤ 0 là không mặc (client vẽ tóc, áo 79899/79999, kiếm gỗ 89999).
    pub hat: i32,
    pub clothing: i32,
    pub weapon: i32,
    /// Mã tấm cánh đang mặc (`equip.graphic` ô cánh), 0 là không cánh.
    pub wing: i32,
    /// Loại hào quang 0..=4 theo cấp cường hoá đồ đang mặc (`aura`).
    pub aura: i32,
    pub weapon_plus: u8,
    /// Hệ của vũ khí (1 Hỏa, 2 Lôi, 4 Thủy, 0 không hệ), −1 khi không cầm vũ khí.
    pub weapon_element: i8,
    /// Ẩn Nón của nhân vật (`Character::hide_hat`): người khác vẽ tóc thay cho nón.
    pub hide_hat: bool,
    /// Danh hiệu đang đeo còn hạn (`titles::active`, mã vật phẩm danh hiệu), 0 là không có (giao thức 13).
    pub title: u16,
}

impl Look {
    pub const NONE: Look = Look {
        pet: 0,
        hat: 0,
        clothing: 0,
        weapon: 0,
        wing: 0,
        aura: 0,
        weapon_plus: 0,
        weapon_element: -1,
        hide_hat: false,
        title: 0,
    };
}

impl Default for Look {
    fn default() -> Self {
        Self::NONE
    }
}

/// `Look` theo đồ đang mặc; món không có trong dữ liệu coi như không mặc.
pub fn look(cat: &Catalog, equipment: &[Equipped]) -> Look {
    use crate::data::EquipSlot;
    let worn = |slot: EquipSlot| equipment.iter().find(|e| e.slot == slot.index());
    let graphic = |slot: EquipSlot| {
        worn(slot)
            .and_then(|e| cat.item(e.item_id)?.equip.as_ref())
            .map_or(0, |eq| eq.graphic.max(0))
    };
    let weapon = worn(EquipSlot::Weapon).filter(|e| cat.item(e.item_id).is_some());
    Look {
        pet: worn_pet(cat, equipment),
        hat: graphic(EquipSlot::Hat),
        // Cải trang che cả áo nên gửi ở ô áo: không đổi byte nào của gói, bản Game cũ vẽ áo mặc định (docs/rules/items.md#cải-trang).
        clothing: match crate::costume::worn(equipment) {
            Some(_) if graphic(EquipSlot::Costume) > 0 => graphic(EquipSlot::Costume),
            _ => graphic(EquipSlot::Armor),
        },
        weapon: graphic(EquipSlot::Weapon),
        wing: graphic(EquipSlot::Wing),
        aura: aura(cat, equipment),
        weapon_plus: weapon.map_or(0, |e| e.plus),
        weapon_element: weapon.map_or(-1, |e| e.element as i8),
        ..Look::NONE
    }
}

/// `look` của nhân vật theo Ẩn Cải Trang, cộng Ẩn Nón và danh hiệu còn hạn lúc `now` (ms Unix).
pub fn look_of(cat: &Catalog, p: &Player, now: u64) -> Look {
    let shown: Vec<Equipped> = p
        .equipment
        .iter()
        .filter(|e| !is_costume(cat, e.item_id) || !(p.character.hide_costume || e.term.past(now)))
        .copied()
        .collect();
    Look {
        hide_hat: p.character.hide_hat,
        title: u16::try_from(crate::titles::active(&p.character, now)).unwrap_or(0),
        ..look(cat, &shown)
    }
}

/// Cấp cường hoá cho hào quang cấp 1..=4: Cẩm nang của game gốc "đủ 4 món từ +8, +12, +14, +16 có hào quang cấp 1
/// đến 4" (docs/rules/items.md#hào-quang).
pub const AURA_PLUS: [u8; 4] = [8, 12, 14, 16];
/// Số món đang mặc phải đạt cấp đó.
pub const AURA_ITEMS: usize = 4;

/// Loại hào quang (0 là không) theo đồ đang mặc: món thứ `AURA_ITEMS` cao nhất về cấp cường hoá quyết định. Thú cưng
/// không tính: "+N" của thú là số lần Khai Linh (docs/rules/smith.md#linh-thú), không phải cường hoá. Cải trang không
/// tính (docs/rules/items.md#cải-trang).
pub fn aura(cat: &Catalog, equipment: &[Equipped]) -> i32 {
    let mut plus: Vec<u8> = equipment
        .iter()
        .filter(|e| cat.item(e.item_id).is_some_and(|d| d.equip.is_some()))
        .filter(|e| !crate::smith::is_pet(cat, e.item_id) && !is_costume(cat, e.item_id))
        .map(|e| e.plus)
        .collect();
    plus.sort_unstable_by(|a, b| b.cmp(a));
    let Some(&fourth) = plus.get(AURA_ITEMS - 1) else {
        return 0;
    };
    AURA_PLUS.iter().filter(|&&t| fourth >= t).count() as i32
}

/// Món mặc vào ô cải trang (docs/rules/items.md#cải-trang).
pub fn is_costume(cat: &Catalog, item_id: u32) -> bool {
    cat.item(item_id)
        .and_then(|i| i.equip.as_ref())
        .is_some_and(|e| e.slot == crate::data::EquipSlot::Costume)
}

pub fn broken(cat: &Catalog, item_id: u32, durability: u32) -> bool {
    durability == 0 && cat.max_durability(item_id) > 0
}

pub fn wear(cat: &Catalog, p: &mut Player, extra: &[u32]) -> Vec<InventoryNotice> {
    let mut notices = Vec::new();
    for e in &mut p.equipment {
        let max = cat.max_durability(e.item_id);
        if max == 0 || e.durability == 0 {
            continue;
        }
        let before = e.durability;
        // Nhẫn Luyện Ngục mất đúng 1 mỗi trận, không thêm theo đòn quái (docs/rules/luyen-nguc.md).
        let lose = if crate::luyen_nguc::ring_tier(cat, e.item_id).is_some() {
            1
        } else {
            1 + extra.get(e.slot as usize).copied().unwrap_or(0)
        };
        e.durability = before.saturating_sub(lose);
        let warn = max * WARN_PERCENT / 100;
        let name = cat.item_name(e.item_id);
        if e.durability == 0 {
            notices.push(InventoryNotice::Broken { item: name });
        } else if before > warn && e.durability <= warn {
            notices.push(InventoryNotice::NearlyBroken { item: name });
        }
    }
    notices
}

#[cfg(test)]
mod tests;
