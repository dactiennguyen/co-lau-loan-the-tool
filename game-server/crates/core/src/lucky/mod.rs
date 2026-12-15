//! Lật hình may mắn (nút Sự kiện): chọn 1 trong 9 ô, mỗi lượt tốn một Vé may mắn, quà của ô vào túi; Lật x10 lật liền
//! `batch` lượt trên cùng ô. Luật: docs/rules/lucky.md
//! Hàm chỉ đổi `Player` (túi, ví, `Player::welfare` cho số lượt trong ngày và trong đợt, `Player::outbox` cho thư
//! thưởng mốc); server chạy trong `Store::update_player` nên trừ vé, nhận quà, đếm lượt và gửi thư mốc nằm trong một
//! transaction (khoá dòng nhân vật).

mod config;
mod messages;

pub use config::*;
pub use messages::{LuckyError, LuckyNotice, LuckyRow, LuckyText};

use crate::action::{GameError, List, Name, Notice, Outcome, Translate};
use crate::data::Catalog;
use crate::history::{Action, ActionItem, ActionKind};
use crate::items::{self, Grant, LOCK_SCALE};
use crate::mail::{MailItem, MailText, NewMail, Queued};
use crate::model::{Player, Welfare};
use crate::rng::Rng;
use crate::wallet::{self, amount_text, Currency};
use crate::welfare::day_of;

/// Vé may mắn: game gốc đếm số lượt còn lại là số vật phẩm 39 trong túi (`com.mh.sqin.a(39)`).
pub const TICKET: u32 = 39;
/// Lưới 3 × 3 (`com.g.e.sqcp.e = 9`).
pub const CELLS: u8 = 9;
/// Chế độ trong gói LuckyFlip, như byte đầu của `c2s/1189`: 0 nút Chọn, 1 nút Lật x10.
pub const SINGLE: u8 = 0;
pub const BATCH: u8 = 1;

/// Một ô của lưới hay một món nhận được; tiền thì `item` là 40–42.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Card {
    pub item: u32,
    pub qty: u32,
    pub locked: bool,
}

/// Kết quả một lần bấm: lưới của lượt cuối, các món đã nhận (mỗi lượt một), chữ hiện trong cửa sổ.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Flipped {
    pub mode: u8,
    pub cell: u8,
    pub board: Vec<Card>,
    pub rewards: Vec<Card>,
    /// `LuckyNotice::Received`; server dịch khi ghi gói.
    pub text: Notice,
    /// `LuckyNotice::Milestone` của các mốc vừa gửi thư (need tăng dần): server thêm mỗi lời một dòng sau `text`.
    pub milestones: Vec<Notice>,
}

impl Flipped {
    /// Dòng Lịch sử đập, mở của cả lần bấm: tốn một vé mỗi lượt đã lật, nhận quà của các lượt (gộp theo món và khoá: món
    /// không khoá một dòng riêng, để hoàn đồ trả đúng món; tiền ghi như khoá, mặc định của lịch sử).
    pub fn action(&self, cat: &Catalog) -> Action {
        let ticket = cat.lucky_flip.ticket;
        let mut received: Vec<ActionItem> = Vec::new();
        for c in &self.rewards {
            let locked = c.locked || Currency::of_item(c.item).is_some();
            match received
                .iter_mut()
                .find(|r| r.item == c.item && r.locked == locked)
            {
                Some(r) => r.qty = r.qty.saturating_add(c.qty),
                None => received.push(ActionItem {
                    locked,
                    ..ActionItem::plain(c.item, c.qty)
                }),
            }
        }
        Action {
            materials: vec![ActionItem::plain(ticket, self.rewards.len() as u32)],
            received,
            ..Action::new(ActionKind::Lucky, ticket)
        }
    }
}

fn short(cat: &Catalog, need: u32) -> LuckyError {
    let ticket = cat.item_name(cat.lucky_flip.ticket);
    if need <= 1 {
        LuckyError::NoTicket { ticket }
    } else {
        LuckyError::NeedTickets { need, ticket }
    }
}

/// Số lượt đã lật hôm nay (giờ Việt Nam).
pub fn flips_today(w: &Welfare, now: u64) -> u32 {
    if w.lucky_day == Some(day_of(now)) {
        w.lucky_flips
    } else {
        0
    }
}

fn count_flips(w: &mut Welfare, now: u64, n: u32) {
    let used = flips_today(w, now);
    w.lucky_day = Some(day_of(now));
    w.lucky_flips = used.saturating_add(n);
}

/// Một quà theo `weight` rồi số lượng đều trong `min..=max`.
pub fn pick(r: &LuckyRules, rng: &mut Rng) -> Card {
    let mut left = rng.next_u64() % r.total_weight().max(1);
    let p = r
        .prizes
        .iter()
        .find(|p| {
            let hit = left < p.weight as u64;
            left = left.saturating_sub(p.weight as u64);
            hit
        })
        .unwrap_or(&r.prizes[0]);
    let span = (p.max - p.min) as u64 + 1;
    let qty = p.min + (rng.next_u64() % span) as u32;
    // Khoá lưng chừng: bốc một lần cho cả ô, nên ô hiện đúng khoá của món nhận. Khoá hẳn hay không khoá thì không bốc,
    // để chuỗi số ngẫu nhiên của bảng cũ không đổi.
    let lock = p.lock();
    let locked = match lock {
        0 => false,
        LOCK_SCALE.. => true,
        _ => items::locked_count(lock, 1, rng.next_u64()) == 1,
    };
    Card {
        item: p.item,
        qty,
        locked,
    }
}

/// Chia 9 ô: mỗi ô bốc độc lập theo bảng (có thể trùng).
pub fn deal(r: &LuckyRules, rng: &mut Rng) -> Vec<Card> {
    (0..CELLS).map(|_| pick(r, rng)).collect()
}

fn card_name(cat: &Catalog, item: u32) -> Name {
    Currency::of_item(item).map_or_else(|| Name::Text(cat.item_name(item)), Name::Money)
}

/// "Đá cấp 5 x2, Xu khóa x1.500" (phần sau "Bạn nhận được: "): cùng tên thì gộp, cộng số lượng, theo thứ tự nhận
/// (`com.mh.s.sqs.a(String[], int[])`, số qua `com.mh.v.sqb.e`: dấu chấm ngăn nghìn). Không nhận gì thì rỗng.
pub fn received_list(cat: &Catalog, rewards: &[Card]) -> List<LuckyRow> {
    let mut rows: Vec<(Name, u64)> = Vec::new();
    for c in rewards {
        let name = card_name(cat, c.item);
        match rows.iter_mut().find(|(n, _)| *n == name) {
            Some(row) => row.1 += c.qty as u64,
            None => rows.push((name, c.qty as u64)),
        }
    }
    rows.into_iter()
        .map(|(name, q)| LuckyRow {
            name,
            qty: amount_text(q),
        })
        .collect::<Vec<_>>()
        .into()
}

/// Trừ một vé và nhận `c`; không nhận được (túi đầy, ví đầy) thì không đổi gì.
fn take_one(cat: &Catalog, p: &mut Player, c: &Card) -> Result<(), GameError> {
    let mut bag = p.bag.clone();
    if !items::remove(&mut bag, cat.lucky_flip.ticket, 1) {
        return Err(short(cat, 1).into());
    }
    if let Some(money) = Currency::of_item(c.item) {
        if !wallet::fits(&p.character, money, c.qty as u64) {
            return Err(wallet::over_cap(money).into());
        }
        wallet::gain(&mut p.character, money, c.qty as u64);
    } else {
        let qty = c.qty.min(u16::MAX as u32) as u16;
        let g = if c.locked {
            Grant::locked(c.item, qty)
        } else {
            Grant::new(c.item, qty)
        };
        if !items::add_grants(cat, &mut bag, items::capacity(&p.character), &[g]) {
            return Err(crate::action::CommonError::FullBag.into());
        }
    }
    p.bag = bag;
    Ok(())
}

/// Số lượt đã lật trong đợt hiện tại của `r` và id các mốc đã gửi: nhân vật đang đếm đợt khác (`lucky_event` khác
/// `LuckyRules::event_key`) thì 0 lượt, chưa gửi mốc nào.
pub fn event_progress<'a>(r: &LuckyRules, w: &'a Welfare) -> (u32, &'a [u32]) {
    if r.event_start > 0 && w.lucky_event == r.event_key() {
        (w.lucky_event_flips, &w.lucky_sent)
    } else {
        (0, &[])
    }
}

/// Khoá chống trùng của thư mốc `id` trong đợt mã `event` (`LuckyRules::event_key`): thêm một lớp sau `lucky_sent`.
pub fn mail_key(event: u64, id: u32) -> String {
    format!("lucky:{event}:{id}")
}

/// Thư Hệ Thống của mốc `m` trong đợt mã `event`: tiền 40–42 vào tiền của thư (bỏ qua khoá), món theo `locked`.
pub fn milestone_mail(cat: &Catalog, event: u64, m: &Milestone, text: Translate) -> NewMail {
    let mut mail = NewMail::system(
        text(&MailText::Sender),
        text(&LuckyText::MilestoneTitle { need: m.need }),
        text(&LuckyText::MilestoneBody { need: m.need }),
    )
    .with_key(mail_key(event, m.id));
    attach(cat, &mut mail, &m.items);
    mail.clamped()
}

/// Đính quà của một mốc vào thư: tiền 40–42 vào tiền của thư (bỏ qua khoá), món theo `locked`.
pub(crate) fn attach(cat: &Catalog, mail: &mut NewMail, items: &[MilestoneItem]) {
    for it in items {
        let qty = it.qty as u64;
        match Currency::of_item(it.item) {
            Some(Currency::Xu) => mail.xu = mail.xu.saturating_add(qty),
            Some(Currency::XuKhoa) => mail.xu_khoa = mail.xu_khoa.saturating_add(qty),
            Some(Currency::Luong) => mail.luong = mail.luong.saturating_add(qty),
            None => {
                let qty = it.qty.min(u16::MAX as u32) as u16;
                let g = if it.locked {
                    Grant::locked(it.item, qty)
                } else {
                    Grant::new(it.item, qty)
                };
                mail.items.push(MailItem::grant(cat, g));
            }
        }
    }
}

/// Cộng `n` lượt lật thành công lúc `now` vào đợt đang diễn ra (ngoài `[event_start, event_end)` không đếm) rồi gửi
/// các mốc đã đủ lượt (`award`). Trả `LuckyNotice::Milestone` của các mốc vừa gửi, need tăng dần.
fn count_event(cat: &Catalog, p: &mut Player, now: u64, n: u32, text: Translate) -> Vec<Notice> {
    if n == 0 {
        return Vec::new();
    }
    award(cat, p, now, n, text)
}

/// Có mốc đã đủ lượt mà chưa gửi lúc `now` (đợt đang diễn ra): chỉ đọc, server hỏi trước khi mở transaction cho
/// `settle_event`.
pub fn settle_due(r: &LuckyRules, w: &Welfare, now: u64) -> bool {
    if r.event_state(now) != EventState::Running {
        return false;
    }
    let (flips, sent) = event_progress(r, w);
    r.milestones
        .iter()
        .any(|m| m.need <= flips && !sent.contains(&m.id))
}

/// Gửi ngay các mốc đã đủ lượt mà chưa gửi, không cộng lượt: quản trị hạ `need` hay thêm mốc mà người chơi đã vượt
/// giữa đợt. Server gọi lúc vào game và khi mở cửa sổ (LuckyMilestones), sau `settle_due`. Không có mốc nào đến hạn
/// thì không đổi gì. Trả `LuckyNotice::Milestone` của các mốc vừa gửi, need tăng dần.
pub fn settle_event(cat: &Catalog, p: &mut Player, now: u64, text: Translate) -> Vec<Notice> {
    if !settle_due(&cat.lucky_flip, &p.welfare, now) {
        return Vec::new();
    }
    award(cat, p, now, 0, text)
}

/// Phần chung của `count_event` và `settle_event`: đợt đang diễn ra thì cộng `n` lượt (đợt mới thì đếm lại từ 0 và quên
/// các mốc đã gửi); mọi mốc đã đủ lượt mà chưa gửi được gửi thư (vào `p.outbox`, cùng transaction) và đánh dấu đã gửi.
fn award(cat: &Catalog, p: &mut Player, now: u64, n: u32, text: Translate) -> Vec<Notice> {
    let r = &cat.lucky_flip;
    if r.event_state(now) != EventState::Running {
        return Vec::new();
    }
    let w = &mut p.welfare;
    if w.lucky_event != r.event_key() {
        w.lucky_event = r.event_key();
        w.lucky_event_flips = 0;
        w.lucky_sent.clear();
    }
    w.lucky_event_flips = w.lucky_event_flips.saturating_add(n);
    let mut reached = Vec::new();
    for m in r.milestones_by_need() {
        if m.need > w.lucky_event_flips || w.lucky_sent.contains(&m.id) {
            continue;
        }
        w.lucky_sent.push(m.id);
        p.outbox.push(Queued {
            at: now,
            mail: milestone_mail(cat, r.event_key(), m, text),
        });
        reached.push(LuckyNotice::Milestone { need: m.need }.into());
    }
    reached
}

/// Một mốc trong gói LuckyMilestones.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct MilestoneRow<'a> {
    pub milestone: &'a Milestone,
    pub sent: bool,
}

/// Thưởng mốc nhìn từ một nhân vật lúc `now` (gói LuckyMilestones). Tắt thì giờ, số lượt là 0 và không có mốc.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct EventView<'a> {
    pub state: EventState,
    pub start: u64,
    pub end: u64,
    pub flips: u32,
    /// Theo `need` tăng dần.
    pub rows: Vec<MilestoneRow<'a>>,
}

pub fn event_view<'a>(r: &'a LuckyRules, w: &Welfare, now: u64) -> EventView<'a> {
    let state = r.event_state(now);
    if state == EventState::Off {
        return EventView {
            state,
            start: 0,
            end: 0,
            flips: 0,
            rows: Vec::new(),
        };
    }
    let (flips, sent) = event_progress(r, w);
    EventView {
        state,
        start: r.event_start,
        end: r.event_end,
        flips,
        rows: r
            .milestones_by_need()
            .into_iter()
            .map(|m| MilestoneRow {
                milestone: m,
                sent: sent.contains(&m.id),
            })
            .collect(),
    }
}

/// Lật `mode` (SINGLE một lượt, BATCH `batch` lượt) ở ô `cell`. Cần đủ vé cho mọi lượt trước khi lật; Lật x10 dừng ở
/// lượt đầu không nhận được quà (túi hay ví đầy), giữ các lượt trước. Lượt đầu đã không nhận được thì từ chối, không
/// mất vé. Lượt đã lật thật trong đợt sự kiện được đếm cho thưởng mốc (`count_event`); `text` dịch chữ của thư mốc.
#[allow(clippy::too_many_arguments)]
pub fn flip(
    cat: &Catalog,
    p: &mut Player,
    mode: u8,
    cell: u8,
    now: u64,
    rng: &mut Rng,
    text: Translate,
    out: &mut Outcome,
) -> Result<Flipped, GameError> {
    let r = &cat.lucky_flip;
    if !r.enabled() {
        return Err(LuckyError::Closed.into());
    }
    let want = match mode {
        SINGLE => 1,
        BATCH => r.batch.max(1) as u32,
        _ => return Err(LuckyError::BadMode.into()),
    };
    if cell >= CELLS {
        return Err(LuckyError::Pick.into());
    }
    if items::count(&p.bag, r.ticket) < want {
        return Err(short(cat, want).into());
    }
    if r.daily_max > 0 && flips_today(&p.welfare, now).saturating_add(want) > r.daily_max {
        return Err(LuckyError::DailyFull { max: r.daily_max }.into());
    }
    let mut board = Vec::new();
    let mut rewards = Vec::new();
    for i in 0..want {
        let cards = deal(r, rng);
        let prize = cards[cell as usize];
        if let Err(e) = take_one(cat, p, &prize) {
            if i == 0 {
                return Err(e);
            }
            out.notices.push(LuckyNotice::Stopped {
                reason: Box::new(e),
                after: i,
            });
            break;
        }
        rewards.push(prize);
        board = cards;
    }
    count_flips(&mut p.welfare, now, rewards.len() as u32);
    let milestones = count_event(cat, p, now, rewards.len() as u32, text);
    out.bag_changed = true;
    out.character_changed = true;
    Ok(Flipped {
        mode,
        cell,
        board,
        text: LuckyNotice::Received {
            list: received_list(cat, &rewards),
        }
        .into(),
        rewards,
        milestones,
    })
}

#[cfg(test)]
mod tests;
#[cfg(test)]
mod tests_milestones;
