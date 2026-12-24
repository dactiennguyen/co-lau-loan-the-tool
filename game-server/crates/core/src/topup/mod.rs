//! Mốc nạp: trong một đợt, tổng tiền một tài khoản nạp (Nạp Kim, giao dịch đã gửi Kim, xét theo giờ giao dịch tới) đủ một
//! mốc thì người chơi bấm Nhận lấy quà; hết đợt thì quà đã đạt mà chưa nhận được gửi qua thư. Luật: docs/rules/topup.md
//! Tổng tiền nạp server đọc từ bảng giao dịch rồi đưa vào đây; hàm chỉ đổi `Player` (`Player::welfare.topup`, túi, ví,
//! `Player::outbox`) trong `Store::update_player`, nên một mốc không nhận được hai lần.

mod config;
mod messages;

pub use config::*;
pub use messages::{TopupError, TopupText};

use crate::action::{GameError, Outcome, Translate};
use crate::data::Catalog;
use crate::lucky::{attach, by_need, EventState};
use crate::mail::{MailText, NewMail, Queued};
use crate::model::{Player, Topup};
use crate::spend::{status, take, Row, View};
use crate::welfare::READY;

/// Mã mốc 0 trong gói TopupClaim: mọi mốc đang nhận được.
pub const ALL: u32 = 0;

/// Id các mốc của đợt `event` đã nhận.
pub fn claimed(t: &Topup, event: u64) -> Vec<u32> {
    t.claimed
        .iter()
        .filter(|&&(e, _)| event > 0 && e == event)
        .map(|&(_, id)| id)
        .collect()
}

/// Bỏ các mốc đã nhận của đợt không còn trong cấu hình (đợt đóng đã trả hết quà và bị bỏ khỏi `closed`).
fn prune(r: &TopupRules, t: &mut Topup) {
    let current = (r.event_start > 0).then(|| r.event_key());
    t.claimed
        .retain(|&(e, _)| Some(e) == current || r.closed.iter().any(|c| c.event_id == e));
}

/// Nhận mốc `id` (`ALL`: mọi mốc nhận được) lúc `now`, khi tài khoản đã nạp `total` đồng trong đợt (`TopupRules::window`).
/// Mốc không trao được (túi đầy, ví đầy) giữ nguyên, lần sau nhận tiếp.
pub fn claim(
    cat: &Catalog,
    p: &mut Player,
    id: u32,
    total: u64,
    now: u64,
    out: &mut Outcome,
) -> Result<(), GameError> {
    let r = &cat.topup_event;
    if r.event_state(now) != EventState::Running {
        return Err(TopupError::Closed.into());
    }
    let event = r.event_key();
    let done = claimed(&p.welfare.topup, event);
    let got = take(cat, p, r.milestones_by_need(), &|_| total, &done, id, out)
        .ok_or(TopupError::NoMilestone { id })?;
    let t = &mut p.welfare.topup;
    prune(r, t);
    t.claimed.extend(got.into_iter().map(|id| (event, id)));
    Ok(())
}

/// Khoá chống trùng của thư trả mốc `id` trong đợt mã `event`, thêm một lớp sau `Topup::claimed`.
pub fn mail_key(event: u64, id: u32) -> String {
    format!("topup:{event}:{id}")
}

/// Trả quà đã đạt mà chưa nhận của đợt đã hết `o` (một mục của `TopupRules::over`), khi tài khoản đã nạp `total` đồng trong
/// khoảng giờ của đợt: mỗi mốc một thư Hệ Thống vào `p.outbox`, đánh dấu đã nhận trong cùng transaction. Trả số thư.
pub fn settle(
    cat: &Catalog,
    p: &mut Player,
    o: &Over,
    total: u64,
    now: u64,
    text: Translate,
) -> usize {
    if o.event == 0 {
        return 0;
    }
    let mut done = claimed(&p.welfare.topup, o.event);
    let mut sent = 0;
    for m in by_need(o.milestones) {
        if status(m, total, &done) != READY {
            continue;
        }
        done.push(m.id);
        p.welfare.topup.claimed.push((o.event, m.id));
        let mut mail = NewMail::system(
            text(&MailText::Sender),
            text(&TopupText::MailTitle { need: m.need }),
            text(&TopupText::MailBody { need: m.need }),
        )
        .with_key(mail_key(o.event, m.id));
        attach(cat, &mut mail, &m.items);
        p.outbox.push(Queued {
            at: now,
            mail: mail.clamped(),
        });
        sent += 1;
    }
    prune(&cat.topup_event, &mut p.welfare.topup);
    sent
}

/// Bảng Mốc nạp của một nhân vật lúc `now` (gói TopupInfo), khi tài khoản đã nạp `total` đồng trong đợt. Chỉ có khi đợt sắp
/// mở hay đang diễn ra.
pub fn view<'a>(r: &'a TopupRules, t: &Topup, total: u64, now: u64) -> Option<View<'a>> {
    let state = r.event_state(now);
    if !matches!(state, EventState::Upcoming | EventState::Running) {
        return None;
    }
    let total = if state == EventState::Running {
        total
    } else {
        0
    };
    let done = claimed(t, r.event_key());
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
                status: status(m, total, &done),
            })
            .collect(),
    })
}

/// Giờ kế tiếp trạng thái đợt đổi (bắt đầu hay kết thúc), để server gửi lại TopupInfo đúng lúc.
pub fn next_change(r: &TopupRules, now: u64) -> Option<u64> {
    match r.event_state(now) {
        EventState::Upcoming => Some(r.event_start),
        EventState::Running => Some(r.event_end),
        EventState::Off | EventState::Ended => None,
    }
}

#[cfg(test)]
mod tests;
