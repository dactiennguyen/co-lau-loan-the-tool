//! `[spend_event]` của `data/world.toml` (mục `spend_event` của trang quản trị): đợt, việc nào được tính, mốc và quà của Mốc
//! tiêu Kim. Luật: docs/rules/spend.md#cấu-hình

use serde::{Deserialize, Serialize};
use strum::IntoEnumIterator;

use crate::data::Catalog;
use crate::items::BAG_CAPACITY;
use crate::lucky::{by_need, next_event_id, rows_problems, EventState, Milestone};
use crate::wallet::Currency;

/// Số đợt đã đóng luôn giữ lại (`SpendRules::closed`); đợt cũ hơn chỉ bỏ khi không còn ai chờ quà (`SpendRules::spare_closed`).
const CLOSED_KEPT: usize = 5;
/// Tiền nhiều nhất của một món quà (game gốc có mốc 5.000.000 Xu khóa).
pub const MONEY_MAX: u32 = 100_000_000;
/// Id mốc lớn nhất: `character_welfare.spend_claimed` là INTEGER. Id 0 là "mọi mốc" trong gói SpendClaim (`super::ALL`).
const ID_MAX: u32 = i32::MAX as u32;

fn yes() -> bool {
    true
}

/// Việc tiêu Kim được tính vào mốc. Mua ở Chợ trời không bao giờ tính (hai nick mua qua bán lại chỉ mất phí chợ), lập sứ
/// quân cũng không.
#[derive(Debug, Clone, Copy, PartialEq, Eq, strum::EnumIter)]
pub enum Source {
    Shop,
    Smith,
    Open,
    Craft,
    Exchange,
    /// Cây Thông Noel: mua Hoa Tuyết, phí chế hộp khi phí là Kim.
    Snow,
}

impl Source {
    /// Theo nguồn của lịch sử đồ (`game_server::history::source`); nguồn khác thì không tính.
    pub fn of_code(code: &str) -> Option<Self> {
        Some(match code {
            "shop" => Self::Shop,
            "smith" => Self::Smith,
            "open" => Self::Open,
            "craft" => Self::Craft,
            "exchange" => Self::Exchange,
            "snow" => Self::Snow,
            _ => return None,
        })
    }
}

/// Một đợt đã đóng: mã và các mốc lúc đóng. Server trả quà đã đạt mà chưa nhận theo bản này (`crate::spend::settle`).
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct ClosedEvent {
    pub event_id: u64,
    pub milestones: Vec<Milestone>,
}

/// Không có đợt hay không có mốc thì tính năng tắt. `event_id`, `milestone_seq`, `closed` do server đặt mỗi lần lưu (`carry`).
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct SpendRules {
    /// Đợt, ms Unix, `[event_start, event_end)`; cả hai 0 là không đặt đợt.
    pub event_start: u64,
    pub event_end: u64,
    /// Mã của đợt (`event_key`), cùng luật với Lật hình (docs/rules/lucky.md#mã-đợt-và-mã-mốc).
    pub event_id: u64,
    /// Id mốc lớn nhất từng có, kể cả mốc đã xoá: mốc mới không mang lại id cũ.
    pub milestone_seq: u32,
    /// Các việc được tính.
    #[serde(default = "yes")]
    pub shop: bool,
    #[serde(default = "yes")]
    pub smith: bool,
    #[serde(default = "yes")]
    pub open: bool,
    #[serde(default = "yes")]
    pub craft: bool,
    /// Đổi Kim lấy Xu, Xu khóa ở Hương Lão.
    #[serde(default = "yes")]
    pub exchange: bool,
    /// Sự kiện Noel; bản đã lưu trước khi có ô này thì tính.
    #[serde(default = "yes")]
    pub snow: bool,
    /// `need` là số Kim đã tiêu trong đợt.
    pub milestones: Vec<Milestone>,
    /// Các đợt đã đóng gần đây, cũ trước.
    pub closed: Vec<ClosedEvent>,
}

impl Default for SpendRules {
    fn default() -> Self {
        SpendRules {
            event_start: 0,
            event_end: 0,
            event_id: 0,
            milestone_seq: 0,
            shop: true,
            smith: true,
            open: true,
            craft: true,
            exchange: true,
            snow: true,
            milestones: Vec::new(),
            closed: Vec::new(),
        }
    }
}

impl SpendRules {
    pub fn events_on(&self) -> bool {
        self.event_start > 0 && self.event_end > self.event_start && !self.milestones.is_empty()
    }

    pub fn event_state(&self, now: u64) -> EventState {
        if !self.events_on() {
            EventState::Off
        } else if now < self.event_start {
            EventState::Upcoming
        } else if now < self.event_end {
            EventState::Running
        } else {
            EventState::Ended
        }
    }

    /// Mã nhận diện đợt; người chơi lưu mã này (`Spend::event`).
    pub fn event_key(&self) -> u64 {
        if self.event_id > 0 {
            self.event_id
        } else {
            self.event_start
        }
    }

    pub fn top_milestone_id(&self) -> u32 {
        self.milestones
            .iter()
            .map(|m| m.id)
            .fold(self.milestone_seq, u32::max)
    }

    pub fn milestones_by_need(&self) -> Vec<&Milestone> {
        by_need(&self.milestones)
    }

    pub fn counts(&self, s: Source) -> bool {
        match s {
            Source::Shop => self.shop,
            Source::Smith => self.smith,
            Source::Open => self.open,
            Source::Craft => self.craft,
            Source::Exchange => self.exchange,
            Source::Snow => self.snow,
        }
    }

    /// Các đợt đã đóng cũ hơn `CLOSED_KEPT` đợt gần nhất: lúc lưu, đợt nào đã trả hết quà thì bỏ khỏi `closed`.
    pub fn spare_closed(&self) -> &[ClosedEvent] {
        &self.closed[..self.closed.len().saturating_sub(CLOSED_KEPT)]
    }

    /// Bảng mốc chốt của đợt đang đặt giờ, khi đợt đã hết mà quản trị còn sửa (`carry`).
    fn frozen(&self) -> Option<&ClosedEvent> {
        let key = self.event_key();
        self.closed
            .iter()
            .find(|c| self.event_start > 0 && c.event_id == key)
    }

    /// Các đợt đã hết lúc `now` mà quà chưa nhận phải trả qua thư: các đợt đã đóng, và đợt hiện tại khi đã qua giờ kết
    /// thúc (theo bảng mốc chốt nếu có).
    pub fn over(&self, now: u64) -> Vec<(u64, &[Milestone])> {
        let ended = self.event_state(now) == EventState::Ended && self.frozen().is_none();
        self.closed
            .iter()
            .map(|c| (c.event_id, c.milestones.as_slice()))
            .chain(ended.then(|| (self.event_key(), self.milestones.as_slice())))
            .collect()
    }

    /// Đợt để thống kê và các mốc của nó: đợt đang đặt giờ (bảng mốc chốt nếu có), không có thì đợt đóng gần nhất.
    pub fn latest(&self) -> Option<(u64, &[Milestone])> {
        if let Some(c) = self.frozen() {
            return Some((c.event_id, &c.milestones));
        }
        if self.events_on() {
            return Some((self.event_key(), &self.milestones));
        }
        self.closed.last().map(|c| (c.event_id, &c.milestones[..]))
    }
}

/// Lưu `spend_event` từ trang quản trị lúc `now`: đặt `event_id`, `milestone_seq`, `closed` của bản mới `next` theo bản đang
/// chạy `cur`, bất kể bản gửi lên ghi gì. Mã đợt như Lật hình (`lucky::carry`), khác một điểm: bỏ đợt (xoá giờ) là đóng đợt
/// luôn, các mốc lúc đó vào `closed` để server trả quà chưa nhận; đặt lại giờ sau đó là đợt mới.
/// Đợt đã hết mà còn giữ giờ thì cũng chốt các mốc vào `closed`: quản trị thay mốc cho đợt sau trước khi đổi giờ không làm
/// người đợt cũ nhận thêm hay mất quà. Kéo dài đợt đó thì bỏ bản chốt, các mốc lại sửa được như đợt đang chạy.
pub fn carry(cur: &SpendRules, next: &mut SpendRules, now: u64) {
    next.milestone_seq = cur.top_milestone_id().max(next.top_milestone_id());
    let running = (cur.event_start, cur.event_end, cur.event_key());
    next.event_id = next_event_id(running, next.event_start, now);
    next.closed = cur.closed.clone();
    let same = next.event_start > 0 && next.event_id == cur.event_key();
    if same && now < next.event_end {
        next.closed.retain(|c| c.event_id != next.event_id);
        return;
    }
    if cur.events_on() && !next.closed.iter().any(|c| c.event_id == cur.event_key()) {
        next.closed.push(ClosedEvent {
            event_id: cur.event_key(),
            milestones: cur.milestones.clone(),
        });
    }
}

/// Cảnh báo (không chặn) khi lưu lúc `now`, sau `carry`:
/// - bỏ đợt chưa hết: đợt đóng ngay, quà chưa nhận gửi qua thư;
/// - bỏ một mốc của đợt đang diễn ra: ai đã đạt mà chưa nhận sẽ mất quà mốc đó, thêm lại là mốc mới;
/// - sửa mốc của đợt đã hết: người đợt đó vẫn nhận theo bảng mốc cũ;
/// - quà có Kim: người chơi tiêu tiếp Kim đó để lên mốc sau;
/// - không việc nào được tính.
pub fn save_warnings(cur: &SpendRules, next: &SpendRules, now: u64) -> Vec<String> {
    let mut out = Vec::new();
    let running = cur.event_state(now) == EventState::Running;
    if running && next.event_start == 0 {
        out.push(
            "Bỏ đợt đang diễn ra là kết thúc sớm: quà đã đạt mà chưa nhận được gửi qua thư, đặt giờ lại sau đó là đợt mới (đếm lại từ 0)"
                .to_string(),
        );
    } else if cur.event_state(now) == EventState::Ended
        && next.event_start > 0
        && next.event_key() == cur.event_key()
        && next.event_end <= now
        && next.milestones != cur.milestones
    {
        out.push(
            "Đợt này đã hết: người chơi của đợt vẫn nhận quà theo bảng mốc cũ, mốc vừa sửa chỉ dùng khi đặt giờ đợt mới"
                .to_string(),
        );
    } else if running && now < next.event_end && next.event_key() == cur.event_key() {
        out.extend(
            cur.milestones_by_need()
                .into_iter()
                .filter(|m| !next.milestones.iter().any(|n| n.id == m.id))
                .map(|m| {
                    format!(
                        "Bỏ mốc {} Kim khi đợt đang diễn ra: ai đã đạt mà chưa bấm Nhận sẽ mất quà mốc này; thêm lại sau đó là mốc mới, ai đã nhận được nhận lần nữa",
                        m.need
                    )
                }),
        );
    }
    out.extend(
        next.milestones_by_need()
            .into_iter()
            .filter(|m| {
                m.items
                    .iter()
                    .any(|i| Currency::of_item(i.item) == Some(Currency::Kim))
            })
            .map(|m| {
                format!(
                    "Quà mốc {} Kim có Kim: người chơi tiêu tiếp số Kim đó để lên mốc sau",
                    m.need
                )
            }),
    );
    if next.events_on() && !Source::iter().any(|s| next.counts(s)) {
        out.push("Không việc nào được tính: không ai lên được mốc".to_string());
    }
    out
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.spend_event;
    let set = (r.event_start, r.event_end) != (0, 0);
    if set && (r.event_start == 0 || r.event_end <= r.event_start) {
        out.push("spend_event: event_end phải sau event_start (cả hai 0 là không đặt đợt)".into());
    }
    for m in r.milestones.iter().filter(|m| m.id == 0 || m.id > ID_MAX) {
        out.push(format!("spend_event: mốc {}: id cần 1–{ID_MAX}", m.id));
    }
    if r.milestone_seq > ID_MAX {
        out.push(format!("spend_event: milestone_seq tối đa {ID_MAX}"));
    }
    rows_problems(cat, "spend_event", &r.milestones, &[], MONEY_MAX, out);
    too_big(cat, "spend_event", &r.milestones, out);
}

/// Quà một mốc trao cả hoặc không gì: cần nhiều ô hơn cả túi thì không bao giờ nhận được. `key`: mục cấu hình của bảng mốc.
pub(crate) fn too_big(cat: &Catalog, key: &str, rows: &[Milestone], out: &mut Vec<String>) {
    for m in rows {
        let slots: u32 = m
            .items
            .iter()
            .filter(|i| Currency::of_item(i.item).is_none())
            .map(|i| i.qty.div_ceil(cat.stack(i.item).max(1) as u32))
            .fold(0, u32::saturating_add);
        if slots > BAG_CAPACITY as u32 {
            out.push(format!(
                "{key}: mốc {}: quà cần {slots} ô, túi chỉ có {BAG_CAPACITY} ô",
                m.id
            ));
        }
    }
}
