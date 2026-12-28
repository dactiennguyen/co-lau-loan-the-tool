//! `[snow_event]` của `data/world.toml` (mục `snow_event` của trang quản trị): mọi thứ của Sự kiện Noel sửa được lúc chạy:
//! giờ, NPC và lời thoại, đồ rơi, Hoa Tuyết, công thức hộp, Khối Tuyết, hai bảng mốc. Luật: docs/rules/snow.md#cấu-hình

use std::collections::HashSet;

use serde::{Deserialize, Serialize};

use crate::common::time::DAY_MS;
use crate::data::{Catalog, NpcDef};
use crate::ground::{check_unlocked, is_zero};
use crate::lucky::{by_need, next_event_id, rows_problems, Milestone};
use crate::open::{self, OpenBox, OpenDef, OpenGift};
use crate::spend::{too_big, MONEY_MAX};
use crate::wallet::Currency;

/// Số hộp nhiều nhất một lần chế; client có cùng số ở `SnowBoard.CraftMax`.
pub const CRAFT_MAX: u16 = 1000;
/// Số hộp mỗi loại một nhân vật chế được trong cả đợt khi công thức không ghi `limit`.
pub const CRAFT_LIMIT: u32 = 1000;
/// Số đợt đã đóng luôn giữ lại (`SnowRules::closed`), như Mốc tiêu Kim.
const CLOSED_KEPT: usize = 5;
/// Số ngày thu dọn nhiều nhất sau khi hết đợt.
const CLEANUP_MAX: u32 = 30;
/// Khoảng trống quanh NPC nhiều nhất, ô mỗi bên.
const MOB_GAP_MAX: u8 = 20;
/// Số lượng lớn nhất của một món trong công thức.
const QTY_MAX: u32 = 999;
/// Số lớn nhất của mọi giới hạn ngày và giới hạn chế cả đợt.
const DAILY_MAX: u32 = 100_000;
const DROP_ITEMS_MAX: usize = 20;
const RECIPES_MAX: usize = 6;
const MATERIALS_MAX: usize = 6;
/// Chữ của nút, tên sự kiện và lời: như tên và lời của NPC.
const LABEL_MAX: usize = 100;
const TEXT_MAX: usize = 500;
/// Id mốc lớn nhất: `character_welfare.snow_*_claimed` là INTEGER. Id 0 là "mọi mốc" (`super::ALL`).
const ID_MAX: u32 = i32::MAX as u32;

/// Đồ rơi thêm sau trận thắng ở một loại bản đồ: `percent` % số trận ra một món, bốc theo `weight`; số còn lại không ra gì.
#[derive(Debug, Clone, Default, PartialEq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct DropRule {
    /// 0..=100.
    pub percent: f64,
    /// Số cái nhiều nhất mỗi nhân vật mỗi ngày (cộng số lượng của từng lần rơi); 0 là không rơi.
    pub per_day: u32,
    pub items: Vec<DropItem>,
}

#[derive(Debug, Clone, Copy, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct DropItem {
    pub item: u32,
    pub weight: u32,
    /// Số lượng một lần rơi, bốc đều `min..=max`. Bằng 1 thì không ghi ra: bản sửa cũ giữ nguyên dạng.
    #[serde(default = "one", skip_serializing_if = "is_one")]
    pub min: u32,
    #[serde(default = "one", skip_serializing_if = "is_one")]
    pub max: u32,
    /// Phần 0..1 số lần rơi mà món không khoá giao dịch, như `ground::DropRoll::unlocked`; 0 là luôn khoá.
    #[serde(default, skip_serializing_if = "is_zero")]
    pub unlocked: f64,
}

fn one() -> u32 {
    1
}

fn is_one(v: &u32) -> bool {
    *v == 1
}

/// Hoa Tuyết: phát ở NPC, thưởng thêm khi trả nhiệm vụ ngày, bán ở NPC. Món nhận về luôn khoá.
#[derive(Debug, Clone, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct TokenRule {
    /// 0: không có Hoa Tuyết (không phát, không bán).
    pub item: u32,
    /// Số bông một lần nhận mỗi ngày; 0 là không phát.
    pub free: u32,
    /// Số bông mỗi nhiệm vụ ngày, và số nhiệm vụ được thưởng mỗi ngày.
    pub per_quest: u32,
    pub quests_per_day: u32,
    /// Giá một bông; `currency` như gói tin (0 Xu, 2 Kim).
    pub price: u64,
    pub currency: u8,
    /// 0: không bán.
    pub buy_per_day: u32,
}

impl TokenRule {
    pub fn currency(&self) -> Currency {
        Currency::from_u8(self.currency).unwrap_or(Currency::Kim)
    }
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct Material {
    pub item: u32,
    pub qty: u32,
}

fn craft_limit() -> u32 {
    CRAFT_LIMIT
}

/// Một loại hộp: chế từ `materials` và phí, mở ra một phần của `gifts`.
#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct Recipe {
    pub item: u32,
    #[serde(default)]
    pub fee: u64,
    /// Như gói tin (0 Xu, 2 Kim).
    #[serde(default)]
    pub currency: u8,
    /// % số lần mở hộp này ra thêm một Khối Tuyết.
    #[serde(default)]
    pub snow_percent: f64,
    /// Số hộp loại này mỗi nhân vật chế được trong cả đợt; 0 là không giới hạn.
    #[serde(default = "craft_limit")]
    pub limit: u32,
    pub materials: Vec<Material>,
    /// Quà trong hộp, cùng luật với `gifts` của `[[open]]`; mở không mất phí, không đòi cấp.
    #[serde(default)]
    pub gifts: Vec<OpenGift>,
}

impl Recipe {
    /// Bảng để mở hộp; `None` khi chưa có quà.
    pub fn opening(&self) -> Option<OpenBox<'_>> {
        (!self.gifts.is_empty()).then(|| OpenBox {
            fee: 0,
            currency: Currency::Xu,
            level: 0,
            choose: false,
            pick: false,
            gifts: &self.gifts,
        })
    }

    /// Cùng bảng dạng `[[open]]`, để kiểm và cảnh báo chung một chỗ với Mở hộp.
    fn as_open(&self) -> OpenDef {
        OpenDef {
            item: self.item,
            fee: 0,
            currency: Currency::Xu as u8,
            level: 0,
            choose: false,
            pick: false,
            gifts: self.gifts.clone(),
        }
    }

    pub fn currency(&self) -> Currency {
        Currency::from_u8(self.currency).unwrap_or(Currency::Xu)
    }
}

/// Chữ trên các nút trong hộp thoại của NPC; nút Hướng dẫn mở lời `guide_text`.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct Labels {
    pub craft: String,
    pub boxes: String,
    pub build: String,
    pub guide: String,
    pub guide_text: String,
}

impl Default for Labels {
    fn default() -> Self {
        Labels {
            craft: "Chế tạo hộp quà".into(),
            boxes: "Quà mốc sử dụng hộp".into(),
            build: "Đắp Người Tuyết".into(),
            guide: "Hướng dẫn".into(),
            guide_text: String::new(),
        }
    }
}

/// Một đợt đã đóng: mã và hai bảng mốc lúc đóng, để trả quà đã đạt mà chưa nhận (`crate::snow::settle`).
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct ClosedSnow {
    pub event_id: u64,
    /// Tên sự kiện lúc đóng, dùng trong thư trả quà.
    #[serde(default)]
    pub name: String,
    pub box_milestones: Vec<Milestone>,
    pub build_milestones: Vec<Milestone>,
}

/// Giai đoạn của sự kiện lúc `now`.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Phase {
    /// Không đặt giờ hay không có loại hộp nào.
    Off,
    Upcoming,
    Running,
    /// Hết giờ, còn chế, mở, đắp, nhận quà; không rơi đồ, không phát và không bán Hoa Tuyết.
    Cleanup,
    Ended,
}

impl Phase {
    /// NPC có mặt, cửa sổ mở được.
    pub fn visible(self) -> bool {
        matches!(self, Self::Running | Self::Cleanup)
    }
}

/// Hai bảng mốc (byte `loại` của gói Snow).
#[derive(Debug, Clone, Copy, PartialEq, Eq, strum::EnumIter)]
pub enum Track {
    /// Số hộp đã mở.
    Boxes,
    /// Số Khối Tuyết đã đắp.
    Build,
}

impl Track {
    pub fn from_id(id: u8) -> Option<Self> {
        match id {
            0 => Some(Self::Boxes),
            1 => Some(Self::Build),
            _ => None,
        }
    }

    pub fn id(self) -> u8 {
        match self {
            Self::Boxes => 0,
            Self::Build => 1,
        }
    }
}

/// Không đặt giờ thì sự kiện tắt. `event_id`, `box_seq`, `build_seq`, `closed` do server đặt mỗi lần lưu (`carry`).
#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct SnowRules {
    /// Tên hiện ở cửa sổ và thư trả quà.
    pub name: String,
    /// Công tắc: tắt thì không có gì của sự kiện trong game, kể cả khi đang trong giờ. Đợt và số đã làm giữ nguyên.
    pub enabled: bool,
    /// Đợt, ms Unix, `[event_start, event_end)`; cả hai 0 là không đặt đợt.
    pub event_start: u64,
    pub event_end: u64,
    /// Số ngày thu dọn sau `event_end`.
    pub cleanup_days: u32,
    /// Mã của đợt (`event_key`), cùng luật với Mốc tiêu Kim (docs/rules/lucky.md#mã-đợt-và-mã-mốc).
    pub event_id: u64,
    /// Id mốc lớn nhất từng có của mỗi bảng, kể cả mốc đã xoá.
    pub box_seq: u32,
    pub build_seq: u32,
    /// Khối Tuyết: món rơi thêm khi mở hộp, dùng để đắp.
    pub snow_item: u32,
    /// NPC của sự kiện, không nằm trong `[[npc]]`: chỉ có mặt khi sự kiện đang mở. `menu`, `shop` phải trống.
    pub npc: NpcDef,
    /// Quái đi trên cùng nền đất không vào gần NPC hơn số ô này mỗi bên (client chặn); 0 là quái đi như thường.
    pub mob_gap: u8,
    pub labels: Labels,
    pub map_drops: DropRule,
    pub ln_drops: DropRule,
    pub token: TokenRule,
    pub recipes: Vec<Recipe>,
    /// `need` là số hộp đã mở trong đợt (mọi loại).
    pub box_milestones: Vec<Milestone>,
    /// `need` là số Khối Tuyết đã đắp trong đợt.
    pub build_milestones: Vec<Milestone>,
    /// Các đợt đã đóng gần đây, cũ trước.
    pub closed: Vec<ClosedSnow>,
}

impl Default for SnowRules {
    fn default() -> Self {
        SnowRules {
            name: "Sự kiện Noel".into(),
            enabled: false,
            event_start: 0,
            event_end: 0,
            cleanup_days: 3,
            event_id: 0,
            box_seq: 0,
            build_seq: 0,
            snow_item: 0,
            npc: NpcDef {
                id: 0,
                name: String::new(),
                map: 0,
                x: 0,
                y: 0,
                shop: Vec::new(),
                text: String::new(),
                menu: Vec::new(),
            },
            mob_gap: 0,
            labels: Labels::default(),
            map_drops: DropRule::default(),
            ln_drops: DropRule::default(),
            token: TokenRule::default(),
            recipes: Vec::new(),
            box_milestones: Vec::new(),
            build_milestones: Vec::new(),
            closed: Vec::new(),
        }
    }
}

/// Hai bảng mốc của một đợt: `[hộp, đắp]`.
pub type Tables<'a> = [&'a [Milestone]; 2];

impl SnowRules {
    pub fn events_on(&self) -> bool {
        self.event_start > 0 && self.event_end > self.event_start && !self.recipes.is_empty()
    }

    /// Lúc NPC biến mất và quà chưa nhận gửi qua thư.
    pub fn close_at(&self) -> u64 {
        self.event_end
            .saturating_add(self.cleanup_days as u64 * DAY_MS)
    }

    /// Giai đoạn người chơi thấy; công tắc tắt là `Off`.
    pub fn phase(&self, now: u64) -> Phase {
        if self.enabled {
            self.clock(now)
        } else {
            Phase::Off
        }
    }

    /// Giai đoạn theo giờ, không kể công tắc: đợt đang tắt vẫn tới lúc hết và trả quà.
    fn clock(&self, now: u64) -> Phase {
        if !self.events_on() {
            Phase::Off
        } else if now < self.event_start {
            Phase::Upcoming
        } else if now < self.event_end {
            Phase::Running
        } else if now < self.close_at() {
            Phase::Cleanup
        } else {
            Phase::Ended
        }
    }

    /// NPC của sự kiện, khi đang có mặt.
    pub fn npc_at(&self, now: u64) -> Option<&NpcDef> {
        self.phase(now).visible().then_some(&self.npc)
    }

    /// Giờ kế tiếp giai đoạn đổi.
    pub fn next_change(&self, now: u64) -> Option<u64> {
        match self.phase(now) {
            Phase::Upcoming => Some(self.event_start),
            Phase::Running => Some(self.event_end),
            Phase::Cleanup => Some(self.close_at()),
            Phase::Off | Phase::Ended => None,
        }
    }

    /// Mã nhận diện đợt; người chơi lưu mã này (`Snow::event`).
    pub fn event_key(&self) -> u64 {
        if self.event_id > 0 {
            self.event_id
        } else {
            self.event_start
        }
    }

    pub fn recipe(&self, item: u32) -> Option<&Recipe> {
        self.recipes.iter().find(|r| r.item == item)
    }

    pub fn milestones(&self, t: Track) -> &[Milestone] {
        match t {
            Track::Boxes => &self.box_milestones,
            Track::Build => &self.build_milestones,
        }
    }

    pub fn milestones_by_need(&self, t: Track) -> Vec<&Milestone> {
        by_need(self.milestones(t))
    }

    /// Số khối của mốc đắp cuối: đắp quá số này không được gì.
    pub fn build_top(&self) -> u32 {
        self.build_milestones
            .iter()
            .map(|m| m.need)
            .max()
            .unwrap_or(0)
    }

    fn tables(&self) -> Tables<'_> {
        [&self.box_milestones, &self.build_milestones]
    }

    /// Các đợt đã đóng cũ hơn `CLOSED_KEPT` đợt gần nhất: lúc lưu, đợt nào đã trả hết quà thì bỏ khỏi `closed`.
    pub fn spare_closed(&self) -> &[ClosedSnow] {
        &self.closed[..self.closed.len().saturating_sub(CLOSED_KEPT)]
    }

    /// Bảng mốc chốt của đợt đang đặt giờ, khi đợt đã hết mà quản trị còn sửa (`carry`).
    fn frozen(&self) -> Option<&ClosedSnow> {
        let key = self.event_key();
        self.closed
            .iter()
            .find(|c| self.event_start > 0 && c.event_id == key)
    }

    /// Các đợt đã hết lúc `now` mà quà chưa nhận phải trả qua thư: mã, tên, hai bảng mốc.
    pub fn over(&self, now: u64) -> Vec<(u64, &str, Tables<'_>)> {
        let ended = self.clock(now) == Phase::Ended && self.frozen().is_none();
        self.closed
            .iter()
            .map(|c| (c.event_id, c.name.as_str(), c.tables()))
            .chain(ended.then(|| (self.event_key(), self.name.as_str(), self.tables())))
            .collect()
    }

    /// Đợt để thống kê: đợt đang đặt giờ (bảng mốc chốt nếu có), không có thì đợt đóng gần nhất.
    pub fn latest(&self) -> Option<(u64, Tables<'_>)> {
        if let Some(c) = self.frozen() {
            return Some((c.event_id, c.tables()));
        }
        if self.events_on() {
            return Some((self.event_key(), self.tables()));
        }
        self.closed.last().map(|c| (c.event_id, c.tables()))
    }
}

impl ClosedSnow {
    fn tables(&self) -> Tables<'_> {
        [&self.box_milestones, &self.build_milestones]
    }
}

fn top_id(seq: u32, rows: &[Milestone]) -> u32 {
    rows.iter().map(|m| m.id).fold(seq, u32::max)
}

/// Lưu `snow_event` từ trang quản trị lúc `now`: đặt `event_id`, hai số id, `closed` của bản mới `next` theo bản đang chạy
/// `cur`, cùng luật với `spend::carry` (đợt còn tính tới hết ngày thu dọn).
pub fn carry(cur: &SnowRules, next: &mut SnowRules, now: u64) {
    next.box_seq = top_id(
        top_id(cur.box_seq, &cur.box_milestones).max(next.box_seq),
        &next.box_milestones,
    );
    next.build_seq = top_id(
        top_id(cur.build_seq, &cur.build_milestones).max(next.build_seq),
        &next.build_milestones,
    );
    let running = (cur.event_start, cur.close_at(), cur.event_key());
    next.event_id = next_event_id(running, next.event_start, now);
    next.closed = cur.closed.clone();
    let same = next.event_start > 0 && next.event_id == cur.event_key();
    if same && now < next.close_at() {
        next.closed.retain(|c| c.event_id != next.event_id);
        return;
    }
    if cur.events_on() && !next.closed.iter().any(|c| c.event_id == cur.event_key()) {
        next.closed.push(ClosedSnow {
            event_id: cur.event_key(),
            name: cur.name.clone(),
            box_milestones: cur.box_milestones.clone(),
            build_milestones: cur.build_milestones.clone(),
        });
    }
}

/// Mốc hộp cao hơn giới hạn chế của loại hộp đó: không ai nhận được. Báo lúc lưu, và lúc khởi động khi sự kiện bật (bản sửa
/// lưu trước khi có `limit` nhận giới hạn mặc định mà không qua lần lưu nào).
pub fn limit_warnings(cat: &Catalog) -> Vec<String> {
    let r = &cat.snow_event;
    r.recipes
        .iter()
        .filter(|x| x.limit > 0)
        .filter_map(|x| {
            let top = r
                .box_milestones
                .iter()
                .filter(|m| m.item == x.item)
                .map(|m| m.need)
                .max()?;
            (top > x.limit).then(|| {
                format!(
                    "{}: cả đợt chế tối đa {} hộp, ít hơn mốc {top} hộp, nên không ai chế đủ để nhận mốc đó",
                    cat.item_name(x.item),
                    x.limit
                )
            })
        })
        .collect()
}

/// Cảnh báo (không chặn) khi lưu bản `next` (catalog đã áp dụng là `cat`) lúc `now`, sau `carry`.
pub fn save_warnings(cur: &SnowRules, cat: &Catalog, now: u64) -> Vec<String> {
    let next = &cat.snow_event;
    let mut out = Vec::new();
    let open = cur.clock(now).visible();
    if open && next.event_start == 0 {
        out.push(
            "Bỏ đợt đang mở là kết thúc sớm: NPC biến mất ngay, quà mốc chưa nhận gửi qua thư, đặt giờ lại sau đó là đợt mới (đếm lại từ 0)"
                .to_string(),
        );
    } else if open && next.event_key() == cur.event_key() {
        for (t, name) in [(Track::Boxes, "hộp"), (Track::Build, "Khối Tuyết")] {
            let gone = cur
                .milestones_by_need(t)
                .into_iter()
                .filter(|m| !next.milestones(t).iter().any(|n| n.id == m.id));
            out.extend(gone.map(|m| {
                format!(
                    "Bỏ mốc {} {name} khi sự kiện đang mở: ai đã đạt mà chưa bấm Nhận sẽ mất quà mốc này; thêm lại sau đó là mốc mới, ai đã nhận được nhận lần nữa",
                    m.need
                )
            }));
        }
    } else if cur.clock(now) == Phase::Ended
        && next.event_start > 0
        && next.event_key() == cur.event_key()
        && next.tables() != cur.tables()
    {
        out.push(
            "Đợt này đã hết: người chơi của đợt vẫn nhận quà theo bảng mốc cũ, mốc vừa sửa chỉ dùng khi đặt giờ đợt mới"
                .to_string(),
        );
    }
    if cur.phase(now).visible() && next.event_key() == cur.event_key() && !next.enabled {
        out.push(
            "Tắt khi sự kiện đang mở: NPC biến mất ngay, người chơi giữ số đã làm và chơi tiếp khi bật lại; giờ kết thúc vẫn tính như cũ"
                .to_string(),
        );
    }
    for r in &cur.recipes {
        if next.recipe(r.item).is_none() {
            out.push(format!(
                "Bỏ {}: ai còn hộp này trong túi sẽ không mở được nữa",
                cat.item_name(r.item)
            ));
        }
    }
    out.extend(limit_warnings(cat));
    let sources: HashSet<u32> = next
        .map_drops
        .items
        .iter()
        .chain(&next.ln_drops.items)
        .map(|d| d.item)
        .chain([next.token.item])
        .collect();
    for m in next.recipes.iter().flat_map(|r| &r.materials) {
        if !sources.contains(&m.item) {
            let text = format!(
                "{} là nguyên liệu nhưng không rơi ra và không phải Hoa Tuyết: kiểm lại người chơi lấy ở đâu",
                cat.item_name(m.item)
            );
            if !out.contains(&text) {
                out.push(text);
            }
        }
    }
    out
}

/// Cảnh báo quà trong hộp khi khác mặc định, như màn Mở hộp (quà hiếm ra nhiều hơn).
pub fn warnings(next: &Catalog, default: &Catalog) -> Vec<String> {
    let boxes = |c: &Catalog| -> Vec<OpenDef> {
        c.snow_event.recipes.iter().map(Recipe::as_open).collect()
    };
    open::table_warnings(next, &boxes(next), default, &boxes(default))
}

fn text(out: &mut Vec<String>, what: &str, s: &str, max: usize) {
    if s.trim().is_empty() {
        out.push(format!("snow_event: {what} trống"));
    } else if s.chars().count() > max {
        out.push(format!("snow_event: {what} dài quá {max} ký tự"));
    }
}

fn percent(out: &mut Vec<String>, what: &str, v: f64) {
    if !(0.0..=100.0).contains(&v) {
        out.push(format!("snow_event: {what} cần 0–100%"));
    }
}

/// Món thật của bảng vật phẩm (không phải tiền).
fn item(cat: &Catalog, out: &mut Vec<String>, what: &str, id: u32) {
    if Currency::of_item(id).is_some() || cat.item(id).is_none() {
        out.push(format!("snow_event: {what}: không có món {id}"));
    }
}

fn drop_problems(cat: &Catalog, what: &str, d: &DropRule, out: &mut Vec<String>) {
    percent(out, &format!("{what}: tỉ lệ rơi"), d.percent);
    if d.per_day > DAILY_MAX {
        out.push(format!("snow_event: {what}: per_day tối đa {DAILY_MAX}"));
    }
    if d.items.len() > DROP_ITEMS_MAX {
        out.push(format!("snow_event: {what}: tối đa {DROP_ITEMS_MAX} món"));
    }
    for i in &d.items {
        item(cat, out, what, i.item);
        if i.min == 0 || i.min > i.max || i.max > QTY_MAX {
            out.push(format!(
                "snow_event: {what}: món {} cần 1 ≤ min ≤ max ≤ {QTY_MAX}",
                i.item
            ));
        }
        let at = format!("snow_event: {what}: món {}", i.item);
        check_unlocked(out, &at, i.unlocked, false);
    }
    let total: u64 = d.items.iter().map(|i| i.weight as u64).sum();
    if d.percent > 0.0 && d.per_day > 0 && total == 0 {
        out.push(format!("snow_event: {what}: chưa có món nào để rơi"));
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.snow_event;
    if *r == SnowRules::default() {
        return;
    }
    if (r.event_start, r.event_end) != (0, 0) {
        if r.event_start == 0 || r.event_end <= r.event_start {
            out.push(
                "snow_event: event_end phải sau event_start (cả hai 0 là không đặt đợt)".into(),
            );
        }
        if r.recipes.is_empty() {
            out.push("snow_event: đặt giờ thì cần ít nhất một loại hộp".into());
        }
    }
    if r.cleanup_days > CLEANUP_MAX {
        out.push(format!("snow_event: cleanup_days tối đa {CLEANUP_MAX}"));
    }
    text(out, "tên sự kiện", &r.name, LABEL_MAX);
    let n = &r.npc;
    text(out, "tên NPC", &n.name, LABEL_MAX);
    text(out, "lời của NPC", &n.text, TEXT_MAX);
    if n.id == 0 || cat.npcs.iter().any(|x| x.id == n.id) {
        out.push(format!(
            "snow_event: mã NPC {} bằng 0 hay trùng NPC có sẵn",
            n.id
        ));
    }
    if !n.menu.is_empty() || !n.shop.is_empty() {
        out.push("snow_event: npc không khai menu hay shop (nút nằm ở labels)".into());
    }
    if !cat.inside(n.map, n.x, n.y) {
        out.push(format!(
            "snow_event: chỗ đứng của NPC ({}, {}) ngoài bản đồ {}",
            n.x, n.y, n.map
        ));
    }
    if r.mob_gap > MOB_GAP_MAX {
        out.push(format!(
            "snow_event: khoảng trống quanh NPC tối đa {MOB_GAP_MAX} ô"
        ));
    }
    let l = &r.labels;
    for (what, s) in [
        ("nút Chế tạo", &l.craft),
        ("nút Quà mốc", &l.boxes),
        ("nút Đắp Người Tuyết", &l.build),
    ] {
        text(out, what, s, LABEL_MAX);
    }
    if !l.guide_text.trim().is_empty() {
        text(out, "nút Hướng dẫn", &l.guide, LABEL_MAX);
        text(out, "lời hướng dẫn", &l.guide_text, GUIDE_MAX);
    }
    item(cat, out, "Khối Tuyết", r.snow_item);
    drop_problems(cat, "rơi ở bản đồ thường", &r.map_drops, out);
    drop_problems(cat, "rơi ở Luyện Ngục", &r.ln_drops, out);
    let t = &r.token;
    if t.item != 0 {
        item(cat, out, "Hoa Tuyết", t.item);
    }
    for (what, v, max) in [
        ("số bông phát mỗi ngày", t.free, QTY_MAX),
        ("số bông mỗi nhiệm vụ ngày", t.per_quest, QTY_MAX),
        ("số nhiệm vụ ngày được thưởng", t.quests_per_day, QTY_MAX),
        ("số bông mua mỗi ngày", t.buy_per_day, DAILY_MAX),
    ] {
        if v > max {
            out.push(format!("snow_event: {what} tối đa {max}"));
        }
    }
    if Currency::from_u8(t.currency).is_none() {
        out.push(format!(
            "snow_event: tiền mua Hoa Tuyết phải là {}",
            Currency::CODES
        ));
    }
    if t.item != 0 && t.buy_per_day > 0 && (t.price == 0 || t.price > MONEY_MAX as u64) {
        out.push(format!("snow_event: giá Hoa Tuyết cần 1–{MONEY_MAX}"));
    }
    if r.recipes.len() > RECIPES_MAX {
        out.push(format!("snow_event: tối đa {RECIPES_MAX} loại hộp"));
    }
    let mut boxes = HashSet::new();
    for x in &r.recipes {
        let at = format!("hộp {}", x.item);
        item(cat, out, "hộp quà", x.item);
        if !boxes.insert(x.item) {
            out.push(format!("snow_event: {at} khai hai lần"));
        }
        if cat.opens.iter().any(|o| o.item == x.item) {
            out.push(format!(
                "snow_event: {at} đã có bảng quà ở Mở hộp: bỏ ở một trong hai chỗ"
            ));
        }
        open::def_problems(cat, &x.as_open(), out);
        percent(out, &format!("{at}: % Khối Tuyết"), x.snow_percent);
        if x.limit > DAILY_MAX {
            out.push(format!(
                "snow_event: {at}: số hộp chế cả đợt tối đa {DAILY_MAX} (0 là không giới hạn)"
            ));
        }
        if x.fee > MONEY_MAX as u64 || Currency::from_u8(x.currency).is_none() {
            out.push(format!(
                "snow_event: {at}: phí tối đa {MONEY_MAX}, tiền phải là {}",
                Currency::CODES
            ));
        }
        if x.materials.is_empty() || x.materials.len() > MATERIALS_MAX {
            out.push(format!(
                "snow_event: {at}: cần 1–{MATERIALS_MAX} nguyên liệu"
            ));
        }
        let mut seen = HashSet::new();
        for m in &x.materials {
            item(cat, out, &at, m.item);
            if m.qty == 0 || m.qty > QTY_MAX {
                out.push(format!(
                    "snow_event: {at}: nguyên liệu {} cần 1–{QTY_MAX} cái",
                    m.item
                ));
            }
            if m.item == x.item || !seen.insert(m.item) {
                out.push(format!(
                    "snow_event: {at}: nguyên liệu {} khai hai lần hay là chính hộp đó",
                    m.item
                ));
            }
        }
    }
    let boxes: Vec<u32> = r.recipes.iter().map(|x| x.item).collect();
    for (key, rows, seq, boxes) in [
        (
            "snow_event.box_milestones",
            &r.box_milestones,
            r.box_seq,
            &boxes[..],
        ),
        (
            "snow_event.build_milestones",
            &r.build_milestones,
            r.build_seq,
            &[][..],
        ),
    ] {
        if seq > ID_MAX || rows.iter().any(|m| m.id == 0 || m.id > ID_MAX) {
            out.push(format!("{key}: id cần 1–{ID_MAX}"));
        }
        rows_problems(cat, key, rows, boxes, MONEY_MAX, out);
        too_big(cat, key, rows, out);
    }
}

/// Lời hướng dẫn dài hơn lời thường của NPC (server tự xuống dòng, `npc_menu::wrap`).
const GUIDE_MAX: usize = 1_000;
