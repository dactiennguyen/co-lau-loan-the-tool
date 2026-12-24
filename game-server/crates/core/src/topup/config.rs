//! `[topup_event]` của `data/world.toml` (mục `topup_event` của trang quản trị): đợt, mốc và quà của Mốc nạp. Luật:
//! docs/rules/topup.md#cấu-hình

use serde::{Deserialize, Serialize};

use crate::data::Catalog;
use crate::lucky::{by_need, next_event_id, rows_problems_upto, EventState, Milestone};
use crate::spend::{too_big, MONEY_MAX};

/// Số đợt đã đóng luôn giữ lại (`TopupRules::closed`); đợt cũ hơn chỉ bỏ khi không còn ai chờ quà (`TopupRules::spare_closed`).
const CLOSED_KEPT: usize = 5;
/// Id mốc lớn nhất: `character_welfare.topup_ids` là INTEGER. Id 0 là "mọi mốc" trong gói TopupClaim (`super::ALL`).
const ID_MAX: u32 = i32::MAX as u32;
/// Số tiền (đồng) lớn nhất của một mốc.
pub const NEED_MAX: u32 = 1_000_000_000;

/// Một đợt đã đóng: mã, khoảng giờ đã đếm tiền nạp `[start, end)` và các mốc lúc đóng. Server trả quà đã đạt mà chưa nhận
/// theo bản này (`crate::topup::settle`).
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct ClosedEvent {
    pub event_id: u64,
    pub start: u64,
    pub end: u64,
    pub milestones: Vec<Milestone>,
}

/// Một đợt đã hết mà quà chưa nhận phải trả qua thư (`TopupRules::over`).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Over<'a> {
    pub event: u64,
    /// Khoảng giờ đếm tiền nạp, `[start, end)`.
    pub start: u64,
    pub end: u64,
    pub milestones: &'a [Milestone],
}

/// Không có đợt hay không có mốc thì tính năng tắt. `event_id`, `milestone_seq`, `closed` do server đặt mỗi lần lưu (`carry`).
#[derive(Debug, Clone, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct TopupRules {
    /// Đợt, ms Unix, `[event_start, event_end)`; cả hai 0 là không đặt đợt.
    pub event_start: u64,
    pub event_end: u64,
    /// Mã của đợt (`event_key`), cùng luật với Lật hình (docs/rules/lucky.md#mã-đợt-và-mã-mốc).
    pub event_id: u64,
    /// Id mốc lớn nhất từng có, kể cả mốc đã xoá: mốc mới không mang lại id cũ.
    pub milestone_seq: u32,
    /// `need` là số tiền (đồng) đã nạp trong đợt.
    pub milestones: Vec<Milestone>,
    /// Các đợt đã đóng gần đây, cũ trước.
    pub closed: Vec<ClosedEvent>,
}

impl TopupRules {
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

    /// Mã nhận diện đợt; người chơi lưu mã này (`Topup::event`).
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

    /// Khoảng giờ đếm tiền nạp của đợt đang đặt giờ: từ giờ bắt đầu, nhưng không sớm hơn giờ kết thúc của đợt đã đóng gần
    /// nhất, để một giao dịch không được tính ở hai đợt (đóng sớm rồi đặt đợt mới bắt đầu lùi về trước).
    pub fn window(&self) -> (u64, u64) {
        let key = self.event_key();
        let after = self
            .closed
            .iter()
            .filter(|c| c.event_id != key)
            .map(|c| c.end)
            .max()
            .unwrap_or(0);
        (self.event_start.max(after), self.event_end)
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

    /// Các đợt đã hết lúc `now` mà quà chưa nhận phải trả qua thư, mã tăng dần: các đợt đã đóng, và đợt hiện tại khi đã qua
    /// giờ kết thúc (theo bảng mốc chốt nếu có).
    pub fn over(&self, now: u64) -> Vec<Over<'_>> {
        let ended = self.event_state(now) == EventState::Ended && self.frozen().is_none();
        let (start, end) = self.window();
        let mut out: Vec<Over<'_>> = self
            .closed
            .iter()
            .map(|c| Over {
                event: c.event_id,
                start: c.start,
                end: c.end,
                milestones: &c.milestones,
            })
            .chain(ended.then(|| Over {
                event: self.event_key(),
                start,
                end,
                milestones: &self.milestones,
            }))
            .collect();
        out.sort_by_key(|o| o.event);
        out
    }
}

/// Lưu `topup_event` từ trang quản trị lúc `now`: đặt `event_id`, `milestone_seq`, `closed` của bản mới `next` theo bản đang
/// chạy `cur`, bất kể bản gửi lên ghi gì. Như `spend::carry`: bỏ đợt (xoá giờ) là đóng đợt luôn; đợt đã hết mà còn giữ giờ
/// thì chốt các mốc; kéo dài đợt đó thì bỏ bản chốt. Đợt đóng ghi khoảng giờ đã đếm, kết thúc không muộn hơn `now`.
pub fn carry(cur: &TopupRules, next: &mut TopupRules, now: u64) {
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
        let (start, end) = cur.window();
        next.closed.push(ClosedEvent {
            event_id: cur.event_key(),
            start,
            end: end.min(now).max(start),
            milestones: cur.milestones.clone(),
        });
    }
}

/// Cảnh báo (không chặn) khi lưu lúc `now`, sau `carry`:
/// - bỏ đợt chưa hết: đợt đóng ngay, quà chưa nhận gửi qua thư;
/// - sửa mốc của đợt đã hết: người đợt đó vẫn nhận theo bảng mốc cũ;
/// - bỏ một mốc của đợt đang diễn ra: ai đã đạt mà chưa nhận sẽ mất quà mốc đó, thêm lại là mốc mới;
/// - đợt mới bắt đầu trước khi đợt trước kết thúc: phần giờ chồng lên chỉ tính cho đợt trước.
pub fn save_warnings(cur: &TopupRules, next: &TopupRules, now: u64) -> Vec<String> {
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
                        "Bỏ mốc {} đ khi đợt đang diễn ra: ai đã đạt mà chưa bấm Nhận sẽ mất quà mốc này; thêm lại sau đó là mốc mới, ai đã nhận được nhận lần nữa",
                        m.need
                    )
                }),
        );
    }
    let (start, _) = next.window();
    if next.events_on() && start > next.event_start {
        out.push(
            "Đợt bắt đầu trước khi đợt trước kết thúc: tiền nạp trước giờ kết thúc của đợt trước chỉ tính cho đợt trước"
                .to_string(),
        );
    }
    out
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.topup_event;
    let set = (r.event_start, r.event_end) != (0, 0);
    if set && (r.event_start == 0 || r.event_end <= r.event_start) {
        out.push("topup_event: event_end phải sau event_start (cả hai 0 là không đặt đợt)".into());
    }
    for m in r.milestones.iter().filter(|m| m.id == 0 || m.id > ID_MAX) {
        out.push(format!("topup_event: mốc {}: id cần 1–{ID_MAX}", m.id));
    }
    if r.milestone_seq > ID_MAX {
        out.push(format!("topup_event: milestone_seq tối đa {ID_MAX}"));
    }
    rows_problems_upto(
        cat,
        "topup_event",
        &r.milestones,
        &[],
        MONEY_MAX,
        NEED_MAX,
        out,
    );
    too_big(cat, "topup_event", &r.milestones, out);
}
