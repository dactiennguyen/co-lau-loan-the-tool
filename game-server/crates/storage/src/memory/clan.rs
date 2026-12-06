//! Sứ quân của `MemoryStore`: cùng luật với PostgreSQL (migration 0051).

use game_core::action::GameError;
use game_core::clan::Clan;
use game_core::wallet;

use super::MemoryStore;
use crate::{BoxFuture, ClanStore, ClanWrite, StoreError};

impl ClanStore for MemoryStore {
    fn clan_load(
        &self,
        now: u64,
    ) -> BoxFuture<'_, Result<(Vec<Clan>, Vec<(i64, u64)>), StoreError>> {
        let m = self.inner.lock().unwrap();
        let alive = |id: i64| m.characters.iter().any(|c| c.id == id);
        let clans = m
            .clans
            .values()
            .map(|c| {
                let mut c = c.clone();
                c.members.retain(|x| alive(x.id));
                c
            })
            .collect();
        let waits = m
            .clan_waits
            .iter()
            .filter(|&(&id, &until)| until > now && alive(id))
            .map(|(&id, &until)| (id, until))
            .collect();
        Box::pin(async move { Ok((clans, waits)) })
    }

    fn clan_commit(
        &self,
        w: ClanWrite,
    ) -> BoxFuture<'_, Result<Result<(), GameError>, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let result = (|| {
            if let Some((id, charge)) = w.charge {
                let Some(c) = m.characters.iter_mut().find(|c| c.id == id) else {
                    return Err(StoreError::Backend(format!("không có nhân vật {id}")));
                };
                let mut after = c.clone();
                if let Err(e) = wallet::pay(&mut after, charge.currency, charge.amount) {
                    return Ok(Err(e.into()));
                }
                *c = after;
            }
            for c in w.save {
                m.clans.insert(c.id, c);
            }
            for id in &w.delete {
                m.clans.remove(id);
            }
            for (id, until) in w.waits {
                if until == 0 {
                    m.clan_waits.remove(&id);
                } else {
                    m.clan_waits.insert(id, until);
                }
            }
            Ok(Ok(()))
        })();
        Box::pin(async move { result })
    }
}
