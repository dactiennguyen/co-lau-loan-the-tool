//! Đấu Trường xếp hạng của `PgStore` (migration 0048).

use sqlx::postgres::PgRow;
use sqlx::Row as _;

use game_core::action::{GameError, Translate};
use game_core::arena::prize::{self, Purse};
use game_core::arena::ranked::{Bracket, Entry, Standing};
use game_core::arena::{Prize, PrizeEnd};
use game_core::model::Character;
use game_core::wallet::{self, Currency};

use super::{backend, big, mail, PgStore};
use crate::arena::{payees, prize_key};
use crate::{ArenaStore, BoxFuture, PrizeHeld, PrizePaid, StoreError};

/// Khoá ví của hai bên theo mã tăng dần (hai trận chéo nhau không thành khoá vòng); nhân vật đã xoá thì thiếu trong kết quả.
async fn lock_pair(
    db: &mut sqlx::PgConnection,
    a: i64,
    b: i64,
) -> Result<Vec<Character>, StoreError> {
    let rows = sqlx::query(
        "SELECT id, name, xu, xu_khoa, luong FROM characters WHERE id = ANY($1)
         ORDER BY id FOR NO KEY UPDATE",
    )
    .bind(vec![a, b])
    .fetch_all(db)
    .await
    .map_err(backend)?;
    let money = |r: &PgRow, c: &str| r.get::<i64, _>(c).max(0) as u64;
    Ok(rows
        .iter()
        .map(|r| Character {
            id: r.get("id"),
            name: r.get("name"),
            xu: money(r, "xu"),
            xu_khoa: money(r, "xu_khoa"),
            luong: money(r, "luong"),
            ..Default::default()
        })
        .collect())
}

async fn save_money(db: &mut sqlx::PgConnection, c: &Character) -> Result<(), StoreError> {
    sqlx::query("UPDATE characters SET xu = $2, luong = $3 WHERE id = $1")
        .bind(c.id)
        .bind(big(c.xu))
        .bind(big(c.luong))
        .execute(db)
        .await
        .map_err(backend)?;
    Ok(())
}

/// Trận đã hoàn không tính vào lượt trong ngày.
async fn prizes_since<'e, E: sqlx::PgExecutor<'e>>(
    db: E,
    character_id: i64,
    since: u64,
) -> Result<u32, StoreError> {
    let n: i64 = sqlx::query_scalar(
        "SELECT count(*) FROM duel_prizes
         WHERE (a_id = $1 OR b_id = $1) AND created_at >= $2 AND status <> 2",
    )
    .bind(character_id)
    .bind(big(since))
    .fetch_one(db)
    .await
    .map_err(backend)?;
    Ok(n.clamp(0, u32::MAX as i64) as u32)
}

/// Dòng điểm tuần; `None` khi mã bậc trong database không phải bậc nào (dòng hỏng: bỏ qua như chưa có).
fn standing(r: &PgRow) -> Option<Standing> {
    let count = |c: &str| r.get::<i32, _>(c).clamp(0, u16::MAX as i32) as u16;
    let points = |c: &str| r.get::<i32, _>(c).max(0) as u32;
    let bracket = u8::try_from(r.get::<i16, _>("bracket"))
        .ok()
        .and_then(Bracket::from_id)?;
    Some(Standing {
        week: r.get("week"),
        bracket,
        points: points("points"),
        best: points("best"),
        best_at: r.get::<i64, _>("best_at").max(0) as u64,
        day: r.get("day"),
        matches_day: count("matches_day"),
        matches_week: count("matches_week"),
        opponents: r.get("opponents"),
    })
}

const COLUMNS: &str =
    "week, bracket, points, best, best_at, day, matches_day, matches_week, opponents";

/// Ghi đè dòng của nhân vật; nhân vật đã xoá thì không ghi gì (INSERT … SELECT từ characters).
async fn save<'e, E: sqlx::PgExecutor<'e>>(
    db: E,
    character_id: i64,
    s: &Standing,
) -> Result<(), StoreError> {
    let int = |v: u32| v.min(i32::MAX as u32) as i32;
    sqlx::query(&format!(
        "INSERT INTO arena_standings (character_id, {COLUMNS})
         SELECT id, $2, $3, $4, $5, $6, $7, $8, $9, $10 FROM characters WHERE id = $1
         ON CONFLICT (character_id) DO UPDATE SET
           week = EXCLUDED.week, bracket = EXCLUDED.bracket, points = EXCLUDED.points,
           best = EXCLUDED.best, best_at = EXCLUDED.best_at, day = EXCLUDED.day,
           matches_day = EXCLUDED.matches_day, matches_week = EXCLUDED.matches_week,
           opponents = EXCLUDED.opponents"
    ))
    .bind(character_id)
    .bind(s.week)
    .bind(s.bracket.id() as i16)
    .bind(int(s.points))
    .bind(int(s.best))
    .bind(big(s.best_at))
    .bind(s.day)
    .bind(s.matches_day as i32)
    .bind(s.matches_week as i32)
    .bind(&s.opponents)
    .execute(db)
    .await
    .map_err(backend)?;
    Ok(())
}

impl ArenaStore for PgStore {
    fn arena_standing(
        &self,
        character_id: i64,
    ) -> BoxFuture<'_, Result<Option<Standing>, StoreError>> {
        Box::pin(async move {
            let row = sqlx::query(&format!(
                "SELECT {COLUMNS} FROM arena_standings WHERE character_id = $1"
            ))
            .bind(character_id)
            .fetch_optional(&self.pool)
            .await
            .map_err(backend)?;
            Ok(row.as_ref().and_then(standing))
        })
    }

    fn arena_save(&self, character_id: i64, s: Standing) -> BoxFuture<'_, Result<(), StoreError>> {
        Box::pin(async move { save(&self.pool, character_id, &s).await })
    }

    fn arena_save_pair(
        &self,
        a: (i64, Standing),
        b: (i64, Standing),
    ) -> BoxFuture<'_, Result<(), StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool.begin().await.map_err(backend)?;
            save(&mut *tx, a.0, &a.1).await?;
            save(&mut *tx, b.0, &b.1).await?;
            tx.commit().await.map_err(backend)
        })
    }

    fn arena_rank(
        &self,
        week: i64,
        bracket: Bracket,
        character_id: i64,
    ) -> BoxFuture<'_, Result<u32, StoreError>> {
        Box::pin(async move {
            // Cùng thứ tự với `rk::rank_of`: best lớn trước, best_at nhỏ trước, mã nhỏ trước; chỉ dòng có trận tuần đó.
            let row = sqlx::query(
                "WITH me AS (
                   SELECT a.best, a.best_at FROM arena_standings a JOIN characters c ON c.id = a.character_id
                   WHERE a.character_id = $3 AND a.week = $1 AND a.bracket = $2 AND a.matches_week > 0)
                 SELECT (SELECT COUNT(*) FROM me) AS mine,
                        (SELECT COUNT(*) FROM arena_standings o JOIN characters c ON c.id = o.character_id, me
                         WHERE o.week = $1 AND o.bracket = $2 AND o.matches_week > 0
                           AND (o.best > me.best
                                OR (o.best = me.best AND (o.best_at < me.best_at
                                    OR (o.best_at = me.best_at AND o.character_id < $3))))) AS ahead",
            )
            .bind(week)
            .bind(bracket.id() as i16)
            .bind(character_id)
            .fetch_one(&self.pool)
            .await
            .map_err(backend)?;
            let (mine, ahead): (i64, i64) = (row.get("mine"), row.get("ahead"));
            Ok(if mine == 0 { 0 } else { ahead as u32 + 1 })
        })
    }

    fn arena_entries(
        &self,
        week: i64,
        bracket: Bracket,
    ) -> BoxFuture<'_, Result<Vec<Entry>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT a.character_id, c.name, a.week, a.bracket, a.points, a.best, a.best_at, a.day,
                        a.matches_day, a.matches_week, a.opponents
                 FROM arena_standings a JOIN characters c ON c.id = a.character_id
                 WHERE a.week = $1 AND a.bracket = $2
                 ORDER BY a.character_id",
            )
            .bind(week)
            .bind(bracket.id() as i16)
            .fetch_all(&self.pool)
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .filter_map(|r| {
                    Some(Entry {
                        id: r.get("character_id"),
                        name: r.get("name"),
                        standing: standing(r)?,
                    })
                })
                .collect())
        })
    }

    fn arena_week_paid(&self, week: i64) -> BoxFuture<'_, Result<bool, StoreError>> {
        Box::pin(async move {
            let row = sqlx::query("SELECT 1 FROM arena_weeks_paid WHERE week = $1")
                .bind(week)
                .fetch_optional(&self.pool)
                .await
                .map_err(backend)?;
            Ok(row.is_some())
        })
    }

    fn arena_set_week_paid(&self, week: i64, at: u64) -> BoxFuture<'_, Result<(), StoreError>> {
        Box::pin(async move {
            sqlx::query(
                "INSERT INTO arena_weeks_paid (week, paid_at) VALUES ($1, $2) ON CONFLICT (week) DO NOTHING",
            )
            .bind(week)
            .bind(at.min(i64::MAX as u64) as i64)
            .execute(&self.pool)
            .await
            .map_err(backend)?;
            Ok(())
        })
    }

    fn duel_prizes_since(
        &self,
        character_id: i64,
        since: u64,
    ) -> BoxFuture<'_, Result<u32, StoreError>> {
        Box::pin(prizes_since(self.pool(), character_id, since))
    }

    fn duel_prize_open(
        &self,
        a: i64,
        b: i64,
        prize: Prize,
        per_day: u16,
        day_start: u64,
        now: u64,
    ) -> BoxFuture<'_, Result<Result<PrizeHeld, GameError>, StoreError>> {
        Box::pin(async move {
            // Bỏ `tx` là huỷ transaction.
            let mut tx = self.pool().begin().await.map_err(backend)?;
            let mut pair = lock_pair(&mut tx, a, b).await?;
            let [first, second] = pair.as_mut_slice() else {
                return Err(StoreError::Backend(format!(
                    "không có nhân vật {a} hay {b}"
                )));
            };
            let (ca, cb) = if first.id == a {
                (first, second)
            } else {
                (second, first)
            };
            let foe = Purse {
                today: prizes_since(&mut *tx, a, day_start).await?,
                character: &mut *ca,
            };
            let me = Purse {
                today: prizes_since(&mut *tx, b, day_start).await?,
                character: &mut *cb,
            };
            if let Err(e) = prize::hold(&prize, per_day, me, foe) {
                return Ok(Err(e));
            }
            save_money(&mut tx, ca).await?;
            save_money(&mut tx, cb).await?;
            let id: i64 = sqlx::query_scalar(
                "INSERT INTO duel_prizes (a_id, b_id, currency, stake, fee_percent, created_at)
                 VALUES ($1, $2, $3, $4, $5, $6) RETURNING id",
            )
            .bind(a)
            .bind(b)
            .bind(prize.currency as i16)
            .bind(big(prize.stake))
            .bind(prize.fee_percent as i16)
            .bind(big(now))
            .fetch_one(&mut *tx)
            .await
            .map_err(backend)?;
            let balances = [
                wallet::balance(ca, prize.currency),
                wallet::balance(cb, prize.currency),
            ];
            tx.commit().await.map_err(backend)?;
            Ok(Ok(PrizeHeld { id, balances }))
        })
    }

    fn duel_prize_close<'a>(
        &'a self,
        id: i64,
        end: PrizeEnd,
        by_mail: bool,
        now: u64,
        text: Translate<'a>,
    ) -> BoxFuture<'a, Result<Vec<PrizePaid>, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(backend)?;
            // Hai bên của dòng không bao giờ đổi: đọc trước để khoá nhân vật trước dòng phần thưởng.
            let Some(r) = sqlx::query("SELECT a_id, b_id FROM duel_prizes WHERE id = $1")
                .bind(id)
                .fetch_optional(&mut *tx)
                .await
                .map_err(backend)?
            else {
                return Ok(Vec::new());
            };
            let (a, b): (i64, i64) = (r.get("a_id"), r.get("b_id"));
            let mut pair = lock_pair(&mut tx, a, b).await?;
            let (status, winner) = match end {
                PrizeEnd::Won(w) => (1i16, Some(w)),
                PrizeEnd::Refund => (2, None),
            };
            let Some(r) = sqlx::query(
                "UPDATE duel_prizes SET status = $2, winner_id = $3, closed_at = $4
                 WHERE id = $1 AND status = 0 RETURNING currency, stake, fee_percent",
            )
            .bind(id)
            .bind(status)
            .bind(winner)
            .bind(big(now))
            .fetch_optional(&mut *tx)
            .await
            .map_err(backend)?
            else {
                return Ok(Vec::new());
            };
            let prize = Prize {
                // Cột chỉ nhận 0, 2 (migration 0081).
                currency: Currency::from_u8(r.get::<i16, _>("currency").clamp(0, 2) as u8)
                    .unwrap_or_default(),
                stake: r.get::<i64, _>("stake").max(0) as u64,
                fee_percent: r.get::<i16, _>("fee_percent").clamp(0, 100) as u8,
            };
            let mut paid = Vec::new();
            for to in payees(end, a, b) {
                let Some(c) = pair.iter_mut().find(|c| c.id == to) else {
                    continue;
                };
                let (amount, note) = prize::pay_out(&prize, end, c, by_mail, prize_key(id), text);
                let (balance, mail) = match note {
                    None => {
                        save_money(&mut tx, c).await?;
                        (Some(wallet::balance(c, prize.currency)), None)
                    }
                    Some(n) => (None, mail::insert_mail(&mut tx, to, n, now).await?),
                };
                paid.push(PrizePaid {
                    to,
                    amount,
                    balance,
                    mail,
                });
            }
            tx.commit().await.map_err(backend)?;
            Ok(paid)
        })
    }

    fn duel_prizes_open(&self, before: u64) -> BoxFuture<'_, Result<Vec<i64>, StoreError>> {
        Box::pin(async move {
            sqlx::query_scalar(
                "SELECT id FROM duel_prizes WHERE status = 0 AND created_at < $1 ORDER BY id",
            )
            .bind(big(before))
            .fetch_all(self.pool())
            .await
            .map_err(backend)
        })
    }
}
