//! Sứ quân của `MemoryStore`: cùng luật với PostgreSQL (migration 0051, 0053).

use game_core::action::GameError;
use game_core::clan::Clan;
use game_core::data::Catalog;
use game_core::ground::GroundError;
use game_core::items::{self, Grant};
use game_core::model::BagItem;
use game_core::wallet;

use super::MemoryStore;
use crate::{BoxFuture, ClanStore, ClanWrite, StoreError};

impl ClanStore for MemoryStore {
    fn clan_load(
        &self,
        now: u64,
    ) -> BoxFuture<'_, Result<(Vec<Clan>, Vec<(i64, u64)>), StoreError>> {
        #[cfg(feature = "fail-points")]
        if self
            .fail_clan_load
            .load(std::sync::atomic::Ordering::SeqCst)
        {
            return Box::pin(async { Err(StoreError::Backend("thử lỗi".into())) });
        }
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
        #[cfg(feature = "fail-points")]
        if let Some(gate) = self.clan_commit_gate.lock().unwrap().take() {
            return Box::pin(async move {
                gate.await;
                self.clan_commit(w).await
            });
        }
        let fail = self.clan_fail();
        if fail == 1 {
            return Box::pin(async {
                Err(StoreError::Backend("thử lỗi trước khi ghi".into()))
            });
        }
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
            write(&mut m, w);
            Ok(Ok(()))
        })();
        let result = lost(result, fail);
        Box::pin(async move { result })
    }

    fn clan_next_id(&self) -> BoxFuture<'_, Result<u32, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let top = m.clans.keys().next_back().copied().unwrap_or(0);
        m.clan_seq = m.clan_seq.max(top) + 1;
        let id = m.clan_seq;
        Box::pin(async move { Ok(id) })
    }

    fn clan_commit_grant<'a>(
        &'a self,
        cat: &'a Catalog,
        w: ClanWrite,
        character: i64,
        grant: Vec<Grant>,
    ) -> BoxFuture<'a, Result<Result<(Vec<BagItem>, Vec<BagItem>), GameError>, StoreError>> {
        let fail = self.clan_fail();
        if fail == 1 {
            return Box::pin(async {
                Err(StoreError::Backend("thử lỗi trước khi ghi".into()))
            });
        }
        let mut m = self.inner.lock().unwrap();
        let result = (|| {
            let Some(c) = m.characters.iter().find(|c| c.id == character) else {
                return Err(StoreError::Backend(format!(
                    "không có nhân vật {character}"
                )));
            };
            let mut purse = c.clone();
            if let Some((id, charge)) = w.charge {
                if id != character {
                    return Err(StoreError::Backend(format!(
                        "clan_commit_grant: trừ tiền của {id} khác người nhận {character}"
                    )));
                }
                if let Err(e) = wallet::pay(&mut purse, charge.currency, charge.amount) {
                    return Ok(Err(e.into()));
                }
            }
            let cap = items::capacity(c);
            let before = m.bags.get(&character).cloned().unwrap_or_default();
            let mut bag = before.clone();
            if !items::add_grants(cat, &mut bag, cap, &grant) {
                return Ok(Err(GroundError::BagFull.into()));
            }
            m.bags.insert(character, bag.clone());
            if let Some(c) = m.characters.iter_mut().find(|c| c.id == character) {
                *c = purse;
            }
            write(&mut m, w);
            Ok(Ok((before, bag)))
        })();
        let result = lost(result, fail);
        Box::pin(async move { result })
    }
}

impl MemoryStore {
    /// Xoá nhân vật `id` (test, `fail-points`): như nhân vật bị xoá, `clan_load` bỏ thành viên đó.
    #[cfg(feature = "fail-points")]
    pub fn forget_character(&self, id: i64) {
        self.inner.lock().unwrap().characters.retain(|c| c.id != id);
    }

    /// Lần ghi này có thử lỗi không (`fail_clan_commit`, dùng một lần); 0 khi không bật `fail-points`.
    fn clan_fail(&self) -> u8 {
        #[cfg(feature = "fail-points")]
        {
            self.fail_clan_commit
                .swap(0, std::sync::atomic::Ordering::SeqCst)
        }
        #[cfg(not(feature = "fail-points"))]
        {
            0
        }
    }
}

/// Thử lỗi 2: đã ghi nhưng trả lỗi kết nối.
fn lost<T>(r: Result<T, StoreError>, fail: u8) -> Result<T, StoreError> {
    match r {
        Ok(_) if fail == 2 => Err(StoreError::Backend("thử mất trả lời sau khi ghi".into())),
        r => r,
    }
}

fn write(m: &mut super::Memory, w: ClanWrite) {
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
}
