//! Thưởng sứ quân sau mỗi phiên boss thế giới (docs/rules/clan.md#thưởng-bạch-hổ): `tasks::boss` gọi [`reward`] với bảng
//! của phiên vừa hết. Tính ở `Book::boss_reward`, ghi như mọi lệnh (`write::commit`), rồi dòng kênh sứ quân và tin "Sứ quân
//! … dẫn đầu Bạch Hổ hôm nay" ở kênh hệ thống [Đo gói BH2]. Database lỗi thì thử lại sau `PAYOUT_RETRY_MS`; sứ quân đã
//! thưởng phiên này (`RaidWeek::boss_paid`) không thưởng lại.

use game_core::boss::{End, Record};
use game_core::clan::{BossHit, BossRun, ClanError, ClanNotice};
use game_storage::ClanWrite;

use super::fan_out;
use super::write::{self, Wrote};
use crate::prelude::*;
use crate::text::tr;

/// Lần thử tối đa (mỗi `PAYOUT_RETRY_MS`, chừng 10 phút) khi database lỗi.
const TRIES: u32 = 120;

/// Phiên `record` (boss `boss`) cho `Book::boss_reward`: mọi dòng của mọi bậc; đủ ngưỡng theo ngưỡng của bậc mình.
pub(crate) fn run_of(record: &Record, boss: String) -> BossRun {
    let hits = record
        .tiers
        .iter()
        .flat_map(|t| {
            t.rows.iter().map(move |r| BossHit {
                id: r.id,
                damage: r.damage,
                reached: r.damage >= t.threshold,
            })
        })
        .collect();
    BossRun {
        spawn: record.spawn,
        started: record.started,
        killed: record.end == End::Killed,
        boss,
        hits,
    }
}

/// Thưởng sứ quân của phiên `run`; thử lại khi database lỗi. `true` khi đã xong (hay không có gì để thưởng).
pub(crate) async fn reward(shared: &Shared, run: &BossRun) -> bool {
    for n in 1..=TRIES {
        match once(shared, run).await {
            Some(done) => return done,
            None if n == TRIES => break,
            None => {}
        }
        tokio::time::sleep(Duration::from_millis(game_core::boss::PAYOUT_RETRY_MS)).await;
    }
    tracing::error!(
        "bỏ thưởng sứ quân của boss (spawn {}, mở lúc {}) sau {TRIES} lần thử",
        run.spawn,
        run.started
    );
    false
}

/// Một lần: `Some(true)` đã ghi (hay không có gì), `Some(false)` bị từ chối (không thử lại), `None` lỗi database.
async fn once(shared: &Shared, run: &BossRun) -> Option<bool> {
    let cat = shared.cat();
    let now = (shared.clock)();
    let mut book = shared.clans.book.lock().await;
    let pay = book.boss_reward(&cat.clan_rules.boss, run, now);
    if pay.plan.save.is_empty() {
        return Some(true);
    }
    let cw = ClanWrite {
        charge: None,
        save: pay.plan.save.clone(),
        delete: Vec::new(),
        waits: Vec::new(),
        now,
    };
    match write::commit(shared, &mut book, &pay.plan, "thưởng boss", now, || {
        shared.store.clan_commit(cw)
    })
    .await
    {
        Wrote::Done(_) => {}
        // Sứ quân chưa rõ (lần ghi trước mất kết nối): thử lại sau, khi đã đọc lại database.
        Wrote::Refused(GameError::Clan(ClanError::Unsure)) => return None,
        Wrote::Refused(e) => {
            tracing::error!("Sứ quân: thưởng boss bị từ chối: {e:?}");
            return Some(false);
        }
        Wrote::Failed { .. } => return None,
    }
    fan_out(shared, &mut book, &pay.plan, 0, now);
    drop(book);
    tracing::info!(
        "Sứ quân: thưởng boss spawn {} cho {} sứ quân",
        run.spawn,
        pay.plan.save.len()
    );
    if let Some((_, name)) = pay.lead {
        shared
            .presence
            .announce_chat_only(&tr(&ClanNotice::BossLead { name }));
    }
    Some(true)
}
