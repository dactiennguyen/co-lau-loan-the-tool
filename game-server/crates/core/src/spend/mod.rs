//! Mốc tiêu Ken: trong một đợt, người chơi tiêu đủ số Ken của một mốc thì bấm Nhận lấy quà; hết đợt thì quà đã đạt mà
//! chưa nhận được gửi qua thư. Luật: docs/rules/spend.md
//! Hàm chỉ đổi `Player` (`Player::welfare.spend`, túi, ví, `Player::outbox`); server chạy trong `Store::update_player`, nên
//! đếm Ken nằm cùng transaction với lần tiêu, và một mốc không nhận được hai lần.

mod config;
mod messages;

pub use config::*;
pub use messages::{SpendError, SpendText};

use strum::IntoEnumIterator;

use crate::action::{CommonError, GameError, Outcome, Translate};
use crate::data::Catalog;
use crate::items::{self, Grant};
use crate::lucky::{attach, by_need, EventState, Milestone, MilestoneItem};
use crate::mail::{MailText, NewMail, Queued};
use crate::model::{Player, Spend};
use crate::wallet::{self, Currency};
use crate::welfare::{WelfareNotice, CLAIMED, NOT_YET, READY};

/// Mã mốc 0 trong gói SpendClaim: mọi mốc đang nhận được.
pub const ALL: u32 = 0;

/// Ken đã tiêu trong đợt hiện tại của `r` và id các mốc đã nhận: nhân vật đang đếm đợt khác thì 0.
pub fn progress<'a>(r: &SpendRules, s: &'a Spend) -> (u64, &'a [u32]) {
    if r.event_start > 0 && s.event == r.event_key() {
        (s.total, &s.claimed)
    } else {
        (0, &[])
    }
}

/// `welfare::{NOT_YET, READY, CLAIMED}` của mốc `m` khi đã đếm tới `total`.
pub(crate) fn status(m: &Milestone, total: u64, claimed: &[u32]) -> u8 {
    if claimed.contains(&m.id) {
        CLAIMED
    } else if total >= m.need as u64 {
        READY
    } else {
        NOT_YET
    }
}

/// Cộng `amount` Ken vừa tiêu ở việc `source` (nguồn của lịch sử đồ) lúc `now`. Ngoài đợt, hay việc không được tính, thì
/// không đổi gì. Nhân vật còn đếm đợt cũ thì trả quà đợt cũ qua thư trước (`settle`), rồi đếm đợt này từ 0.
pub fn count(cat: &Catalog, p: &mut Player, now: u64, source: &str, amount: u64, text: Translate) {
    let r = &cat.spend_event;
    let counted = Source::of_code(source).is_some_and(|s| r.counts(s));
    if amount == 0 || !counted || r.event_state(now) != EventState::Running {
        return;
    }
    if p.welfare.spend.event != r.event_key() {
        settle(cat, p, now, text);
        p.welfare.spend = Spend {
            event: r.event_key(),
            ..Spend::default()
        };
    }
    let s = &mut p.welfare.spend;
    s.total = s.total.saturating_add(amount);
}

/// Cả hoặc không gì: ví vượt trần hay túi đầy thì không đổi gì.
fn give(
    cat: &Catalog,
    p: &mut Player,
    list: &[MilestoneItem],
    out: &mut Outcome,
) -> Result<(), GameError> {
    let mut money: Vec<(Currency, u64)> = Vec::new();
    let mut grants = Vec::new();
    for it in list {
        match Currency::of_item(it.item) {
            Some(cur) => money.push((cur, it.qty as u64)),
            None => {
                let qty = it.qty.min(u16::MAX as u32) as u16;
                grants.push(if it.locked {
                    Grant::locked(it.item, qty)
                } else {
                    Grant::new(it.item, qty)
                });
            }
        }
    }
    if let Some(&(cur, _)) = money
        .iter()
        .find(|&&(cur, n)| !wallet::fits(&p.character, cur, n))
    {
        return Err(wallet::over_cap(cur).into());
    }
    if !grants.is_empty() {
        if !items::give(cat, p, &grants) {
            return Err(CommonError::FullBag.into());
        }
        out.bag_changed = true;
    }
    for (cur, n) in money {
        wallet::gain(&mut p.character, cur, n);
        out.character_changed = true;
    }
    Ok(())
}

/// Nhận mốc `id` (`ALL`: mọi mốc nhận được) lúc `now`. Mốc không trao được (túi đầy, ví đầy) giữ nguyên, lần sau nhận tiếp.
pub fn claim(
    cat: &Catalog,
    p: &mut Player,
    id: u32,
    now: u64,
    out: &mut Outcome,
) -> Result<(), GameError> {
    let r = &cat.spend_event;
    if r.event_state(now) != EventState::Running {
        return Err(SpendError::Closed.into());
    }
    let (total, claimed) = progress(r, &p.welfare.spend);
    let claimed = claimed.to_vec();
    let got = take(
        cat,
        p,
        r.milestones_by_need(),
        &|_| total,
        &claimed,
        id,
        out,
    )
    .ok_or(SpendError::NoMilestone { id })?;
    p.welfare.spend.claimed.extend(got);
    Ok(())
}

/// Trao quà mốc `id` (`ALL`: mọi mốc nhận được) của `rows` cho người đã đếm tới `total`, đã nhận `claimed`; báo kết quả
/// bằng lời của Phúc lợi. Trả id các mốc vừa trao (nơi gọi ghi lại), `None` khi không có mốc `id`.
pub(crate) fn take(
    cat: &Catalog,
    p: &mut Player,
    rows: Vec<&Milestone>,
    total: &dyn Fn(&Milestone) -> u64,
    claimed: &[u32],
    id: u32,
    out: &mut Outcome,
) -> Option<Vec<u32>> {
    let targets: Vec<&Milestone> = if id == ALL {
        rows.into_iter()
            .filter(|m| status(m, total(m), claimed) == READY)
            .collect()
    } else {
        let m = rows.into_iter().find(|m| m.id == id)?;
        match status(m, total(m), claimed) {
            CLAIMED => {
                out.notices.push(WelfareNotice::Already);
                return Some(Vec::new());
            }
            NOT_YET => {
                out.notices.push(WelfareNotice::NotYet);
                return Some(Vec::new());
            }
            _ => vec![m],
        }
    };
    if targets.is_empty() {
        out.notices.push(WelfareNotice::Nothing);
        return Some(Vec::new());
    }
    let mut got = Vec::new();
    let mut skipped = 0;
    let mut reason = None;
    for m in targets {
        match give(cat, p, &m.items, out) {
            Ok(()) => got.push(m.id),
            Err(e) => {
                skipped += 1;
                reason.get_or_insert(e);
            }
        }
    }
    let n = got.len() as u32;
    out.notices.push(match reason {
        None => WelfareNotice::Claimed { n },
        Some(e) if n == 0 => WelfareNotice::Refused {
            reason: Box::new(e),
        },
        Some(e) => WelfareNotice::ClaimedSome {
            n,
            skipped,
            reason: Box::new(e),
        },
    });
    Some(got)
}

/// Khoá chống trùng của thư trả mốc `id` trong đợt mã `event`, thêm một lớp sau `Spend::claimed`.
pub fn mail_key(event: u64, id: u32) -> String {
    format!("spend:{event}:{id}")
}

/// Trả quà đã đạt mà chưa nhận của đợt đã hết (`SpendRules::over`) mà nhân vật đang đếm: mỗi mốc một thư Hệ Thống vào
/// `p.outbox`, đánh dấu đã nhận trong cùng transaction. Trả số thư.
pub fn settle(cat: &Catalog, p: &mut Player, now: u64, text: Translate) -> usize {
    let over = cat.spend_event.over(now);
    let Some(&(event, milestones)) = over
        .iter()
        .find(|(event, _)| *event > 0 && *event == p.welfare.spend.event)
    else {
        return 0;
    };
    let mut sent = 0;
    for m in by_need(milestones) {
        let s = &mut p.welfare.spend;
        if status(m, s.total, &s.claimed) != READY {
            continue;
        }
        s.claimed.push(m.id);
        let mut mail = NewMail::system(
            text(&MailText::Sender),
            text(&SpendText::MailTitle { need: m.need }),
            text(&SpendText::MailBody { need: m.need }),
        )
        .with_key(mail_key(event, m.id));
        attach(cat, &mut mail, &m.items);
        p.outbox.push(Queued {
            at: now,
            mail: mail.clamped(),
        });
        sent += 1;
    }
    sent
}

/// Một mốc trong gói SpendInfo.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Row<'a> {
    pub milestone: &'a Milestone,
    /// `welfare::{NOT_YET, READY, CLAIMED}`.
    pub status: u8,
}

/// Bảng Quà tri ân của một nhân vật lúc `now` (gói SpendInfo). Chỉ có khi đợt sắp mở hay đang diễn ra.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct View<'a> {
    pub state: EventState,
    pub start: u64,
    pub end: u64,
    pub total: u64,
    /// Theo `need` tăng dần.
    pub rows: Vec<Row<'a>>,
}

pub fn view<'a>(r: &'a SpendRules, s: &Spend, now: u64) -> Option<View<'a>> {
    let state = r.event_state(now);
    if !matches!(state, EventState::Upcoming | EventState::Running) {
        return None;
    }
    let (total, claimed) = progress(r, s);
    Some(View {
        state,
        start: r.event_start,
        end: r.event_end,
        total,
        rows: r
            .milestones_by_need()
            .into_iter()
            .map(|m| Row {
                milestone: m,
                status: status(m, total, claimed),
            })
            .collect(),
    })
}

/// "Tính Ken tiêu ở …": các việc đang được tính.
pub fn note(r: &SpendRules) -> SpendText {
    SpendText::Note {
        sources: Source::iter()
            .filter(|&s| r.counts(s))
            .collect::<Vec<_>>()
            .into(),
    }
}

/// Giờ kế tiếp trạng thái đợt đổi (bắt đầu hay kết thúc), để server gửi lại SpendInfo đúng lúc.
pub fn next_change(r: &SpendRules, now: u64) -> Option<u64> {
    match r.event_state(now) {
        EventState::Upcoming => Some(r.event_start),
        EventState::Running => Some(r.event_end),
        EventState::Off | EventState::Ended => None,
    }
}

#[cfg(test)]
mod tests;
