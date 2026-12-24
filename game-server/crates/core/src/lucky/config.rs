//! `[lucky_flip]` của `data/world.toml` (mục `lucky_flip` của trang quản trị): vé, số lượt của Lật x10, giới hạn ngày,
//! bảng quà, đợt sự kiện và thưởng mốc lượt lật. Luật: docs/rules/lucky.md#cấu-hình

use std::collections::{HashMap, HashSet};

use serde::{Deserialize, Serialize};

use crate::common::time::vn_day;
use crate::data::Catalog;
use crate::items::LOCK_SCALE;
use crate::wallet::Currency;

const PRIZES_MAX: usize = 100;
const QTY_MAX: u32 = 999;
const MONEY_MAX: u32 = 1_000_000;
const BATCH_MAX: u8 = 10;
/// Thưởng mốc: số mốc, số món mỗi mốc (vừa một thư, `mail::ITEMS_MAX`), số lượt lớn nhất của một mốc.
pub const MILESTONES_MAX: usize = 20;
pub const MILESTONE_ITEMS_MAX: usize = 10;
pub const NEED_MAX: u32 = 1_000_000;

fn one() -> u32 {
    1
}

fn yes() -> bool {
    true
}

/// Một quà của bảng: món (hay tiền 40, 42) với số lượng bốc đều trong `min..=max`, chọn theo `weight`.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct LuckyPrize {
    pub weight: u32,
    pub item: u32,
    #[serde(default = "one")]
    pub min: u32,
    #[serde(default = "one")]
    pub max: u32,
    /// Món vào túi đã khoá giao dịch (tiền thì bỏ qua).
    #[serde(default = "yes")]
    pub locked: bool,
    /// Tỉ lệ khoá phần vạn (`items::LOCK_SCALE`): có thì thay `locked`; lưng chừng thì mỗi lượt lật bốc riêng (cả ô khoá
    /// hay cả ô không). Tiền không được đặt.
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub lock_rate: Option<u16>,
}

impl LuckyPrize {
    /// Tỉ lệ khoá thật (phần vạn): `lock_rate` (cắt ở `LOCK_SCALE`), không đặt thì theo `locked`.
    pub fn lock(&self) -> u16 {
        match self.lock_rate {
            Some(l) => l.min(LOCK_SCALE),
            None if self.locked => LOCK_SCALE,
            None => 0,
        }
    }
}

/// Một món của thưởng mốc (tiền 40, 42 vào thư dưới dạng tiền, bỏ qua `locked`).
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct MilestoneItem {
    pub item: u32,
    #[serde(default = "one")]
    pub qty: u32,
    #[serde(default = "yes")]
    pub locked: bool,
}

/// Một mốc: lật đủ `need` lượt trong đợt thì Hệ Thống gửi thư mang mọi món của mốc. `id` cố định (admin sinh khi thêm):
/// người chơi lưu id mốc đã gửi, nên sửa `need` giữa đợt không gửi lại.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct Milestone {
    pub id: u32,
    pub need: u32,
    /// Chỉ bảng mốc hộp của Sự kiện Noel (`snow_event.box_milestones`): mốc đếm số hộp mã này đã mở (một hộp của
    /// `snow_event.recipes`); 0 là đếm mọi hộp. Các bảng mốc khác luôn 0.
    #[serde(default, skip_serializing_if = "is_zero")]
    pub item: u32,
    pub items: Vec<MilestoneItem>,
}

fn is_zero(v: &u32) -> bool {
    *v == 0
}

/// Trạng thái đợt sự kiện của thưởng mốc lúc `now` (byte trạng thái của gói LuckyMilestones).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum EventState {
    /// Không đặt đợt hay không có mốc.
    Off,
    Upcoming,
    Running,
    Ended,
}

impl EventState {
    pub fn id(self) -> u8 {
        match self {
            Self::Off => 0,
            Self::Upcoming => 1,
            Self::Running => 2,
            Self::Ended => 3,
        }
    }
}

/// Bảng quà trống thì trò lật hình tắt.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct LuckyRules {
    /// Vé mỗi lượt lật (game gốc đếm vật phẩm 39 Vé may mắn trong túi, `sqin.a(39)`).
    pub ticket: u32,
    /// Số lượt của nút Lật x10.
    pub batch: u8,
    /// Số lượt tối đa mỗi ngày (giờ Việt Nam), 0 là không giới hạn.
    pub daily_max: u32,
    pub prizes: Vec<LuckyPrize>,
    /// Đợt sự kiện của thưởng mốc, ms Unix, `[event_start, event_end)`; cả hai 0 là không đặt đợt (mốc tắt).
    pub event_start: u64,
    pub event_end: u64,
    /// Mã của đợt (`event_key`): server tự đặt mỗi lần lưu (`carry`), sửa tay vô ích. Sửa giờ của đợt chưa kết thúc giữ
    /// mã, nên số lượt và các mốc đã gửi của người chơi không mất; bỏ đợt vẫn giữ mã cuối để đợt sau lấy mã lớn hơn; 0 (bản
    /// cũ, `world.toml`) thì mã là `event_start`.
    pub event_id: u64,
    /// Id mốc lớn nhất từng có (kể cả mốc đã xoá): server giữ khi lưu (`carry`), admin cấp mốc mới bằng số lớn hơn, để
    /// mốc mới không mang id của mốc đã xoá (người đã nhận mốc cũ sẽ không bao giờ nhận mốc mới).
    pub milestone_seq: u32,
    /// Thưởng mốc lượt lật trong đợt; trống thì mốc tắt.
    pub milestones: Vec<Milestone>,
}

impl Default for LuckyRules {
    fn default() -> Self {
        LuckyRules {
            ticket: crate::lucky::TICKET,
            batch: BATCH_MAX,
            daily_max: 0,
            prizes: Vec::new(),
            event_start: 0,
            event_end: 0,
            event_id: 0,
            milestone_seq: 0,
            milestones: Vec::new(),
        }
    }
}

impl LuckyRules {
    pub fn enabled(&self) -> bool {
        !self.prizes.is_empty()
    }

    pub fn total_weight(&self) -> u64 {
        self.prizes.iter().map(|p| p.weight as u64).sum()
    }

    /// Thưởng mốc bật: có đợt hợp lệ và có mốc.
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

    /// Mã nhận diện đợt: người chơi lưu mã này (`Welfare::lucky_event`), khoá thư mốc cũng theo mã này. Khác mã nhân vật
    /// đang đếm là đợt mới: đếm lại từ 0, quên các mốc đã gửi.
    pub fn event_key(&self) -> u64 {
        if self.event_id > 0 {
            self.event_id
        } else {
            self.event_start
        }
    }

    /// Id mốc lớn nhất từng có: lớn hơn `milestone_seq` và mọi id đang có.
    pub fn top_milestone_id(&self) -> u32 {
        self.milestones
            .iter()
            .map(|m| m.id)
            .fold(self.milestone_seq, u32::max)
    }

    /// Các mốc theo `need` tăng dần.
    pub fn milestones_by_need(&self) -> Vec<&Milestone> {
        by_need(&self.milestones)
    }

    /// Số ngày lịch (giờ Việt Nam) đợt chạm tới, tính cả ngày đầu và ngày cuối; 0 khi không đặt đợt.
    pub fn event_days(&self) -> u64 {
        if self.event_start == 0 || self.event_end <= self.event_start {
            return 0;
        }
        (vn_day(self.event_end - 1) - vn_day(self.event_start) + 1).max(0) as u64
    }
}

/// Các mốc theo `need` tăng dần (cùng `need` thì theo `id`).
pub(crate) fn by_need(list: &[Milestone]) -> Vec<&Milestone> {
    let mut v: Vec<&Milestone> = list.iter().collect();
    v.sort_by_key(|m| (m.need, m.id));
    v
}

/// Lưu `lucky_flip` từ trang quản trị lúc `now`: đặt `event_id`, `milestone_seq` của bản mới `next` theo bản đang chạy
/// `cur` (docs/rules/lucky.md#mã-đợt-và-mã-mốc), bất kể bản gửi lên ghi gì.
/// - Đợt đang chạy chưa kết thúc, hay đợt mới bắt đầu trước giờ kết thúc của đợt đang chạy (sửa giờ, kéo dài đợt đã hết):
///   cùng đợt, giữ mã (`event_key` của `cur`, cả khi `cur` là bản cũ chưa có mã).
/// - Không đặt đợt: giữ mã cuối (`event_key` của `cur`), để đợt đặt sau đó lấy mã lớn hơn.
/// - Còn lại (đợt cũ đã kết thúc và đợt mới bắt đầu từ giờ kết thúc cũ trở đi, hay trước đó không có đợt): đợt mới, mã là
///   `event_start` của nó nhưng luôn lớn hơn mã cuối, nên không bao giờ trùng mã một đợt cũ (đợt cũ bị dời giờ sớm hơn
///   thì mã của nó lớn hơn giờ bắt đầu của nó).
/// - `milestone_seq`: lớn nhất của id mọi mốc từng có ở cả hai bản, không bao giờ giảm.
pub fn carry(cur: &LuckyRules, next: &mut LuckyRules, now: u64) {
    next.milestone_seq = cur.top_milestone_id().max(next.top_milestone_id());
    let running = (cur.event_start, cur.event_end, cur.event_key());
    next.event_id = next_event_id(running, next.event_start, now);
}

/// Mã đợt của bản lưu có giờ bắt đầu `start` lúc `now`, theo đợt đang chạy `(bắt đầu, kết thúc, mã)`: luật ở `carry`, dùng
/// chung với mốc tiêu Kim (`crate::spend::carry`).
pub(crate) fn next_event_id(cur: (u64, u64, u64), start: u64, now: u64) -> u64 {
    let (cur_start, cur_end, last) = cur;
    if start == 0 || (cur_start > 0 && (now < cur_end || start < cur_end)) {
        last
    } else {
        start.max(last.saturating_add(1))
    }
}

/// Cảnh báo (không chặn) khi lưu `lucky_flip` lúc `now`, sau `carry`:
/// - bỏ đợt chưa kết thúc: đợt đặt sau đó là đợt mới, người chơi đếm lại từ 0 và nhận lại quà mốc;
/// - cùng đợt mà có mốc mang lại id của mốc đã xoá (như khi đem lại một bản cũ): người đã nhận mốc đó sẽ không nhận lại.
pub fn save_warnings(cur: &LuckyRules, next: &LuckyRules, now: u64) -> Vec<String> {
    let mut out = Vec::new();
    if cur.events_on() && now < cur.event_end && next.event_start == 0 {
        out.push(
            "Bỏ đợt thưởng mốc chưa kết thúc: đặt giờ lại sau đó là đợt mới, người chơi đếm lại từ 0 và nhận lại quà mốc"
                .to_string(),
        );
    }
    if next.event_start == 0 || cur.event_start == 0 || next.event_key() != cur.event_key() {
        return out;
    }
    let top = cur.top_milestone_id();
    out.extend(
        next.milestones_by_need()
            .into_iter()
            .filter(|m| m.id <= top && !cur.milestones.iter().any(|c| c.id == m.id))
            .map(|m| {
                format!(
                    "Mốc {} lượt mang lại id {} của một mốc đã xoá trong đợt này: ai đã nhận mốc cũ sẽ không nhận mốc này",
                    m.need, m.id
                )
            }),
    );
    out
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.lucky_flip;
    if r.enabled() && cat.item(r.ticket).is_none() {
        out.push(format!("lucky_flip: vé {} không có", r.ticket));
    }
    if r.batch == 0 || r.batch > BATCH_MAX {
        out.push(format!("lucky_flip: batch cần 1–{BATCH_MAX}"));
    }
    if r.prizes.len() > PRIZES_MAX {
        out.push(format!("lucky_flip: tối đa {PRIZES_MAX} quà"));
    }
    if r.enabled() && r.total_weight() == 0 {
        out.push("lucky_flip: tổng weight phải > 0".into());
    }
    let mut seen = HashSet::new();
    for p in &r.prizes {
        let at = format!("lucky_flip: quà {}", p.item);
        let money = Currency::of_item(p.item).is_some();
        if p.lock_rate.is_some_and(|l| l > LOCK_SCALE) {
            out.push(format!("{at} lock_rate 0–{LOCK_SCALE}"));
        }
        if money && p.lock_rate.is_some() {
            out.push(format!("{at} là tiền (vào ví), bỏ lock_rate"));
        }
        let most = if money {
            MONEY_MAX
        } else if cat.item(p.item).is_some() {
            QTY_MAX
        } else {
            out.push(format!("{at} không có"));
            continue;
        };
        if p.min == 0 || p.min > p.max || p.max > most {
            out.push(format!("{at} cần 1 ≤ min ≤ max ≤ {most}"));
        }
        if !seen.insert((p.item, p.min, p.max, p.lock())) {
            out.push(format!("{at} khai hai lần"));
        }
    }
    milestone_problems(cat, out);
}

/// Đợt và thưởng mốc: kiểm cả khi trò lật tắt (bảng quà trống), để bản sửa sai không chờ tới lúc bật mới lộ.
fn milestone_problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.lucky_flip;
    let set = (r.event_start, r.event_end) != (0, 0);
    if set && (r.event_start == 0 || r.event_end <= r.event_start) {
        out.push("lucky_flip: event_end phải sau event_start (cả hai 0 là không đặt đợt)".into());
    }
    rows_problems(cat, "lucky_flip", &r.milestones, &[], MONEY_MAX, out);
}

/// Kiểm danh sách mốc của mục cấu hình `key` (thưởng mốc Lật hình, mốc tiêu Kim): id và `need` không trùng, món có thật, số
/// lượng trong khoảng (tiền tới `money_max`), không khai hai lần.
pub(crate) fn rows_problems(
    cat: &Catalog,
    key: &str,
    milestones: &[Milestone],
    boxes: &[u32],
    money_max: u32,
    out: &mut Vec<String>,
) {
    rows_problems_upto(cat, key, milestones, boxes, money_max, NEED_MAX, out);
}

/// Như `rows_problems`, `need` của mốc tới `need_max` (mốc nạp đếm tiền đồng, `crate::topup`).
pub(crate) fn rows_problems_upto(
    cat: &Catalog,
    key: &str,
    milestones: &[Milestone],
    boxes: &[u32],
    money_max: u32,
    need_max: u32,
    out: &mut Vec<String>,
) {
    // Mỗi bảng (một hộp, hay item 0) tối đa MILESTONES_MAX mốc, như trang admin đếm theo từng bảng.
    let mut per_table: HashMap<u32, usize> = HashMap::new();
    for m in milestones {
        *per_table.entry(m.item).or_default() += 1;
    }
    let mut over: Vec<u32> = per_table
        .into_iter()
        .filter(|&(_, n)| n > MILESTONES_MAX)
        .map(|(item, _)| item)
        .collect();
    over.sort_unstable();
    for item in over {
        if item == 0 {
            out.push(format!("{key}: tối đa {MILESTONES_MAX} mốc"));
        } else {
            out.push(format!("{key}: hộp {item} tối đa {MILESTONES_MAX} mốc"));
        }
    }
    let mut ids = HashSet::new();
    let mut needs = HashSet::new();
    for m in milestones {
        let at = format!("{key}: mốc {}", m.id);
        if !ids.insert(m.id) {
            out.push(format!("{at}: id trùng"));
        }
        if m.item != 0 && !boxes.contains(&m.item) {
            out.push(format!(
                "{at}: item {} không phải hộp nào của bảng này",
                m.item
            ));
        }
        if m.need == 0 || m.need > need_max {
            out.push(format!("{at}: need cần 1–{need_max}"));
        } else if !needs.insert((m.item, m.need)) {
            out.push(format!("{at}: need {} trùng mốc khác", m.need));
        }
        if m.items.is_empty() || m.items.len() > MILESTONE_ITEMS_MAX {
            out.push(format!("{at}: cần 1–{MILESTONE_ITEMS_MAX} món"));
        }
        let mut seen = HashSet::new();
        for it in &m.items {
            let money = Currency::of_item(it.item).is_some();
            let most = if money {
                money_max
            } else if cat.item(it.item).is_some() {
                QTY_MAX
            } else {
                out.push(format!("{at}: món {} không có", it.item));
                continue;
            };
            if it.qty == 0 || it.qty > most {
                out.push(format!("{at}: món {} cần 1 ≤ qty ≤ {most}", it.item));
            }
            // Tiền bỏ qua khoá: cùng mã là trùng.
            if !seen.insert((it.item, money || it.locked)) {
                out.push(format!("{at}: món {} khai hai lần", it.item));
            }
        }
    }
}

/// Cảnh báo (không chặn) khi lưu `lucky_flip`: có giới hạn ngày mà một mốc cần nhiều lượt hơn số lượt lật được trong
/// cả đợt (số ngày của đợt × `daily_max`).
pub fn warnings(r: &LuckyRules) -> Vec<String> {
    if r.daily_max == 0 || !r.events_on() {
        return Vec::new();
    }
    let days = r.event_days();
    let most = days.saturating_mul(r.daily_max as u64);
    r.milestones_by_need()
        .into_iter()
        .filter(|m| m.need as u64 > most)
        .map(|m| {
            format!(
                "lucky_flip: mốc {} ({} lượt) không đạt được: đợt {days} ngày × tối đa {} lượt mỗi ngày = {most} lượt",
                m.id, m.need, r.daily_max
            )
        })
        .collect()
}
