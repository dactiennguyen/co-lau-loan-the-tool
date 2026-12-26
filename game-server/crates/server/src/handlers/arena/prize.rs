//! Phần thưởng của Khiêu chiến tự do (`docs/rules/arena.md#phần-thưởng-khiêu-chiến`): kiểm lúc mời, giữ tiền lúc đồng ý, trả
//! lúc trận hết, hoàn khi trận không diễn ra hay server tắt giữa trận. Luật: `game_core::arena::prize`.

use std::collections::HashMap;
use std::sync::Mutex;

use game_core::action::GameError;
use game_core::arena::prize::check_day;
use game_core::arena::{ArenaError, ArenaText, Prize, PrizeEnd};
use game_core::history::{Delta, Holdings};
use game_core::model::Character;
use game_core::wallet::{self, Currency};
use game_core::welfare::day_start;
use game_storage::{PrizePaid, StoreError};

use crate::packets::quests::notice_body;
use crate::prelude::*;

/// Trả thưởng lỗi database thì thử lại bấy nhiêu lần, cách nhau `RETRY_EVERY`; vẫn lỗi thì lần khởi động sau hoàn tiền.
const RETRIES: u32 = 60;
const RETRY_EVERY: Duration = Duration::from_secs(5);

/// Phần thưởng đang giữ của một trận.
#[derive(Debug, Clone, Copy)]
pub(crate) struct Held {
    id: i64,
    prize: Prize,
}

/// Khoản tiền đã ghi lịch sử (nguồn `duel`) mà `Conn::held` của người đó chưa biết: `act` kế tiếp bỏ ra khi so đồ, không ghi lần hai.
#[derive(Default)]
pub(super) struct Ledger(Mutex<HashMap<i64, Vec<(Currency, i64)>>>);

impl Ledger {
    fn lock(&self) -> std::sync::MutexGuard<'_, HashMap<i64, Vec<(Currency, i64)>>> {
        self.0.lock().unwrap_or_else(|e| e.into_inner())
    }

    pub(super) fn recount(&self, id: i64, held: Option<&mut Holdings>) {
        let Some(moved) = self.lock().remove(&id) else {
            return;
        };
        if let Some(h) = held {
            for (c, by) in moved {
                h.adjust_money(c, by);
            }
        }
    }

    pub(super) fn clear(&self, id: i64) {
        self.lock().remove(&id);
    }
}

/// Đuôi dòng log của lời mời có phần thưởng.
pub(super) fn log(prize: Option<&Prize>) -> String {
    prize.map_or(String::new(), |p| {
        format!(", phần thưởng mỗi bên {} {:?}", p.stake, p.currency)
    })
}

/// Người mời `c` đặt phần thưởng: loại tiền đang mở, số trong khoảng, đủ tiền, còn lượt hôm nay. Chưa trừ gì.
pub(super) async fn offer(
    shared: &Shared,
    c: &Character,
    currency: Option<Currency>,
    stake: u64,
    now: u64,
) -> Result<Result<Prize, GameError>, StoreError> {
    let cat = shared.cat();
    let r = &cat.arena.prize;
    let prize = match r.prize(currency, stake) {
        Ok(p) => p,
        Err(e) => return Ok(Err(e.into())),
    };
    if wallet::balance(c, prize.currency) < prize.stake {
        let currency = prize.currency;
        return Ok(Err(CommonError::NoMoney { currency }.into()));
    }
    let today = shared.store.duel_prizes_since(c.id, day_start(now)).await?;
    Ok(check_day(r.per_day, today)
        .map(|()| prize)
        .map_err(Into::into))
}

/// Trừ phần góp của người mời `a` và người đồng ý `b` ngay trước khi mở trận. Quản trị vừa tắt loại tiền này thì từ chối.
pub(super) async fn hold(
    shared: &Shared,
    cat: &Catalog,
    a: i64,
    b: i64,
    prize: Prize,
    now: u64,
) -> Result<Result<Held, GameError>, StoreError> {
    let r = &cat.arena.prize;
    if !r.allows(prize.currency) {
        return Ok(Err(ArenaError::PrizeOff.into()));
    }
    let held = shared
        .store
        .duel_prize_open(a, b, prize, r.per_day, day_start(now), now)
        .await?;
    Ok(held.map(|h| {
        for (id, balance) in [a, b].into_iter().zip(h.balances) {
            record(shared, id, &prize, -signed(prize.stake), balance, now);
        }
        Held { id: h.id, prize }
    }))
}

fn signed(v: u64) -> i64 {
    v.min(i64::MAX as u64) as i64
}

/// Một dòng lịch sử đồ nguồn `duel`; người đang online thì nhớ để `act` kế tiếp không ghi lại.
fn record(shared: &Shared, id: i64, prize: &Prize, qty: i64, balance: u64, now: u64) {
    if shared.presence.info(id).is_some() {
        let mut l = shared.duels.ledger.lock();
        l.entry(id).or_default().push((prize.currency, qty));
    }
    let delta = Delta {
        item_id: prize.currency.item_id(),
        qty,
        plus: 0,
        quality: 0,
        roll: 0,
        element: 0,
        locked: false,
        term: Default::default(),
        balance_after: signed(balance),
        gems: Default::default(),
    };
    shared
        .history
        .items(id, crate::history::DUEL, now, vec![delta]);
}

/// Khép phần thưởng: người thắng nhận (Notice), hay hoàn cả hai (Notice). Lỗi database thì thử lại ở nền.
pub(super) async fn close(shared: &Shared, held: &Held, end: PrizeEnd) {
    if try_close(shared, held, end).await {
        return;
    }
    let (shared, held) = (shared.clone(), *held);
    tokio::spawn(async move {
        for _ in 0..RETRIES {
            tokio::time::sleep(RETRY_EVERY).await;
            if try_close(&shared, &held, end).await {
                return;
            }
        }
        tracing::error!(
            "khiêu chiến: chưa trả được phần thưởng {} ({end:?}); lần khởi động sau sẽ hoàn tiền",
            held.id
        );
    });
}

async fn try_close(shared: &Shared, held: &Held, end: PrizeEnd) -> bool {
    let now = (shared.clock)();
    let r = shared
        .store
        .duel_prize_close(held.id, end, false, now, crate::text::translate())
        .await;
    match r {
        Ok(paid) => {
            for p in &paid {
                told(shared, &held.prize, end, p, now);
            }
            true
        }
        Err(e) => {
            tracing::error!("không trả được phần thưởng khiêu chiến {}: {e:?}", held.id);
            false
        }
    }
}

fn told(shared: &Shared, prize: &Prize, end: PrizeEnd, p: &PrizePaid, now: u64) {
    let (amount, currency, fee_percent) = (p.amount, prize.currency, prize.fee_percent);
    if let Some(balance) = p.balance {
        record(shared, p.to, prize, signed(amount), balance, now);
    }
    if let Some(m) = &p.mail {
        crate::handlers::mail::push(shared, p.to, m);
    }
    let text = match end {
        PrizeEnd::Won(_) if p.balance.is_some() => ArenaText::PrizeWon {
            amount,
            currency,
            fee_percent,
        },
        PrizeEnd::Won(_) => ArenaText::PrizeWonByMail {
            amount,
            currency,
            fee_percent,
        },
        PrizeEnd::Refund => ArenaText::PrizeRefund { amount, currency },
    };
    notice(shared, p.to, &text);
}

/// Báo người thua số đã mất (tiền đã trừ từ lúc vào trận).
pub(super) fn lost(shared: &Shared, held: &Held, loser: i64) {
    let text = ArenaText::PrizeLost {
        amount: held.prize.stake,
        currency: held.prize.currency,
    };
    notice(shared, loser, &text);
}

fn notice(shared: &Shared, to: i64, text: &ArenaText) {
    let body = notice_body(&crate::text::tr(text));
    shared.presence.send_to(&[to], s2c::NOTICE, &body);
}

/// Lúc khởi động: các trận còn mở từ trước `before` bị dở vì server tắt, hoàn cả hai bên bằng thư. Lỗi database thì thử lại.
pub(crate) async fn refund_left(shared: Shared, before: u64) {
    for _ in 0..RETRIES {
        match refund_open(&shared, before).await {
            Ok(0) => return,
            Ok(n) => return tracing::info!("khiêu chiến: đã hoàn {n} phần thưởng dở dang"),
            Err(e) => tracing::error!("không hoàn được phần thưởng khiêu chiến dở dang: {e:?}"),
        }
        tokio::time::sleep(RETRY_EVERY).await;
    }
}

async fn refund_open(shared: &Shared, before: u64) -> Result<usize, StoreError> {
    let open = shared.store.duel_prizes_open(before).await?;
    for &id in &open {
        let now = (shared.clock)();
        let paid = shared
            .store
            .duel_prize_close(id, PrizeEnd::Refund, true, now, crate::text::translate())
            .await?;
        for p in &paid {
            if let Some(m) = &p.mail {
                crate::handlers::mail::push(shared, p.to, m);
            }
        }
    }
    Ok(open.len())
}
