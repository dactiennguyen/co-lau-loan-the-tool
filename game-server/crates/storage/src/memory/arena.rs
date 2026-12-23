//! Đấu Trường xếp hạng của `MemoryStore`: cùng luật với PostgreSQL (migration 0048).

use game_core::action::{GameError, Translate};
use game_core::arena::prize::{self, Purse};
use game_core::arena::ranked::{Bracket, Entry, Standing};
use game_core::arena::{Prize, PrizeEnd};
use game_core::wallet;

use super::MemoryStore;
use crate::{ArenaStore, BoxFuture, PrizeHeld, PrizePaid, StoreError};

/// Một dòng của `duel_prizes`.
pub(super) struct DuelPrize {
    a: i64,
    b: i64,
    prize: Prize,
    end: Option<PrizeEnd>,
    created_at: u64,
}

impl DuelPrize {
    fn counts(&self, id: i64, since: u64) -> bool {
        (self.a == id || self.b == id)
            && self.created_at >= since
            && self.end != Some(PrizeEnd::Refund)
    }
}

impl ArenaStore for MemoryStore {
    fn arena_standing(
        &self,
        character_id: i64,
    ) -> BoxFuture<'_, Result<Option<Standing>, StoreError>> {
        let s = self.inner.lock().unwrap().arena.get(&character_id).cloned();
        Box::pin(async move { Ok(s) })
    }

    fn arena_save(
        &self,
        character_id: i64,
        standing: Standing,
    ) -> BoxFuture<'_, Result<(), StoreError>> {
        let mut m = self.inner.lock().unwrap();
        if m.characters.iter().any(|c| c.id == character_id) {
            m.arena.insert(character_id, standing);
        }
        Box::pin(async move { Ok(()) })
    }

    fn arena_save_pair(
        &self,
        a: (i64, Standing),
        b: (i64, Standing),
    ) -> BoxFuture<'_, Result<(), StoreError>> {
        let mut m = self.inner.lock().unwrap();
        for (id, s) in [a, b] {
            if m.characters.iter().any(|c| c.id == id) {
                m.arena.insert(id, s);
            }
        }
        Box::pin(async move { Ok(()) })
    }

    fn arena_rank(
        &self,
        week: i64,
        bracket: Bracket,
        character_id: i64,
    ) -> BoxFuture<'_, Result<u32, StoreError>> {
        let m = self.inner.lock().unwrap();
        let entries: Vec<Entry> = m
            .arena
            .iter()
            .filter(|(id, s)| {
                s.week == week && s.bracket == bracket && m.characters.iter().any(|c| c.id == **id)
            })
            .map(|(id, s)| Entry {
                id: *id,
                name: String::new(),
                standing: s.clone(),
            })
            .collect();
        let rank = game_core::arena::ranked::rank_of(&entries, week, bracket, character_id);
        Box::pin(async move { Ok(rank) })
    }

    fn arena_entries(
        &self,
        week: i64,
        bracket: Bracket,
    ) -> BoxFuture<'_, Result<Vec<Entry>, StoreError>> {
        #[cfg(feature = "fail-points")]
        if self
            .fail_arena_entries
            .load(std::sync::atomic::Ordering::SeqCst)
        {
            return Box::pin(async { Err(StoreError::Backend("thử lỗi".into())) });
        }
        let m = self.inner.lock().unwrap();
        let mut v: Vec<Entry> = m
            .arena
            .iter()
            .filter(|(_, s)| s.week == week && s.bracket == bracket)
            .filter_map(|(id, s)| {
                let c = m.characters.iter().find(|c| c.id == *id)?;
                Some(Entry {
                    id: *id,
                    name: c.name.clone(),
                    standing: s.clone(),
                })
            })
            .collect();
        v.sort_by_key(|e| e.id);
        Box::pin(async move { Ok(v) })
    }

    fn arena_week_paid(&self, week: i64) -> BoxFuture<'_, Result<bool, StoreError>> {
        let paid = self.inner.lock().unwrap().arena_weeks_paid.contains(&week);
        Box::pin(async move { Ok(paid) })
    }

    fn arena_set_week_paid(&self, week: i64, _at: u64) -> BoxFuture<'_, Result<(), StoreError>> {
        self.inner.lock().unwrap().arena_weeks_paid.insert(week);
        Box::pin(async { Ok(()) })
    }

    fn duel_prizes_since(
        &self,
        character_id: i64,
        since: u64,
    ) -> BoxFuture<'_, Result<u32, StoreError>> {
        let m = self.inner.lock().unwrap();
        let n = m
            .duel_prizes
            .iter()
            .filter(|d| d.counts(character_id, since))
            .count();
        Box::pin(async move { Ok(n as u32) })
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
        let mut m = self.inner.lock().unwrap();
        let today = |id| {
            m.duel_prizes
                .iter()
                .filter(|d| d.counts(id, day_start))
                .count() as u32
        };
        let (ta, tb) = (today(a), today(b));
        let find = |id: i64| m.characters.iter().position(|c| c.id == id);
        let (Some(ia), Some(ib)) = (find(a), find(b)) else {
            let e = StoreError::Backend(format!("không có nhân vật {a} hay {b}"));
            return Box::pin(async move { Err(e) });
        };
        let (mut ca, mut cb) = (m.characters[ia].clone(), m.characters[ib].clone());
        let me = Purse {
            character: &mut cb,
            today: tb,
        };
        let foe = Purse {
            character: &mut ca,
            today: ta,
        };
        let r = prize::hold(&prize, per_day, me, foe, now).map(|()| {
            let balances = [
                wallet::balance(&ca, prize.currency),
                wallet::balance(&cb, prize.currency),
            ];
            m.characters[ia] = ca;
            m.characters[ib] = cb;
            m.duel_prizes.push(DuelPrize {
                a,
                b,
                prize,
                end: None,
                created_at: now,
            });
            PrizeHeld {
                id: m.duel_prizes.len() as i64,
                balances,
            }
        });
        Box::pin(async move { Ok(r) })
    }

    fn duel_prize_close<'a>(
        &'a self,
        id: i64,
        end: PrizeEnd,
        by_mail: bool,
        now: u64,
        text: Translate<'a>,
    ) -> BoxFuture<'a, Result<Vec<PrizePaid>, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let mut paid = Vec::new();
        let row = usize::try_from(id - 1)
            .ok()
            .and_then(|i| m.duel_prizes.get_mut(i))
            .filter(|d| d.end.is_none());
        if let Some(d) = row {
            d.end = Some(end);
            let prize = d.prize;
            for to in crate::arena::payees(end, d.a, d.b) {
                let Some(c) = m.characters.iter_mut().find(|c| c.id == to) else {
                    continue;
                };
                let key = crate::arena::prize_key(id);
                let (amount, note) = prize::pay_out(&prize, end, c, by_mail, key, text);
                let balance = note.is_none().then(|| wallet::balance(c, prize.currency));
                let mail = note.and_then(|n| self.mail.lock().unwrap().insert(to, n, now));
                paid.push(PrizePaid {
                    to,
                    amount,
                    balance,
                    mail,
                });
            }
        }
        Box::pin(async move { Ok(paid) })
    }

    fn duel_prizes_open(&self, before: u64) -> BoxFuture<'_, Result<Vec<i64>, StoreError>> {
        let m = self.inner.lock().unwrap();
        let ids = (1..)
            .zip(&m.duel_prizes)
            .filter(|(_, d)| d.end.is_none() && d.created_at < before)
            .map(|(id, _)| id)
            .collect();
        Box::pin(async move { Ok(ids) })
    }
}
