//! Lật hình may mắn (nút Sự kiện): chọn 1 trong 9 ô, mỗi lượt tốn một Vé may mắn, quà của ô vào túi; Lật x10 lật liền
//! `batch` lượt trên cùng ô. Luật: docs/rules/lucky.md
//! Hàm chỉ đổi `Player` (túi, ví, `Player::welfare` cho số lượt trong ngày); server chạy trong `Store::update_player`
//! nên trừ vé, nhận quà và đếm lượt nằm trong một transaction (khoá dòng nhân vật).

mod config;
mod messages;

pub use config::*;
pub use messages::{LuckyError, LuckyNotice, LuckyRow};

use crate::action::{GameError, List, Name, Notice, Outcome};
use crate::data::Catalog;
use crate::history::{Action, ActionItem, ActionKind};
use crate::items::{self, Grant};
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
}

impl Flipped {
    /// Dòng Lịch sử đập, mở của cả lần bấm: tốn một vé mỗi lượt đã lật, nhận quà của các lượt (gộp theo món).
    pub fn action(&self, cat: &Catalog) -> Action {
        let ticket = cat.lucky_flip.ticket;
        let mut received: Vec<ActionItem> = Vec::new();
        for c in &self.rewards {
            match received.iter_mut().find(|r| r.item == c.item) {
                Some(r) => r.qty = r.qty.saturating_add(c.qty),
                None => received.push(ActionItem::plain(c.item, c.qty)),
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
    Card {
        item: p.item,
        qty: p.min + (rng.next_u64() % span) as u32,
        locked: p.locked,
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

/// Lật `mode` (SINGLE một lượt, BATCH `batch` lượt) ở ô `cell`. Cần đủ vé cho mọi lượt trước khi lật; Lật x10 dừng ở
/// lượt đầu không nhận được quà (túi hay ví đầy), giữ các lượt trước. Lượt đầu đã không nhận được thì từ chối, không
/// mất vé.
pub fn flip(
    cat: &Catalog,
    p: &mut Player,
    mode: u8,
    cell: u8,
    now: u64,
    rng: &mut Rng,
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
    })
}

#[cfg(test)]
mod tests;
