//! Đồ rơi trên đất, như game gốc (docs/app/events/13-drops-items.md, "Đồ trên đất", "Tỉ lệ rơi"): thắng quái thì đồ
//! rơi xuống đất ngay chỗ nhân vật đứng (các món của một trận cách nhau 32 đơn vị), ai cùng bản đồ cũng thấy. Khoảng
//! 16 s đầu chỉ người làm rơi nhặt được, sau đó ai cũng nhặt được; mỗi món mất sau 600 s. Nhặt theo mã, đứng đâu
//! trên cùng bản đồ cũng được (game gốc không kiểm khoảng cách, K3).
//!
//! Ở đây chỉ có luật thuần: bốc đồ rơi theo `[[drop_band]]` và `drops` của quái (`roll`), kho đồ trên đất theo bản đồ
//! (`Ground`, một `Mutex`, không giữ qua `.await`), cộng món nhặt được vào nhân vật (`grant`), gói tin. Nối với kết
//! nối ở `server/ground.rs`. Đồ trên đất chỉ ở bộ nhớ như game gốc: tắt server là mất.

use std::collections::{HashMap, VecDeque};
use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::Mutex;

use serde::Deserialize;

use crate::items::{self, Grant};
use crate::protocol::{Reader, Writer};
use crate::quests::Outcome;
use crate::rng::Rng;
use crate::store::Player;
use crate::wallet::{self, Currency};
use crate::world::{Catalog, MobDef};

/// Câu của game gốc khi túi không còn chỗ cho món nhặt (món nằm lại trên đất).
pub const BAG_FULL: &str = "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa";
/// Câu của game gốc khi món đã mất (người khác nhặt, hết hạn) hay mã không có (K3).
pub const GONE: &str = "Không thể thực hiện";
/// Câu của game gốc khi món còn được giữ cho người làm rơi (K3).
pub const NOT_YOURS: &str = "Không thể nhặt vật phẩm của người khác";

/// Lý do món rời khỏi đất (gói GroundRemove).
pub const PICKED: u8 = 0;
pub const EXPIRED: u8 = 1;
/// Bản đồ đã đủ `max_per_map` món: món cũ nhất bị bỏ cho món mới (project đặt, game gốc chưa đo).
pub const EVICTED: u8 = 2;

/// Số bản ghi tối đa mỗi gói GroundList/GroundAdd (tên dài nhất 100 ký tự: gói vẫn dưới 64 KB).
pub const PER_PACKET: usize = 100;
/// Hệ của trang bị rơi: Hỏa, Lôi, Thủy, bốc đều (game gốc: cùng một món rơi ra đủ ba hệ).
pub const ELEMENTS: [u8; 3] = [1, 2, 4];

/// Bảng `[ground]` của `data/world.toml`. Không khai thì theo số đo của game gốc.
#[derive(Debug, Clone, Deserialize)]
#[serde(default, deny_unknown_fields)]
pub struct GroundRules {
    /// Bao lâu chỉ người làm rơi nhặt được. Game gốc: người khác bị từ chối ở 5–7 s và 16 s, nhặt được từ 17 s (K3).
    pub protect_secs: u32,
    /// Món mất sau bấy nhiêu giây kể từ lúc rơi. Game gốc: khoảng 600 s (mọi món ở P3 hết hạn sau 601 s).
    pub expire_secs: u32,
    /// Số món tối đa trên một bản đồ, để giữ bộ nhớ; đủ thì món cũ nhất bị bỏ. Project đặt (P3: M10 khu 0 có 20 món).
    pub max_per_map: u32,
    /// Khoảng cách giữa các món của một trận. Game gốc: 32 (G1, P3).
    pub spacing: u16,
}

impl Default for GroundRules {
    fn default() -> Self {
        Self {
            protect_secs: 16,
            expire_secs: 600,
            max_per_map: 200,
            spacing: 32,
        }
    }
}

/// Một lần bốc trong một bậc đồ rơi: với xác suất `chance` rơi một món bốc đều trong `items`, số lượng bốc đều trong
/// `min..=max`. Trang bị có phẩm chất `quality` (mặc định 1 Hiếm, như mọi trang bị rơi đã thấy) và hệ bốc đều
/// (`ELEMENTS`); món khác không hệ, phẩm chất 0. Tiền (`#41` Xu khóa) vào ví lúc nhặt.
#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct DropRoll {
    pub chance: f64,
    pub items: Vec<u32>,
    #[serde(default = "one")]
    pub min: u32,
    #[serde(default = "one")]
    pub max: u32,
    #[serde(default = "one_u8")]
    pub quality: u8,
}

fn one() -> u32 {
    1
}

fn one_u8() -> u8 {
    1
}

/// Bậc đồ rơi theo cấp quái (`[[drop_band]]`): quái cấp `min_level..=max_level` bốc từng `rolls`, độc lập nhau.
#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct DropBand {
    pub min_level: u16,
    pub max_level: u16,
    pub rolls: Vec<DropRoll>,
}

/// Bậc đồ rơi của quái cấp `level` (không có thì quái chỉ rơi `drops` riêng của nó).
pub fn band(cat: &Catalog, level: u16) -> Option<&DropBand> {
    cat.drop_bands
        .iter()
        .find(|b| (b.min_level..=b.max_level).contains(&level))
}

/// Số lớn nhất của một lần bốc: tiền tối đa bấy nhiêu, món tối đa một chồng 999.
const MONEY_MAX: u32 = 1_000_000;
const QTY_MAX: u32 = 999;
/// Số lần bốc tối đa mỗi bậc.
const ROLLS_MAX: usize = 20;

/// Chỗ sai của `[ground]` và `[[drop_band]]` (gọi từ `Catalog::problems`).
pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let g = &cat.ground;
    if !(1..=86_400).contains(&g.expire_secs) || g.protect_secs > g.expire_secs {
        out.push(
            "ground: expire_secs phải từ 1 tới 86400, protect_secs không quá expire_secs".into(),
        );
    }
    if !(1..=1000).contains(&g.max_per_map) || g.spacing > 1000 {
        out.push("ground: max_per_map phải từ 1 tới 1000, spacing tối đa 1000".into());
    }
    let mut bands: Vec<&DropBand> = cat.drop_bands.iter().collect();
    bands.sort_by_key(|b| b.min_level);
    for w in bands.windows(2) {
        if w[1].min_level <= w[0].max_level {
            out.push(format!(
                "drop_band {}–{} chồng lên {}–{}",
                w[1].min_level, w[1].max_level, w[0].min_level, w[0].max_level
            ));
        }
    }
    for b in &cat.drop_bands {
        let at = format!("drop_band {}–{}", b.min_level, b.max_level);
        if b.min_level == 0 || b.min_level > b.max_level {
            out.push(format!("{at}: cần 1 ≤ min_level ≤ max_level"));
        }
        if b.rolls.len() > ROLLS_MAX {
            out.push(format!("{at}: quá {ROLLS_MAX} lần bốc"));
        }
        for r in &b.rolls {
            if !(0.0..=1.0).contains(&r.chance) {
                out.push(format!("{at}: chance {} ngoài 0..1", r.chance));
            }
            if r.items.is_empty() {
                out.push(format!("{at}: lần bốc không có món nào (items)"));
            }
            if r.quality > 3 {
                out.push(format!("{at}: phẩm chất {} ngoài 0..=3", r.quality));
            }
            for &id in &r.items {
                let most = if Currency::of_item(id).is_some() {
                    MONEY_MAX
                } else if cat.item(id).is_some() {
                    QTY_MAX
                } else {
                    out.push(format!("{at}: vật phẩm {id} không có"));
                    continue;
                };
                if r.min == 0 || r.min > r.max || r.max > most {
                    out.push(format!("{at}: vật phẩm {id} cần 1 ≤ min ≤ max ≤ {most}"));
                }
            }
        }
    }
}

/// Một món vừa bốc, chưa đặt xuống đất.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Drop {
    pub item_id: u32,
    pub qty: u32,
    pub element: u8,
    pub quality: u8,
}

fn make(cat: &Catalog, item_id: u32, qty: u32, quality: u8, rng: &mut Rng) -> Drop {
    let equip = cat.item(item_id).is_some_and(|i| i.equip.is_some());
    Drop {
        item_id,
        qty,
        element: if equip {
            ELEMENTS[rng.below(ELEMENTS.len())]
        } else {
            0
        },
        quality: if equip { quality } else { 0 },
    }
}

/// Có rơi đồ không: chỉ trận thắng với quái đứng trên bản đồ (không phải tỷ thí `spawn` 0, không phải boss thế giới),
/// và người chơi không cao hơn quái quá `reward_max_gap` cấp (Cẩm nang: "thấp hơn bạn hơn 20 cấp thì không có kinh
/// nghiệm, vàng và đồ rơi", đúng ở NP1). Boss bản đồ (`boss = true`) vẫn rơi như quái thường [đoán, chưa đo].
pub fn drops_allowed(cat: &Catalog, spawn: u32, mob: &MobDef, player_level: u16) -> bool {
    spawn != 0
        && cat.world_boss(spawn).is_none()
        && player_level as i32 - mob.level as i32 <= cat.battle.reward_max_gap as i32
}

/// Bốc đồ rơi của một trận thắng: `drops` riêng của quái (mỗi loại theo `chance`) rồi từng lần bốc trong bậc của cấp
/// quái. Trang bị rơi ra có hệ ngẫu nhiên và phẩm chất Hiếm.
pub fn roll(cat: &Catalog, mob: &MobDef, rng: &mut Rng) -> Vec<Drop> {
    let mut out = Vec::new();
    for d in &mob.drops {
        if rng.next_f64() < d.chance {
            out.push(make(cat, d.item, d.qty as u32, 1, rng));
        }
    }
    if let Some(b) = band(cat, mob.level) {
        for r in &b.rolls {
            if r.items.is_empty() || rng.next_f64() >= r.chance {
                continue;
            }
            let item = r.items[rng.below(r.items.len())];
            let span = r.max.saturating_sub(r.min) as usize + 1;
            let qty = r.min + rng.below(span) as u32;
            out.push(make(cat, item, qty, r.quality, rng));
        }
    }
    out
}

/// Một món đang nằm trên đất.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct GroundItem {
    /// Mã món trên đất (game gốc: uuid), không trùng trong một lần chạy server.
    pub id: u64,
    pub item_id: u32,
    pub qty: u32,
    pub x: u16,
    pub y: u16,
    pub element: u8,
    pub quality: u8,
    /// Người làm rơi (mã nhân vật): nhặt được ngay; người khác chờ hết `protect_secs`.
    pub owner: i64,
    /// Lúc rơi (ms Unix, theo đồng hồ của `Ground`).
    pub dropped_at: u64,
}

/// Vì sao không nhặt được.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum TakeError {
    /// Món không có (đã bị nhặt, hết hạn, ở bản đồ khác).
    Gone,
    /// Còn được giữ cho người làm rơi.
    NotYours,
}

impl TakeError {
    pub fn text(self) -> &'static str {
        match self {
            TakeError::Gone => GONE,
            TakeError::NotYours => NOT_YOURS,
        }
    }
}

/// Kết quả đặt đồ xuống đất: các món mới và các món bị bỏ (`(mã, lý do)`: hết hạn, bản đồ đầy).
#[derive(Debug, Default)]
pub struct Placed {
    pub added: Vec<GroundItem>,
    pub removed: Vec<(u64, u8)>,
}

/// Đồ trên đất của mọi bản đồ (`Shared::ground`). Đồng hồ là giờ hệ thống cộng `skew` (test tua nhanh bằng
/// `advance`).
pub struct Ground {
    pub rules: GroundRules,
    maps: Mutex<HashMap<u16, VecDeque<GroundItem>>>,
    next_id: AtomicU64,
    skew_ms: AtomicU64,
}

impl Ground {
    pub fn new(rules: GroundRules) -> Self {
        Self {
            rules,
            maps: Mutex::new(HashMap::new()),
            next_id: AtomicU64::new(1),
            skew_ms: AtomicU64::new(0),
        }
    }

    fn lock(&self) -> std::sync::MutexGuard<'_, HashMap<u16, VecDeque<GroundItem>>> {
        self.maps.lock().unwrap_or_else(|e| e.into_inner())
    }

    /// Bây giờ (ms Unix) theo đồng hồ của kho.
    pub fn now(&self) -> u64 {
        crate::inventory::now_ms() + self.skew_ms.load(Ordering::Relaxed)
    }

    /// Tua đồng hồ của kho tới trước `ms` (test: hết giờ giữ riêng, hết hạn mà không phải chờ).
    pub fn advance(&self, ms: u64) {
        self.skew_ms.fetch_add(ms, Ordering::Relaxed);
    }

    fn expired(&self, it: &GroundItem, now: u64) -> bool {
        now >= it.dropped_at + self.rules.expire_secs as u64 * 1000
    }

    /// Còn bao lâu (ms) chỉ người làm rơi nhặt được; 0 là ai cũng nhặt được.
    pub fn protect_left(&self, it: &GroundItem, now: u64) -> u64 {
        (it.dropped_at + self.rules.protect_secs as u64 * 1000).saturating_sub(now)
    }

    /// Còn bao lâu (ms) tới khi món mất.
    pub fn expires_in(&self, it: &GroundItem, now: u64) -> u64 {
        (it.dropped_at + self.rules.expire_secs as u64 * 1000).saturating_sub(now)
    }

    /// Đặt `drops` xuống bản đồ `map` ở (x, y) (món sau cách món trước `spacing`, không quá `max_x`), của `owner`.
    /// Bỏ món đã hết hạn của bản đồ đó, và món cũ nhất khi quá `max_per_map`.
    pub fn place(
        &self,
        map: u16,
        owner: i64,
        (x, y): (u16, u16),
        max_x: u16,
        drops: &[Drop],
    ) -> Placed {
        let now = self.now();
        let mut out = Placed::default();
        let mut maps = self.lock();
        let list = maps.entry(map).or_default();
        list.retain(|it| {
            let gone = self.expired(it, now);
            if gone {
                out.removed.push((it.id, EXPIRED));
            }
            !gone
        });
        for (i, d) in drops.iter().enumerate() {
            let dx = (self.rules.spacing as u32 * i as u32).min(u16::MAX as u32) as u16;
            let it = GroundItem {
                id: self.next_id.fetch_add(1, Ordering::Relaxed),
                item_id: d.item_id,
                qty: d.qty,
                x: x.saturating_add(dx).min(max_x),
                y,
                element: d.element,
                quality: d.quality,
                owner,
                dropped_at: now,
            };
            list.push_back(it);
            out.added.push(it);
        }
        while list.len() > self.rules.max_per_map as usize {
            if let Some(old) = list.pop_front() {
                out.removed.push((old.id, EVICTED));
                out.added.retain(|a| a.id != old.id);
            }
        }
        out
    }

    /// Các món còn hạn trên bản đồ `map`, cũ trước.
    pub fn list(&self, map: u16) -> Vec<GroundItem> {
        let now = self.now();
        self.lock().get(&map).map_or_else(Vec::new, |l| {
            l.iter()
                .filter(|it| !self.expired(it, now))
                .copied()
                .collect()
        })
    }

    /// Nhặt món `id` trên bản đồ `map` cho nhân vật `who`: lấy ra khỏi đất dưới khoá, nên hai người cùng nhặt thì chỉ
    /// một người được. Món hết hạn coi như không có (để `sweep` bỏ và báo).
    pub fn take(&self, map: u16, id: u64, who: i64) -> Result<GroundItem, TakeError> {
        let now = self.now();
        let mut maps = self.lock();
        let list = maps.get_mut(&map).ok_or(TakeError::Gone)?;
        let i = list
            .iter()
            .position(|it| it.id == id && !self.expired(it, now))
            .ok_or(TakeError::Gone)?;
        if list[i].owner != who && self.protect_left(&list[i], now) > 0 {
            return Err(TakeError::NotYours);
        }
        Ok(list.remove(i).expect("vừa tìm thấy"))
    }

    /// Trả món vừa lấy ra mà không nhận được (túi đầy, lỗi database) về chỗ cũ, giữ mã và lúc rơi. Đã hết hạn thì
    /// không trả, `false` (người gọi báo món đã mất).
    pub fn put_back(&self, map: u16, it: GroundItem) -> bool {
        if self.expired(&it, self.now()) {
            return false;
        }
        let mut maps = self.lock();
        let list = maps.entry(map).or_default();
        let at = list
            .iter()
            .position(|o| o.dropped_at > it.dropped_at)
            .unwrap_or(list.len());
        list.insert(at, it);
        true
    }

    /// Bỏ mọi món đã hết hạn; trả `(bản đồ, mã)` để báo người trên bản đồ đó.
    pub fn sweep(&self) -> Vec<(u16, u64)> {
        let now = self.now();
        let mut out = Vec::new();
        let mut maps = self.lock();
        for (&map, list) in maps.iter_mut() {
            list.retain(|it| {
                let gone = self.expired(it, now);
                if gone {
                    out.push((map, it.id));
                }
                !gone
            });
        }
        maps.retain(|_, l| !l.is_empty());
        out
    }
}

/// Tên hiện của món: tiền theo tên loại tiền ("Xu khóa"), món khác theo dữ liệu.
pub fn name(cat: &Catalog, item_id: u32) -> String {
    match Currency::of_item(item_id) {
        Some(c) => c.name().to_string(),
        None => cat.item_name(item_id),
    }
}

/// Câu báo khi nhặt được, như game gốc: "Bạn vừa nhận được 137 Xu khóa", "Bạn vừa nhận được Áo Âu Lạc". Món nhiều
/// cái: "Bạn vừa nhận được 2 Gỗ Bậc 1" (project đặt; game gốc chưa thấy nguyên liệu nhặt được).
pub fn received_text(cat: &Catalog, item_id: u32, qty: u32) -> String {
    let what = name(cat, item_id);
    if Currency::of_item(item_id).is_some() {
        format!(
            "Bạn vừa nhận được {} {what}",
            wallet::amount_text(qty as u64)
        )
    } else if qty > 1 {
        format!("Bạn vừa nhận được {qty} {what}")
    } else {
        format!("Bạn vừa nhận được {what}")
    }
}

/// Cộng món nhặt được vào nhân vật: tiền vào ví (Xu khóa thì tính cho nhiệm vụ ngày Nhặt xu), món khác vào túi đã
/// khoá giao dịch, giữ hệ và phẩm chất. Túi không đủ chỗ thì từ chối với `BAG_FULL` (món nằm lại trên đất).
pub fn grant(
    cat: &Catalog,
    p: &mut Player,
    it: &GroundItem,
    out: &mut Outcome,
) -> Result<(), String> {
    if let Some(cur) = Currency::of_item(it.item_id) {
        if !wallet::fits(&p.character, cur, it.qty as u64) {
            return Err(wallet::over_cap(cur));
        }
        wallet::gain(&mut p.character, cur, it.qty as u64);
        out.character_changed = true;
        if cur == Currency::XuKhoa {
            crate::daily::picked_xu_khoa(cat, p, it.qty as u64, out);
        }
    } else {
        let g = Grant {
            element: it.element,
            quality: it.quality,
            ..Grant::locked(it.item_id, it.qty.min(u16::MAX as u32) as u16)
        };
        if !items::add_grants(cat, &mut p.bag, &[g]) {
            return Err(BAG_FULL.into());
        }
        out.bag_changed = true;
    }
    out.notices.push(received_text(cat, it.item_id, it.qty));
    Ok(())
}

/// Bản ghi một món trên đất: `u64 mã, u32 mã vật phẩm, str tên, u32 số lượng, u16 x, u16 y, u8 hệ, u8 phẩm chất,
/// u64 mã nhân vật làm rơi, u32 ms còn giữ riêng cho người đó (0: ai cũng nhặt được), u32 ms còn tới khi mất`.
fn write_item(cat: &Catalog, g: &Ground, w: Writer, it: &GroundItem, now: u64) -> Writer {
    w.u64(it.id)
        .u32(it.item_id)
        .str(&name(cat, it.item_id))
        .u32(it.qty)
        .u16(it.x)
        .u16(it.y)
        .u8(it.element)
        .u8(it.quality)
        .u64(it.owner as u64)
        .u32(g.protect_left(it, now).min(u32::MAX as u64) as u32)
        .u32(g.expires_in(it, now).min(u32::MAX as u64) as u32)
}

/// GroundList, GroundAdd: `u16 bản đồ, u16 n, n × bản ghi` (`write_item`). Gọi với tối đa `PER_PACKET` món.
pub fn items_body(cat: &Catalog, g: &Ground, map: u16, items: &[GroundItem]) -> Vec<u8> {
    let now = g.now();
    items
        .iter()
        .fold(Writer::new().u16(map).u16(items.len() as u16), |w, it| {
            write_item(cat, g, w, it, now)
        })
        .into_bytes()
}

/// GroundRemove: `u16 bản đồ, u64 mã, u8 lý do (0 có người nhặt, 1 hết hạn, 2 bản đồ đầy)`.
pub fn remove_body(map: u16, id: u64, reason: u8) -> Vec<u8> {
    Writer::new().u16(map).u64(id).u8(reason).into_bytes()
}

/// Dựng, đọc gói đồ trên đất cho test và client thử (`server::client` có lại các hàm này).
pub mod client {
    use super::*;

    /// PickUp: `u64 mã món trên đất`.
    pub fn pick_up(id: u64) -> Vec<u8> {
        Writer::new().u64(id).into_bytes()
    }

    /// Một món trong GroundList/GroundAdd.
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct GroundRow {
        pub id: u64,
        pub item_id: u32,
        pub name: String,
        pub qty: u32,
        pub x: u16,
        pub y: u16,
        pub element: u8,
        pub quality: u8,
        pub owner: i64,
        pub protect_ms: u32,
        pub expire_ms: u32,
    }

    /// Đọc GroundList hay GroundAdd: `(bản đồ, các món)`.
    pub fn ground_items(payload: &[u8]) -> Option<(u16, Vec<GroundRow>)> {
        let mut rd = Reader::new(payload);
        let map = rd.u16()?;
        let rows = (0..rd.u16()?)
            .map(|_| {
                Some(GroundRow {
                    id: rd.u64()?,
                    item_id: rd.u32()?,
                    name: rd.str()?,
                    qty: rd.u32()?,
                    x: rd.u16()?,
                    y: rd.u16()?,
                    element: rd.u8()?,
                    quality: rd.u8()?,
                    owner: rd.u64()? as i64,
                    protect_ms: rd.u32()?,
                    expire_ms: rd.u32()?,
                })
            })
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some((map, rows))
    }

    /// Đọc GroundRemove: `(bản đồ, mã, lý do)`.
    pub fn ground_remove(payload: &[u8]) -> Option<(u16, u64, u8)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u16()?, rd.u64()?, rd.u8()?);
        rd.done().then_some(v)
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::store::Character;

    fn drop_of(item_id: u32, qty: u32) -> Drop {
        Drop {
            item_id,
            qty,
            element: 0,
            quality: 0,
        }
    }

    #[test]
    fn items_of_one_battle_lie_32_apart_and_only_the_owner_picks_them_first() {
        let g = Ground::new(GroundRules::default());
        let p = g.place(2, 7, (320, 576), 2000, &[drop_of(41, 137), drop_of(4, 1)]);
        assert!(p.removed.is_empty());
        let xs: Vec<_> = p.added.iter().map(|it| (it.x, it.y)).collect();
        assert_eq!(
            xs,
            [(320, 576), (352, 576)],
            "như G1: (320, 576) và (352, 576)"
        );
        let (a, b) = (p.added[0], p.added[1]);
        assert_eq!(g.take(2, a.id, 8), Err(TakeError::NotYours));
        assert_eq!(g.take(1, a.id, 7), Err(TakeError::Gone), "bản đồ khác");
        assert_eq!(g.take(2, a.id, 7), Ok(a), "người làm rơi nhặt ngay được");
        assert_eq!(g.take(2, a.id, 7), Err(TakeError::Gone), "nhặt rồi thì hết");
        // 16 s sau: còn giữ; 16 s + 1 ms: ai cũng nhặt được.
        g.advance(15_999);
        assert!(g.protect_left(&b, g.now()) > 0);
        assert_eq!(g.take(2, b.id, 8), Err(TakeError::NotYours));
        g.advance(1);
        assert_eq!(g.protect_left(&b, g.now()), 0);
        assert_eq!(g.take(2, b.id, 8), Ok(b));
    }

    #[test]
    fn items_expire_after_600_s_and_the_sweep_reports_them() {
        let g = Ground::new(GroundRules::default());
        let a = g.place(2, 7, (100, 100), 2000, &[drop_of(41, 5)]).added[0];
        g.advance(300_000);
        let b = g.place(2, 7, (100, 100), 2000, &[drop_of(41, 6)]).added[0];
        assert!(g.sweep().is_empty());
        g.advance(300_000);
        assert_eq!(
            g.list(2),
            [b],
            "món đầu đã hết hạn, không còn trong danh sách"
        );
        assert_eq!(g.take(2, a.id, 7), Err(TakeError::Gone));
        assert_eq!(g.sweep(), [(2, a.id)]);
        assert!(g.sweep().is_empty(), "mỗi món chỉ báo một lần");
        let it = g.take(2, b.id, 7).unwrap();
        g.advance(300_000);
        assert!(!g.put_back(2, it), "hết hạn thì không trả về đất");
        assert!(g.list(2).is_empty());
    }

    #[test]
    fn a_full_map_drops_its_oldest_items_and_items_stay_inside_the_map() {
        let rules = GroundRules {
            max_per_map: 3,
            ..Default::default()
        };
        let g = Ground::new(rules);
        let first = g.place(5, 1, (90, 10), 120, &[drop_of(41, 1), drop_of(41, 2)]);
        let xs: Vec<_> = first.added.iter().map(|it| it.x).collect();
        assert_eq!(xs, [90, 120], "không quá mép bản đồ");
        let next = g.place(5, 1, (10, 10), 120, &[drop_of(41, 3), drop_of(41, 4)]);
        assert_eq!(next.removed, [(first.added[0].id, EVICTED)]);
        assert_eq!(g.list(5).len(), 3);
    }

    #[test]
    fn a_taken_item_goes_back_in_its_place() {
        let g = Ground::new(GroundRules::default());
        let a = g.place(2, 7, (0, 0), 2000, &[drop_of(41, 1)]).added[0];
        g.advance(10);
        let b = g.place(2, 7, (0, 0), 2000, &[drop_of(41, 2)]).added[0];
        let it = g.take(2, a.id, 7).unwrap();
        assert!(g.put_back(2, it));
        assert_eq!(g.list(2), [a, b]);
    }

    fn band_catalog() -> Catalog {
        let mut cat = Catalog::sample();
        cat.drop_bands = vec![DropBand {
            min_level: 1,
            max_level: 10,
            rolls: vec![
                DropRoll {
                    chance: 1.0,
                    items: vec![41],
                    min: 121,
                    max: 148,
                    quality: 1,
                },
                DropRoll {
                    chance: 1.0,
                    items: vec![4],
                    min: 1,
                    max: 1,
                    quality: 1,
                },
                DropRoll {
                    chance: 0.0,
                    items: vec![1],
                    min: 1,
                    max: 1,
                    quality: 1,
                },
            ],
        }];
        cat
    }

    #[test]
    fn rolls_follow_the_band_and_gear_gets_an_element_and_rare_quality() {
        let cat = band_catalog();
        let mut mob = cat.mob(1).unwrap().clone();
        mob.drops.clear();
        let mut rng = Rng::new(3);
        let mut elements = std::collections::HashSet::new();
        for _ in 0..200 {
            let d = roll(&cat, &mob, &mut rng);
            assert_eq!(d.len(), 2, "chance 1 luôn rơi, chance 0 không bao giờ");
            assert_eq!((d[0].item_id, d[0].element, d[0].quality), (41, 0, 0));
            assert!((121..=148).contains(&d[0].qty));
            assert_eq!((d[1].item_id, d[1].qty, d[1].quality), (4, 1, 1));
            elements.insert(d[1].element);
        }
        assert_eq!(elements, [1, 2, 4].into(), "đủ ba hệ");
        mob.level = 11;
        assert!(roll(&cat, &mob, &mut rng).is_empty(), "ngoài mọi bậc");
    }

    /// Bảng của `data/world.toml` ở cấp 7–10: khoảng 63% trận thắng có đồ, trung bình 0,76 món (G1: 59/93, 71 món).
    #[test]
    fn the_builtin_table_drops_like_the_measured_battles() {
        let cat = Catalog::builtin();
        let mut mob = cat
            .mobs
            .iter()
            .find(|m| m.name == "Sơn Tặc")
            .unwrap()
            .clone();
        mob.drops.clear();
        let mut rng = Rng::new(11);
        let n = 20_000;
        let (mut any, mut items, mut xu) = (0, 0, 0u64);
        for _ in 0..n {
            let d = roll(&cat, &mob, &mut rng);
            any += !d.is_empty() as u32;
            items += d.len();
            for x in d.iter().filter(|d| d.item_id == 41) {
                assert!((121..=148).contains(&x.qty), "{x:?}");
                xu += x.qty as u64;
            }
        }
        let any = any as f64 / n as f64;
        let mean = items as f64 / n as f64;
        assert!((0.55..=0.68).contains(&any), "có đồ {any}");
        assert!((0.72..=0.80).contains(&mean), "trung bình {mean}");
        // G1: trung bình 63 Xu khóa trên đất mỗi trận thắng ở M1.
        let per_win = xu as f64 / n as f64;
        assert!(
            (55.0..=65.0).contains(&per_win),
            "Xu khóa mỗi trận {per_win}"
        );
        // Mọi quái của thế giới thật nằm trong một bậc.
        for m in &cat.mobs {
            assert!(
                band(&cat, m.level).is_some(),
                "quái {} cấp {}",
                m.name,
                m.level
            );
        }
    }

    #[test]
    fn drops_need_a_map_mob_not_too_low() {
        let cat = Catalog::sample();
        let mob = cat.mob(1).unwrap();
        assert!(drops_allowed(&cat, 1, mob, mob.level + 20));
        assert!(
            !drops_allowed(&cat, 1, mob, mob.level + 21),
            "thấp hơn quá 20 cấp"
        );
        assert!(!drops_allowed(&cat, 0, mob, mob.level), "tỷ thí");
        let boss = cat.world_bosses[0].spawn;
        assert!(!drops_allowed(&cat, boss, mob, mob.level), "boss thế giới");
    }

    fn player() -> Player {
        Player {
            character: Character {
                id: 7,
                level: 5,
                ..Default::default()
            },
            ..Default::default()
        }
    }

    fn lying(item_id: u32, qty: u32) -> GroundItem {
        GroundItem {
            id: 9,
            item_id,
            qty,
            x: 0,
            y: 0,
            element: 2,
            quality: 1,
            owner: 7,
            dropped_at: 0,
        }
    }

    #[test]
    fn picking_up_money_fills_the_wallet_and_items_go_in_locked() {
        let cat = Catalog::sample();
        let mut p = player();
        let mut out = Outcome::default();
        grant(&cat, &mut p, &lying(41, 1639), &mut out).unwrap();
        assert_eq!(p.character.xu_khoa, 1639);
        assert_eq!(out.notices, ["Bạn vừa nhận được 1.639 Xu khóa"]);
        assert!(out.character_changed && !out.bag_changed);

        let mut out = Outcome::default();
        grant(&cat, &mut p, &lying(4, 1), &mut out).unwrap();
        let b = p.bag[0];
        assert_eq!(
            (b.item_id, b.qty, b.locked, b.element, b.quality),
            (4, 1, true, 2, 1)
        );
        assert_eq!(out.notices, ["Bạn vừa nhận được Áo vải"]);
        let mut out = Outcome::default();
        grant(&cat, &mut p, &lying(1, 2), &mut out).unwrap();
        assert_eq!(out.notices, ["Bạn vừa nhận được 2 Bình máu nhỏ"]);
    }

    #[test]
    fn a_full_bag_refuses_items_but_not_money() {
        let cat = Catalog::sample();
        let mut p = player();
        assert!(items::add(
            &cat,
            &mut p.bag,
            &[(3, items::BAG_CAPACITY as u16)]
        ));
        let mut out = Outcome::default();
        assert_eq!(
            grant(&cat, &mut p, &lying(4, 1), &mut out),
            Err(BAG_FULL.to_string())
        );
        grant(&cat, &mut p, &lying(41, 5), &mut out).unwrap();
        assert_eq!(p.character.xu_khoa, 5);
    }

    #[test]
    fn packets_round_trip() {
        let cat = Catalog::sample();
        let g = Ground::new(GroundRules::default());
        let p = g.place(2, 7, (320, 576), 2000, &[drop_of(41, 137)]);
        let (map, rows) = client::ground_items(&items_body(&cat, &g, 2, &p.added)).unwrap();
        assert_eq!(map, 2);
        let r = &rows[0];
        assert_eq!(
            (r.id, r.item_id, r.name.as_str(), r.qty, r.x, r.y, r.owner),
            (p.added[0].id, 41, "Xu khóa", 137, 320, 576, 7)
        );
        assert!(r.protect_ms > 15_000 && r.protect_ms <= 16_000);
        assert!(r.expire_ms > 599_000 && r.expire_ms <= 600_000);
        assert_eq!(
            client::ground_remove(&remove_body(2, 5, EXPIRED)),
            Some((2, 5, EXPIRED))
        );
    }

    #[test]
    fn bad_tables_are_reported() {
        let mut cat = band_catalog();
        cat.drop_bands.push(DropBand {
            min_level: 10,
            max_level: 12,
            rolls: vec![DropRoll {
                chance: 1.5,
                items: vec![77, 41],
                min: 0,
                max: 1,
                quality: 1,
            }],
        });
        let mut out = Vec::new();
        problems(&cat, &mut out);
        let all = out.join("\n");
        for want in [
            "chồng lên",
            "chance 1.5",
            "vật phẩm 77 không có",
            "vật phẩm 41 cần 1 ≤ min",
        ] {
            assert!(all.contains(want), "thiếu {want:?} trong:\n{all}");
        }
    }
}
